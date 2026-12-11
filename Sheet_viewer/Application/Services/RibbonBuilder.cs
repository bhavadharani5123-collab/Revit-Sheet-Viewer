using System;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;
using Serilog;

namespace Sheet_viewer.Application.Services
{
    /// <summary>
    /// Builds ribbon tab, panel, and buttons for Sheet Viewer.
    /// Safely handles pre-existing tabs or panels to avoid startup exceptions.
    /// </summary>
    public static class RibbonBuilder
    {
        public static void Build(UIControlledApplication application)
        {
            if (application == null)
                throw new ArgumentNullException(nameof(application));

            const string tabName = "Sheet Viewer";
            const string panelName = "Tools";

            // 1. Create ribbon tab safely
            try
            {
                application.CreateRibbonTab(tabName);
                Log.Information("Created ribbon tab '{TabName}'", tabName);
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException)
            {
                // Tab already exists or built-in, ignore safely
                Log.Debug("Ribbon tab '{TabName}' already exists.", tabName);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Could not create custom ribbon tab '{TabName}'", tabName);
            }

            // 2. Locate or create ribbon panel safely
            RibbonPanel? panel = null;
            try
            {
                var existingPanels = application.GetRibbonPanels(tabName);
                foreach (var p in existingPanels)
                {
                    if (string.Equals(p.Name, panelName, StringComparison.OrdinalIgnoreCase))
                    {
                        panel = p;
                        break;
                    }
                }
            }
            catch
            {
                // Ignore tab lookup issues
            }

            if (panel == null)
            {
                try
                {
                    panel = application.CreateRibbonPanel(tabName, panelName);
                }
                catch
                {
                    // Fallback: create in default Add-Ins tab if custom tab failed
                    panel = application.CreateRibbonPanel(panelName);
                }
            }

            // 3. Create push button for ShowSheetViewerCommand
            string assemblyPath = Assembly.GetExecutingAssembly().Location;
            string className = typeof(Commands.ShowSheetViewerCommand).FullName!;

            var buttonData = new PushButtonData(
                "btnSheetViewerScan",
                "Sheet\nViewer",
                assemblyPath,
                className)
            {
                ToolTip = "Open Sheet Viewer to scan for duplicate views, duplicate sheets, and sheet placement status.",
                LongDescription = "Scans all Floor Plans, Ceiling Plans, Sections, Elevations, 3D Views, Drafting Views, Legends, Callouts, and Sheets. Identifies duplicate copy families and unplaced views without removing unplaced items."
            };

            // Set ribbon icons safely
            try
            {
                var icon16 = LoadEmbeddedIcon("Sheet_viewer.Resources.Icons.icon16.png");
                var icon32 = LoadEmbeddedIcon("Sheet_viewer.Resources.Icons.icon32.png");

                if (icon16 != null) buttonData.Image = icon16;
                if (icon32 != null) buttonData.LargeImage = icon32;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to load ribbon icon resources; using default button appearance.");
            }

            panel.AddItem(buttonData);
            Log.Information("Successfully added Sheet Viewer ribbon push button.");
        }

        private static BitmapSource? LoadEmbeddedIcon(string resourceName)
        {
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream != null)
                {
                    // Copy stream to memory stream to ensure it remains open while BitmapImage initializes
                    var memoryStream = new MemoryStream();
                    stream.CopyTo(memoryStream);
                    memoryStream.Position = 0;

                    var image = new BitmapImage();
                    image.BeginInit();
                    image.StreamSource = memoryStream;
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.EndInit();
                    image.Freeze(); // Crucial for Revit API UI thread safety

                    return image;
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Could not load embedded icon '{ResourceName}'.", resourceName);
            }
            return null;
        }
    }
}
