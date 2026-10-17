using System.Runtime.Serialization;
using System.Windows.Controls;

#pragma warning disable SYSLIB0050, SYSLIB0051
public static class ExactGenuineCaller
{
    public static void Verify()
    {
        var empty = new PrintDialogException();
        Require(empty.Message == "Exception of type 'System.Windows.Controls.PrintDialogException' was thrown.");
        Require(empty.HResult == unchecked((int)0x80131500) && empty.InnerException is null);
        foreach (var message in new string?[] { null, "", "message", "line\nbreak", "日本語" })
        {
            var single = new PrintDialogException(message!);
            Require(single.Message == (message ?? empty.Message));
            Require(single.InnerException is null && single.HResult == empty.HResult);
            foreach (var inner in new Exception?[] { null, new InvalidOperationException("inner") })
            {
                var pair = new PrintDialogException(message!, inner!);
                Require(pair.Message == (message ?? empty.Message));
                Require(ReferenceEquals(pair.InnerException, inner));
                Require(pair.HResult == empty.HResult);
                Require(ReferenceEquals(pair.GetBaseException(), inner ?? pair));
                var info = NewInfo();
                pair.GetObjectData(info, default);
                var restored = new Derived(info, default);
                var expectedMessage = info.GetString("Message") ?? new Exception(null).Message.Replace(
                    typeof(Exception).FullName!, typeof(Derived).FullName!, StringComparison.Ordinal);
                Require(restored.Message == expectedMessage && restored.HResult == pair.HResult);
                Require(ReferenceEquals(restored.InnerException, inner));
            }
        }
        Require(Capture(() => _ = new Derived(null!, default)) is ArgumentNullException { ParamName: "info" });
    }

    private static SerializationInfo NewInfo() => new(typeof(PrintDialogException), new FormatterConverter());
    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { return error; }
    }
    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Genuine-reference exception contract failed.");
    }
    private sealed class Derived(SerializationInfo info, StreamingContext context) : PrintDialogException(info, context);
}
#pragma warning restore SYSLIB0050, SYSLIB0051
