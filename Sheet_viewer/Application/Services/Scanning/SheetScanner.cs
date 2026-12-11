using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Autodesk.Revit.DB;
using Serilog;
using Sheet_viewer.Utilities;

namespace Sheet_viewer.Application.Services.Scanning
{
    /// <summary>
    /// Collects sheets through ViewSheet — never through OfClass(typeof(View)) / ViewType.
    /// </summary>
    public sealed class SheetScanner
    {
        private static readonly Regex TemporarySheetRegex = new(
            @"\bTEMP(?:ORARY)?\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly Document _document;

        public SheetScanner(Document document)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
        }

        /// <summary>Non-placeholder sheets used for duplicate-name detection.</summary>
        public IReadOnlyList<ScanCandidate> CollectNormalSheets()
        {
            var sheets = CollectViewSheets().Where(s => !s.IsPlaceholder).ToList();
            Log.Information("[SheetScanner] Duplicate Sheets: collected {Count} non-placeholder sheet(s).", sheets.Count);

            foreach (var s in sheets)
                Log.Debug("[SheetScanner] DuplicateSheet | Id={Id} Number='{Num}' Name='{Name}'",
                    s.Id.ToIdValue(), s.SheetNumber, s.Name);

            return ToCandidates(sheets, "Duplicate Sheet", placementOverride: "-");
        }

        /// <summary>Sheets with no placed views / viewports / schedules.</summary>
        public IReadOnlyList<ScanCandidate> CollectEmptySheets()
        {
            var all = CollectViewSheets();
            var empty = all
                .Where(s => !s.IsPlaceholder && RevitSheetHelper.IsEmptySheet(s, _document))
                .ToList();

            Log.Information("[SheetScanner] Empty Sheets: {Empty} of {Total} sheet(s).", empty.Count, all.Count);
            return ToCandidates(empty, "Empty Sheet", placementOverride: "Empty (0 views)");
        }

        /// <summary>
        /// Placeholder / temporary sheets via ViewSheet.IsPlaceholder OR sheet name/number containing 'TEMP' / 'TEMPORARY'.
        /// </summary>
        public IReadOnlyList<ScanCandidate> CollectTemporarySheets()
        {
            var all = CollectViewSheets();
            var temporary = all.Where(IsTemporarySheet).ToList();

            Log.Information("[SheetScanner] Temporary Sheets: {Temp} sheet(s) of {Total} total sheet(s).", temporary.Count, all.Count);

            foreach (var s in temporary)
                Log.Debug("[SheetScanner] TemporarySheet | Id={Id} Number='{Num}' Name='{Name}' IsPlaceholder={IsPH}",
                    s.Id.ToIdValue(), s.SheetNumber, s.Name, s.IsPlaceholder);

            return temporary
                .Select(s => new ScanCandidate
                {
                    ElementId         = s.Id,
                    Name              = s.Name,
                    DisplayName       = $"{s.SheetNumber} - {s.Name}",
                    Category          = "Temporary Sheet",
                    PlacementOverride = s.IsPlaceholder ? "Placeholder" : "Temporary"
                })
                .ToList();
        }

        public static bool IsTemporarySheet(ViewSheet sheet)
        {
            if (sheet == null)
                return false;

            if (sheet.IsPlaceholder)
                return true;

            string name = sheet.Name ?? string.Empty;
            string number = sheet.SheetNumber ?? string.Empty;

            return TemporarySheetRegex.IsMatch($"{name} {number}");
        }

        private List<ViewSheet> CollectViewSheets()
        {
            return new FilteredElementCollector(_document)
                .OfClass(typeof(ViewSheet))
                .WhereElementIsNotElementType()
                .Cast<ViewSheet>()
                .Where(s => s != null)
                .ToList();
        }

        private static List<ScanCandidate> ToCandidates(
            IEnumerable<ViewSheet> sheets,
            string category,
            string placementOverride)
        {
            return sheets
                .Select(s => new ScanCandidate
                {
                    ElementId          = s.Id,
                    Name               = s.Name,
                    DisplayName        = $"{s.SheetNumber} - {s.Name}",
                    Category           = category,
                    PlacementOverride  = placementOverride
                })
                .ToList();
        }
    }
}
