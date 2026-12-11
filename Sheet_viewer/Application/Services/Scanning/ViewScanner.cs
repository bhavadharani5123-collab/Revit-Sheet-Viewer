using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Serilog;
using Sheet_viewer.Utilities;

namespace Sheet_viewer.Application.Services.Scanning
{
    /// <summary>
    /// Collects views with category-specific Revit API filters.
    /// Does not apply duplicate or placement logic.
    ///
    /// Key design rule: NEVER filter by Copy suffix here.
    /// Every valid Revit element in the requested category is collected 100%
    /// and handed to <see cref="DuplicateDetectionService"/> intact.
    /// </summary>
    public sealed class ViewScanner
    {
        private readonly Document _document;

        public ViewScanner(Document document)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
        }

        public IReadOnlyList<ScanCandidate> Collect(SheetViewerCategory category)
        {
            var views = category switch
            {
                SheetViewerCategory.FloorPlans    => CollectByViewType(ViewType.FloorPlan),
                SheetViewerCategory.CeilingPlans  => CollectByViewType(ViewType.CeilingPlan),
                SheetViewerCategory.Sections      => CollectByViewType(ViewType.Section),
                SheetViewerCategory.Elevations    => CollectByViewType(ViewType.Elevation),
                SheetViewerCategory.ThreeDViews   => CollectByViewType(ViewType.ThreeD),
                SheetViewerCategory.DraftingViews => CollectByViewType(ViewType.DraftingView),
                SheetViewerCategory.Legends       => CollectByViewType(ViewType.Legend),
                SheetViewerCategory.Callouts      => CollectCallouts(),
                _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Not a view category.")
            };

            string label = CategoryDisplayName(category);

            // ── Diagnostic: log every element collected ───────────────────────
            Log.Information("[ViewScanner] {Category}: collected {Count} view(s) total.", label, views.Count);

            foreach (var view in views)
            {
                Log.Debug(
                    "[ViewScanner] {Category} | Id={Id} Name='{Name}' ViewType={VT} IsCallout={IC}",
                    label,
                    view.Id.ToIdValue(),
                    view.Name,
                    view.ViewType,
                    ViewCalloutClassifier.IsCallout(view));
            }

            return views
                .Select(v => new ScanCandidate
                {
                    ElementId   = v.Id,
                    Name        = v.Name,
                    DisplayName = v.Name,
                    Category    = label
                })
                .ToList();
        }

        private List<View> CollectByViewType(ViewType viewType)
        {
            return new FilteredElementCollector(_document)
                .OfClass(typeof(View))
                .WhereElementIsNotElementType()
                .Cast<View>()
                .Where(v => v != null && !v.IsTemplate && v.ViewType == viewType)
                .ToList();
        }

        private List<View> CollectCallouts()
        {
            return new FilteredElementCollector(_document)
                .OfClass(typeof(View))
                .WhereElementIsNotElementType()
                .Cast<View>()
                .Where(v => v != null && !v.IsTemplate && ViewCalloutClassifier.IsCallout(v))
                .ToList();
        }

        public static string CategoryDisplayName(SheetViewerCategory category) => category switch
        {
            SheetViewerCategory.FloorPlans    => "Floor Plans",
            SheetViewerCategory.CeilingPlans  => "Ceiling Plans",
            SheetViewerCategory.Sections      => "Sections",
            SheetViewerCategory.Elevations    => "Elevations",
            SheetViewerCategory.ThreeDViews   => "3D Views",
            SheetViewerCategory.DraftingViews => "Drafting Views",
            SheetViewerCategory.Legends       => "Legends",
            SheetViewerCategory.Callouts      => "Callouts",
            _                                 => category.ToString()
        };
    }
}
