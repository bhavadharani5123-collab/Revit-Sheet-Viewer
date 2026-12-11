using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Sheet_viewer.Application.Services.Scanning;
using Sheet_viewer.Domain.Interfaces;
using Sheet_viewer.Utilities;

namespace Sheet_viewer.Application.Services
{
    public enum SheetViewerCategory
    {
        FloorPlans,
        CeilingPlans,
        Sections,
        Elevations,
        ThreeDViews,
        DraftingViews,
        Legends,
        Callouts,
        DuplicateSheets,
        EmptySheets,
        TemporarySheets,
        Import
    }

    // ── DuplicateItem ────────────────────────────────────────────────────────
    // Inherits ObservableObject so IsSelected raises PropertyChanged
    // and the WPF DataGrid checkbox stays in sync.

    public sealed partial class DuplicateItem : ObservableObject
    {
        public ElementId ElementId  { get; init; } = ElementId.InvalidElementId;
        public string    Category   { get; init; } = string.Empty;
        public string    Name       { get; init; } = string.Empty;
        public string    NormalizedBaseName { get; init; } = string.Empty;

        public bool IsOriginal  { get; set; }
        public bool IsDuplicate { get; set; }
        public bool IsRemovable { get; set; }

        /// <summary>
        /// True when this item is a singleton view with no Copy suffix.
        /// Its final status (ORIGINAL vs DUPLICATE) is resolved by PlacementStatusService based on whether it is placed on a sheet.
        /// </summary>
        public bool IsSingletonWithoutCopy { get; set; }

        [ObservableProperty]
        private bool _isSelected;

        /// <summary>
        /// Set after duplicate detection. Empty until PlacementStatusService runs
        /// (unless a scanner supplied an override such as Placeholder / Empty).
        /// </summary>
        public string PlacedOnSheet { get; set; } = string.Empty;

        public bool IsPlacedOnSheet =>
            !string.IsNullOrWhiteSpace(PlacedOnSheet) &&
            PlacedOnSheet != "-";

        /// <summary>
        /// ORIGINAL = protected original (green, not removable).
        /// FIX TO CORRECT = duplicate copy that is placed on a sheet (yellow, removable).
        /// DUPLICATE = duplicate copy or unplaced singleton that is not on a sheet (red, removable).
        /// </summary>
        public string Status =>
            IsOriginal  ? "ORIGINAL"  :
            IsDuplicate && IsPlacedOnSheet ? "FIX TO CORRECT" :
            IsDuplicate ? "DUPLICATE" :
            string.Empty;

        // Pre-computed search blob for O(1) filter in the ViewModel.
        private string? _searchBlob;
        public bool MatchesSearch(string normalizedQuery)
        {
            _searchBlob ??= string.Concat(
                Name,              "\u0001",
                Category,          "\u0001",
                PlacedOnSheet,     "\u0001",
                Status,            "\u0001",
                NormalizedBaseName).ToLowerInvariant();

            return _searchBlob.Contains(normalizedQuery);
        }
    }

    // ── DuplicateScanResult ──────────────────────────────────────────────────

    public sealed class DuplicateScanResult
    {
        public List<DuplicateItem> Items { get; } = new();

        /// <summary>Only the copy-flagged / removable rows (originals excluded from count).</summary>
        public int DuplicateCount => Items.Count(x => x.IsDuplicate);

        public int GroupCount      { get; set; }
        public int CandidateCount  { get; set; }
        public int ProcessedCount  { get; set; }
    }

    /// <summary>
    /// Orchestrates:
    ///   ViewScanner / SheetScanner / ImportScanner
    ///     → DuplicateDetectionService
    ///     → PlacementStatusService
    /// </summary>
    public sealed class DuplicateScannerService
    {
        private readonly Document _document;
        private readonly INameNormalizer _normalizer;

        public DuplicateScannerService(Document document, INameNormalizer? normalizer = null)
        {
            _document = document ?? throw new ArgumentNullException(nameof(document));
            _normalizer = normalizer ?? new NameNormalizer();
        }

