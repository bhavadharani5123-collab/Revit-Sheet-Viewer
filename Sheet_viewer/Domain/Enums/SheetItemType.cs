namespace Sheet_viewer.Domain.Enums
{
    /// <summary>
    /// Represents all supported view and sheet categories that the scanner targets.
    /// Model elements (walls, doors, rooms, etc.) are explicitly excluded.
    /// </summary>
    public enum SheetItemType
    {
        /// <summary>ViewPlan where ViewType == FloorPlan</summary>
        FloorPlan,

        /// <summary>ViewPlan where ViewType == CeilingPlan</summary>
        CeilingPlan,

        /// <summary>ViewSection where IsCallout == false and ViewType == Section</summary>
        Section,

        /// <summary>ViewSection where ViewType == Elevation</summary>
        Elevation,

        /// <summary>View3D</summary>
        ThreeDView,

        /// <summary>ViewDrafting</summary>
        DraftingView,

        /// <summary>View where ViewType == Legend</summary>
        Legend,

        /// <summary>ViewSection where IsCallout == true</summary>
        Callout,

        /// <summary>A normal placed ViewSheet</summary>
        Sheet,

        /// <summary>A ViewSheet with no placed content (Viewport, Schedule, Legend)</summary>
        EmptySheet,

        /// <summary>A ViewSheet where IsPlaceholder == true (Revit API property)</summary>
        TemporarySheet,

        /// <summary>An imported CAD file (ImportInstance)</summary>
        Import,
    }
}
