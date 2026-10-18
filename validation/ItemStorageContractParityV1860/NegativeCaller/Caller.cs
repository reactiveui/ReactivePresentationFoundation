using System.Windows.Controls.Primitives;
public static class InvalidCaller
{
    public static void Call(IContainItemStorage storage) => storage.ClearValue();
}
