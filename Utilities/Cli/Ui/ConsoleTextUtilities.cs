using System.Globalization;
using System.Text;

namespace Melanchall.DryWetMidi.Cli.Ui
{
    internal static class ConsoleTextUtilities
    {
        #region Nested types

        private readonly record struct CodePointsRange(int First, int Last);

        #endregion

        #region Constants

        private const char EmojiPresentationSelector = '\uFE0F';

        private static readonly CodePointsRange[] WideCodePointsRanges =
        {
            new(0x1100, 0x115F),
            new(0x231A, 0x231B),
            new(0x2329, 0x232A),
            new(0x23E9, 0x23EC),
            new(0x23F0, 0x23F0),
            new(0x23F3, 0x23F3),
            new(0x25FD, 0x25FE),
            new(0x2614, 0x2615),
            new(0x2648, 0x2653),
            new(0x267F, 0x267F),
            new(0x2693, 0x2693),
            new(0x26A1, 0x26A1),
            new(0x26AA, 0x26AB),
            new(0x26BD, 0x26BE),
            new(0x26C4, 0x26C5),
            new(0x26CE, 0x26CE),
            new(0x26D4, 0x26D4),
            new(0x26EA, 0x26EA),
            new(0x26F2, 0x26F3),
            new(0x26F5, 0x26F5),
            new(0x26FA, 0x26FA),
            new(0x26FD, 0x26FD),
            new(0x2705, 0x2705),
            new(0x270A, 0x270B),
            new(0x2728, 0x2728),
            new(0x274C, 0x274C),
            new(0x274E, 0x274E),
            new(0x2753, 0x2755),
            new(0x2757, 0x2757),
            new(0x2795, 0x2797),
            new(0x27B0, 0x27B0),
            new(0x27BF, 0x27BF),
            new(0x2B1B, 0x2B1C),
            new(0x2B50, 0x2B50),
            new(0x2B55, 0x2B55),
            new(0x2E80, 0x303E),
            new(0x3041, 0x33FF),
            new(0x3400, 0x4DBF),
            new(0x4E00, 0x9FFF),
            new(0xA000, 0xA4CF),
            new(0xA960, 0xA97F),
            new(0xAC00, 0xD7A3),
            new(0xF900, 0xFAFF),
            new(0xFE10, 0xFE19),
            new(0xFE30, 0xFE6F),
            new(0xFF00, 0xFF60),
            new(0xFFE0, 0xFFE6),
            new(0x16FE0, 0x16FE4),
            new(0x17000, 0x18AFF),
            new(0x1B000, 0x1B2FF),
            new(0x1F004, 0x1F004),
            new(0x1F0CF, 0x1F0CF),
            new(0x1F18E, 0x1F18E),
            new(0x1F191, 0x1F19A),
            new(0x1F200, 0x1F2FF),
            new(0x1F300, 0x1F64F),
            new(0x1F680, 0x1F6FF),
            new(0x1F7E0, 0x1F7EB),
            new(0x1F90C, 0x1F9FF),
            new(0x1FA70, 0x1FAFF),
            new(0x20000, 0x2FFFD),
            new(0x30000, 0x3FFFD),
        };

        #endregion

        #region Methods

        public static string FitToColumnsCount(string text, int columnsCount)
        {
            var result = new StringBuilder();
            var resultColumnsCount = 0;

            var textElementEnumerator = StringInfo.GetTextElementEnumerator(text);

            while (textElementEnumerator.MoveNext())
            {
                var textElement = textElementEnumerator.GetTextElement();
                var textElementColumnsCount = GetColumnsCount(textElement);
                if (textElementColumnsCount == 0)
                    continue;

                if (resultColumnsCount + textElementColumnsCount > columnsCount)
                    break;

                result.Append(textElement);
                resultColumnsCount += textElementColumnsCount;
            }

            result.Append(' ', columnsCount - resultColumnsCount);
            return result.ToString();
        }

        private static int GetColumnsCount(string textElement)
        {
            var rune = Rune.GetRuneAt(textElement, 0);

            switch (Rune.GetUnicodeCategory(rune))
            {
                case UnicodeCategory.Control:
                case UnicodeCategory.Format:
                case UnicodeCategory.NonSpacingMark:
                case UnicodeCategory.EnclosingMark:
                    return 0;
            }

            if (textElement.IndexOf(EmojiPresentationSelector) >= 0 || IsWideCodePoint(rune.Value))
                return 2;

            return 1;
        }

        private static bool IsWideCodePoint(int codePoint)
        {
            foreach (var codePointsRange in WideCodePointsRanges)
            {
                if (codePoint < codePointsRange.First)
                    return false;

                if (codePoint <= codePointsRange.Last)
                    return true;
            }

            return false;
        }

        #endregion
    }
}
