namespace Sheet_viewer.Application.DTOs
{
    /// <summary>
    /// Returned after a Remove operation completes on the Revit API thread.
    /// </summary>
    public sealed class RemoveResultDto
    {
        /// <summary>Number of elements successfully deleted.</summary>
        public int DeletedCount { get; init; }

        /// <summary>Number of elements that could not be deleted (not found, locked, etc.).</summary>
        public int FailedCount { get; init; }

        /// <summary>
        /// A fresh ScanResultDto taken immediately after the deletion,
        /// so the UI can update without a manual re-scan.
        /// May be null if the scan itself failed.
        /// </summary>
        public ScanResultDto? RefreshedScan { get; init; }
    }
}
