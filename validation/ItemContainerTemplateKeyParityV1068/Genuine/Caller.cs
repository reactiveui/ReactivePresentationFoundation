using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

public static class Caller
{
    public static void Verify()
    {
        var empty = new ItemContainerTemplateKey();
        Require(empty.DataType is null && empty.Assembly is null, "Default state");
        Require(empty.GetHashCode() == 1, "Canonical TableTemplate default hash");
        Require(empty.ToString() == "ItemContainerTemplateKey(null)", "Default display");
        Require(empty.Equals(new ItemContainerTemplateKey()), "Empty equality");
        foreach (var value in new object[] { "", "entry", typeof(string), typeof(int), typeof(void), typeof(System.Collections.Generic.List<>) })
        {
            var key = new ItemContainerTemplateKey(value);
            Require(ReferenceEquals(key.DataType, value), "Constructor retains data type");
            Require(key.Assembly == (value as Type)?.Assembly, "Assembly follows data type");
            Require(key.GetHashCode() == unchecked(value.GetHashCode() + 1), "Canonical TableTemplate hash");
            Require(key.Equals(new ItemContainerTemplateKey(value)), "Equal constructor keys");
            Require(key.Equals(new Derived(value)), "Derived equality");
            Require(key.Equals(new TableKey(value)) && new TableKey(value).Equals(key), "Table category equality");
            Require(!key.Equals(new DataTemplateKey(value)), "Data category distinct");
            Require(!key.Equals(null) && !key.Equals(new object()) && !key.Equals(new ItemContainerTemplateKey("other")), "Unequal keys");
            if (key is null) throw new InvalidOperationException("Constructed key must remain non-null.");
            Require(ReferenceEquals(key, key.ProvideValue(null!)), "Markup reception preserves key");
            Require(key.ToString() == "ItemContainerTemplateKey(" + value + ")", "Display");
            var initialized = new ItemContainerTemplateKey();
            var init = (ISupportInitialize)initialized;
            init.BeginInit(); init.BeginInit(); initialized.DataType = value; initialized.DataType = value; init.EndInit();
            Require(initialized.Equals(key), "Initialization equals constructor");
            Expect<InvalidOperationException>(() => initialized.DataType = value);
            init.BeginInit(); Expect<InvalidOperationException>(() => initialized.DataType = "replacement"); init.EndInit();
            var dictionary = new ResourceDictionary { [key] = "received" };
            Require(Equals(dictionary[new TableKey(value)], "received"), "Resource dictionary reception");
            Require(!dictionary.Contains(new DataTemplateKey(value)), "Resource dictionary category separation");
        }
        foreach (var value in new object?[] { null, typeof(object), 42, new object() })
        {
            var expected = value is null ? typeof(ArgumentNullException) : typeof(ArgumentException);
            var constructor = Capture(() => _ = new ItemContainerTemplateKey(value!));
            Require(constructor.GetType() == expected && ((ArgumentException)constructor).ParamName == "dataType", "Constructor validation");
            var key = new ItemContainerTemplateKey();
            ((ISupportInitialize)key).BeginInit();
            var setter = Capture(() => key.DataType = value!);
            Require(setter.GetType() == expected && ((ArgumentException)setter).ParamName == "value", "Initialization validation");
            key.DataType = "recovered"; ((ISupportInitialize)key).EndInit();
            Require(Equals(key.DataType, "recovered"), "Validation permits recovery");
        }
        Expect<InvalidOperationException>(() => empty.DataType = "outside");
        Expect<InvalidOperationException>(() => ((ISupportInitialize)empty).EndInit());
        ((ISupportInitialize)empty).BeginInit();
        Expect<InvalidOperationException>(() => ((ISupportInitialize)empty).EndInit());
        empty.DataType = "afterFailedEnd"; ((ISupportInitialize)empty).EndInit();
        var assembly = typeof(ItemContainerTemplateKey).Assembly;
        Require(assembly.GetName().Name == "PresentationFramework", "Actual assembly name");
        Require(typeof(ItemContainerTemplateKey).BaseType == typeof(TemplateKey), "Canonical base type");
        Console.WriteLine("candidate=" + assembly.Location + ";mvid=" + assembly.ManifestModule.ModuleVersionId);
    }

    private static Exception Capture(Action action)
    {
        try { action(); } catch (Exception error) { return error; }
        throw new InvalidOperationException("Expected failure");
    }

    private static void Expect<T>(Action action) where T : Exception => Require(Capture(action) is T, typeof(T).Name);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    public sealed class Derived(object dataType) : ItemContainerTemplateKey(dataType);
    public sealed class TableKey(object dataType) : TemplateKey(TemplateType.TableTemplate, dataType);
}
