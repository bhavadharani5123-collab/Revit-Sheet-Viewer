using System;
using Autodesk.Revit.UI;
using Serilog;
using Sheet_viewer.Application.Services;

namespace Sheet_viewer.Application
{
    /// <summary>
    /// Revit External Application Entry Point.
    /// FullClassName: Sheet_viewer.Application.SheetViewerApplication
    /// </summary>
    public class SheetViewerApplication : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                Log.Information("Starting Sheet_viewer application...");

                RibbonBuilder.Build(application);

                Log.Information("Sheet_viewer application started successfully.");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Failed to start Sheet_viewer application");

                TaskDialog.Show(
                    "Sheet Viewer Error",
                    $"Sheet Viewer failed to start:\n\n{ex}");

                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            try
            {
                Log.Information("Shutting down Sheet_viewer application...");
                Log.CloseAndFlush();
                return Result.Succeeded;
            }
            catch
            {
                return Result.Succeeded;
            }
        }
    }
}
