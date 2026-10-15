using System.Reflection;
using System.Text.Json;

// On a genuine Windows WPF runtime, this SAME fixture binary can record oracle observations.
// Portable replay uses the existing compatibility host and never invokes this entry point.
internal static class GeometryFixtureOracle
{
    private static int Main(string[] args)
    {
        var methods = typeof(NameCompatibilityFixture.KnownSignatureGaps).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(m => m.ReturnType == typeof(int) && m.GetParameters().Length == 0 && m.Name != "AuditPinnedReference")
            .Where(m => args.Length == 0 || args.Contains(m.Name, StringComparer.Ordinal)).OrderBy(m => m.Name, StringComparer.Ordinal).ToArray();
        if (methods.Length == 0) throw new ArgumentException("No requested case matched.");
        var failures = 0;
        foreach (var method in methods)
        {
            try
            {
                var result = method.Invoke(null, null);
                var success = Equals(result, 31);
                Console.WriteLine(JsonSerializer.Serialize(new { method = method.Name, success, result }));
                if (!success) failures++;
            }
            catch (Exception exception)
            {
                var failure = exception is TargetInvocationException { InnerException: not null } wrapped ? wrapped.InnerException! : exception;
                Console.WriteLine(JsonSerializer.Serialize(new { method = method.Name, success = false, exceptionType = failure.GetType().FullName, failure.Message }));
                failures++;
            }
        }
        return failures == 0 ? 0 : 1;
    }
}
