using System.Reflection;
using System.Windows;

internal static class Program
{
    private const string DisableCaching = "TestSwitch.LocalAppContext.DisableCaching";

    private static int Main(string[] args)
    {
        var mode = args.Length == 0 ? "default" : args[0];
        if (mode == "uncached")
        {
            AppContext.SetSwitch(DisableCaching, true);
        }

        var type = typeof(WeakEventManager).GetNestedType("CompatibilitySwitches", BindingFlags.NonPublic)!;
        foreach (var name in new[] { "EnableCleanupSchedulingImprovements", "EnableWeakEventMemoryImprovements", "DoNotInvokeInWeakEventTableShutdownListener" })
        {
            var property = type.GetProperty(name, BindingFlags.NonPublic | BindingFlags.Static)!;
            var switchName = "Switch.MS.Internal." + name;
            var firstExpected = mode == "true";
            if (firstExpected)
            {
                AppContext.SetSwitch(switchName, true);
            }

            var first = (bool)property.GetValue(null)!;
            if (mode == "late-disable")
            {
                AppContext.SetSwitch(DisableCaching, true);
            }

            AppContext.SetSwitch(switchName, !firstExpected);
            var second = (bool)property.GetValue(null)!;
            var secondExpected = mode == "uncached" ? !firstExpected : firstExpected;
            if (first != firstExpected || second != secondExpected)
            {
                return 1;
            }

            AppContext.SetSwitch(switchName, firstExpected);
            if ((bool)property.GetValue(null)! != firstExpected)
            {
                return 2;
            }
        }

        Console.WriteLine($"All three weak-event switches passed {mode} caching checks.");
        return 0;
    }
}
