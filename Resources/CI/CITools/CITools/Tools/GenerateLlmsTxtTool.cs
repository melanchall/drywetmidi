using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CITools.Tools
{
    [Tool("GenerateLlmsTxt")]
    internal sealed class GenerateLlmsTxtTool : ITool
    {
        private sealed record Article(string Section, string Title, string SourcePath, string Url);

        private sealed record ApiNamespace(string Name, string Url);

        private const string BaseUrl = "https://melanchall.github.io/drywetmidi/";
        private const string ArticlesFolderName = "articles";
        private const string ApiFolderName = "api";
        private const string ApiTocFileName = "toc.json";
        private const string TocFileName = "toc.md";
        private const string LlmsTxtFileName = "llms.txt";
        private const string LlmsFullTxtFileName = "llms-full.txt";
        private const string XrefMapFileName = "xrefmap.yml";
        private const string MigrationArticleUid = "a_develop_migration_to_9";

        private static readonly Regex SectionRegex = new(@"^#\s+(?<title>[^\[].*?)\s*$");
        private static readonly Regex TocItemRegex = new(@"^#{2,}\s+\[(?<title>.+?)\]\((?<path>.+?\.md)\)\s*$");
        private static readonly Regex FrontMatterRegex = new(@"\A---\s*\r?\n(?<content>.*?)\r?\n---\s*(\r?\n|\z)", RegexOptions.Singleline);
        private static readonly Regex XrefMapUidRegex = new(@"^- uid:\s*(?<uid>\S+)\s*$");
        private static readonly Regex XrefMapHrefRegex = new(@"^\s+href:\s*(?<href>\S+)\s*$");
        private static readonly Regex XrefLinkRegex = new(@"\[(?<label>[^\]]*)\]\(xref:(?<uid>[^()#\s]+(\([^()\s]*\))?)(?<anchor>#[^)\s]*)?\)");
        private static readonly Regex RelativeLinkRegex = new(@"\]\((?!https?:|xref:|#|mailto:)(?<path>[^)\s]+?)(?<anchor>#[^)\s]*)?\)");

        public void Execute(string[] args)
        {
            if (args.Length < 2)
                throw new ArgumentException("Invalid number of arguments. Expected 2 arguments: path to the docs root folder and path to the built site folder.");

            var docsRootPath = args[0];
            if (!Directory.Exists(docsRootPath))
                throw new DirectoryNotFoundException($"Docs root folder not found at path: '{docsRootPath}'.");

            var sitePath = args[1];
            if (!Directory.Exists(sitePath))
                throw new DirectoryNotFoundException($"Site folder not found at path: '{sitePath}'.");

            var articlesPath = Path.Combine(docsRootPath, ArticlesFolderName);

            Console.WriteLine($"Reading articles from '{articlesPath}'...");
            var articles = GetArticles(articlesPath);
            Console.WriteLine($"- {articles.Count} articles found");

            Console.WriteLine("Reading xref map...");
            var xrefUrls = GetXrefUrls(sitePath);
            Console.WriteLine($"- {xrefUrls.Count} UIDs found");

            var migrationArticleUrl = xrefUrls.TryGetValue(MigrationArticleUid, out var url)
                ? url
                : throw new InvalidOperationException($"Migration article with UID '{MigrationArticleUid}' not found.");

            Console.WriteLine("Reading API namespaces...");
            var apiNamespaces = GetApiNamespaces(sitePath);
            Console.WriteLine($"- {apiNamespaces.Count} namespaces found");

            var llmsTxtPath = Path.Combine(sitePath, LlmsTxtFileName);
            Console.WriteLine($"Writing '{llmsTxtPath}'...");
            File.WriteAllText(llmsTxtPath, GetLlmsTxtContent(articles, apiNamespaces, migrationArticleUrl));
            Console.WriteLine("- written");

            var llmsFullTxtPath = Path.Combine(sitePath, LlmsFullTxtFileName);
            Console.WriteLine($"Writing '{llmsFullTxtPath}'...");
            File.WriteAllText(llmsFullTxtPath, GetLlmsFullTxtContent(articles, xrefUrls, migrationArticleUrl));
            Console.WriteLine("- written");
        }

        private static List<Article> GetArticles(string articlesPath)
        {
            var tocPath = Path.Combine(articlesPath, TocFileName);
            if (!File.Exists(tocPath))
                throw new FileNotFoundException($"Articles TOC file not found at path: '{tocPath}'.");

            var result = new List<Article>();
            var section = string.Empty;

            foreach (var line in File.ReadAllLines(tocPath))
            {
                var sectionMatch = SectionRegex.Match(line);
                if (sectionMatch.Success)
                {
                    section = sectionMatch.Groups["title"].Value;
                    continue;
                }

                var itemMatch = TocItemRegex.Match(line);
                if (!itemMatch.Success)
                    continue;

                var relativePath = itemMatch.Groups["path"].Value;
                var sourcePath = Path.Combine(articlesPath, relativePath);
                if (!File.Exists(sourcePath))
                    throw new FileNotFoundException($"Article file not found at path: '{sourcePath}'.");

                var articleUrl = $"{BaseUrl}{ArticlesFolderName}/{Path.ChangeExtension(relativePath, ".html")}";
                result.Add(new Article(section, itemMatch.Groups["title"].Value, sourcePath, articleUrl));
            }

            return result;
        }

        private static List<ApiNamespace> GetApiNamespaces(string sitePath)
        {
            var apiTocPath = Path.Combine(sitePath, ApiFolderName, ApiTocFileName);
            if (!File.Exists(apiTocPath))
                throw new FileNotFoundException($"API TOC file not found at path: '{apiTocPath}'.");

            using var apiTocDocument = JsonDocument.Parse(File.ReadAllText(apiTocPath));
            var result = new List<ApiNamespace>();

            foreach (var item in apiTocDocument.RootElement.GetProperty("items").EnumerateArray())
            {
                var name = item.GetProperty("name").GetString();
                var href = item.GetProperty("href").GetString();
                result.Add(new ApiNamespace(name!, $"{BaseUrl}{ApiFolderName}/{href}"));
            }

            return result;
        }

        private static Dictionary<string, string> GetXrefUrls(string sitePath)
        {
            var xrefMapPath = Path.Combine(sitePath, XrefMapFileName);
            if (!File.Exists(xrefMapPath))
                throw new FileNotFoundException($"Xref map file not found at path: '{xrefMapPath}'.");

            var result = new Dictionary<string, string>();
            string? uid = null;

            foreach (var line in File.ReadAllLines(xrefMapPath))
            {
                var uidMatch = XrefMapUidRegex.Match(line);
                if (uidMatch.Success)
                {
                    uid = uidMatch.Groups["uid"].Value;
                    continue;
                }

                var hrefMatch = XrefMapHrefRegex.Match(line);
                if (uid == null || !hrefMatch.Success)
                    continue;

                result[uid] = $"{BaseUrl}{hrefMatch.Groups["href"].Value}";
                uid = null;
            }

            return result;
        }

        private static string GetLlmsTxtContent(IEnumerable<Article> articles, IEnumerable<ApiNamespace> apiNamespaces, string migrationArticleUrl)
        {
            var stringBuilder = new StringBuilder();

            stringBuilder.AppendLine("# DryWetMIDI");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine("> DryWetMIDI is a .NET library to work with MIDI data and MIDI devices. It allows to read, write and create Standard MIDI Files, send and receive MIDI events via MIDI endpoints, play and record MIDI data, manage MIDI data using high-level objects like notes and chords with different time representations, and use music theory API.");
            stringBuilder.AppendLine();
            AppendVersionNotes(stringBuilder, migrationArticleUrl);
            stringBuilder.AppendLine($"Full content of all the articles is available in [{LlmsFullTxtFileName}]({BaseUrl}{LlmsFullTxtFileName}).");

            foreach (var sectionArticles in articles.GroupBy(a => a.Section))
            {
                stringBuilder.AppendLine();
                stringBuilder.AppendLine($"## {sectionArticles.Key}");
                stringBuilder.AppendLine();

                foreach (var article in sectionArticles)
                {
                    stringBuilder.AppendLine($"- [{article.Title}]({article.Url})");
                }
            }

            stringBuilder.AppendLine();
            stringBuilder.AppendLine("## API reference");
            stringBuilder.AppendLine();

            foreach (var apiNamespace in apiNamespaces)
            {
                stringBuilder.AppendLine($"- [{apiNamespace.Name}]({apiNamespace.Url})");
            }

            stringBuilder.AppendLine();
            stringBuilder.AppendLine("## Optional");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine($"- [Obsolete API]({BaseUrl}obsolete/obsolete.html): Obsolete and removed API with replacements.");
            stringBuilder.AppendLine("- [GitHub repository](https://github.com/melanchall/drywetmidi): Source code, issues and discussions.");

            return stringBuilder.ToString();
        }

        private static string GetLlmsFullTxtContent(IEnumerable<Article> articles, IReadOnlyDictionary<string, string> xrefUrls, string migrationArticleUrl)
        {
            var stringBuilder = new StringBuilder();

            stringBuilder.AppendLine("# DryWetMIDI");
            stringBuilder.AppendLine();
            AppendVersionNotes(stringBuilder, migrationArticleUrl);

            foreach (var article in articles)
            {
                var content = FrontMatterRegex.Replace(ReadArticle(article.SourcePath), string.Empty);
                content = ReplaceXrefLinks(content, xrefUrls);
                content = ReplaceRelativeLinks(content, article.Url);

                stringBuilder.AppendLine();
                stringBuilder.AppendLine("---");
                stringBuilder.AppendLine();
                stringBuilder.AppendLine($"Source: {article.Url}");
                stringBuilder.AppendLine();
                stringBuilder.AppendLine(content.Trim());
            }

            return stringBuilder.ToString();
        }

        private static void AppendVersionNotes(StringBuilder stringBuilder, string migrationArticleUrl)
        {
            stringBuilder.AppendLine("Important notes for generating code:");
            stringBuilder.AppendLine();
            stringBuilder.AppendLine("- This documentation describes the latest version of the library (9.x). Version 9.0.0 contains breaking changes compared to 8.x, so code written for older versions may not compile.");
            stringBuilder.AppendLine("- MIDI devices API has been replaced with MIDI endpoints one: use `InputEndpoint`, `OutputEndpoint`, `MidiEndpoint`, `IInputEndpoint`, `IOutputEndpoint`, `EndpointsWatcher` and `EndpointsConnector` instead of `InputDevice`, `OutputDevice`, `MidiDevice`, `IInputDevice`, `IOutputDevice`, `DevicesWatcher` and `DevicesConnector`.");
            stringBuilder.AppendLine("- Information about the device an endpoint belongs to is retrieved via `MidiEndpoint.GetDeviceInformation()`.");
            stringBuilder.AppendLine("- Windows-specific settings are set via `LibraryConfiguration.WindowsConfiguration` (`Melanchall.DryWetMidi.Configuration` namespace).");
            stringBuilder.AppendLine($"- See [Migration to 9.0.0]({migrationArticleUrl}) for the full list of changes.");
            stringBuilder.AppendLine();
        }

        private static string ReadArticle(string path)
        {
            return File.ReadAllText(path).TrimStart('\uFEFF');
        }

        private static string ReplaceXrefLinks(string content, IReadOnlyDictionary<string, string> xrefUrls)
        {
            return XrefLinkRegex.Replace(content, match =>
            {
                var label = match.Groups["label"].Value;
                var uid = match.Groups["uid"].Value;

                if (!xrefUrls.TryGetValue(uid, out var url))
                    return label;

                var anchor = match.Groups["anchor"].Value;
                if (!string.IsNullOrEmpty(anchor))
                    url = url.Split('#')[0] + anchor;

                return $"[{label}]({url})";
            });
        }

        private static string ReplaceRelativeLinks(string content, string articleUrl)
        {
            var articleUri = new Uri(articleUrl);

            return RelativeLinkRegex.Replace(content, match =>
            {
                var path = match.Groups["path"].Value;
                if (path.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                    path = Path.ChangeExtension(path, ".html");

                var absoluteUrl = new Uri(articleUri, path).AbsoluteUri;
                return $"]({absoluteUrl}{match.Groups["anchor"].Value})";
            });
        }
    }
}
