using System.Reflection;
using System.Windows.Media.Imaging;

// Explicit standalone construction tests: reflection of the internal constructor
// does not imply a public consumer constructor or exercise an event producer.
internal static class StandaloneConstruction
{
    internal static void Verify()
    {
        Surface();
        Values();
    }

    internal static void Surface()
    {
        var type = typeof(DownloadProgressEventArgs);
        Check(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(EventArgs), "open EventArgs class");
        Check(type.GetConstructors().Length == 0, "no public constructor");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        Check(constructors.Length == 1 && constructors[0].IsAssembly, "single internal constructor");
        var parameters = constructors[0].GetParameters();
        Check(parameters.Length == 1 && parameters[0].ParameterType == typeof(int) && parameters[0].Name == "percentComplete", "constructor signature");
        var property = type.GetProperty("Progress")!;
        Check(property.PropertyType == typeof(int) && property.GetMethod!.IsPublic && property.SetMethod is null, "readonly public getter");
    }

    internal static void Values()
    {
        var ctor = typeof(DownloadProgressEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(int) }, null)!;
        foreach (var expected in new[] { int.MinValue, -100, -1, 0, 1, 2, 50, 99, 100, 101, int.MaxValue })
        {
            var value = (DownloadProgressEventArgs)ctor.Invoke(new object[] { expected });
            var second = (DownloadProgressEventArgs)ctor.Invoke(new object[] { unchecked(~expected) });
            DownloadProgressReferenceCaller.Verify(value, expected);
            DownloadProgressReferenceCaller.Verify(second, unchecked(~expected));
            Check(!ReferenceEquals(value, second), "independent argument identity");
            EventArgs asBase = value;
            Check(ReferenceEquals(asBase, value), "base identity");
            for (var repetition = 0; repetition < 4; repetition++)
                DownloadProgressReferenceCaller.Verify(value, expected);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
