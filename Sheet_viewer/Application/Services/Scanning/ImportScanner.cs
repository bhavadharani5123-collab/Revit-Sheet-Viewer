using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Serilog;
using Sheet_viewer.Utilities;

namespace Sheet_viewer.Application.Services.Scanning
{
    public sealed class ImportScanner
    {
        private readonly Document _document;

        public ImportScanner(Document document)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
        }

        public IReadOnlyList<ScanCandidate> Collect()
        {
            var candidates = new FilteredElementCollector(_document)
                .OfClass(typeof(ImportInstance))
                .WhereElementIsNotElementType()
                .Cast<ImportInstance>()
                .Select(i =>
                {
                    string name = GetImportName(i);
                    return new ScanCandidate
                    {
                        ElementId                  = i.Id,
                        Name                       = name,
                        DisplayName                = name,
                        Category                   = "Import",
                        PlacementOverride          = "-",
                        UseImportNameNormalization = true
                    };
                })
                .ToList();

            Log.Information("[ImportScanner] Import: collected {Count} ImportInstance element(s).", candidates.Count);

            foreach (var c in candidates)
                Log.Debug("[ImportScanner] Id={Id} Name='{Name}'", c.ElementId.ToIdValue(), c.Name);

            return candidates;
        }

        private static string GetImportName(ImportInstance import)
        {
            if (import == null)
                return string.Empty;

            string n = import.Name;
            return string.IsNullOrWhiteSpace(n)
                ? $"Import {import.Id.ToIdValue()}"
                : n;
        }
    }
}
