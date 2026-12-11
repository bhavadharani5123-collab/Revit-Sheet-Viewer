using System;
using System.Text.RegularExpressions;
using Sheet_viewer.Domain.Interfaces;

namespace Sheet_viewer.Utilities
{
    /// <summary>
    /// Implements <see cref="INameNormalizer"/> using a robust regex-based approach.
    ///
    /// Recognizes all Revit copy naming variations:
    ///   - "Level 01 Copy"          → "Level 01"
    ///   - "Level 01 Copy 1"        → "Level 01"
    ///   - "Level 01 Copy1"         → "Level 01"
    ///   - "Level 01 Copy (1)"      → "Level 01"
    ///   - "Level 01 Copy(1)"       → "Level 01"
    ///   - "Level 01 - Copy 1"      → "Level 01"
    ///   - "Level 01 (Copy 1)"      → "Level 01"
    ///   - "Copy of Level 01"       → "Level 01"
    ///   - "Copy 1 of Level 01"     → "Level 01"
    ///   - "floor Copy 1.dwg"       → "floor.dwg"
    ///   - "floor.dwg Copy 1"       → "floor.dwg"
    /// </summary>
    public sealed class NameNormalizer : INameNormalizer
    {
        // Matches trailing Copy patterns:
        //   optional " - " or "_" delimiter
        //   "(Copy 1)", "(Copy)", "Copy", "Copy 1", "Copy1", "Copy (1)", "Copy(1)"
        //   lookahead for optional extension or end of string
        private static readonly Regex TrailingCopyRegex = new Regex(
            @"\s*[-_]?\s*(?:\(Copy(?:\s*\d+|\s*\(\d+\))?\)|\bCopy(?:\s*\d+|\s*\(\d+\))?)\s*(?=\.[a-zA-Z0-9]+$|$)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Matches leading "Copy of", "Copy 1 of", "Copy (1) of"
        private static readonly Regex LeadingCopyRegex = new Regex(
            @"^\s*Copy(?:\s*\d+|\s*\(\d+\))?\s+of\s+",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Matches multiple internal whitespace characters
        private static readonly Regex CollapseWhitespace = new Regex(
            @"\s{2,}",
            RegexOptions.Compiled);

        /// <inheritdoc />
        public string Normalize(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return string.Empty;

            // Step 1: Trim & collapse whitespace
            var name = CollapseWhitespace.Replace(rawName.Trim(), " ");

            // Step 2: Remove leading "Copy of" prefixes
            name = LeadingCopyRegex.Replace(name, string.Empty).Trim();

            // Step 3: Remove trailing Copy suffixes (repeated until stable)
            string previous;
            do
            {
                previous = name;
                name = TrailingCopyRegex.Replace(name, string.Empty).TrimEnd();
            }
            while (!string.Equals(name, previous, StringComparison.OrdinalIgnoreCase));

            return name.Trim();
        }

        /// <inheritdoc />
        public bool HasCopySuffix(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return false;

            var normalized = Normalize(rawName);
            var cleaned = CollapseWhitespace.Replace(rawName.Trim(), " ");
            return !string.Equals(normalized, cleaned, StringComparison.OrdinalIgnoreCase);
        }

        /// <inheritdoc />
        public int GetCopyNumber(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return 0;

            string name = rawName.Trim();

            // Check trailing digits in Copy suffix: e.g. "Copy 2", "Copy2", "Copy (2)"
            var m = Regex.Match(
                name,
                @"(?:Copy|Copy\s*\(|\(Copy\s*)\s*(\d+)",
                RegexOptions.IgnoreCase);

            if (m.Success && int.TryParse(m.Groups[1].Value, out int n))
                return n;

            // Check if it's a bare "Copy" or "Copy of" without explicit number
            if (HasCopySuffix(name))
                return 1;

            return 0;
        }

        /// <inheritdoc />
        public string NormalizeImportName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return string.Empty;

            string name = rawName.Trim();

            // Handle "floor Copy 1.dwg"
            name = Regex.Replace(
                name,
                @"\s*[-_]?\s*(?:\(Copy(?:\s*\d+|\s*\(\d+\))?\)|\bCopy(?:\s*\d+|\s*\(\d+\))?)\s*(?=\.[^.]+$)",
                string.Empty,
                RegexOptions.IgnoreCase);

            // Handle trailing copy after extension or without extension
            name = TrailingCopyRegex.Replace(name, string.Empty);

            return Normalize(name);
        }
    }
}
