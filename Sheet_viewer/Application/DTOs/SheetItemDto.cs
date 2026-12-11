using System.Collections.Generic;
using Sheet_viewer.Domain.Entities;
using Sheet_viewer.Domain.Enums;

namespace Sheet_viewer.Application.DTOs
{
    /// <summary>
    /// Lightweight DTO representing a single scanned view or sheet,
    /// ready for binding in the WPF DataGrid.
    /// </summary>
    public sealed class SheetItemDto
    {
        public int ElementId { get; init; }
        public string Name { get; init; } = string.Empty;
        public string NormalizedName { get; init; } = string.Empty;
        public SheetItemType ItemType { get; init; }
        public string TypeLabel { get; init; } = string.Empty;
        public bool IsPlacedOnSheet { get; init; }
        public string PlacedOnSheetDisplay { get; init; } = "-";
        public bool IsEmptySheet { get; init; }
        public bool IsTemporarySheet { get; init; }
        public bool IsDuplicate { get; init; }
        public bool IsOriginal { get; init; }
        public bool IsRemovable { get; init; }
        public bool IsSelected { get; init; }
        public string? SheetNumber { get; init; }

        /// <summary>Full display name, e.g. "Floor Plan: Ground Floor".</summary>
        public string DisplayName => $"{TypeLabel}: {Name}";

        /// <summary>Maps a domain SheetItem to this DTO.</summary>
        public static SheetItemDto FromDomain(SheetItem item) => new SheetItemDto
        {
            ElementId            = item.ElementId,
            Name                 = item.Name,
            NormalizedName       = item.NormalizedName,
            ItemType             = item.ItemType,
            TypeLabel            = item.TypeLabel,
            IsPlacedOnSheet      = item.IsPlacedOnSheet,
            PlacedOnSheetDisplay = item.PlacedOnSheetDisplay,
            IsEmptySheet         = item.IsEmptySheet,
            IsTemporarySheet     = item.IsTemporarySheet,
            IsDuplicate          = item.IsDuplicate,
            IsOriginal           = item.IsOriginal,
            IsRemovable          = item.IsRemovable,
            IsSelected           = item.IsSelected,
            SheetNumber          = item.SheetNumber,
        };
    }
}