        public DuplicateScanResult Scan(SheetViewerCategory category)
        {
            var result = new DuplicateScanResult();

            Log.Information("========== SHEET VIEWER SCAN ==========");
            Log.Information("Category requested        : {Cat}", category);

            var detector = new DuplicateDetectionService(_normalizer);
            var placement = new PlacementStatusService(_document);

            IReadOnlyList<ScanCandidate> candidates;

            switch (category)
            {
                case SheetViewerCategory.FloorPlans:
                case SheetViewerCategory.CeilingPlans:
                case SheetViewerCategory.Sections:
                case SheetViewerCategory.Elevations:
                case SheetViewerCategory.ThreeDViews:
                case SheetViewerCategory.DraftingViews:
                case SheetViewerCategory.Legends:
                case SheetViewerCategory.Callouts:
                {
                    candidates = new ViewScanner(_document).Collect(category);
                    result.CandidateCount = candidates.Count;
                    LogCandidatesCheck(category, candidates);
                    detector.Detect(candidates, result);
                    break;
                }

                case SheetViewerCategory.DuplicateSheets:
                {
                    candidates = new SheetScanner(_document).CollectNormalSheets();
                    result.CandidateCount = candidates.Count;
                    LogCandidatesCheck(category, candidates);
                    detector.Detect(candidates, result);
                    break;
                }

                case SheetViewerCategory.EmptySheets:
                {
                    candidates = new SheetScanner(_document).CollectEmptySheets();
                    result.CandidateCount = candidates.Count;
                    LogCandidatesCheck(category, candidates);
                    detector.EmitAllAsRemovable(candidates, result);
                    break;
                }

                case SheetViewerCategory.TemporarySheets:
                {
                    candidates = new SheetScanner(_document).CollectTemporarySheets();
                    result.CandidateCount = candidates.Count;
                    LogCandidatesCheck(category, candidates);
                    detector.EmitAllAsRemovable(candidates, result);
                    break;
                }

                case SheetViewerCategory.Import:
                {
                    candidates = new ImportScanner(_document).Collect();
                    result.CandidateCount = candidates.Count;
                    LogCandidatesCheck(category, candidates);
                    detector.Detect(candidates, result);
                    break;
                }

                default:
                    throw new ArgumentOutOfRangeException(nameof(category), category, null);
            }

            // Placement status resolution (maps viewports and determines placed vs unplaced status)
            placement.Apply(result.Items);

            // ── Final summary diagnostic ─────────────────────────────────────
            int originals      = result.Items.Count(i => i.IsOriginal);
            int unplacedDups   = result.Items.Count(i => i.IsDuplicate && !i.IsPlacedOnSheet);
            int placedDups     = result.Items.Count(i => i.IsDuplicate &&  i.IsPlacedOnSheet);

            Log.Information("Total candidate elements  : {N}", result.CandidateCount);
            Log.Information("Processed by detector     : {N}", result.ProcessedCount);
            Log.Information("Duplicate groups found    : {N}", result.GroupCount);
            Log.Information("  Originals (green)       : {N}", originals);
            Log.Information("  Duplicates - unplaced   : {N} (red  — DUPLICATE)",      unplacedDups);
            Log.Information("  Duplicates - placed     : {N} (yellow — FIX TO CORRECT)", placedDups);
            Log.Information("Final UI rows             : {N}", result.Items.Count);
            Log.Information("========================================");

            return result;
        }

        private static void LogCandidatesCheck(SheetViewerCategory category, IReadOnlyList<ScanCandidate> candidates)
        {
            Log.Information("[SCAN-CHECK] Category={Category} Candidates={Count}", category, candidates.Count);

            foreach (var c in candidates)
            {
                Log.Debug(
                    "[SCAN-CHECK] {Category} | Id={Id} | Name='{Name}'",
                    category,
                    c.ElementId.ToIdValue(),
                    c.Name);
            }
        }
    }
}
