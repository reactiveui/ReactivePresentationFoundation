using System.Collections.Specialized;
using System.Printing;

var names = new StringCollection { "QueueStatus", "Location" };
using var value = new PrintSystemObjectPropertiesChangedEventArgs(names);
if (!ReferenceEquals(names, value.PropertiesNames) || value.PropertiesNames.Count != 2)
{
    return 1;
}

Console.WriteLine($"PASS source caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;
