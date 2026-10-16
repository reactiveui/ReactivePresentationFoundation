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
        Add("default", () => new PublicKey().DataType);
        Add("defaultAssembly", () => new PublicKey().Assembly);
        Add("defaultHash", () => new PublicKey().GetHashCode());
        Add("defaultString", () => new PublicKey().ToString());
        foreach (var value in new object?[] { null, typeof(string), "hello", "", 1, typeof(object), typeof(int), typeof(List<>), typeof(void) })
        {
            string label = value is Type type ? type.ToString() : value?.ToString() ?? "null";
            Add("ctor:" + label, () => { var key = new PublicKey(value!); return key.DataType + ";" + key.Assembly?.GetName().Name + ";" + key; });
            Add("set:" + label, () => { var key = new PublicKey(); key.DataType = value!; return key.DataType; });
            Add("initset:" + label, () => { var key = new PublicKey(); ((ISupportInitialize)key).BeginInit(); key.DataType = value!; ((ISupportInitialize)key).EndInit(); return key.DataType; });
        }
        Add("end-empty", () => { ((ISupportInitialize)new PublicKey()).EndInit(); return "ok"; });
        Add("end-without-begin", () => { ((ISupportInitialize)new PublicKey(typeof(string))).EndInit(); return "ok"; });
        Add("double-begin", () => { var key = (ISupportInitialize)new PublicKey(); key.BeginInit(); key.BeginInit(); return "ok"; });
        Add("double-end", () => { var key = (ISupportInitialize)new PublicKey(typeof(string)); key.BeginInit(); key.EndInit(); key.EndInit(); return "ok"; });
        Add("reinit", () => { var key = new PublicKey(typeof(string)); ((ISupportInitialize)key).BeginInit(); key.DataType = typeof(int); ((ISupportInitialize)key).EndInit(); return key.DataType; });
        Add("init-replace", () => { var key = new PublicKey(); ((ISupportInitialize)key).BeginInit(); key.DataType = "first"; key.DataType = "second"; return key.DataType; });
        Add("init-same", () => { var key = new PublicKey(); ((ISupportInitialize)key).BeginInit(); key.DataType = "same"; key.DataType = "same"; return key.DataType; });
        Add("equals-null", () => new PublicKey().Equals(null));
        Add("equals-empty", () => new PublicKey().Equals(new PublicKey()));
        Add("equals-string", () => new PublicKey("x").Equals(new PublicKey("x")));
        Add("equals-type", () => new PublicKey(typeof(string)).Equals(new PublicKey(typeof(string))));
        Add("equals-kind", () => new PublicKey("x").Equals(new PublicKey("x", true)));
        Add("equals-other", () => new PublicKey("x").Equals("x"));
        Add("hash-string", () => new PublicKey("x").GetHashCode() == "x".GetHashCode());
        Add("hash-type", () => new PublicKey(typeof(string)).GetHashCode() == typeof(string).GetHashCode());
        Add("hash-kind", () => new PublicKey("x", true).GetHashCode() - "x".GetHashCode());
        Add("kind-values", () => PublicKey.Kinds());
        Add("bad-kind", () => new PublicKey("x", 12).ToString());
        Add("default-kind-hash", () => new PublicKey(1).GetHashCode());
        Add("default-kind-string", () => new PublicKey(1).ToString());
        Add("empty-vs-set", () => new PublicKey().Equals(new PublicKey("x")));
        Add("set-vs-empty", () => new PublicKey("x").Equals(new PublicKey()));
        Add("unequal-string", () => new PublicKey("x").Equals(new PublicKey("y")));
        Add("same-ref", () => { var key = new PublicKey("x"); return key.Equals(key); });
        Add("derived", () => new PublicKey("x").Equals(new OtherKey("x")));
        Add("init-null-after-set", () => { var key = new PublicKey("x"); ((ISupportInitialize)key).BeginInit(); key.DataType = null!; return "ok"; });
        Add("init-invalid-after-set", () => { var key = new PublicKey("x"); ((ISupportInitialize)key).BeginInit(); key.DataType = 1; return "ok"; });
        Add("init-equal-distinct", () => { var key = new PublicKey(new string('x', 1)); ((ISupportInitialize)key).BeginInit(); key.DataType = new string('x', 1); return key.DataType; });
        Add("init-type-same", () => { var key = new PublicKey(typeof(int)); ((ISupportInitialize)key).BeginInit(); key.DataType = typeof(int); return key.DataType; });
        Add("failed-end-then-set", () => { var key = new PublicKey(); var init = (ISupportInitialize)key; init.BeginInit(); try { init.EndInit(); } catch (InvalidOperationException) { } key.DataType = "x"; return key.DataType; });
        Add("failed-value-then-set", () => { var key = new PublicKey(); var init = (ISupportInitialize)key; init.BeginInit(); try { key.DataType = 1; } catch (ArgumentException) { } key.DataType = "x"; init.EndInit(); return key.DataType; });
        Add("provide", () => { var key = new PublicKey("x"); return ReferenceEquals(key, key.ProvideValue(null!)); });
        Add("dictionary", () => { var dictionary = new Dictionary<TemplateKey, string> { [new PublicKey("x")] = "found" }; return dictionary[new OtherKey("x")]; });
        return rows.ToArray();
    }
    public sealed class OtherKey(object dataType) : TemplateKey(TemplateType.DataTemplate, dataType);
    public sealed class PublicKey : TemplateKey
    {
        public PublicKey() : base(TemplateType.DataTemplate) { }
        public PublicKey(int kind) : base((TemplateType)kind) { }
        public PublicKey(object dataType) : base(TemplateType.DataTemplate, dataType) { }
        public PublicKey(object dataType, bool item) : base(item ? TemplateType.TableTemplate : TemplateType.DataTemplate, dataType) { }
        public PublicKey(object dataType, int kind) : base((TemplateType)kind, dataType) { }
        public static string Kinds() => string.Join(";", Enum.GetNames<TemplateType>().Select(n => n + ":" + (int)Enum.Parse<TemplateType>(n)));
    }
}
