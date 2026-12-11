using System;
using System.Collections.Generic;
using System.Linq;
using Serilog;
using Sheet_viewer.Domain.Interfaces;
using Sheet_viewer.Utilities;

namespace Sheet_viewer.Application.Services.Scanning
{
    /// <summary>
    /// Shared duplicate engine for every view and sheet category.
    ///
    /// Processing pipeline (strictly ordered):
    ///   1. COLLECT ALL  — callers pass 100% valid elements, no Copy-filter during collection
    ///   2. NORMALIZE    — strip Copy / Copy1 / Copy N / Copy (N) suffixes
    ///   3. GROUP        — group elements by normalized base name
    ///   4. DETERMINE ORIGINAL / DUPLICATE — Copy suffix = duplicate; no-Copy = original
    ///   5. UNPLACED SINGLETONS — singleton with no Copy suffix marked with IsSingletonWithoutCopy
    ///   6. PLACEMENT    — applied afterwards by <see cref="PlacementStatusService"/>
    ///   7. STATUS       — DuplicateItem.Status computed property assigns colour
    ///
    /// Rules:
    ///   • Original (no-Copy base member of a duplicate family)  → ORIGINAL  🟢  not removable
    ///   • Copy member, not placed on sheet                      → DUPLICATE 🔴  removable
    ///   • Copy member, placed on sheet                          → FIX TO CORRECT 🟡 removable
    ///   • Unplaced singleton with no Copy suffix                → DUPLICATE 🔴  removable
    ///   • Placed singleton with no Copy suffix                  → ORIGINAL  🟢  not removable
    ///
    /// Placement is NEVER used to decide whether an element is a duplicate family member.
    /// </summary>
    public sealed class DuplicateDetectionService
    {
        private readonly INameNormalizer _normalizer;

        public DuplicateDetectionService(INameNormalizer? normalizer = null)
        {
            _normalizer = normalizer ?? new NameNormalizer();
        }

        // ── Main detection entry point ────────────────────────────────────────

        /// <summary>
        /// Groups candidates by normalized base name and assigns Original / Duplicate status.
        /// Placement data is NOT consulted here — <see cref="PlacementStatusService"/> runs next.
        /// </summary>
        public void Detect(IReadOnlyList<ScanCandidate> candidates, DuplicateScanResult result)
        {
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));
            if (result == null)
                throw new ArgumentNullException(nameof(result));

            result.ProcessedCount = candidates.Count;

            Log.Information("[DuplicateDetection] Starting detection on {Count} candidate(s).", candidates.Count);

            var groups = candidates
                .GroupBy(c => Normalize(c), StringComparer.OrdinalIgnoreCase)
                .ToList();

            Log.Information("[DuplicateDetection] Normalized into {Groups} name group(s).", groups.Count);

            int emittedOriginals    = 0;
            int emittedDuplicates   = 0;
            int emittedSingletons   = 0;

            foreach (var group in groups)
            {
                var members = group
                    .OrderBy(c => _normalizer.GetCopyNumber(c.Name))
                    .ThenBy(c => c.ElementId.ToIdValue())
                    .ToList();

                if (members.Count == 0)
                    continue;

                bool hasCopy         = members.Any(c => _normalizer.HasCopySuffix(c.Name));
                bool multipleMembers = members.Count > 1;

                // ── Branch A: Duplicate family ──────────────────────────────
                // A family exists when any member has a Copy suffix,
                // OR when multiple elements share the same normalized name.
                if (hasCopy || multipleMembers)
                {
                    result.GroupCount++;

                    // The protected original is the first member without a Copy suffix.
                    // If every member has a Copy suffix (no base original found), protect the
                    // lowest-ID member so the group always has one original.
                    ScanCandidate original =
                        members.FirstOrDefault(c => !_normalizer.HasCopySuffix(c.Name))
                        ?? members[0];

                    Log.Debug(
                        "[DuplicateDetection] Group '{BaseName}': {Count} member(s), original='{Original}', copies={Copies}.",
                        group.Key,
                        members.Count,
                        original.Name,
                        members.Count - 1);

                    foreach (ScanCandidate candidate in members)
                    {
                        bool isOriginal = candidate.ElementId == original.ElementId;

                        if (isOriginal)
                            emittedOriginals++;
                        else
                            emittedDuplicates++;

                        result.Items.Add(ToItem(
                            candidate,
                            isOriginal:             isOriginal,
                            isDuplicate:            !isOriginal,
                            isRemovable:            !isOriginal,
                            isSingletonWithoutCopy: false));
                    }

                    continue;
                }

                // ── Branch B: Singleton without Copy suffix ─────────────────
                // A view with no Copy suffix and no twins.
                // It is emitted as an orphan candidate with IsSingletonWithoutCopy = true.
                // PlacementStatusService will resolve its final status:
                //   • Placed on sheet => ORIGINAL (🟢 Green, not removable)
                //   • Unplaced        => DUPLICATE (🔴 Red, removable)
                {
                    ScanCandidate single = members[0];

                    Log.Debug(
                        "[DuplicateDetection] Singleton '{Name}' (no Copy suffix) — emitted with IsSingletonWithoutCopy=true.",
                        single.Name);

                    result.GroupCount++;
                    emittedSingletons++;

                    result.Items.Add(ToItem(
                        single,
                        isOriginal:             false,
                        isDuplicate:            true,
                        isRemovable:            true,
                        isSingletonWithoutCopy: true));
                }
            }

            Log.Information(
                "[DuplicateDetection] Completed. Originals={O} Duplicates={D} Singletons={S} TotalRows={R}.",
                emittedOriginals,
                emittedDuplicates,
                emittedSingletons,
                result.Items.Count);
        }

        // ── Empty / temporary sheets ──────────────────────────────────────────

        /// <summary>
        /// Empty sheets and temporary sheets: every collected item is a removable candidate.
        /// </summary>
        public void EmitAllAsRemovable(IReadOnlyList<ScanCandidate> candidates, DuplicateScanResult result)
        {
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));
            if (result == null)
                throw new ArgumentNullException(nameof(result));

            result.ProcessedCount = candidates.Count;
            result.GroupCount     = candidates.Count;

            Log.Information("[DuplicateDetection] EmitAllAsRemovable: emitting {Count} candidate(s) as removable.", candidates.Count);

            foreach (ScanCandidate candidate in candidates)
                result.Items.Add(ToItem(candidate, isOriginal: false, isDuplicate: true, isRemovable: true, isSingletonWithoutCopy: false));
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private string Normalize(ScanCandidate candidate) =>
            candidate.UseImportNameNormalization
                ? _normalizer.NormalizeImportName(candidate.Name)
                : _normalizer.Normalize(candidate.Name);

        private DuplicateItem ToItem(
            ScanCandidate candidate,
            bool isOriginal,
            bool isDuplicate,
            bool isRemovable,
            bool isSingletonWithoutCopy)
        {
            return new DuplicateItem
            {
                ElementId              = candidate.ElementId,
                Category               = candidate.Category,
                Name                   = string.IsNullOrWhiteSpace(candidate.DisplayName)
                                             ? candidate.Name
                                             : candidate.DisplayName,
                NormalizedBaseName     = Normalize(candidate),
                IsOriginal             = isOriginal,
                IsDuplicate            = isDuplicate,
                IsRemovable            = isRemovable,
                IsSingletonWithoutCopy = isSingletonWithoutCopy,
                IsSelected             = false,
                PlacedOnSheet          = candidate.PlacementOverride ?? string.Empty
            };
        }
    }
}
