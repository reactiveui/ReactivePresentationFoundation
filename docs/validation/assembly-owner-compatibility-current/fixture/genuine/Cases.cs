using System.Windows;
using System.Windows.Input;

namespace NameCompatibilityFixture;

// This namespace/type fits the unchanged, previously compiled generic gap runner.
// Every WPF symbol below retains its original SDK name; no aliases/adapters are used.
public static class KnownSignatureGaps
{
    private const int Success = 31;
    public static int OwnerClipboard() => Present(typeof(Clipboard));
    public static int OwnerDataFormats() => Present(typeof(DataFormats));
    public static int OwnerDataObject() => Present(typeof(DataObject));
    public static int OwnerIDataObject() => Present(typeof(IDataObject));
    public static int OwnerTextDataFormat() => Present(typeof(TextDataFormat));
    public static int OwnerCornerRadius() => Present(typeof(CornerRadius));
    public static int OwnerPropertyPath() => Present(typeof(PropertyPath));
    public static int OwnerRoutedArgs() => Present(typeof(RoutedPropertyChangedEventArgs<int>));
    public static int OwnerRoutedHandler() => Present(typeof(RoutedPropertyChangedEventHandler<int>));
    public static int OwnerThickness() => Present(typeof(Thickness));
    public static int OwnerKey() => Present(typeof(Key));

    public static int UseDataFormats() { _ = DataFormats.Text; _ = DataFormats.UnicodeText; return Success; }
    public static int UseDataObject() { _ = new DataObject().GetFormats(); return Success; }
    public static int UseIDataObject() { IDataObject value = new DataObject(); _ = value.GetFormats(); return Success; }
    public static int UseTextDataFormat() => Convert.ToInt32(typeof(TextDataFormat).GetField(nameof(TextDataFormat.UnicodeText))!.GetRawConstantValue()) == (int)TextDataFormat.UnicodeText ? Success : 0;
    public static int UseCornerRadius() { _ = new CornerRadius(2).TopLeft; return Success; }
    public static int UsePropertyPath() { _ = new PropertyPath("Name").Path; return Success; }
    public static int UseRoutedArgs() { _ = new RoutedPropertyChangedEventArgs<int>(1, 2).NewValue; return Success; }
    public static int UseRoutedHandler() { RoutedPropertyChangedEventHandler<int> handler = static (_, _) => { }; handler(null!, new RoutedPropertyChangedEventArgs<int>(1, 2)); return Success; }
    public static int UseThickness() { _ = new Thickness(2).Left; return Success; }
    public static int UseKey() => Convert.ToInt32(typeof(Key).GetField(nameof(Key.Enter))!.GetRawConstantValue()) == (int)Key.Enter ? Success : 0;

    private static int Present(Type value) => value.FullName is null ? 0 : Success;
}
