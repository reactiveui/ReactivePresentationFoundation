using System.Reflection;
using System.Runtime.Serialization;
using System.Windows.Markup;

#pragma warning disable SYSLIB0050, SYSLIB0051
namespace PresentationXamlParseExceptionParityV1074;

public sealed class Contracts
{
    [Test]
    public void ConstructorsPreserveEveryMessageAndInnerIdentity()
    {
        var empty = new XamlParseException();
        Require(empty.Message == "System error.");
        Require(empty.HResult == unchecked((int)0x80131501));
        Require(empty.InnerException is null && empty.GetBaseException() == empty);
        foreach (var message in new string?[] { null, "", "message", "\0", "line\nbreak", "日本語" })
        {
            var single = new XamlParseException(message!);
            Require(single.Message == (message ?? "Exception of type 'System.Windows.Markup.XamlParseException' was thrown."));
            Require(single.InnerException is null && single.HResult == empty.HResult);
            foreach (var inner in new Exception?[] { null, new ArgumentException("inner"), new Exception("outer", new Exception("root")) })
            {
                var pair = new XamlParseException(message!, inner!);
                Require(pair.Message == (message ?? "Exception of type 'System.Windows.Markup.XamlParseException' was thrown."));
                Require(ReferenceEquals(pair.InnerException, inner));
                Require(pair.HResult == empty.HResult);
                Require(ReferenceEquals(pair.GetBaseException(), inner?.GetBaseException() ?? pair));
                Require(pair.ToString().Contains(nameof(XamlParseException), StringComparison.Ordinal));
            }
        }
    }

    [Test]
    public void ProtectedConstructorRestoresInheritedSerializationStateDirectly()
    {
        foreach (var inner in new Exception?[] { null, new InvalidOperationException("inner") })
        foreach (var message in new string?[] { null, "", "restored" })
        {
            var original = new XamlParseException(message!, inner!) { HelpLink = "https://example.test/help", Source = "source" };
            original.Data["key"] = "value";
            var info = NewInfo();
            original.GetObjectData(info, default);
            foreach (var context in new[] { default(StreamingContext), new StreamingContext(StreamingContextStates.Clone, "context") })
            {
                var restored = new Derived(info, context);
                Require(info.GetString("Message") == message);
                Require(restored.Message == (message ?? BclSerializationOracle.DefaultMessage(typeof(Derived))));
                BclSerializationOracle.AssertInheritedState(restored, info, context);
                Require(ReferenceEquals(restored.InnerException, inner));
                Require(restored.HResult == original.HResult);
                Require(restored.Source == original.Source && restored.HelpLink == original.HelpLink);
                Require(Equals(restored.Data["key"], "value"));
                Require(restored.StackTrace is null && restored.TargetSite is null);
            }
        }
    }

    [Test]
    public void SerializationRejectsNullMissingAndMalformedRequiredState()
    {
        Require(Capture(() => _ = new Derived(null!, default)) is ArgumentNullException { ParamName: "info" });
        var original = new XamlParseException("message");
        Require(Capture(() => original.GetObjectData(null!, default)) is ArgumentNullException { ParamName: "info" });
        var info = NewInfo();
        original.GetObjectData(info, default);
        foreach (var missing in new[] { "Message", "InnerException", "HelpURL", "StackTraceString", "RemoteStackTraceString", "HResult", "Source", "Line", "Position" })
        {
            var incomplete = NewInfo();
            foreach (var entry in info)
            {
                if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
            }
            Require(Capture(() => _ = new Derived(incomplete, default)) is SerializationException);
            if (missing is not "Line" and not "Position")
                Require(Capture(() => _ = new BclSerializationOracle.ExceptionProbe(incomplete, default)) is SerializationException);
        }
        // .NET 10 ignores ClassName and legacy fields; Data and WatsonBuckets
        // are optional. Pinned WPF adds only required Line and Position.
        foreach (var missing in new[] { "ClassName", "Data", "RemoteStackIndex", "ExceptionMethod", "WatsonBuckets" })
        {
            var incomplete = NewInfo();
            foreach (var entry in info)
                if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
            var restored = new Derived(incomplete, default);
            BclSerializationOracle.AssertInheritedState(restored, incomplete, default);
            Require(restored.LineNumber == 0 && restored.LinePosition == 0);
        }
        foreach (var field in new[] { "HResult", "Line", "Position" })
        {
            var malformed = NewInfo();
            foreach (var entry in info)
                malformed.AddValue(entry.Name, entry.Name == field ? "not an integer" : entry.Value,
                    entry.Name == field ? typeof(string) : entry.ObjectType);
            Require(Capture(() => _ = new Derived(malformed, default)) is FormatException);
            if (field == "HResult")
                Require(Capture(() => _ = new BclSerializationOracle.ExceptionProbe(malformed, default)) is FormatException);
        }
        var modified = NewInfo();
        foreach (var entry in info)
            modified.AddValue(entry.Name, entry.Name == "HResult" ? 12345 : entry.Value, entry.ObjectType);
        Require(new Derived(modified, default).HResult == 12345);
        Require(Capture(() => original.GetObjectData(info, default)) is SerializationException);
    }

