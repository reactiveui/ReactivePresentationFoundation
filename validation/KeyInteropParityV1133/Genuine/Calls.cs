using System.Windows.Input;
public static class KeyInteropReferenceCalls
{
    public static void Run()
    {
        for (var vk = 0; vk <= 255; vk++) Check((int)KeyInterop.KeyFromVirtualKey(vk), KeyInteropExpected.FromVirtualKey(vk), "VK " + vk);
        foreach (var name in Enum.GetNames<Key>())
        {
            var key = Enum.Parse<Key>(name);
            Check(KeyInterop.VirtualKeyFromKey(key), KeyInteropExpected.FromKey((int)key), name);
        }
        for (var key = -256; key <= 512; key++) Check(KeyInterop.VirtualKeyFromKey((Key)key), KeyInteropExpected.FromKey(key), "Key " + key);
        int[] unknown = [int.MinValue, -65536, -1, 256, 65536, int.MaxValue];
        foreach (var value in unknown) Check((int)KeyInterop.KeyFromVirtualKey(value), 0, "unknown VK " + value);
        foreach (var value in unknown) Check(KeyInterop.VirtualKeyFromKey((Key)value), 0, "unknown Key " + value);
        Check((int)KeyInterop.KeyFromVirtualKey(0x10), (int)Key.LeftShift, "generic shift");
        Check(KeyInterop.VirtualKeyFromKey(Key.LeftShift), 0xA0, "left shift canonical reverse");
        Check(KeyInterop.VirtualKeyFromKey(Key.LineFeed), 0, "line feed");
        Check(KeyInterop.VirtualKeyFromKey(Key.System), 0, "system");
        Check(KeyInterop.VirtualKeyFromKey(Key.DeadCharProcessed), 0, "dead character");
    }
    private static void Check(int actual, int expected, string context)
    {
        if (actual != expected) throw new InvalidOperationException($"{context}: expected {expected}, got {actual}");
    }
}

