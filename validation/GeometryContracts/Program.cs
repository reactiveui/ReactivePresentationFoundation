#pragma warning disable CS1718 // Deliberately probe self-comparison with NaN.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Converters;
using System.Windows.Media;

[assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1505", Justification = "This bounded public oracle keeps its ordered scenarios together for auditable unchanged execution.")]

// Uses public API only, compiled against official reference assemblies once for both runs.
var observations = new List<object>();
var french = CultureInfo.GetCultureInfo("fr-FR");
var invariant = CultureInfo.InvariantCulture;
var sc = new SizeConverter();
var vc = new VectorConverter();
var ss = new SizeValueSerializer();
var vs = new VectorValueSerializer();
var pc = new PointConverter();
var rc = new RectConverter();
var ps = new PointValueSerializer();
var rs = new RectValueSerializer();
var mc = new MatrixConverter();
Observe("matrix-general-multiply", () => Matrix.Multiply(new Matrix(2, 3, 4, 5, 6, 7), new Matrix(3, 2, 5, 4, 7, 6)).ToString(invariant));
Observe("matrix-general-inverse", () => { var value = new Matrix(2, 3, 4, 5, 6, 7); value.Invert(); return value.ToString(invariant); });
Observe("matrix-general-append", () => { var value = new Matrix(2, 3, 4, 5, 6, 7); value.Append(new Matrix(3, 2, 5, 4, 7, 6)); return value.ToString(invariant); });
Observe("matrix-general-prepend", () => { var value = new Matrix(2, 3, 4, 5, 6, 7); value.Prepend(new Matrix(3, 2, 5, 4, 7, 6)); return value.ToString(invariant); });
Observe("rect-general-transform", () => Describe(Rect.Transform(new Rect(1, 2, 3, 4), new Matrix(2, 3, 4, 5, 6, 7))));
Observe("matrix-null-points", () => { var matrix = Matrix.Identity; matrix.Transform((Point[])null!); return "completed"; });
Observe("matrix-null-vectors", () => { var matrix = Matrix.Identity; matrix.Transform((Vector[])null!); return "completed"; });
Observe("matrix-identity-nonfinite-point", () => Describe(Matrix.Identity.Transform(new Point(double.NaN, double.PositiveInfinity))));
Observe("matrix-explicit-identity-nonfinite-point", () => Describe(new Matrix(1, 0, 0, 1, 0, 0).Transform(new Point(double.NaN, double.PositiveInfinity))));
Observe("matrix-identity-nonfinite-vector", () => Describe(Matrix.Identity.Transform(new Vector(double.NaN, double.PositiveInfinity))));
Observe("matrix-explicit-identity-nonfinite-vector", () => Describe(new Matrix(1, 0, 0, 1, 0, 0).Transform(new Vector(double.NaN, double.PositiveInfinity))));
Observe("matrix-rotate-center", () => { var matrix = Matrix.Identity; matrix.RotateAt(90, 10, 20); return Describe(matrix.Transform(new Point(11, 20))); });
Observe("matrix-converter-fr-to", () => mc.ConvertTo(null, french, new Matrix(1.5, 0, 0, 1, 2.5, 3.5), typeof(string))?.ToString());
foreach (var source in new string?[] { null, "", "Identity", " Identity ", "identity", "1,0,0,1,0,0", "1,0,0,1,0,0,", "1 0 0 1 0 0", "1,5;0;0;1;0;0" })
{
    Observe("matrix-parse:" + source, () => Matrix.Parse(source!).ToString(invariant));
    Observe("matrix-converter-fr:" + source, () => ((Matrix)mc.ConvertFrom(null, french, source!)!).ToString(invariant));
}
foreach (var determinant in new[] { 0.0, double.Epsilon, 1e-16, 1e-15, double.NaN, double.PositiveInfinity })
{
    var matrix = new Matrix(determinant, 0, 0, 1, 2, 3);
    Observe("matrix-hasinverse:" + Number(determinant), () => matrix.HasInverse.ToString());
    Observe("matrix-invert:" + Number(determinant), () => { var value = matrix; value.Invert(); return value.ToString(invariant); });
}
Observe("matrix-default", () => string.Join('|', default(Matrix).IsIdentity, default(Matrix).M11.ToString(invariant), default(Matrix).M22.ToString(invariant), default(Matrix).HasInverse));
Observe("point-cast-size", () => Describe((Size)new Point(-3, -4)));
Observe("point-cast-vector", () => Describe((Vector)new Point(-3, -4)));
Observe("point-add", () => Describe(new Point(1, 2) + new Vector(3, 4)));
Observe("point-subtract", () => Describe(new Point(1, 2) - new Point(3, 4)));
Observe("point-converter-fr-to", () => pc.ConvertTo(null, french, new Point(1.5, 2.5), typeof(string))?.ToString());
Observe("rect-converter-fr-to", () => rc.ConvertTo(null, french, new Rect(1.5, 2.5, 3.5, 4.5), typeof(string))?.ToString());
Observe("size-converter-fr-to", () => sc.ConvertTo(null, french, new Size(1.5, 2.5), typeof(string))?.ToString());
Observe("vector-converter-fr-to", () => vc.ConvertTo(null, french, new Vector(1.5, 2.5), typeof(string))?.ToString());
Observe("size-converter-descriptor", () => Describe(sc.ConvertFrom(new InstanceDescriptor(typeof(Size).GetConstructor([typeof(double), typeof(double)]), new object[] { 1.5, 2.5 }))!));
Observe("vector-converter-descriptor", () => Describe(vc.ConvertFrom(new InstanceDescriptor(typeof(Vector).GetConstructor([typeof(double), typeof(double)]), new object[] { 1.5, 2.5 }))!));
Observe("size-empty", () => Describe(Size.Empty));
Observe("size-default", () => Describe(default(Size)));
foreach (var value in new[] { -1.0, double.NegativeInfinity, double.NaN, double.PositiveInfinity, -0.0 })
{
    var label = Number(value);
    Observe("size-ctor-width:" + label, () => Describe(new Size(value, 2)));
    Observe("size-ctor-height:" + label, () => Describe(new Size(2, value)));
    Observe("size-width:" + label, () => { var size = new Size(1, 2); size.Width = value; return Describe(size); });
    Observe("size-height:" + label, () => { var size = new Size(1, 2); size.Height = value; return Describe(size); });
    Observe("size-empty-width:" + label, () => { var size = Size.Empty; size.Width = value; return Describe(size); });
    Observe("size-empty-height:" + label, () => { var size = Size.Empty; size.Height = value; return Describe(size); });
}
foreach (var source in new string?[] { null, "", "Empty", " Empty ", "empty", "1", "1,", ",1", "1,2", "1 2", "1,2,", "1,,2", "1,2,3", "1 2 3", "NaN,Infinity", "-1,2", "1,5;2,5", "1,2,3,4", "1 2 3 4", "1,2,3,4,", "1,2,,3,4", "1,2,3,4,5", "1,5;2,5;3,5;4,5" })
{
    Observe("size-parse:" + source, () => Describe(Size.Parse(source!)));
    Observe("vector-parse:" + source, () => Describe(Vector.Parse(source!)));
    Observe("size-converter-fr:" + source, () => Describe((Size)sc.ConvertFrom(null, french, source!)!));
    Observe("vector-converter-fr:" + source, () => Describe((Vector)vc.ConvertFrom(null, french, source!)!));
    Observe("point-parse:" + source, () => Describe(Point.Parse(source!)));
    Observe("rect-parse:" + source, () => Describe(Rect.Parse(source!)));
    Observe("point-converter-fr:" + source, () => Describe((Point)pc.ConvertFrom(null, french, source!)!));
    Observe("rect-converter-fr:" + source, () => Describe((Rect)rc.ConvertFrom(null, french, source!)!));
}
foreach (var vector in new[] { new Vector(3, 4), new Vector(double.MaxValue, double.MaxValue), new Vector(double.Epsilon, double.Epsilon), new Vector(double.Epsilon, 0), default(Vector), new Vector(double.PositiveInfinity, 1), new Vector(double.NaN, 1), new Vector(-0.0, 0) })
{
    var label = Describe(vector);
    Observe("normalize:" + label, () => { var value = vector; value.Normalize(); return Describe(value); });
    Observe("divide:" + label, () => Describe(vector / 3));
    Observe("vector-equals:" + label, () => string.Join('|', vector.Equals(vector), Vector.Equals(vector, vector), vector == vector, vector != vector));
}
foreach (var size in new[] { Size.Empty, new Size(double.NaN, 1), new Size(-0.0, 0), new Size(1.5, 2.5) })
{
    Observe("size-equals:" + Describe(size), () => string.Join('|', size.Equals(size), Size.Equals(size, size), size == size, size != size));
}
foreach (var (name, converter) in new (string, TypeConverter)[] { ("size", sc), ("vector", vc), ("point", pc), ("rect", rc) })
{
    foreach (var type in new[] { typeof(string), typeof(InstanceDescriptor), typeof(int) })
    {
        Observe(name + "-canfrom:" + type.Name, () => converter.CanConvertFrom(null, type).ToString());
        Observe(name + "-canto:" + type.Name, () => converter.CanConvertTo(null, type).ToString());
    }
    foreach (var value in new object?[] { null, "1,2", 3 })
    {
        Observe(name + "-convertfrom:" + value, () => converter.ConvertFrom(null, invariant, value!)?.ToString());
        Observe(name + "-convertto:" + value, () => converter.ConvertTo(null, invariant, value, typeof(string))?.ToString());
    }
}
foreach (var (name, serializer) in new (string, System.Windows.Markup.ValueSerializer)[] { ("point", ps), ("rect", rs) })
{
    foreach (var source in new string?[] { null, "", "Empty", "1,2", "1,2,3,4", "1,2,3,4,", "1,,2" })
    {
        Observe(name + "-serializer-canfrom:" + source, () => serializer.CanConvertFromString(source, null).ToString());
        Observe(name + "-serializer-from:" + source, () => Describe(serializer.ConvertFromString(source, null)));
    }
    foreach (var value in new object?[] { null, "1,2", new Point(1.5, 2.5), new Rect(1.5, 2.5, 3.5, 4.5) })
    {
        var label = value?.GetType().Name ?? "null";
        Observe(name + "-serializer-canto:" + label, () => serializer.CanConvertToString(value!, null).ToString());
        Observe(name + "-serializer-to:" + label, () => serializer.ConvertToString(value!, null));
    }
}
foreach (var value in new object?[] { null, "1,2", new Size(1.5, 2.5), new Vector(1.5, 2.5) })
{
    var label = value?.GetType().Name ?? "null";
    Observe("size-serializer-canfrom:" + label, () => ss.CanConvertFromString(value as string, null).ToString());
    Observe("vector-serializer-canfrom:" + label, () => vs.CanConvertFromString(value as string, null).ToString());
    Observe("size-serializer-canto:" + label, () => ss.CanConvertToString(value!, null).ToString());
    Observe("vector-serializer-canto:" + label, () => vs.CanConvertToString(value!, null).ToString());
    Observe("size-serializer-from:" + label, () => Describe((Size)ss.ConvertFromString(value as string, null)));
    Observe("vector-serializer-from:" + label, () => Describe((Vector)vs.ConvertFromString(value as string, null)));
    Observe("size-serializer-to:" + label, () => ss.ConvertToString(value!, null));
    Observe("vector-serializer-to:" + label, () => vs.ConvertToString(value!, null));
}
Console.WriteLine(JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));
void Observe(string scenario, Func<string?> action)
{
    string? result = null, error = null, parameter = null;
    try { result = action(); }
    catch (Exception exception) { error = exception.GetType().FullName; parameter = (exception as ArgumentException)?.ParamName; }
    observations.Add(new { scenario, result, error, parameter });
}
static string Describe(object value) => value switch
{
    Size size => $"{Number(size.Width)}|{Number(size.Height)}|{size.IsEmpty}",
    Vector vector => $"{Number(vector.X)}|{Number(vector.Y)}",
    Point point => $"{Number(point.X)}|{Number(point.Y)}",
    Rect rect => $"{Number(rect.X)}|{Number(rect.Y)}|{Number(rect.Width)}|{Number(rect.Height)}|{rect.IsEmpty}",
    _ => throw new InvalidOperationException(),
};
static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture) + ":" + BitConverter.DoubleToInt64Bits(value).ToString("X16", CultureInfo.InvariantCulture);
