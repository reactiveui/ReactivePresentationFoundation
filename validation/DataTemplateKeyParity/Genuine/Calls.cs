using System.ComponentModel;
using System.Windows;

public static class Calls
{
    public static string[] Observe()
    {
        var rows = new List<string>();
        void Add(string name, Func<object?> action)
        {
            try { rows.Add(name + "=" + (action()?.ToString() ?? "<null>")); }
            catch (Exception error) { rows.Add(name + "=!" + error.GetType().FullName + "|" + (error is ArgumentException argument ? argument.ParamName : "") + "|" + error.Message); }
        }
        Add("default", () => new DataTemplateKey().DataType);
        Add("defaultAssembly", () => new DataTemplateKey().Assembly);
        Add("defaultHash", () => new DataTemplateKey().GetHashCode());
        Add("defaultString", () => new DataTemplateKey().ToString());
        foreach (var value in new object?[] { null, typeof(string), "hello", "", 1, typeof(object), typeof(int), typeof(List<>), typeof(void) })
        {
            string label = value is Type type ? type.ToString() : value?.ToString() ?? "null";
            Add("ctor:" + label, () => { var key = new DataTemplateKey(value!); return key.DataType + ";" + key.Assembly?.GetName().Name + ";" + key; });
            Add("set:" + label, () => { var key = new DataTemplateKey(); key.DataType = value!; return key.DataType; });
            Add("initset:" + label, () => { var key = new DataTemplateKey(); ((ISupportInitialize)key).BeginInit(); key.DataType = value!; ((ISupportInitialize)key).EndInit(); return key.DataType; });
        }
        Add("empty-end", () => { ((ISupportInitialize)new DataTemplateKey()).EndInit(); return "ok"; });
        Add("reinit", () => { var key = new DataTemplateKey("first"); ((ISupportInitialize)key).BeginInit(); key.DataType = "second"; return key.DataType; });
        Add("provide", () => { var key = new DataTemplateKey("x"); return ReferenceEquals(key, key.ProvideValue(null!)); });
        Add("equal-empty", () => new DataTemplateKey().Equals(new DataTemplateKey()));
        Add("equal-string", () => new DataTemplateKey("x").Equals(new DataTemplateKey("x")));
        Add("equal-type", () => new DataTemplateKey(typeof(string)).Equals(new DataTemplateKey(typeof(string))));
        Add("equal-derived", () => new DataTemplateKey("x").Equals(new Derived("x")));
        Add("equal-base", () => new DataTemplateKey("x").Equals(new BaseKey("x")));
        Add("hash-string", () => new DataTemplateKey("x").GetHashCode() == "x".GetHashCode());
        Add("dictionary", () => { var dictionary = new Dictionary<TemplateKey, string> { [new DataTemplateKey("x")] = "found" }; return dictionary[new BaseKey("x")]; });
        Add("resource-dictionary", () => { var dictionary = new ResourceDictionary { [new DataTemplateKey(typeof(string))] = "found" }; return dictionary[new DataTemplateKey(typeof(string))]; });
        return rows.ToArray();
    }
    public sealed class Derived(object dataType) : DataTemplateKey(dataType);
    public sealed class BaseKey(object dataType) : TemplateKey(TemplateType.DataTemplate, dataType);
}
