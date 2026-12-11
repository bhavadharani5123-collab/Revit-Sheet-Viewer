using System.Collections.Generic;
using Sheet_viewer.Domain.Enums;

namespace Sheet_viewer.Domain.Entities
{
    /// <summary>
    /// Represents a single scanned view or sheet from the Revit document.
    /// This is a pure domain object — no Revit API references.
    /// </summary>
    public sealed class SheetItem
    {
        /// <summary>Revit ElementId integer value (stored as int for domain purity).</summary>
        public int ElementId { get; init; }

        /// <summary>The raw name as stored in the Revit model.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// Name after normalisation: trimmed, whitespace collapsed, Copy suffix removed.
        /// Used as the key for duplicate-group comparison.
        /// </summary>
        public string NormalizedName { get; init; } = string.Empty;

        /// <summary>Category of this item (FloorPlan, Section, Sheet, etc.).</summary>
        public SheetItemType ItemType { get; init; }

        /// <summary>
        /// Human-readable type label, e.g. "Floor Plan", "3D View", "Sheet".
        /// Used for display in the UI.
        /// </summary>
        public string TypeLabel { get; init; } = string.Empty;

        // ── Sheet placement ────────────────────────────────────────────────

        /// <summary>
        /// True when this view appears on at least one sheet via a Viewport.
        /// Legends may appear on multiple sheets.
        /// </summary>
        public bool IsPlacedOnSheet { get; set; }

        /// <summary>
        /// The display strings for each sheet this item is placed on,
        /// e.g. ["A101 - Ground Floor", "A102 - First Floor"].
        /// Empty for unplaced views.
        /// </summary>
        public List<string> SheetLocations { get; set; } = new List<string>();

        // ── Sheet-specific flags ───────────────────────────────────────────

        /// <summary>True when this is a ViewSheet with no placed Viewports, Schedules or Legends.</summary>
        public bool IsEmptySheet { get; set; }

        /// <summary>True when this is a placeholder/temporary ViewSheet (ViewSheet.IsPlaceholder == true).</summary>
        public bool IsTemporarySheet { get; set; }

        // ── Duplicate flag ─────────────────────────────────────────────────

        /// <summary>
        /// True when this item belongs to a duplicate group (i.e. another item has the same
        /// NormalizedName and ItemType).  Set by DuplicateDetectionService after scanning.
        /// </summary>
        public bool IsDuplicate { get; set; }

        /// <summary>True when this item is identified as the original view/sheet (not a Copy suffix item).</summary>
        public bool IsOriginal { get; set; }

        /// <summary>True when this duplicate item can be removed (i.e. is not the protected original).</summary>
        public bool IsRemovable { get; set; } = true;

        /// <summary>True when the item is checked/selected in the UI.</summary>
        public bool IsSelected { get; set; }

        // ── Sheet number (for sheet items only) ────────────────────────────

        /// <summary>Sheet number, e.g. "A101".  Null for non-sheet items.</summary>
        public string? SheetNumber { get; init; }

        /// <summary>Normalized sheet number used for sheet-level duplicate detection.</summary>
        public string? NormalizedSheetNumber { get; init; }

        // ── Helpers ────────────────────────────────────────────────────────

        /// <summary>Compact display string shown in the "Placed on a sheet" column.</summary>
        public string PlacedOnSheetDisplay
        {
            get
            {
                if (!IsPlacedOnSheet || SheetLocations.Count == 0)
                    return "-";
                return string.Join("; ", SheetLocations);
            }
        }

        /// <summary>Full display name shown in the "Name" column, e.g. "Floor Plan: Ground Floor".</summary>
        public string DisplayName => $"{TypeLabel}: {Name}";

        public override string ToString() => DisplayName;
    }
}