    [Test]
    public void PublicAndProtectedDeclarationRemainsTheGenuineExceptionSurface()
    {
        var type = typeof(XamlParseException);
        Require(type.BaseType == typeof(SystemException) && type.IsPublic && !type.IsSealed);
        Require((type.Attributes & TypeAttributes.Serializable) != 0);
        Require(type.GetConstructors().Length == 5);
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 6);
        Require(constructors.Single(c => c.IsFamily).GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(SerializationInfo), typeof(StreamingContext) }));
        Require(constructors.All(c => !c.IsDefined(typeof(ObsoleteAttribute), false)));
        Require(type.GetMethod("GetObjectData")!.DeclaringType == type);
    }

    private static SerializationInfo NewInfo() => new(typeof(XamlParseException), new FormatterConverter());
    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { return error; }
    }
    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("XamlParseException contract failed.");
    }
    private sealed class Derived(SerializationInfo info, StreamingContext context) : XamlParseException(info, context);
}
#pragma warning restore SYSLIB0050, SYSLIB0051

public sealed class CoordinateContracts
{
    [Test]
    public void CoordinatesRemainVerbatimAndRoundTripWithoutContext()
    {
#pragma warning disable SYSLIB0050, SYSLIB0051
        foreach (var line in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        foreach (var position in new[] { int.MinValue, -1, 0, 17, int.MaxValue })
        foreach (var message in new string?[] { null, "", "message", "日本語" })
        {
            var cause = new InvalidOperationException("inner");
            foreach (var value in new[] { new XamlParseException(message!, line, position), new XamlParseException(message!, line, position, cause) })
            {
                Check(value.LineNumber == line && value.LinePosition == position);
                Check(value.Message == (message ?? "Exception of type 'System.Windows.Markup.XamlParseException' was thrown."));
                Check(value.KeyContext is null && value.NameContext is null && value.UidContext is null && value.BaseUri is null);
                var info = new SerializationInfo(typeof(XamlParseException), new FormatterConverter());
                value.GetObjectData(info, default);
                Check(info.GetInt32("Line") == line && info.GetInt32("Position") == position);
                var restored = new CoordinateDerived(info, default);
                Check(restored.LineNumber == line && restored.LinePosition == position);
                Check(restored.Message == (message ?? BclSerializationOracle.DefaultMessage(typeof(CoordinateDerived))));
                BclSerializationOracle.AssertInheritedState(restored, info, default);
                Check(ReferenceEquals(restored.InnerException, value.InnerException));
                Check(restored.KeyContext is null && restored.NameContext is null && restored.UidContext is null && restored.BaseUri is null);
                foreach (var property in new[] { "KeyContext", "UidContext", "NameContext", "BaseUri" })
                {
                    try { info.GetValue(property, typeof(object)); throw new InvalidOperationException("Context unexpectedly serialized"); }
                    catch (SerializationException) { }
                }
            }
        }
#pragma warning restore SYSLIB0050, SYSLIB0051
    }

    [Test]
    public void SourcePropertiesHavePublicGettersAndInternalSetters()
    {
        foreach (var name in new[] { "LineNumber", "LinePosition", "KeyContext", "UidContext", "NameContext", "BaseUri" })
        {
            var property = typeof(XamlParseException).GetProperty(name)!;
            Check(property.GetMethod!.IsPublic);
            Check(property.SetMethod!.IsAssembly);
        }
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Coordinate contract failed.");
    }
#pragma warning disable SYSLIB0051
    private sealed class CoordinateDerived(SerializationInfo info, StreamingContext context) : XamlParseException(info, context);
#pragma warning restore SYSLIB0051
}

public sealed class ContextContracts
{
    [Test]
    public void RuntimeContextIsAvailableButNotSerialized()
    {
#pragma warning disable SYSLIB0050, SYSLIB0051
        var original = new XamlParseException("message", 12, 13);
        var key = new object();
        var uri = new Uri("relative.xaml", UriKind.Relative);
        var values = new Dictionary<string, object>
        {
            ["KeyContext"] = key,
            ["UidContext"] = "uid",
            ["NameContext"] = "name",
            ["BaseUri"] = uri,
        };
        foreach (var pair in values)
        {
            var property = typeof(XamlParseException).GetProperty(pair.Key)!;
            property.SetValue(original, pair.Value);
            if (!ReferenceEquals(property.GetValue(original), pair.Value)) throw new InvalidOperationException("Context identity lost.");
        }
        var info = new SerializationInfo(typeof(XamlParseException), new FormatterConverter());
        original.GetObjectData(info, default);
        var restored = new ContextDerived(info, default);
        if (restored.KeyContext is not null || restored.NameContext is not null || restored.UidContext is not null || restored.BaseUri is not null) throw new InvalidOperationException("Context was serialized.");
        if (restored.LineNumber != 12 || restored.LinePosition != 13) throw new InvalidOperationException("Coordinates were lost.");
#pragma warning restore SYSLIB0050, SYSLIB0051
    }
#pragma warning disable SYSLIB0051
    private sealed class ContextDerived(SerializationInfo info, StreamingContext context) : XamlParseException(info, context);
#pragma warning restore SYSLIB0051
}

#pragma warning disable SYSLIB0050, SYSLIB0051
// Independent BCL deserialization oracle; no WPF implementation is executed.
internal static class BclSerializationOracle
{
    internal static string DefaultMessage(Type type) => new Exception((string?)null).Message.Replace(
        typeof(Exception).ToString(), type.ToString(), StringComparison.Ordinal);

