using System.Reflection;
using Autodesk.Revit.DB;

namespace Sheet_viewer.Utilities
{
    public static class ElementIdHelper
    {
        private static readonly PropertyInfo? ValueProperty = typeof(ElementId).GetProperty("Value");
        private static readonly PropertyInfo? IntegerValueProperty = typeof(ElementId).GetProperty("IntegerValue");

        public static int ToIdValue(this ElementId id)
        {
            if (id == null)
                return -1;

            if (ValueProperty != null)
            {
                var val = ValueProperty.GetValue(id);
                if (val is long l) return (int)l;
                if (val is int i) return i;
            }

            if (IntegerValueProperty != null)
            {
                var val = IntegerValueProperty.GetValue(id);
                if (val is int i) return i;
            }

            return -1;
        }
    }
}
