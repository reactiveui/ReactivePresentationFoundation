if (args[0] == "--bcl")
{
    var converter = new BclConverter();
    _ = converter.ConvertFromString("x");
    _ = converter.ConvertToInvariantString("x");
}
else Console.WriteLine(MouseActionPublicMatrix.Run(args[0]));

sealed class BclConverter : System.ComponentModel.TypeConverter
{
    public override object? ConvertFrom(System.ComponentModel.ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value) { Console.WriteLine($"read context={context is null}, culture={culture?.Name ?? "<null>"}"); return value; }
    public override object? ConvertTo(System.ComponentModel.ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType) { Console.WriteLine($"write context={context is null}, culture={culture?.Name ?? "<null>"}"); return value; }
}
