using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Input;

public static class Calls
{
    public static List<Row> Observe()
    {
        var converter = new KeyConverter();
        var rows = new List<Row>();
        Type?[] types = [null, typeof(string), typeof(object), typeof(int), typeof(Key), typeof(InstanceDescriptor)];
        foreach (var type in types)
        {
            Add("from:" + type?.FullName, () => converter.CanConvertFrom(null, type!));
            Add("to:" + type?.FullName, () => converter.CanConvertTo(null, type!));
        }
        foreach (var instance in new object?[] { null, Key.None, Key.A, Key.DeadCharProcessed, (Key)(-1), (Key)173, "A", 0 })
        {
            var context = new ValueContext(instance);
            foreach (var type in types) Add("context-to:" + instance?.GetType().FullName + ":" + (instance is Key key ? (int)key : instance) + ":" + type?.FullName, () => converter.CanConvertTo(context, type!));
        }
        foreach (var text in new[] { "", " ", "A", "a", "Z", "0", "9", "1", "BS", "Bksp", "Backspace", "Pipe", "Plus", "Break", "Comma", "Minus", "PRTSC", "Tilde", "Finish", "Period", "Quotes", "Question", "Backslash", "Semicolon", "Application", "LeftWindows", "RightWindows", "OpenBrackets", "CloseBrackets", "Back", "Clear", "Esc", "Escape", "Enter", "Return", "Space", "PgUp", "PageUp", "PgDn", "PageDown", "LeftCtrl", "RightCtrl", "LeftControl", "RightControl", "LeftAlt", "RightAlt", "LeftShift", "RightShift", "Ctrl", "Control", "Alt", "Shift", "Win", "Windows", "Del", "Ins", "Delete", "Insert", "F1", "F24", "F25", "Oem1", "OemSemicolon", "None", "System", "DeadCharProcessed", "ImeProcessed", "A, B", "+", ";", "?", "-1", "172", "173", "999", "  a  ", "\tENTER\r\n", "é", "ı" })
            Add("text:" + text, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, text));
        foreach (Key value in Enum.GetValues<Key>())
        {
            Add("enum:" + (int)value + ":" + Enum.GetName(value), () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(string)));
            Add("roundtrip:" + (int)value + ":" + Enum.GetName(value), () => converter.ConvertFrom(converter.ConvertToInvariantString(value)!));
        }
        foreach (var value in new object?[] { null, 0, 1, "A", new object(), new Hostile(), (Key)(-1), (Key)173, (Key)999 })
        {
            var name = value?.GetType().FullName + ":" + (value is Key key ? (int)key : value is int integer ? integer : value is string text ? text : "");
            Add("value-from:" + name, () => converter.ConvertFrom(null, CultureInfo.InvariantCulture, value!));
            foreach (var type in types) Add("value-to:" + name + ":" + type?.FullName, () => converter.ConvertTo(null, CultureInfo.InvariantCulture, value, type!));
        }
        foreach (var culture in new[] { CultureInfo.GetCultureInfo("tr-TR"), CultureInfo.GetCultureInfo("ar-SA") })
        {
            Add("culture:" + culture.Name, () => converter.ConvertFrom(new HostileContext(), culture, "insert"));
            Add("culture-to:" + culture.Name, () => converter.ConvertTo(new HostileContext(), culture, Key.Insert, typeof(string)));
        }
        foreach (var alias in new[] { "BS", "BKSP", "Backspace", "Alt", "Del", "Esc", "Ins", "Win", "Windows", "LeftWindows", "Ctrl", "Control", "PGDN", "PGUP", "Pipe", "Plus", "Break", "Comma", "Enter", "Minus", "PRTSC", "Shift", "Tilde", "Finish", "Period", "Quotes", "Question", "Backslash", "Semicolon", "Application", "OpenBrackets", "RightWindows", "CloseBrackets" })
        {
            Add("alias-case:" + alias, () => converter.ConvertFrom(alias.ToLowerInvariant()));
            for (var index = 0; index < alias.Length; index++)
            {
                var misspelling = alias[..index] + "?" + alias[(index + 1)..];
                Add("alias-misspelling:" + misspelling, () => converter.ConvertFrom(misspelling));
            }
            Add("alias-truncated:" + alias, () => converter.ConvertFrom(alias[..^1]));
            Add("alias-appended:" + alias, () => converter.ConvertFrom(alias + "?"));
        }
        var serializer = new KeyValueSerializer();
        foreach (var value in new object?[] { null, Key.None, Key.A, Key.D9, Key.Back, Key.LineFeed, Key.F12, Key.DeadCharProcessed, (Key)(-1), (Key)173, 0, "A", new object() })
        {
            var label = value?.GetType().FullName + ":" + (value is Key key ? (int)key : value is int integer ? integer : value is string text ? text : "");
            Add("serializer-can-to:" + label, () => serializer.CanConvertToString(value!, null));
            Add("serializer-to:" + label, () => serializer.ConvertToString(value!, null));
        }
        foreach (var text in new string?[] { null, "", " A ", "Backspace", "Ctrl", "999", "é", "invalid" })
        {
            Add("serializer-can-from:" + text, () => serializer.CanConvertFromString(text!, null));
            Add("serializer-from:" + text, () => serializer.ConvertFromString(text!, null));
        }
        Add("discovery", () => TypeDescriptor.GetConverter(typeof(Key)).GetType().FullName);
        return rows;
        void Add(string name, Func<object?> action)
        {
            try { var result = action(); rows.Add(new(name, result?.GetType().FullName, result?.ToString(), null, null, null)); }
            catch (Exception ex) { rows.Add(new(name, null, null, ex.GetType().FullName, ex.Message, (ex as ArgumentException)?.ParamName)); }
        }
    }
}
public sealed record Row(string Name, string? ResultType, string? Result, string? ErrorType, string? Message, string? Parameter);
public sealed class Hostile { public override string ToString() => throw new InvalidOperationException("Input must not be formatted."); }
public sealed class HostileContext : ITypeDescriptorContext
{
    public IContainer Container => throw new InvalidOperationException("Context must not be read.");
    public object Instance => throw new InvalidOperationException("Context must not be read.");
    public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException("Context must not be read.");
    public object? GetService(Type serviceType) => throw new InvalidOperationException("Context must not be read.");
    public void OnComponentChanged() => throw new InvalidOperationException("Context must not be read.");
    public bool OnComponentChanging() => throw new InvalidOperationException("Context must not be read.");
}
public sealed class ValueContext(object? instance) : ITypeDescriptorContext
{
    public IContainer? Container => null;
    public object? Instance => instance;
    public PropertyDescriptor? PropertyDescriptor => null;
    public object? GetService(Type serviceType) => null;
    public void OnComponentChanged() { }
    public bool OnComponentChanging() => true;
}
