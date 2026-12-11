namespace Sheet_viewer.Domain.Interfaces
{
    /// <summary>
    /// Responsible for normalizing a raw Revit view/sheet name into a base name
    /// by removing valid trailing Copy suffixes.
    ///
    /// Algorithm:
    ///   1. Trim leading/trailing whitespace
    ///   2. Collapse internal whitespace runs to a single space
    ///   3. Case-insensitively remove trailing " Copy" or " Copy N" suffixes
    ///      (repeated until the name is stable)
    ///   4. Return the normalised base name
    ///
    /// Examples:
    ///   "NORTH CORRIDOR FIRST FLOOR Copy 2" → "NORTH CORRIDOR FIRST FLOOR"
    ///   "Level 01 Copy"                     → "Level 01"
    ///   "Section A Copy 1"                  → "Section A"
    ///   "TEMPORARY ELECTRICAL"              → "TEMPORARY ELECTRICAL"  (unchanged — no Copy suffix)
    /// </summary>
    public interface INameNormalizer
    {
        /// <summary>
        /// Returns the normalised base name of the given raw name.
        /// Never returns null; an empty/null input returns an empty string.
        /// </summary>
        string Normalize(string rawName);

        /// <summary>
        /// Returns true when <paramref name="rawName"/> contains a valid Copy suffix or prefix
        /// (i.e. Normalize(rawName) != rawName, ignoring case/whitespace).
        /// </summary>
        bool HasCopySuffix(string rawName);

        /// <summary>
        /// Returns 0 for original items, 1 for "Copy", N for "Copy N" or "Copy (N)".
        /// </summary>
        int GetCopyNumber(string rawName);

        /// <summary>
        /// Normalizes CAD/DWG import names by stripping copy indicators while preserving or handling extensions.
        /// </summary>
        string NormalizeImportName(string rawName);
    }
}
