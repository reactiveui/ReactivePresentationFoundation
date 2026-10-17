using System.Reflection;
using System.Runtime.Serialization;
using System.Windows.Controls;

#pragma warning disable SYSLIB0050, SYSLIB0051
namespace PrintDialogExceptionParityV1040;

public sealed class Contracts
{
    [Test]
    public void ConstructorsPreserveEveryMessageAndInnerIdentity()
    {
        var empty = new PrintDialogException();
        Require(empty.Message == "Exception of type 'System.Windows.Controls.PrintDialogException' was thrown.");
        Require(empty.HResult == unchecked((int)0x80131500));
        Require(empty.InnerException is null && empty.GetBaseException() == empty);
        foreach (var message in new string?[] { null, "", "message", "\0", "line\nbreak", "日本語" })
        {
            var single = new PrintDialogException(message!);
            Require(single.Message == (message ?? empty.Message));
            Require(single.InnerException is null && single.HResult == empty.HResult);
            foreach (var inner in new Exception?[] { null, new ArgumentException("inner"), new Exception("outer", new Exception("root")) })
            {
                var pair = new PrintDialogException(message!, inner!);
                Require(pair.Message == (message ?? empty.Message));
                Require(ReferenceEquals(pair.InnerException, inner));
                Require(pair.HResult == empty.HResult);
                Require(ReferenceEquals(pair.GetBaseException(), inner?.GetBaseException() ?? pair));
                Require(pair.ToString().Contains(nameof(PrintDialogException), StringComparison.Ordinal));
            }
        }
    }

    [Test]
    public void ProtectedConstructorRestoresInheritedSerializationStateDirectly()
    {
        foreach (var inner in new Exception?[] { null, new InvalidOperationException("inner") })
        foreach (var message in new string?[] { null, "", "restored" })
        {
            var original = new PrintDialogException(message!, inner!) { HelpLink = "https://example.test/help", Source = "source" };
            original.Data["key"] = "value";
            var info = NewInfo();
            original.GetObjectData(info, default);
            foreach (var context in new[] { default(StreamingContext), new StreamingContext(StreamingContextStates.Clone, "context") })
            {
                var restored = new Derived(info, context);
                Require(info.GetString("Message") == message);
                Require(restored.Message == (message ?? DefaultMessage(typeof(Derived))));
                AssertInheritedState(restored, new BclException(info, context));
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
        var inner = new InvalidOperationException("inner");
        var original = new PrintDialogException("message", inner) { HelpLink = "help", Source = "source" };
        original.Data["key"] = "value";
        Require(Capture(() => original.GetObjectData(null!, default)) is ArgumentNullException { ParamName: "info" });
        var info = NewInfo();
        original.GetObjectData(info, default);
        // dotnet/runtime v10.0.13: libraries/System.Private.CoreLib/src/System/Exception.cs
        // reads these seven entries with throwing getters; ClassName is not read.
        // coreclr/System.Private.CoreLib/src/System/Exception.CoreCLR.cs reads WatsonBuckets
        // with GetValueNoThrow, as Exception.cs does for Data; the other legacy fields are ignored.
        foreach (var missing in new[] { "Message", "InnerException", "HelpURL", "StackTraceString", "RemoteStackTraceString", "HResult", "Source" })
        {
            var incomplete = NewInfo();
            foreach (var entry in info)
            {
                if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
            }
            Require(Capture(() => _ = new Derived(incomplete, default)) is SerializationException);
            Require(Capture(() => _ = new BclException(incomplete, default)) is SerializationException);
        }
        foreach (var missing in new[] { "ClassName", "Data", "RemoteStackIndex", "ExceptionMethod", "WatsonBuckets" })
        {
            var incomplete = NewInfo();
            foreach (var entry in info)
                if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
            var restored = new Derived(incomplete, default);
            AssertInheritedState(restored, new BclException(incomplete, default));
            Require(restored.Message == "message" && ReferenceEquals(restored.InnerException, inner));
            Require(restored.HResult == original.HResult && restored.HelpLink == "help" && restored.Source == "source");
            Require(missing == "Data" ? restored.Data.Count == 0 : Equals(restored.Data["key"], "value"));
            Require(restored.StackTrace is null && restored.TargetSite is null);
        }
        var modified = NewInfo();
        foreach (var entry in info)
            modified.AddValue(entry.Name, entry.Name == "HResult" ? 12345 : entry.Value, entry.ObjectType);
        var changed = new Derived(modified, default);
        Require(changed.HResult == 12345);
        AssertInheritedState(changed, new BclException(modified, default));
        var malformed = NewInfo();
        foreach (var entry in info)
            malformed.AddValue(entry.Name, entry.Name == "HResult" ? "not an integer" : entry.Value,
                entry.Name == "HResult" ? typeof(string) : entry.ObjectType);
        Require(Capture(() => _ = new Derived(malformed, default)) is FormatException);
        Require(Capture(() => _ = new BclException(malformed, default)) is FormatException);
        Require(Capture(() => original.GetObjectData(info, default)) is SerializationException);
    }

    [Test]
    public void PublicAndProtectedDeclarationRemainsTheGenuineExceptionSurface()
    {
        var type = typeof(PrintDialogException);
        Require(type.BaseType == typeof(Exception) && type.IsPublic && !type.IsSealed);
        Require((type.Attributes & TypeAttributes.Serializable) != 0);
        Require(type.GetConstructors().Length == 3);
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 4);
        Require(constructors.Single(c => c.IsFamily).GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(SerializationInfo), typeof(StreamingContext) }));
        Require(constructors.All(c => !c.IsDefined(typeof(ObsoleteAttribute), false)));
        Require(type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Length == 0);
    }

    private static SerializationInfo NewInfo() => new(typeof(PrintDialogException), new FormatterConverter());
    private static string DefaultMessage(Type type) => new Exception((string?)null).Message.Replace(
        typeof(Exception).ToString(), type.ToString(), StringComparison.Ordinal);

    private static void AssertInheritedState(Derived actual, BclException expected)
    {
        Require(ReferenceEquals(actual.InnerException, expected.InnerException));
        Require(actual.HResult == expected.HResult && actual.HelpLink == expected.HelpLink && actual.Source == expected.Source);
        Require(actual.StackTrace == expected.StackTrace && actual.TargetSite == expected.TargetSite);
        Require(ReferenceEquals(actual.GetBaseException(), actual.InnerException?.GetBaseException() ?? actual));
        var actualInfo = NewInfo();
        var expectedInfo = NewInfo();
        actual.GetObjectData(actualInfo, default);
        expected.GetObjectData(expectedInfo, default);
        Require(actual.Message == (expectedInfo.GetString("Message") ?? DefaultMessage(typeof(Derived))));
        Require(expected.Message == (expectedInfo.GetString("Message") ?? DefaultMessage(typeof(BclException))));
        Require(actualInfo.MemberCount == expectedInfo.MemberCount);
        foreach (var entry in expectedInfo)
        {
            var value = actualInfo.GetValue(entry.Name, entry.ObjectType);
            Require(entry.Name == "ClassName" ? Equals(value, typeof(Derived).ToString()) : Equals(value, entry.Value));
        }
    }
    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { return error; }
    }
    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("PrintDialogException contract failed.");
    }
    private sealed class Derived(SerializationInfo info, StreamingContext context) : PrintDialogException(info, context);
    private sealed class BclException(SerializationInfo info, StreamingContext context) : Exception(info, context);
}
#pragma warning restore SYSLIB0050, SYSLIB0051
