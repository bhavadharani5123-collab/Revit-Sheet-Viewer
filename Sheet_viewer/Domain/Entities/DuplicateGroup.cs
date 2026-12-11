using System.Collections.Generic;
using Sheet_viewer.Domain.Enums;

namespace Sheet_viewer.Domain.Entities
{
    /// <summary>
    /// Represents a group of views/sheets that are considered duplicates of each other.
    /// A group contains 2 or more SheetItems that share the same NormalizedName and ItemType.
    /// </summary>
    public sealed class DuplicateGroup
    {
        /// <summary>
        /// The normalised base name shared by all items in this group.
        /// E.g. "NORTH CORRIDOR FIRST FLOOR" (without any Copy suffix).
        /// </summary>
        public string BaseName { get; init; } = string.Empty;

        /// <summary>The category all items in this group belong to.</summary>
        public SheetItemType ItemType { get; init; }

        /// <summary>
        /// Human-readable label for the item type, e.g. "Floor Plan", "Sheet".
        /// </summary>
        public string TypeLabel { get; init; } = string.Empty;

        /// <summary>
        /// All members of this duplicate group (always 2 or more).
        /// Ordered: original first, then copies in ascending Copy-number order.
        /// </summary>
        public IReadOnlyList<SheetItem> Items { get; init; } = new List<SheetItem>();

        public override string ToString() => $"[{TypeLabel}] {BaseName} ({Items.Count} items)";
    }
}
