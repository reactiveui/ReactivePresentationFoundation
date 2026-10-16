using System.Reflection;

namespace OneWayCountAdapter;

/// <summary>Runs the original unchanged console diagnostic inside the existing private compatibility host.</summary>
public static class Probe
{
    /// <summary>Preserves the original entry-point predicates and translates its process-success value to the host marker.</summary>
    public static int Run()
    {
        var original = Assembly.Load("NonvisualOneWay.BeforeDiagnostic");
        var result = original.EntryPoint!.Invoke(null, [Array.Empty<string>()]);
        return result is 0 ? 31 : 0;
    }
}
