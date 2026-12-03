using System.Net;
using System.Text.RegularExpressions;

namespace CITools.Tools
{
    [Tool("CheckLinks")]
    internal sealed class CheckLinksTool : ITool
    {
        private sealed class LinkCheckResult
        {
            public LinkCheckResult(bool isValid, bool isTransientFailure, string? failureReason)
            {
                IsValid = isValid;
                IsTransientFailure = isTransientFailure;
                FailureReason = failureReason;
            }

            public bool IsValid { get; }

            public bool IsTransientFailure { get; }

            public string? FailureReason { get; }
        }

        private const string LinkPathCharacters = @"-a-zA-Z0-9@:%_\+.~#?&\/=";

        private static readonly Regex LinkRegex = new(
            @"https?:\/\/(www\.)?[-a-zA-Z0-9@:%._\+~#=]{1,256}\.[a-zA-Z0-9]{1,6}\b" +
            $@"(?:[{LinkPathCharacters}]|\([{LinkPathCharacters}]*\))*");
        private static readonly Regex WikiRegex = new(@"melanchall\/drywetmidi\/wiki");

        // example.com is used for placeholder links in code samples;
        // StackOverflow rejects requests from CI runners with 403
        private static readonly string[] IgnoredHosts =
        {
            "example.com",
            "stackoverflow.com"
        };

        private const int AttemptsCount = 3;
        private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

        public void Execute(string[] args)
        {
            if (args.Length < 2)
                throw new InvalidOperationException("Invalid arguments count.");

            var directoryPath = Path.GetFullPath(args[0]);
            var filter = args[1];

            if (!Directory.Exists(directoryPath))
                throw new InvalidOperationException($"Directory '{directoryPath}' doesn't exist.");

            var files = GetFiles(directoryPath, filter);

            using var httpClient = GetHttpClient();
            var failedLinks = CheckLinks(directoryPath, files, httpClient);

            if (failedLinks.Any())
            {
                Console.WriteLine("Failed links:");

                foreach (var failedLink in failedLinks)
                {
                    Console.WriteLine($"- {failedLink}");
                }

                throw new InvalidOperationException("There are failed checks.");
            }
        }

        private static HttpClient GetHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = RequestTimeout
            };

            client.DefaultRequestHeaders.Add("User-Agent", "C# App");
            return client;
        }

        private static List<string> CheckLinks(
            string directoryPath,
            string[] files,
            HttpClient httpClient)
        {
            Console.WriteLine("Checking links...");

            var filesCount = files.Length;
            var checkedLinks = new Dictionary<string, bool>();
            var failedLinks = new List<string>();

            for (var i = 0; i < filesCount; i++)
            {
                var filePath = files[i];
                var relativeFilePath = Path.GetRelativePath(directoryPath, filePath);
                Console.WriteLine($"[{i + 1}/{filesCount}] {relativeFilePath}");

                var fileText = File.ReadAllText(filePath).Replace("&amp;", "&");
                var matches = LinkRegex.Matches(fileText);
                if (!matches.Any())
                {
                    Console.WriteLine("- no links");
                    continue;
                }

                foreach (Match match in matches)
                {
                    var link = match.Value.TrimEnd('.');
                    Console.WriteLine($"- {link}...");

                    if (IsIgnoredLink(link))
                    {
                        Console.WriteLine("-- ignored");
                        continue;
                    }

                    if (!checkedLinks.TryGetValue(link, out var linkIsValid))
                    {
                        linkIsValid = CheckLink(link, httpClient);
                        checkedLinks.Add(link, linkIsValid);
                    }
                    else
                    {
                        Console.WriteLine("-- already checked");
                    }

                    if (linkIsValid)
                        Console.WriteLine("-- OK");
                    else
                    {
                        Console.WriteLine("-- FAIL");
                        failedLinks.Add($"{link} ({relativeFilePath})");
                    }
                }
            }

            return failedLinks;
        }

        private static bool IsIgnoredLink(string link)
        {
            if (!Uri.TryCreate(link, UriKind.Absolute, out var uri))
                return false;

            var host = uri.Host;
            return IgnoredHosts.Any(ignoredHost =>
                host.Equals(ignoredHost, StringComparison.OrdinalIgnoreCase) ||
                host.EndsWith($".{ignoredHost}", StringComparison.OrdinalIgnoreCase));
        }

        private static bool CheckLink(
            string link,
            HttpClient httpClient)
        {
            if (WikiRegex.IsMatch(link))
            {
                Console.WriteLine("-- failed with: Wiki link is prohibited");
                return false;
            }

            for (var i = 0; i < AttemptsCount; i++)
            {
                var result = GetLinkCheckResult(link, httpClient).GetAwaiter().GetResult();
                if (result.IsValid)
                    return true;

                Console.WriteLine($"-- failed with: {result.FailureReason}");

                if (!result.IsTransientFailure || i == AttemptsCount - 1)
                    break;

                Console.WriteLine("-- retrying...");
                Thread.Sleep(RetryInterval);
            }

            return false;
        }

        private static async Task<LinkCheckResult> GetLinkCheckResult(
            string link,
            HttpClient httpClient)
        {
            try
            {
                using var response = await httpClient.GetAsync(link, HttpCompletionOption.ResponseHeadersRead);
                if (response.IsSuccessStatusCode)
                    return new LinkCheckResult(true, false, null);

                var statusCode = response.StatusCode;
                var isTransientFailure =
                    statusCode == HttpStatusCode.RequestTimeout ||
                    statusCode == HttpStatusCode.TooManyRequests ||
                    (int)statusCode >= 500;

                return new LinkCheckResult(false, isTransientFailure, $"{(int)statusCode} {statusCode}");
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                return new LinkCheckResult(false, true, ex.Message);
            }
        }

        private static string[] GetFiles(string directoryPath, string filter)
        {
            Console.WriteLine($"Searching files in the directory '{directoryPath}' by '{filter}' filter...");

            var files = Directory.GetFiles(directoryPath, filter, SearchOption.AllDirectories);

            Console.WriteLine($"- {files.Length} files found");
            return files;
        }
    }
}
