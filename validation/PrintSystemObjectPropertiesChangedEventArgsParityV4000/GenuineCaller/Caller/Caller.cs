using System.Collections.Specialized;
using System.Printing;

namespace GenuinePrintSystemObjectPropertiesChangedCaller;

public static class Caller
{
    public static StringCollection Observe(PrintSystemObjectPropertiesChangedEventArgs value)
    {
        StringCollection result = value.PropertiesNames;
        value.Dispose();
        return result;
    }
}
