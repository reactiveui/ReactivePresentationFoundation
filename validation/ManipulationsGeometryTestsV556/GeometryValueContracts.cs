using System.Reflection;
using System.Windows.Input.Manipulations;
using TUnit.Core;

/// <summary>RPF-owned internal value contracts; these are not genuine implementation parity oracles.</summary>
[NotInParallel]
public sealed class GeometryValueContracts
{
    private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    [Test]
    [Arguments("PointF")]
    [Arguments("VectorF")]
    public void ComponentEqualityAndHashLaws(string name)
    {
        Type type = Geometry(name);
        MethodInfo typedEquals = type.GetMethod("Equals", Members, null, [type], null)!;
        // Different NaN payloads and signed zero are equal under Single.Equals.
        float[] values = [0f, -0f, 1f, -1f, float.PositiveInfinity, float.NegativeInfinity,
            float.NaN, BitConverter.Int32BitsToSingle(unchecked((int)0x7fc00001))];
        foreach (float x in values)
        foreach (float y in values)
        {
            object a = New(type, x, y), copy = New(type, x, y);
            Require(a.Equals(a) && a.Equals(copy) && copy.Equals(a), name + " reflexivity and symmetry");
            Require((bool)typedEquals.Invoke(a, [copy])!, name + " typed equality agrees with object equality");
            Require(a.GetHashCode() == copy.GetHashCode(), name + " equal copies have equal hashes");
            Require(!a.Equals(null) && !a.Equals("unrelated"), name + " rejects null and another type");
            foreach (float other in values)
            {
                Check(New(type, other, y), x.Equals(other));
                Check(New(type, x, other), y.Equals(other));
            }

            void Check(object b, bool expected)
            {
                Require(a!.Equals(b) == expected && b.Equals(a) == expected, name + " Single.Equals component contract");
                Require((bool)typedEquals.Invoke(a, [b])! == expected, name + " typed component contract");
                if (expected)
                {
                    Require(a.GetHashCode() == b.GetHashCode(), name + " equivalent representations have equal hashes");
                    Require(new HashSet<object> { a }.Contains(b), name + " equal key lookup");
                    Require(copy.Equals(b), name + " transitivity");
                }
            }
        }
    }

    [Test]
    public void ArithmeticAndMutableValueCopyContracts()
    {
        Type point = Geometry("PointF"), vector = Geometry("VectorF");
        object difference = Call(point, "op_Subtraction", null, New(point, 4, 6), New(point, 1, 2));
        Coordinates(difference, 3, 4);
        Require(Read(difference, "LengthSquared") == 25 && Read(difference, "Length") == 5, "3-4-5 magnitude");
        Coordinates(Call(vector, "op_Addition", null, difference, New(vector, -3, -4)), 0, 0);
        Require((float)Call(vector, "op_Multiply", null, difference, New(vector, -4, 3)) == 0, "orthogonal dot product");
        Coordinates(Call(vector, "op_Explicit", null, difference), 3, 4);
        object copy = New(vector, 3, 4);
        var keys = new HashSet<object> { copy };
        // Store an independent boxed value, then mutate the original box through its real setters.
        object mutable = New(vector, 3, 4);
        vector.GetProperty("X", Members)!.SetValue(mutable, 8f);
        vector.GetProperty("Y", Members)!.SetValue(mutable, 9f);
        Coordinates(mutable, 8, 9);
        Coordinates(copy, 3, 4);
        Require(keys.Contains(New(vector, 3, 4)), "mutating another value leaves stored key unchanged");
    }

    [Test]
    public void NormalizationAndSignedAngles()
    {
        Type vector = Geometry("VectorF");
        object normalized = New(vector, 3, 4);
        Call(vector, "Normalize", normalized);
        Near(Read(normalized, "Length"), 1, "normalized magnitude");
        Near(Read(normalized, "X") / Read(normalized, "Y"), 0.75f, "normalization preserves direction");
        foreach ((float x, float y) in new (float, float)[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            object axis = New(vector, x, y);
            Call(vector, "Normalize", axis);
            Coordinates(axis, x, y);
        }
        object zero = New(vector, 0, 0);
        Call(vector, "Normalize", zero);
        Require(float.IsNaN(Read(zero, "X")) && float.IsNaN(Read(zero, "Y")), "zero division produces NaN components");
        Angle(1, 0, 1, 0, 0);
        Angle(1, 0, 0, 1, MathF.PI / 2);
        Angle(1, 0, 0, -1, -MathF.PI / 2);
        Angle(-1, -1, -1, 1, -MathF.PI / 2); // Cross positive-pi boundary.
        Angle(-1, 1, -1, -1, MathF.PI / 2); // Cross negative-pi boundary.
        Require(float.IsNaN((float)Call(vector, "AngleBetween", null, New(vector, 0, 0), New(vector, 1, 0))), "zero direction has undefined angle");

        void Angle(float ax, float ay, float bx, float by, float expected)
        {
            object a = New(vector, ax, ay), b = New(vector, bx, by);
            Near((float)Call(vector, "AngleBetween", null, a, b), expected, "signed geometric angle");
            Coordinates(a, ax, ay);
            Coordinates(b, bx, by); // AngleBetween normalizes copies, preserving inputs.
        }
    }

    private static Type Geometry(string name) => typeof(Manipulator2D).Assembly.GetType("System.Windows.Input.Manipulations." + name, true)!;
    private static object New(Type type, float x, float y) => Activator.CreateInstance(type, Members, null, [x, y], null)!;
    private static object Call(Type type, string name, object? instance, params object[] args) => type.GetMethod(name, Members)!.Invoke(instance, args)!;
    private static float Read(object value, string name) => (float)value.GetType().GetProperty(name, Members)!.GetValue(value)!;
    private static void Coordinates(object value, float x, float y) => Require(Read(value, "X").Equals(x) && Read(value, "Y").Equals(y), "component coordinates");
    private static void Near(float actual, float expected, string message) => Require(float.IsFinite(actual) && MathF.Abs(actual - expected) <= 0.000001f, message);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
