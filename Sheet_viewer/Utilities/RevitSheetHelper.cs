using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Sheet_viewer.Domain.Enums;

namespace Sheet_viewer.Utilities
{
    /// <summary>
    /// Utility methods for evaluating Revit ViewSheet properties and content.
    /// </summary>
    public static class RevitSheetHelper
    {
        /// <summary>
        /// Determines whether a ViewSheet is an empty sheet.
        /// A sheet is empty if it has no placed viewports, schedule sheet instances, or other placed view elements.
        /// Does NOT base judgment on sheet name.
        /// </summary>
        public static bool IsEmptySheet(ViewSheet sheet, Document doc)
        {
            if (sheet == null)
                return false;

            // Check viewports placed on sheet
            ICollection<ElementId> viewports = sheet.GetAllViewports();
            if (viewports != null && viewports.Count > 0)
                return false;

            // Check schedule sheet instances placed on sheet
            ICollection<ElementId> scheduleInstances = sheet.GetAllPlacedViews();
            if (scheduleInstances != null && scheduleInstances.Count > 0)
                return false;

            // Additional check using FilteredElementCollector for ScheduleSheetInstance or placed elements owned by this sheet
            var collector = new FilteredElementCollector(doc, sheet.Id)
                .WhereElementIsNotElementType();

            // Filter out default non-content view sheet elements (e.g., TitleBlocks might exist, but viewports/schedules count as content)
            // If there are ScheduleSheetInstance elements on the sheet:
            bool hasScheduleOrView = collector.Any(e => e is ScheduleSheetInstance || e is Viewport);
            if (hasScheduleOrView)
                return false;

            return true;
        }

        /// <summary>
        /// Determines whether a ViewSheet is a temporary / placeholder sheet.
        /// Uses Revit API's IsPlaceholder property rather than searching string names like "TEMP".
        /// </summary>
        public static bool IsTemporarySheet(ViewSheet sheet)
        {
            if (sheet == null)
                return false;

            return sheet.IsPlaceholder;
        }

        /// <summary>
        /// Classifies a sheet into Sheet, EmptySheet, or TemporarySheet.
        /// </summary>
        public static SheetItemType ClassifySheet(ViewSheet sheet, Document doc)
        {
            if (IsTemporarySheet(sheet))
                return SheetItemType.TemporarySheet;

            if (IsEmptySheet(sheet, doc))
                return SheetItemType.EmptySheet;

            return SheetItemType.Sheet;
        }
    }
}