    internal static void AssertInheritedState(XamlParseException actual, SerializationInfo info, StreamingContext context)
    {
        var expected = new ExceptionProbe(info, context);
        Check(actual.Message == (info.GetString("Message") ?? DefaultMessage(actual.GetType())));
        Check(expected.Message == (info.GetString("Message") ?? DefaultMessage(typeof(ExceptionProbe))));
        Check(ReferenceEquals(actual.InnerException, expected.InnerException));
        Check(actual.HResult == expected.HResult && actual.Source == expected.Source && actual.HelpLink == expected.HelpLink);
        Check(actual.StackTrace == expected.StackTrace && actual.TargetSite == expected.TargetSite);
        Check(actual.Data.Count == expected.Data.Count);
        foreach (System.Collections.DictionaryEntry entry in expected.Data)
            Check(Equals(actual.Data[entry.Key], entry.Value));
        var actualInfo = new SerializationInfo(actual.GetType(), new FormatterConverter());
        var expectedInfo = new SerializationInfo(typeof(ExceptionProbe), new FormatterConverter());
        actual.GetObjectData(actualInfo, context);
        expected.GetObjectData(expectedInfo, context);
        Check(actualInfo.MemberCount == expectedInfo.MemberCount + 2);
        foreach (var entry in expectedInfo)
        {
            var value = actualInfo.GetValue(entry.Name, entry.ObjectType);
            var matches = entry.Name switch
            {
                "ClassName" => Equals(value, actual.GetType().ToString()),
                "Data" => ReferenceEquals(value, actual.Data) && ReferenceEquals(entry.Value, expected.Data),
                _ => Equals(value, entry.Value),
            };
            if (!matches) throw new InvalidOperationException("Independent BCL serialization entry mismatch: " + entry.Name);
        }
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Independent BCL serialization oracle mismatch.");
    }
    internal sealed class ExceptionProbe(SerializationInfo info, StreamingContext context) : Exception(info, context);
}
#pragma warning restore SYSLIB0050, SYSLIB0051
