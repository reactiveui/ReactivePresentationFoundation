using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media.Media3D;
using System.Windows.Media.Media3D.Converters;

public static class Media3DScalarSerializersReferenceCalls
{
    public static string Run()
    {
        var types = new[] { typeof(Matrix3D), typeof(Point3D), typeof(Point4D), typeof(Quaternion), typeof(Rect3D), typeof(Size3D), typeof(Vector3D) };
        ValueSerializer[] serializers = [new Matrix3DValueSerializer(), new Point3DValueSerializer(), new Point4DValueSerializer(), new QuaternionValueSerializer(), new Rect3DValueSerializer(), new Size3DValueSerializer(), new Vector3DValueSerializer()];
        string[] inputs = ["1.5,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16", "1.5,2,3", "1.5,2,3,4", "1.5,2,3,4", "1.5,2,3,4,5,6", "1.5,2,3", "1.5,2,3"];
        int[] counts = [16, 3, 4, 4, 6, 3, 3];
        var original = CultureInfo.CurrentCulture;
        var context = new Context();
        var output = new List<string>();
        try
        {
            foreach (var culture in new[] { "en-US", "fr-FR", "de-DE", "ar-SA" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                for (var i = 0; i < types.Length; i++)
                {
                    var serializer = serializers[i];
                    foreach (IValueSerializerContext? ctx in new IValueSerializerContext?[] { null, context })
                    {
                        foreach (string? input in new string?[] { null, "", "garbage", inputs[i] }) Require(serializer.CanConvertFromString(input!, ctx!), "CanFrom");
                        var value = serializer.ConvertFromString(inputs[i], ctx!);
                        Require(value.GetType() == types[i] && serializer.CanConvertToString(value, ctx!), "typed");
                        Require(serializer.ConvertToString(value, ctx!) == inputs[i], "culture");
                        Require(serializer.ConvertToString(serializer.ConvertFromString("  " + inputs[i].Replace(",", " , ") + "  ", ctx!), ctx!) == inputs[i], "whitespace");
                        foreach (object? wrong in new object?[] { null, "text", 1, new object(), serializers[(i + 1) % types.Length] })
                        {
                            Require(!serializer.CanConvertToString(wrong!, ctx!), "CanTo wrong");
                            Throws<NotSupportedException>(() => serializer.ConvertToString(wrong!, ctx!));
                        }
                        Throws<NotSupportedException>(() => serializer.ConvertFromString(null!, ctx!));
                        foreach (var invalid in new[] { "", " ", "garbage", inputs[i] + ",", inputs[i] + ",1", "1,,2", "1;2;3", "identity", "empty" })
                            Throws<FormatException>(() => serializer.ConvertFromString(invalid, ctx!));
                        foreach (var special in new[] { "NaN", "Infinity", "-Infinity" })
                        {
                            // Extents must be nonnegative, so keep their components finite.
                            var components = Enumerable.Repeat("1", counts[i]).ToArray(); components[0] = special;
                            if (i == 5 && special == "-Infinity") continue;
                            var nonfinite = serializer.ConvertFromString(string.Join(",", components), ctx!);
                            Require(serializer.CanConvertToString(nonfinite, ctx!), "nonfinite");
                            _ = serializer.ConvertToString(nonfinite, ctx!);
                        }
                        var discovered = ValueSerializer.GetSerializerFor(types[i], ctx!);
                        Require(discovered?.GetType() == serializer.GetType(), "discovery");
                        Require(discovered!.ConvertToString(value, ctx!) == inputs[i], "discovered conversion");
                        var property = TypeDescriptor.GetProperties(typeof(Holder))[types[i].Name]!;
                        Require(ValueSerializer.GetSerializerFor(property, ctx!)?.GetType() == serializer.GetType(), "property discovery");
                    }
                    if (i == 0 || i == 3) Require(serializer.ConvertToString(serializer.ConvertFromString(" Identity ", null!), null!) == "Identity", "Identity");
                    if (i == 4 || i == 5) Require(serializer.ConvertToString(serializer.ConvertFromString(" Empty ", null!), null!) == "Empty", "Empty");
                    output.Add(serializer.ConvertToString(serializer.ConvertFromString(inputs[i], null!), null!));
                }
            }
        }
        finally { CultureInfo.CurrentCulture = original; }
        return string.Join("|", output);
    }
    private static void Require(bool value, string label) { if (!value) throw new Exception(label); }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }
    private sealed class Context : IValueSerializerContext
    {
        public IContainer? Container => null;
        public object? Instance => null;
        public PropertyDescriptor? PropertyDescriptor => null;
        public object? GetService(Type serviceType) => null;
        public bool OnComponentChanging() => true;
        public void OnComponentChanged() { }
        public ValueSerializer? GetValueSerializerFor(Type type) => null;
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor descriptor) => null;
    }
    private sealed class Holder
    {
        public Matrix3D Matrix3D { get; set; }
        public Point3D Point3D { get; set; }
        public Point4D Point4D { get; set; }
        public Quaternion Quaternion { get; set; }
        public Rect3D Rect3D { get; set; }
        public Size3D Size3D { get; set; }
        public Vector3D Vector3D { get; set; }
    }
}
