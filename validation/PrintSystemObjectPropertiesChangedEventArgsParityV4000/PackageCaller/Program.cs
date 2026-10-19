using System.Collections.Specialized;
using System.Printing;

var names = new StringCollection { "Name", "Comment", "Priority" };
using var value = new PrintSystemObjectPropertiesChangedEventArgs(names);
if (!ReferenceEquals(names, value.PropertiesNames) || value.PropertiesNames[1] != "Comment")
{
    return 1;
}

Console.WriteLine($"PASS package caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;
