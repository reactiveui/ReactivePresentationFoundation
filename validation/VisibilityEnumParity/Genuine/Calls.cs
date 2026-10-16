using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace VisibilityEnumParity.Genuine;

public static class Calls
{
    public static string[] Observe(byte value)
    {
        var visibility = (Visibility)value;
        object boxed = visibility;
        Visibility? nullable = visibility;
        var values = new Visibility[] { visibility, Visibility.Visible };
        return [
            Enum.GetUnderlyingType(typeof(Visibility)).FullName!,
            Unsafe.SizeOf<Visibility>().ToString(CultureInfo.InvariantCulture),
            ((byte)(Visibility)boxed).ToString(CultureInfo.InvariantCulture),
            ((byte)nullable.Value).ToString(CultureInfo.InvariantCulture),
            ((byte)values[0]).ToString(CultureInfo.InvariantCulture),
            visibility.ToString("G"), visibility.ToString("F"), visibility.ToString("D"), visibility.ToString("X"),
            Enum.IsDefined(visibility).ToString(),
            (Enum.Parse<Visibility>(visibility.ToString("G")) == visibility).ToString(),
            (Enum.ToObject(typeof(Visibility), value).Equals(boxed)).ToString(),
            visibility.GetHashCode().ToString(CultureInfo.InvariantCulture),
            ((IConvertible)visibility).GetTypeCode().ToString(),
            Math.Sign(visibility.CompareTo(Visibility.Hidden)).ToString(CultureInfo.InvariantCulture),
            (boxed is Visibility).ToString(),
        ];
    }

    public static int PackedSize() => Marshal.SizeOf<Layout>();

    public static int ValueOffset() => Marshal.OffsetOf<Layout>(nameof(Layout.Value)).ToInt32();

    public static int TailOffset() => Marshal.OffsetOf<Layout>(nameof(Layout.Tail)).ToInt32();

    public static bool RejectsInvalid(byte value)
    {
        var element = new UIElement();
        try
        {
            element.Visibility = (Visibility)value;
            return false;
        }
        catch (ArgumentException)
        {
            return element.Visibility == Visibility.Visible;
        }
    }

    public static bool FocusSmoke()
    {
        var element = new UIElement { Focusable = true, Visibility = Visibility.Hidden };
        if (element.Focus() || element.IsKeyboardFocused) return false;
        element.Visibility = Visibility.Visible;
        if (!element.Focus() || !element.IsKeyboardFocused) return false;
        element.Visibility = Visibility.Collapsed;
        if (element.IsKeyboardFocused || element.Focus()) return false;
        element.Visibility = Visibility.Visible;
        if (!element.Focus()) return false;
        _ = Keyboard.Focus(null);
        return !element.IsKeyboardFocused && element.Focusable;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Layout
    {
        public byte Head;
        public Visibility Value;
        public byte Tail;
    }
}
