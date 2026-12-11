using Autodesk.Revit.DB;

namespace Sheet_viewer.Application.Services.Scanning
{
    /// <summary>
    /// One collected view, sheet, or import before duplicate detection and placement status.
    /// </summary>
    public sealed class ScanCandidate
    {
        public ElementId ElementId { get; init; } = ElementId.InvalidElementId;

        /// <summary>Raw Revit name used for Copy-suffix normalization and grouping.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Value shown in the DataGrid Name column.</summary>
        public string DisplayName { get; init; } = string.Empty;

        public string Category { get; init; } = string.Empty;

        /// <summary>
        /// When set, placement is not derived from viewports
        /// (empty sheets, placeholders, duplicate sheets, imports).
        /// </summary>
        public string? PlacementOverride { get; init; }

        /// <summary>Use CAD-aware copy stripping (Copy before .dwg, etc.).</summary>
        public bool UseImportNameNormalization { get; init; }
    }
}
