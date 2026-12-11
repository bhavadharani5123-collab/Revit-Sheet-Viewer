using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Serilog;
using Sheet_viewer.Application.DTOs;
using Sheet_viewer.Application.Services;
using Sheet_viewer.Presentation.ViewModels;
using Sheet_viewer.Utilities;

namespace Sheet_viewer.Commands
{
    public enum ExternalEventAction
    {
        None,
        Scan,
        Remove
    }

    public sealed class SheetViewerExternalEventHandler : IExternalEventHandler
    {
        public Sheet_viewerViewModel? ViewModel { get; set; }

        public ExternalEvent? ExternalEvent { get; set; }

        public ExternalEventAction ActionToExecute { get; set; } = ExternalEventAction.None;

        public string CategoryToScan { get; set; } = string.Empty;

        public IReadOnlyList<ElementId> ElementIdsToRemove { get; set; } = new List<ElementId>();

        public Action<Application.Services.DuplicateScanResult>? OnScanCompleted { get; set; }
        public Action<Exception>? OnScanFailed { get; set; }
        public Action<RemoveResultDto>? OnRemoveCompleted { get; set; }
        public Action<Exception>? OnRemoveFailed { get; set; }

        public SheetViewerExternalEventHandler()
        {
        }

        public void Execute(UIApplication app)
        {
            var action = ActionToExecute;
            ActionToExecute = ExternalEventAction.None;

            try
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                {
                    Log.Warning("No active Revit document found.");
                    var ex = new InvalidOperationException("No active document.");
                    if (action == ExternalEventAction.Remove)
                        OnRemoveFailed?.Invoke(ex);
                    else
                        OnScanFailed?.Invoke(ex);
                    return;
                }

                switch (action)
                {
                    case ExternalEventAction.Scan:
                        ExecuteScan(doc);
                        break;

                    case ExternalEventAction.Remove:
                        ExecuteRemove(app, ElementIdsToRemove);
                        break;

                    case ExternalEventAction.None:
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error in SheetViewerExternalEventHandler.Execute (action={Action})", action);

                if (action == ExternalEventAction.Remove)
                    OnRemoveFailed?.Invoke(ex);
                else
                    OnScanFailed?.Invoke(ex);
            }
        }

        private static readonly Dictionary<string, SheetViewerCategory> _categoryMap =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Floor Plans"]      = SheetViewerCategory.FloorPlans,
                ["Ceiling Plans"]    = SheetViewerCategory.CeilingPlans,
                ["Sections"]         = SheetViewerCategory.Sections,
                ["Elevations"]       = SheetViewerCategory.Elevations,
                ["3D Views"]         = SheetViewerCategory.ThreeDViews,
                ["Drafting Views"]   = SheetViewerCategory.DraftingViews,
                ["Legends"]          = SheetViewerCategory.Legends,
                ["Callouts"]         = SheetViewerCategory.Callouts,
                ["Duplicate Sheets"] = SheetViewerCategory.DuplicateSheets,
                ["Empty Sheets"]     = SheetViewerCategory.EmptySheets,
                ["Temporary Sheets"] = SheetViewerCategory.TemporarySheets,
                ["Import"]           = SheetViewerCategory.Import,
            };

        private void ExecuteScan(Document doc)
        {
            try
            {
                if (!_categoryMap.TryGetValue(CategoryToScan, out SheetViewerCategory category))
                {
                    Log.Error("Unknown category: {Category}", CategoryToScan);
                    OnScanFailed?.Invoke(new InvalidOperationException($"Unknown category: '{CategoryToScan}'"));
                    return;
                }

                var scanner = new DuplicateScannerService(doc);
                var scanResult = scanner.Scan(category);

                OnScanCompleted?.Invoke(scanResult);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Scan failed inside ExecuteScan.");
                OnScanFailed?.Invoke(ex);
            }
        }

        private void ExecuteRemove(UIApplication uiApp, IReadOnlyList<ElementId> ids)
        {
            Document doc = uiApp.ActiveUIDocument.Document;
            int deleted = 0;
            int failed  = 0;

            var progressReport = ViewModel != null
                ? (Action<double, string, string>)ViewModel.UpdateProgress
                : (_, __, ___) => { };

            try
            {
                using var transaction = new Transaction(doc, "Remove Sheet Viewer Duplicates");
                transaction.Start();

                for (int i = 0; i < ids.Count; i++)
                {
                    ElementId id = ids[i];

                    if (doc.GetElement(id) == null)
                    {
                        failed++;
                        continue;
                    }

                    try
                    {
                        ICollection<ElementId> deletedIds = doc.Delete(id);
                        if (deletedIds.Count > 0)
                            deleted++;
                    }
                    catch (Exception ex)
                    {
                        Log.Warning(ex, "Failed to delete element {Id}.", id.ToIdValue());
                        failed++;
                    }

                    double progress = ((i + 1) * 100.0) / ids.Count;
                    progressReport(progress, "Removing selected duplicates...", $"Deleting {i + 1} of {ids.Count}");
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Transaction failed during ExecuteRemove.");
                OnRemoveFailed?.Invoke(ex);
                return;
            }

            Log.Information("[REMOVE] Deleted={Deleted} Failed={Failed}", deleted, failed);

            OnRemoveCompleted?.Invoke(new RemoveResultDto
            {
                DeletedCount  = deleted,
                FailedCount   = failed,
                RefreshedScan = null
            });
        }

        public string GetName() => "SheetViewerExternalEventHandler";
    }
}
