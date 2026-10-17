using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows.Media.Media3D;

public sealed class Contracts
{
    [Test]
    public void DeclaredContractAndDiscovery()
    {
        var type = typeof(Vector3DCollectionConverter);
        Check(type.IsPublic && type.IsSealed && type.BaseType == typeof(TypeConverter));
        Check(type.GetConstructors().Single().GetParameters().Length == 0);
        var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        Check(methods.Length == 4 && methods.All(m => m.IsVirtual && !m.IsFinal && m.GetBaseDefinition().DeclaringType == typeof(TypeConverter)));
        foreach (var method in methods)
        {
            var names = method.GetParameters().Select(p => p.Name);
            Check(names.SequenceEqual(method.Name switch { "CanConvertFrom" => new[] { "context", "sourceType" }, "CanConvertTo" => new[] { "context", "destinationType" }, "ConvertFrom" => new[] { "context", "culture", "value" }, _ => new[] { "context", "culture", "value", "destinationType" } }));
        }
        Check(TypeDescriptor.GetConverter(typeof(Vector3DCollection)) is Vector3DCollectionConverter);
        Check(typeof(Vector3DCollection).GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName == typeof(Vector3DCollectionConverter).AssemblyQualifiedName);
    }

    [Test]
    public void ConversionAndBaseFallbacks()
    {
        var converter = new Vector3DCollectionConverter();
        var baseline = new TypeConverter();
        foreach (var context in new ITypeDescriptorContext?[] { null, new PoisonContext() })
        {
            foreach (var type in new Type?[] { null, typeof(string), typeof(object), typeof(int), typeof(InstanceDescriptor) })
            {
                Check(converter.CanConvertFrom(context, type!) == (type == typeof(string) || baseline.CanConvertFrom(context, type!)));
                Check(converter.CanConvertTo(context, type!) == (type == typeof(string) || baseline.CanConvertTo(context, type!)));
            }
            foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR") })
            {
                foreach (var text in new[] { "", " ", "1.5,2.5,3.5", "1,2,3 4,5,6", "NaN,Infinity,-Infinity", "1e999,2,3" })
                {
                    var actual = (Vector3DCollection)converter.ConvertFrom(context, culture, text);
                    var expected = Vector3DCollection.Parse(text);
                    Check(actual.Count == expected.Count);
                    for (var i = 0; i < actual.Count; i++)
                    {
                        Check(actual[i].X.Equals(expected[i].X) && actual[i].Y.Equals(expected[i].Y) && actual[i].Z.Equals(expected[i].Z));
                    }
                    Check((string)converter.ConvertTo(context, culture, actual, typeof(string)) == expected.ToString(culture));
                }
                foreach (var malformed in new[] { "1,2", "bad,2,3", "1;2;3" })
                    Throws<FormatException>(() => converter.ConvertFrom(context, culture, malformed));
                Throws<NotSupportedException>(() => converter.ConvertFrom(context, culture, null!));
                Throws<NotSupportedException>(() => converter.ConvertFrom(context, culture, 42));
                var descriptor = new InstanceDescriptor(typeof(Vector3DCollection).GetConstructor(Type.EmptyTypes)!, Array.Empty<object>());
                Check(converter.ConvertFrom(context, culture, descriptor) is Vector3DCollection { Count: 0 });
                foreach (var value in new object?[] { null, 42, new Vector3DCollection() })
                foreach (var destination in new Type?[] { null, typeof(int), typeof(InstanceDescriptor), typeof(string) })
                {
                    if (value is Vector3DCollection && destination == typeof(string)) continue;
                    Check(Observe(() => converter.ConvertTo(context, culture, value, destination!)) == Observe(() => baseline.ConvertTo(context, culture, value, destination!)));
                }
            }
        }
    }

    [Test]
    public void FormattingDelegatesForMutableAndFrozenCollections()
    {
        var converter = new Vector3DCollectionConverter();
        foreach (var frozen in new[] { false, true })
        {
            var values = Vector3DCollection.Parse("1.5,2.5,3.5 4,5,6");
            if (frozen) values.Freeze();
            foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR") })
                Check((string)converter.ConvertTo(null, culture, values, typeof(string)) == values.ToString(culture));
        }
    }

    private static string Observe(Func<object?> action)
    {
        try { return "value:" + action(); }
        catch (Exception error) { return error.GetType().FullName + ":" + (error as ArgumentException)?.ParamName; }
    }
    private static void Check(bool condition) { if (!condition) throw new InvalidOperationException("Contract failed."); }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
    private sealed class PoisonContext : ITypeDescriptorContext
    {
        public IContainer Container => throw new InvalidOperationException();
        public object Instance => throw new InvalidOperationException();
        public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException();
        public object GetService(Type serviceType) => throw new InvalidOperationException();
        public bool OnComponentChanging() => throw new InvalidOperationException();
        public void OnComponentChanged() => throw new InvalidOperationException();
    }
}
