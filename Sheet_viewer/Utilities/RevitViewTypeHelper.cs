using Autodesk.Revit.DB;
using Sheet_viewer.Domain.Enums;

namespace Sheet_viewer.Utilities
{
    /// <summary>
    /// Helps categorize Revit View elements into SheetItemType.
    /// </summary>
    public static class RevitViewTypeHelper
    {
        /// <summary>
        /// Determines the SheetItemType for a given Revit View.
        /// Returns null if the view is not one of the explicitly supported view categories.
        /// </summary>
        public static SheetItemType? GetSheetItemType(View view)
        {
            if (view == null || view.IsTemplate)
                return null;

            if (view is ViewSection calloutSection && calloutSection.IsCallout)
                return SheetItemType.Callout;

            if (view is ViewPlan calloutPlan && calloutPlan.IsCallout)
                return SheetItemType.Callout;

            switch (view.ViewType)
            {
                case ViewType.FloorPlan:
                    return SheetItemType.FloorPlan;

                case ViewType.CeilingPlan:
                    return SheetItemType.CeilingPlan;

                case ViewType.Elevation:
                    return SheetItemType.Elevation;

                case ViewType.ThreeD:
                    return SheetItemType.ThreeDView;

                case ViewType.DraftingView:
                    return SheetItemType.DraftingView;

                case ViewType.Legend:
                    return SheetItemType.Legend;

                case ViewType.Section:
                    return SheetItemType.Section;

                case ViewType.DrawingSheet:
                    return SheetItemType.Sheet;

                default:
                    return null;
            }
        }

        /// <summary>
        /// Returns a human-readable display label for a SheetItemType.
        /// </summary>
        public static string GetTypeLabel(SheetItemType itemType)
        {
            switch (itemType)
            {
                case SheetItemType.FloorPlan:
                    return "Floor Plan";
                case SheetItemType.CeilingPlan:
                    return "Ceiling Plan";
                case SheetItemType.Section:
                    return "Section";
                case SheetItemType.Elevation:
                    return "Elevation";
                case SheetItemType.ThreeDView:
                    return "3D View";
                case SheetItemType.DraftingView:
                    return "Drafting View";
                case SheetItemType.Legend:
                    return "Legend";
                case SheetItemType.Callout:
                    return "Callout";
                case SheetItemType.Sheet:
                    return "Sheet";
                case SheetItemType.EmptySheet:
                    return "Empty Sheet";
                case SheetItemType.TemporarySheet:
                    return "Temporary Sheet";
                default:
                    return itemType.ToString();
            }
        }
    }
}
