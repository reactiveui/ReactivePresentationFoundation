using System.Runtime.Serialization;
using System.Windows.Markup;

#pragma warning disable SYSLIB0050, SYSLIB0051
public static class ExactGenuineCaller
{
    public static void Verify()
    {
        var empty = new XamlParseException();
        Require(empty.Message == "System error.");
        Require(empty.HResult == unchecked((int)0x80131501) && empty.InnerException is null);
        foreach (var message in new string?[] { null, "", "message", "line\nbreak", "日本語" })
        {
            var single = new XamlParseException(message!);
            Require(single.Message == (message ?? "Exception of type 'System.Windows.Markup.XamlParseException' was thrown."));
            Require(single.InnerException is null && single.HResult == empty.HResult);
            foreach (var inner in new Exception?[] { null, new InvalidOperationException("inner") })
            {
                var pair = new XamlParseException(message!, inner!);
                Require(pair.Message == (message ?? "Exception of type 'System.Windows.Markup.XamlParseException' was thrown."));
                Require(ReferenceEquals(pair.InnerException, inner));
                Require(pair.HResult == empty.HResult);
                Require(ReferenceEquals(pair.GetBaseException(), inner ?? pair));
                var info = NewInfo();
                pair.GetObjectData(info, default);
                var restored = new Derived(info, default);
                Require(info.GetString("Message") == message);
                var expectedMessage = message ?? new Exception((string?)null).Message.Replace(
                    typeof(Exception).ToString(), typeof(Derived).ToString(), StringComparison.Ordinal);
                Require(restored.Message == expectedMessage && restored.HResult == pair.HResult);
                var bcl = new BclException(info, default);
                Require(restored.HResult == bcl.HResult && ReferenceEquals(restored.InnerException, bcl.InnerException));
                Require(ReferenceEquals(restored.InnerException, inner));
            }
        }
        Require(Capture(() => _ = new Derived(null!, default)) is ArgumentNullException { ParamName: "info" });
    }

    private static SerializationInfo NewInfo() => new(typeof(XamlParseException), new FormatterConverter());
    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { return error; }
    }
    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Genuine-reference exception contract failed.");
    }
    private sealed class BclException(SerializationInfo info, StreamingContext context) : Exception(info, context);
    private sealed class Derived(SerializationInfo info, StreamingContext context) : XamlParseException(info, context);
}
#pragma warning restore SYSLIB0050, SYSLIB0051

public static class CoordinateGenuineCaller
{
    public static void Verify()
    {
        var inner = new Exception("inner");
        foreach (var line in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        foreach (var position in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        foreach (var value in new[] { new XamlParseException("verbatim", line, position), new XamlParseException("verbatim", line, position, inner) })
        {
            if (value.LineNumber != line || value.LinePosition != position || value.Message != "verbatim") throw new InvalidOperationException("Coordinate binding failed.");
            if (value.KeyContext is not null || value.NameContext is not null || value.UidContext is not null || value.BaseUri is not null) throw new InvalidOperationException("Context binding failed.");
        }
    }
}
