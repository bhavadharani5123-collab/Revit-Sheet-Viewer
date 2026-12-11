using System.Collections.Generic;
using System.Linq;
using Sheet_viewer.Domain.Entities;
using Sheet_viewer.Domain.Enums;

namespace Sheet_viewer.Application.DTOs
{
    /// <summary>
    /// DTO representing one duplicate family, ready for UI display.
    /// </summary>
    public sealed class DuplicateResultDto
    {
        public string BaseName { get; init; } = string.Empty;
        public SheetItemType ItemType { get; init; }
        public string TypeLabel { get; init; } = string.Empty;
        public IReadOnlyList<SheetItemDto> Items { get; init; } = new List<SheetItemDto>();

        public override string ToString() => $"[{TypeLabel}] {BaseName} ({Items.Count} items)";

        /// <summary>Maps a domain DuplicateGroup to this DTO.</summary>
        public static DuplicateResultDto FromDomain(DuplicateGroup group) => new DuplicateResultDto
        {
            BaseName  = group.BaseName,
            ItemType  = group.ItemType,
            TypeLabel = group.TypeLabel,
            Items     = group.Items.Select(SheetItemDto.FromDomain).ToList(),
        };
    }

    /// <summary>
    /// Top-level result returned by <see cref="Interfaces.IScanService.Scan"/>.
    /// Contains all items (flat list) + all duplicate groups.
    /// </summary>
    public sealed class ScanResultDto
    {
        /// <summary>Every scanned view and sheet (placed and unplaced).</summary>
        public IReadOnlyList<SheetItemDto> AllItems { get; init; } = new List<SheetItemDto>();

        /// <summary>All duplicate families (groups with 2+ members).</summary>
        public IReadOnlyList<DuplicateResultDto> DuplicateGroups { get; init; } = new List<DuplicateResultDto>();

        /// <summary>Convenience: all items that are members of a duplicate group.</summary>
        public IReadOnlyList<SheetItemDto> DuplicateItems =>
            AllItems.Where(i => i.IsDuplicate).ToList();

        /// <summary>All empty sheets.</summary>
        public IReadOnlyList<SheetItemDto> EmptySheets =>
            AllItems.Where(i => i.IsEmptySheet).ToList();

        /// <summary>All placeholder / temporary sheets.</summary>
        public IReadOnlyList<SheetItemDto> TemporarySheets =>
            AllItems.Where(i => i.IsTemporarySheet).ToList();
    }
}
