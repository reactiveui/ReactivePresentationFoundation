using System.Reflection;
using System.Runtime.Serialization;
using System.Windows.Media;
using InvalidWmp.Genuine;

namespace InvalidWmp.Contracts;

public sealed class Contracts
{
    [Test]
    public void DefaultConstructorMatchesSystemException()
    {
        var value = new InvalidWmpVersionException();
        Check(value is SystemException);
        Check(value.InnerException is null);
        Check(value.HResult == new SystemException().HResult);
        Check(value.HResult == unchecked((int)0x80131501));
        Check(value.Message == new SystemException().Message);
        Check(value.Data.Count == 0);
        Check(value.HelpLink is null);
        Check(Caller.Default().Message == value.Message);
    }

    [Test]
    public void MessageAndInnerConstructorsRetainInputs()
    {
        foreach (var message in new string?[] { null, "", "problem", "{0}", "line\nbreak", "日本語" })
        {
            var value = new InvalidWmpVersionException(message!);
            Check(value.Message == (message ?? NullMessage(typeof(InvalidWmpVersionException))));
            Check(value.InnerException is null);
            Check(value.HResult == unchecked((int)0x80131501));
            Check(Caller.Message(message).Message == value.Message);
            foreach (var inner in new Exception?[] { null, new Exception("original"), new ArgumentException("detail", "parameter") })
            {
                var nested = new InvalidWmpVersionException(message!, inner!);
                Check(nested.Message == value.Message);
                Check(ReferenceEquals(nested.InnerException, inner));
                Check(nested.HResult == value.HResult);
                Check(ReferenceEquals(nested.GetBaseException(), inner ?? nested));
                Check(ReferenceEquals(Caller.Inner(message, inner).InnerException, inner));
            }
        }
    }

    [Test]
    public void SerializationConstructorRetainsInheritedState()
    {
        foreach (var message in new string?[] { null, "", "serialized" })
        foreach (var inner in new Exception?[] { null, new Exception("nested") })
        {
            var original = new InvalidWmpVersionException(message!, inner!) { Source = "source", HelpLink = "https://example.test/help" };
            original.Data["entry"] = "payload";
            var info = NewInfo();
            original.GetObjectData(info, default);
            Check(info.GetString("Message") == message);
            foreach (var context in new[] { default(StreamingContext), new StreamingContext(StreamingContextStates.CrossProcess, new object()) })
            {
                var restored = new Restored(info, context);
                Check(restored.Message == (message ?? NullMessage(typeof(Restored))));
                Check(restored.HResult == original.HResult);
                Check(ReferenceEquals(restored.InnerException, inner));
                Check(restored.Source == "source");
                Check(restored.HelpLink == original.HelpLink);
                Check(Equals(restored.Data["entry"], "payload"));
                var genuine = Caller.Restore(info, context);
                Check(genuine.Message == (message ?? NullMessage(genuine.GetType())));
                Check(genuine.HResult == restored.HResult);
                Check(ReferenceEquals(genuine.InnerException, inner));
                Check(genuine.Source == restored.Source);
                Check(genuine.HelpLink == restored.HelpLink);
                Check(Equals(genuine.Data["entry"], "payload"));
            }
        }
    }

    [Test]
    public void SerializationConstructorValidatesRequiredData()
    {
        Check(Capture(() => _ = new Restored(null!, default)) is ArgumentNullException { ParamName: "info" });
        Check(Capture(() => _ = Caller.Restore(null!, default)) is ArgumentNullException { ParamName: "info" });
        Check(Capture(() => _ = new Restored(NewInfo(), default)) is SerializationException);
        var complete = NewInfo();
        var original = new InvalidWmpVersionException("original") { Source = "source", HelpLink = "help" };
        original.Data["entry"] = "payload";
        original.GetObjectData(complete, default);
        var altered = NewInfo();
        foreach (var entry in complete)
            altered.AddValue(entry.Name, entry.Name == "HResult" ? 12345 : entry.Value, entry.ObjectType);
        Check(new Restored(altered, default).HResult == 12345);
        // dotnet/runtime v10.0.13 Exception.cs reads these fields directly;
        // ClassName and legacy metadata are ignored, and Data/WatsonBuckets are optional.
        // https://github.com/dotnet/runtime/blob/v10.0.13/src/libraries/System.Private.CoreLib/src/System/Exception.cs
        foreach (var missing in new[] { "Message", "InnerException", "HelpURL", "StackTraceString", "RemoteStackTraceString", "HResult", "Source" })
        {
            var incomplete = NewInfo();
            foreach (var entry in complete)
                if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
            Check(Capture(() => _ = new Restored(incomplete, default)) is SerializationException);
            Check(Capture(() => _ = Caller.Restore(incomplete, default)) is SerializationException);
            Check(Capture(() => _ = new BaseRestored(incomplete, default)) is SerializationException);
        }
        foreach (var missing in new[] { "ClassName", "Data", "RemoteStackIndex", "ExceptionMethod", "WatsonBuckets" })
        {
            var incomplete = NewInfo();
            foreach (var entry in complete)
                if (entry.Name != missing) incomplete.AddValue(entry.Name, entry.Value, entry.ObjectType);
            var restored = new Restored(incomplete, default);
            var genuine = Caller.Restore(incomplete, default);
            var baseline = new BaseRestored(incomplete, default);
            foreach (var value in new SystemException[] { restored, genuine, baseline })
            {
                Check(value.Message == "original");
                Check(value.HResult == unchecked((int)0x80131501));
                Check(value.InnerException is null);
                Check(value.Source == "source");
                Check(value.HelpLink == "help");
                Check(value.StackTrace is null);
                Check(value.Data.Count == (missing == "Data" ? 0 : 1));
                Check(Equals(value.Data["entry"], missing == "Data" ? null : "payload"));
            }
        }
    }

    [Test]
    public void DeclaredSurfaceHasOnlyFourConstructors()
    {
        var type = typeof(InvalidWmpVersionException);
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Check(type.BaseType == typeof(SystemException));
        Check(type.IsSerializable && !type.IsSealed && !type.IsAbstract);
        Check(type.GetConstructors(flags).Length == 4);
        Check(type.GetMethods(flags).Length == 0);
        var serialization = type.GetConstructor(flags, null, [typeof(SerializationInfo), typeof(StreamingContext)], null)!;
        Check(serialization.IsFamily);
        Check(serialization.GetCustomAttribute<ObsoleteAttribute>() is null);
        Check(serialization.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "info", "context" }));
    }

    private static SerializationInfo NewInfo() => new(typeof(InvalidWmpVersionException), new FormatterConverter());
    private static string NullMessage(Type type) => new Exception((string?)null).Message.Replace(typeof(Exception).ToString(), type.ToString(), StringComparison.Ordinal);
    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception exception) { return exception; }
    }
    private static void Check(bool value)
    {
        if (!value) throw new InvalidOperationException("InvalidWmpVersionException contract failed");
    }
    private sealed class Restored : InvalidWmpVersionException
    {
        internal Restored(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
    private sealed class BaseRestored : SystemException
    {
        internal BaseRestored(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
}
