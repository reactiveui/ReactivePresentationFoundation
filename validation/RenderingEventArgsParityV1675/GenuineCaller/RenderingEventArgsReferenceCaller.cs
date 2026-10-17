using System;
using System.Reflection;
using System.Windows.Media;

public static class RenderingEventArgsReferenceCaller
{
    public static void Verify()
    {
        Shape();
        StandaloneInternalConstruction();
        StablePayload();
    }

    public static void Shape()
    {
        var type = typeof(RenderingEventArgs);
        Check(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "public open EventArgs class");
        Check(type.GetConstructors().Length == 0, "no public constructor");
        var property = type.GetProperty(nameof(RenderingEventArgs.RenderingTime))!;
        Check(property.PropertyType == typeof(TimeSpan) && property.GetMethod!.IsPublic && property.SetMethod is null, "public read-only time");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic);
        Check(constructors.Length == 1 && constructors[0].IsAssembly, "single internal constructor");
        var parameters = constructors[0].GetParameters();
        Check(parameters.Length == 1 && parameters[0].ParameterType == typeof(TimeSpan) && parameters[0].Name == "renderingTime", "internal constructor parameter");
    }

    public static void StandaloneInternalConstruction()
    {
        foreach (var ticks in new[] { 0L, long.MinValue, long.MaxValue, -1L, 1L, -17L, 17L, TimeSpan.TicksPerDay, -TimeSpan.TicksPerDay })
        {
            var time = TimeSpan.FromTicks(ticks);
            var value = CreateThroughInternalConstructor(time);
            Check(value is EventArgs, "EventArgs identity");
            Check(ReadAsPublicConsumer(value) == time, "unchanged time payload");
            Check(ReadAsPublicConsumer(value).Ticks == ticks, "unchanged ticks");
        }
    }

    public static void StablePayload()
    {
        var first = CreateThroughInternalConstructor(TimeSpan.MinValue);
        var second = CreateThroughInternalConstructor(TimeSpan.MaxValue);
        Check(!ReferenceEquals(first, second), "independent argument identity");
        EventArgs identity = first;
        for (var i = 0; i < 8; i++)
        {
            Check(ReferenceEquals(identity, first), "stable argument identity");
            Check(ReadAsPublicConsumer(first) == TimeSpan.MinValue, "stable first payload");
            Check(ReadAsPublicConsumer(second) == TimeSpan.MaxValue, "stable second payload");
        }
    }

    // This direct getter is compiled against the genuine official reference assembly.
    public static TimeSpan ReadAsPublicConsumer(RenderingEventArgs value) => value.RenderingTime;

    // Reflection exercises standalone construction; this is not a public consumer constructor.
    private static RenderingEventArgs CreateThroughInternalConstructor(TimeSpan renderingTime)
    {
        var constructor = typeof(RenderingEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(TimeSpan) }, null)
            ?? throw new InvalidOperationException("Missing internal constructor");
        return (RenderingEventArgs)constructor.Invoke(new object[] { renderingTime });
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
