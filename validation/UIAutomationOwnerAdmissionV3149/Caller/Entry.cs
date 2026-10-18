using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace UIAutomationAdmissionCaller;

/// <summary>A framework-only application entered through the actual public compatibility host.</summary>
public static class Entry
{
    /// <summary>Requests the owner, records its actual binding, and optionally enters the genuine-compiled caller.</summary>
    /// <returns>The successful marker.</returns>
    public static int Main()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(Entry).Assembly)!;
        string request = Environment.GetEnvironmentVariable("UIA_ADMISSION_REQUEST")!;
        var owner = context.LoadFromAssemblyName(new AssemblyName(request));
        string? exercise = null;
        if (owner.GetName().Name == "UIAutomationTypes")
        {
            var type = owner.GetType("System.Windows.Automation.DockPosition", true)!;
            if (!type.IsEnum || Convert.ToInt32(Enum.Parse(type, "Fill"), System.Globalization.CultureInfo.InvariantCulture) != 4)
                throw new InvalidDataException("Candidate enum behavior differs.");
            var genuinePath = Path.Combine(Path.GetDirectoryName(typeof(Entry).Assembly.Location)!, "UiaEnumGenuineCaller.dll");
            var genuine = context.LoadFromAssemblyPath(genuinePath);
            exercise = (string)genuine.GetType("EnumExercise", true)!.GetMethod("Run")!.Invoke(null, null)!;
        }
        File.WriteAllText(Environment.GetEnvironmentVariable("UIA_ADMISSION_OBSERVATION")!, JsonSerializer.Serialize(new
        {
            request, identity = owner.FullName, path = owner.Location, mvid = owner.ManifestModule.ModuleVersionId,
            sameApplicationContext = AssemblyLoadContext.GetLoadContext(owner) == context,
            defaultContext = AssemblyLoadContext.GetLoadContext(owner) == AssemblyLoadContext.Default,
            exercise, processId = Environment.ProcessId,
        }));
        return 31;
    }
}
