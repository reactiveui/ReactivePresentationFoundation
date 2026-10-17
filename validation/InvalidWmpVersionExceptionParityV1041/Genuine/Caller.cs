using System.Runtime.Serialization;
using System.Windows.Media;
namespace InvalidWmp.Genuine;
public static class Caller
{
    public static InvalidWmpVersionException Default() => new();
    public static InvalidWmpVersionException Message(string? message) => new(message!);
    public static InvalidWmpVersionException Inner(string? message, Exception? inner) => new(message!, inner!);
    public static InvalidWmpVersionException Restore(SerializationInfo info, StreamingContext context) => new Derived(info, context);
    private sealed class Derived : InvalidWmpVersionException
    {
        public Derived(SerializationInfo info, StreamingContext context) : base(info, context) { }
    }
}
