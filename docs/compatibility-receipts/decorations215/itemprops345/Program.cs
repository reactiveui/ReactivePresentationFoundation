using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;

static class Program
{
    static string TypeName(Type? type) => type == null ? "null" : type.IsGenericType ? (type.FullName!.Split('[')[0] + "<" + string.Join(",", type.GetGenericArguments().Select(TypeName)) + ">") : type.FullName!;
    static void Shape(Type type)
    {
        Console.WriteLine($"SHAPE|{type.FullName}|interfaces={string.Join(",", type.GetInterfaces().Select(t => t.FullName).Order())}");
        foreach(var p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).OrderBy(p => p.Name))
            Console.WriteLine($"PUBLIC_PROPERTY|{type.Name}|{p.Name}|{TypeName(p.PropertyType)}|get={p.GetMethod != null}|set={p.SetMethod != null}");
        foreach(var m in typeof(IItemProperties).IsAssignableFrom(type) ? type.GetInterfaceMap(typeof(IItemProperties)).TargetMethods : Array.Empty<MethodInfo>())
            Console.WriteLine($"INTERFACE_TARGET|{type.Name}|{m.Name}|public={m.IsPublic}|virtual={m.IsVirtual}|declaring={m.DeclaringType!.Name}");
    }
    static void Probe(string name, IList list)
    {
        foreach (var kind in new[] { "CollectionView", "ListCollectionView" })
        {
            try
            {
                CollectionView view = kind == "CollectionView" ? new CollectionView(list) : new ListCollectionView(list);
                if (view is not IItemProperties source) { Console.WriteLine($"CASE|{name}|{kind}|implements=false"); continue; }
                var first = source.ItemProperties;
                var second = source.ItemProperties;
                Console.WriteLine($"CASE|{name}|{kind}|null={first is null}|same={ReferenceEquals(first, second)}|count={first?.Count.ToString() ?? "null"}|collection={TypeName(first?.GetType())}|itemSame={(first?.Count > 0 ? ReferenceEquals(first[0], second![0]).ToString() : "n/a")}|descriptorSame={(first?.Count > 0 ? ReferenceEquals(first[0].Descriptor, second![0].Descriptor).ToString() : "n/a")}");
                if (first != null) foreach(var item in first)
                    Console.WriteLine($"ITEM|{name}|{kind}|{item.Name}|propertyType={TypeName(item.PropertyType)}|descriptor={TypeName(item.Descriptor?.GetType())}|descriptorText={item.Descriptor}");
            }
            catch(Exception e) { Console.WriteLine($"ERROR|{name}|{kind}|{e.GetType().FullName}|{e.Message}"); }
        }
    }
    [STAThread] static void Main()
    {
        Shape(typeof(CollectionView)); Shape(typeof(ListCollectionView));
        Probe("provided", new List<Provided> { new() });
        Probe("empty-provided", new List<Provided>());
        var filtered = new ListCollectionView(new ArrayList { new Model() });
        filtered.Filter = _ => false;
        Console.WriteLine($"FILTERED|count={filtered.Count}|props={filtered.ItemProperties?.Count.ToString() ?? "null"}");
        foreach (IList list in new IList[] { new ArrayList { new Model() }, new List<Model>() })
        {
            var deferred = new ListCollectionView(list);
            using (deferred.DeferRefresh())
            {
                try { Console.WriteLine($"DEFERRED|{list.GetType().Name}|{deferred.ItemProperties?.Count.ToString() ?? "null"}"); }
                catch (Exception e) { Console.WriteLine($"DEFERRED|{list.GetType().Name}|{e.GetType().Name}|{e.Message}"); }
            }
        }
        Probe("model", new List<Model> { new() });
        Probe("empty-model", new List<Model>());
        Probe("empty-arraylist", new ArrayList());
        Probe("null-only", new ArrayList { null });
        Probe("null-first-model", new ArrayList { null, new Model() });
        Probe("heterogeneous", new ArrayList { new Model(), "abc", 7 });
        Probe("string", new List<string> { "abc" });
        Probe("int", new List<int> { 7 });
        Probe("custom", new ArrayList { new Custom() });
        Probe("typed-list", new TypedList());
        Probe("empty-object", new List<object>());
        Probe("object-model", new List<object> { new Model() });
        Probe("object-string", new List<object> { "abc", new Model() });
        Probe("base-derived", new List<BaseModel> { new DerivedModel() });
        var mutable = new ArrayList(); var mutableView = new ListCollectionView(mutable);
        Console.WriteLine($"MUTATE|empty|{mutableView.ItemProperties?.Count.ToString() ?? "null"}");
        mutable.Add(new Model());
        Console.WriteLine($"MUTATE|model|{string.Join(",", mutableView.ItemProperties?.Select(x => x.Name) ?? Array.Empty<string>())}");
        mutable.Clear(); mutable.Add("abc");
        Console.WriteLine($"MUTATE|string|{string.Join(",", mutableView.ItemProperties?.Select(x => x.Name) ?? Array.Empty<string>())}");
        var p = typeof(ListCollectionView).GetProperty("ItemProperties")!;
        Console.WriteLine($"GETTER|public={p.GetMethod!.IsPublic}|virtual={p.GetMethod.IsVirtual}|final={p.GetMethod.IsFinal}");
    }
}
public class Model
{
    public string Name { get; set; } = "x";
    public int ReadOnly => 1;
    public string WriteOnly { set {} }
    public string this[int index] => "x";
    public static string Static { get; set; } = "x";
    internal string Internal => "x";
    public string Field = "field";
}
public class Custom : CustomTypeDescriptor
{
    public override PropertyDescriptorCollection GetProperties() => new(new PropertyDescriptor[] { new SyntheticProperty() });
    public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes) => GetProperties();
}
public class SyntheticProperty : PropertyDescriptor
{
    public SyntheticProperty() : base("Synthetic", null) {}
    public override Type ComponentType => typeof(Custom);
    public override bool IsReadOnly => true;
    public override Type PropertyType => typeof(decimal);
    public override bool CanResetValue(object component) => false;
    public override object? GetValue(object? component) => 42m;
    public override void ResetValue(object component) {}
    public override void SetValue(object? component, object? value) {}
    public override bool ShouldSerializeValue(object component) => false;
}
public class TypedList : ArrayList, ITypedList
{
    public PropertyDescriptorCollection GetItemProperties(PropertyDescriptor[]? accessors) => new(new PropertyDescriptor[] { new SyntheticProperty() });
    public string GetListName(PropertyDescriptor[]? accessors) => "TypedList";
}


public class BaseModel { public int BaseProperty { get; set; } }
public class DerivedModel : BaseModel { public int DerivedProperty { get; set; } }


public class Provided : ICustomTypeProvider { public Type GetCustomType() => typeof(Model); }
