using Autodesk.Revit.DB;

namespace Sheet_viewer.Application.Services.Scanning
{
    /// <summary>
    /// Callouts are not a standalone ViewType. They are ViewSection / ViewPlan
    /// instances with <c>IsCallout == true</c>. Floor/ceiling/section/elevation
    /// collectors must exclude these so they appear under Callouts instead.
    /// </summary>
    public static class ViewCalloutClassifier
    {
        public static bool IsCallout(View view)
        {
            if (view == null || view.IsTemplate)
                return false;

            if (view is ViewSection section)
                return section.IsCallout;

            if (view is ViewPlan plan)
                return plan.IsCallout;

            return false;
        }
    }
}
