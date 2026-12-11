using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Sheet_viewer.Presentation.ViewModels;
using Sheet_viewer.Views;

namespace Sheet_viewer.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class ShowSheetViewerCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var eventHandler = new SheetViewerExternalEventHandler();
                var externalEvent = ExternalEvent.Create(eventHandler);
                eventHandler.ExternalEvent = externalEvent;

                var viewModel = new Sheet_viewerViewModel(externalEvent, eventHandler);
                eventHandler.ViewModel = viewModel;
                var view = new Sheet_viewerView(viewModel);

                // Use non-blocking Show() instead of blocking ShowDialog() so Revit can pump the message loop
                // and process ExternalEvents. Also, removed automatic scan execution.
                view.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.ToString();
                Serilog.Log.Error(ex, "Error executing ShowSheetViewerCommand: {Ex}", ex.ToString());
                TaskDialog.Show("Sheet Viewer Error", $"Command execution failed:\n\n{ex.ToString()}");
                return Result.Failed;
            }
        }
    }
}
