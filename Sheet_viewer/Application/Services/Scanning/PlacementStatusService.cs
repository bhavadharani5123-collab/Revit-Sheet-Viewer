using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Serilog;

namespace Sheet_viewer.Application.Services.Scanning
{
    /// <summary>
    /// Applies sheet placement AFTER duplicate detection.
    ///
    /// Rules:
    ///   • Copy member not placed on sheet     → DUPLICATE (red, removable)
    ///   • Copy member placed on sheet         → FIX TO CORRECT (yellow, removable)
    ///   • Base original of family             → ORIGINAL (green, not removable)
    ///   • Singleton with no Copy placed       → ORIGINAL (green, not removable)
    ///   • Singleton with no Copy unplaced     → DUPLICATE (red, removable orphan)
    /// </summary>
    public sealed class PlacementStatusService
    {
        private readonly Document _document;

        public PlacementStatusService(Document document)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
        }

        public void Apply(IList<DuplicateItem> items)
        {
            if (items == null || items.Count == 0)
                return;

            Dictionary<ElementId, string> map = BuildPlacementMap();

            foreach (DuplicateItem item in items)
            {
                if (string.IsNullOrEmpty(item.PlacedOnSheet))
                {
                    item.PlacedOnSheet = map.TryGetValue(item.ElementId, out string? label)
                        ? label
                        : "-";
                }

                // If this is a singleton without Copy suffix:
                // Placed on sheet => ORIGINAL (green, protected)
                // Unplaced        => DUPLICATE (red, removable orphan)
                if (item.IsSingletonWithoutCopy)
                {
                    if (item.IsPlacedOnSheet)
                    {
                        item.IsOriginal  = true;
                        item.IsDuplicate = false;
                        item.IsRemovable = false;
                    }
                    else
                    {
                        item.IsOriginal  = false;
                        item.IsDuplicate = true;
                        item.IsRemovable = true;
                    }
                }
            }
        }

        private Dictionary<ElementId, string> BuildPlacementMap()
        {
            var map = new Dictionary<ElementId, string>();

            var sheets = new FilteredElementCollector(_document)
                .OfClass(typeof(ViewSheet))
                .WhereElementIsNotElementType()
                .Cast<ViewSheet>();

            foreach (ViewSheet sheet in sheets)
            {
                if (sheet.IsPlaceholder)
                    continue;

                string label = $"{sheet.SheetNumber} - {sheet.Name}";

                foreach (ElementId viewId in sheet.GetAllPlacedViews())
                {
                    if (map.TryGetValue(viewId, out string? existing))
                        map[viewId] = existing + "; " + label;
                    else
                        map[viewId] = label;
                }
            }

            Log.Debug("[PlacementStatusService] View→sheet map entries: {Count}.", map.Count);
            return map;
        }
    }
}
