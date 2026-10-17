using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
if (args.Length > 0 && args[0] == "--freeze")
{
    var directory = Path.GetFullPath(args[1]);
    var source = Path.GetFullPath(args[2]);
    var dll = typeof(Events).Assembly.Location;
    var pdb = Path.ChangeExtension(dll, ".pdb");
    using var pe = new PEReader(File.OpenRead(dll));
    using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
    var metadata = provider.GetMetadataReader();
    var documents = metadata.Documents.Select(h => metadata.GetDocument(h)).Select(d => new { path = metadata.GetString(d.Name), sha256 = Convert.ToHexStringLower(metadata.GetBlobBytes(d.Hash)) }).ToArray();
    if (!documents.Any(d => d.path == source && d.sha256 == Hash(source))) throw new InvalidOperationException("Source checksum proof failed.");
    var codeview = pe.ReadCodeViewDebugDirectoryData(pe.ReadDebugDirectory().Single(d => d.Type == DebugDirectoryEntryType.CodeView));
    var pdbId = new BlobContentId(metadata.DebugMetadataHeader!.Id);
    if (codeview.Guid != pdbId.Guid || codeview.Age != 1) throw new InvalidOperationException("DLL/PDB identity mismatch.");
    File.WriteAllText(Path.Combine(directory, "pins.json"), JsonSerializer.Serialize(new { source = new { path = source, sha256 = Hash(source) }, caller = new { path = dll, sha256 = Hash(dll), mvid = typeof(Events).Assembly.ManifestModule.ModuleVersionId }, pdb = new { path = pdb, sha256 = Hash(pdb), guid = pdbId.Guid, stamp = pdbId.Stamp }, documents, runtime = Runtime() }, new JsonSerializerOptions { WriteIndented = true }));
    return;
}
string[] cases = ["future-name-null", "future-name-empty", "future-name-known", "markup-null-argument", "markup-object-argument", "markup-mixed-arguments", "local-access-denied", "local-access-allowed", "protected-internal-default", "protected-internal-local", "protected-internal-root", "private-protected-root", "serializer-can-throw", "serializer-convert-throw", "constructor-type-mismatch", "dictionary-null-value", "dictionary-markup-key", "nested-markup-conversion", "synthetic-members", "content-peer-scalars", "readonly-null-list", "readonly-scalar", "readonly-dictionary", "property-markup-conversion", "dictionary-alias-equal", "dictionary-alias-unequal", "dictionary-alias-null", "readonly-fixed-contracts", "readonly-method-collection", "future-name-changes", "future-unnamed", "runtime-object-serializer", "converter-serializer-services", "descriptor-no-serializer", "protected-root-mixed", "alternate-schema-stages"];
if (args.Length > 0 && args[0] == "--list") { foreach (var name in cases) Console.WriteLine(name); return; }
var output = new List<object>();
foreach (var name in cases)
{
    Events.Log.Clear();
    var settings = new XamlObjectReaderSettings();
    object root = name switch
    {
        "alternate-schema-stages" => new StageHost(),
        "readonly-fixed-contracts" => new FixedContracts(),
        "readonly-method-collection" => new MethodCollectionHost(),
        "future-name-changes" => FutureChanges(),
        "future-unnamed" => FutureUnnamed(),
        "runtime-object-serializer" => new ObjectHost { Child = new RuntimeSerialized() },
        "converter-serializer-services" => new ServiceValue(),
        "descriptor-no-serializer" => new DescriptorValue(),
        "protected-root-mixed" => new MixedProtected(),
        "synthetic-members" => new SyntheticHost(),
        "content-peer-scalars" => new ContentPeers(),
        "readonly-null-list" => new NullReadOnly(),
        "readonly-scalar" => new ScalarReadOnly(),
        "readonly-dictionary" => new DictionaryReadOnly(),
        "property-markup-conversion" => new PropertyMarkupHost(),
        "dictionary-alias-equal" => new Dictionary<string, KeyedItem> { ["key"] = new() { Key = "key" } },
        "dictionary-alias-unequal" => new Dictionary<string, KeyedItem> { ["key"] = new() { Key = "other" } },
        "dictionary-alias-null" => new Dictionary<string, KeyedItem> { ["key"] = new() { Key = null } },
        "future-name-null" => Future(null), "future-name-empty" => Future(""), "future-name-known" => Future("known"),
        "markup-null-argument" => new ArgumentExtension(null), "markup-object-argument" => new ArgumentExtension(new Poco()),
        "markup-mixed-arguments" => new MixedExtension(null, new Poco()),
        "local-access-denied" or "local-access-allowed" => new LocalAccess(),
        "protected-internal-default" or "protected-internal-local" or "protected-internal-root" => new FamilyAccess(),
        "private-protected-root" => new PrivateFamilyAccess(),
        "serializer-can-throw" => new CanThrowValue(), "serializer-convert-throw" => new ConvertThrowValue(),
        "constructor-type-mismatch" => new MismatchedArgument(4),
        "dictionary-null-value" => new Dictionary<string, object?> { ["key"] = null },
        "dictionary-markup-key" => new Dictionary<MarkupKey, string> { [new()] = "value" },
        _ => new ObjectHost { Child = new MarkupValue() },
    };
    if (name is "local-access-allowed" or "protected-internal-local") settings.LocalAssembly = typeof(Events).Assembly;
    if (name is "protected-internal-root" or "private-protected-root" or "protected-root-mixed") settings.AllowProtectedMembersOnRoot = true;
    var rows = new List<object>();
    var identities = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
    object? Describe(object? value)
    {
        if (value is null) return null;
        if (value is string or int or bool) return new { type = value.GetType().FullName, scalar = value };
        if (!identities.TryGetValue(value, out var identity)) identities.Add(value, identity = identities.Count + 1);
        return new { type = value.GetType().FullName, identity, root = ReferenceEquals(root, value) };
    }
    try
    {
        using var reader = new XamlObjectReader(root, name == "synthetic-members" ? new SyntheticSchema() : name == "alternate-schema-stages" ? new StageSchema() : name == "protected-root-mixed" ? new ProtectedSchema() : new XamlSchemaContext(), settings);
        rows.Add(new { phase = "constructor", events = Events.Log.ToArray() });
        var completed = false;
        for (var i = 0; i < 256; i++)
        {
            var read = reader.Read();
            rows.Add(new { read, node = reader.NodeType.ToString(), eof = reader.IsEof, type = reader.Type is { } t ? new { t.Name, t.PreferredXamlNamespace, clr = t.UnderlyingType?.FullName } : null, member = reader.Member is { } m ? new { m.Name, m.IsDirective, m.IsAttachable, declaring = m.DeclaringType?.Name } : null, ns = reader.Namespace?.Namespace, prefix = reader.Namespace?.Prefix, value = Describe(reader.Value), instance = Describe(reader.Instance), events = Events.Log.ToArray() });
            if (!read) { completed = true; break; }
        }
        if (!completed) throw new InvalidOperationException("Reader exceeded 256 nodes.");
    }
    catch (Exception error) { rows.Add(new { error = Diagnostic(error), events = Events.Log.ToArray() }); }
    output.Add(new { name, rows, events = Events.Log.ToArray() });
}
Console.WriteLine(JsonSerializer.Serialize(new { runtime = Runtime(), cases = output }, new JsonSerializerOptions { WriteIndented = true }));
static object Diagnostic(Exception e) => new { type = e.GetType().FullName, e.Message, param = (e as ArgumentException)?.ParamName, e.HResult, inner = e.InnerException is null ? null : Diagnostic(e.InnerException), raw = e.ToString() };
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static object Runtime() => new { readyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"), processors = Environment.GetEnvironmentVariable("DOTNET_PROCESSOR_COUNT"), assemblies = new[] { typeof(XamlObjectReader).Assembly, typeof(MarkupExtension).Assembly, Assembly.Load("WindowsBase") }.Distinct().Select(a => new { a.FullName, a.Location, sha256 = Hash(a.Location), mvid = a.ManifestModule.ModuleVersionId }).ToArray() };
static ChangingHost FutureChanges() { var child = new ChangingNamed(); return new() { A = new ChangingRequest { Target = child }, B = child, C = child }; }
static UnnamedHost FutureUnnamed() { var child = new Poco(); return new() { A = new NameRequest { Target = child }, B = child, C = child }; }
static FutureHost Future(string? name) { var child = new Named { Name = name }; return new() { A = new NameRequest { Target = child }, B = child, C = child }; }
public static class Events { public static List<string> Log { get; } = []; }
public class Poco { public string Text { get; set; } = "poco"; }
public class FutureHost { public NameRequest A { get; set; } = null!; public Named B { get; set; } = null!; public Named C { get; set; } = null!; }
[RuntimeNameProperty(nameof(Name))] public class Named { private string? _name; public string? Name { get { Events.Log.Add("Name.get"); return _name; } set => _name = value; } public string Text { get; set; } = "child"; }
[TypeConverter(typeof(NameRequestConverter))] public class NameRequest { public object Target { get; set; } = null!; }
public class NameRequestConverter : TypeConverter
{
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string);
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);
    public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        var provider = (IXamlNameProvider)context!.GetService(typeof(IXamlNameProvider))!;
        var target = ((NameRequest)value!).Target;
        Events.Log.Add("first:" + provider.GetName(target));
        Events.Log.Add("second:" + provider.GetName(target));
        return "request";
    }
}
public class ArgumentExtension(object? value) : MarkupExtension { [ConstructorArgument("value")] public object? Value { get; } = value; public override object ProvideValue(IServiceProvider serviceProvider) => throw new NotSupportedException(); }
public class MixedExtension(object? first, object second) : MarkupExtension { [ConstructorArgument("first")] public object? First { get; } = first; [ConstructorArgument("second")] public object Second { get; } = second; public override object ProvideValue(IServiceProvider serviceProvider) => throw new NotSupportedException(); }
public class LocalAccess { public string Read { internal get; set; } = "read"; public string Write { get; internal set; } = "write"; }
public class FamilyAccess { protected internal string Text { get; set; } = "family"; public string Visible { get; set; } = "visible"; }
public class PrivateFamilyAccess { private protected string Text { get; set; } = "private-family"; public string Visible { get; set; } = "visible"; }
[TypeConverter(typeof(ReversibleConverter)), ValueSerializer(typeof(CanThrowSerializer))] public class CanThrowValue { }
[TypeConverter(typeof(ReversibleConverter)), ValueSerializer(typeof(ConvertThrowSerializer))] public class ConvertThrowValue { }
public class ReversibleConverter : TypeConverter { public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string); public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string); public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => "fallback"; }
public class CanThrowSerializer : ValueSerializer { public override bool CanConvertToString(object? value, IValueSerializerContext? context) { Events.Log.Add("serializer.can"); throw new InvalidOperationException("serializer can sentinel"); } }
public class ConvertThrowSerializer : ValueSerializer { public override bool CanConvertToString(object? value, IValueSerializerContext? context) { Events.Log.Add("serializer.can"); return true; } public override string ConvertToString(object? value, IValueSerializerContext? context) { Events.Log.Add("serializer.convert"); throw new InvalidOperationException("serializer convert sentinel"); } }
public class MismatchedArgument(int value) { [ConstructorArgument("value")] public string Value { get; } = value.ToString(CultureInfo.InvariantCulture); }
[TypeConverter(typeof(MarkupConverter))] public class MarkupKey { }
[TypeConverter(typeof(MarkupConverter))] public class MarkupValue { }
public class MarkupConverter : TypeConverter { public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(MarkupExtension); public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) { Events.Log.Add("markup.convert:" + value!.GetType().Name); return new NullExtension(); } }
public class ObjectHost { public object? Child { get; set; } }

[ContentProperty(nameof(Content))] public class ContentPeers { public string Alpha { get; set; } = "alpha"; public string Content { get; set; } = "content"; public string Zeta { get; set; } = "zeta"; }
public class NullReadOnly { [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public List<string>? Items => null; }
public class ScalarReadOnly { [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public Poco Child { get; } = new(); }
public class DictionaryReadOnly { [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public Dictionary<string, string> Items { get; } = new() { ["key"] = "value" }; }
public class PropertyMarkupHost { [TypeConverter(typeof(MarkupConverter))] public object Child { get; set; } = new Poco(); }
[DictionaryKeyProperty(nameof(Key))] public class KeyedItem { public string? Key { get; set; } public string Text { get; set; } = "item"; }
public class SyntheticHost { public string Ordinary { get; set; } = "ordinary"; }
public class SyntheticSchema : XamlSchemaContext
{
    public override XamlType GetXamlType(Type type) => type == typeof(SyntheticHost) ? new SyntheticType(this) : base.GetXamlType(type);
}
public class SyntheticType(XamlSchemaContext schema) : XamlType(typeof(SyntheticHost), schema)
{
    protected override IEnumerable<XamlMember> LookupAllMembers() => new XamlMember[] { new SyntheticMember("First", this), base.LookupAllMembers().Single(), new SyntheticMember("Last", this) };
}
public class SyntheticMember(string name, XamlType declaring) : XamlMember(name, declaring, false)
{
    protected override XamlType LookupType() => DeclaringType.SchemaContext.GetXamlType(typeof(string));
    protected override bool LookupIsUnknown() => false;
    protected override bool LookupIsReadOnly() => false;
    protected override bool LookupIsReadPublic() => true;
    protected override bool LookupIsWritePublic() => true;
    protected override System.Xaml.Schema.XamlMemberInvoker LookupInvoker() => new SyntheticInvoker(this);
}
public class SyntheticInvoker : System.Xaml.Schema.XamlMemberInvoker
{
    private readonly XamlMember member;
    public SyntheticInvoker(XamlMember member) : base(member) { this.member = member; }
    public override object GetValue(object instance) { Events.Log.Add("synthetic.get:" + member.Name); return member.Name.ToLowerInvariant(); }
    public override void SetValue(object instance, object value) => throw new NotSupportedException();
}

public class FixedContracts
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public IList FixedList { get; } = new string[] { "fixed" };
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public IList ReadOnlyList { get; } = ArrayList.ReadOnly(new ArrayList { "readonly" });
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public IDictionary FixedDictionary { get; } = new FixedDictionary();
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public IDictionary ReadOnlyDictionary { get; } = new FixedDictionary(true);
}
public class FixedDictionary(bool readOnly = false) : IDictionary
{
    private readonly Hashtable entries = new() { ["key"] = "value" };
    public bool IsReadOnly { get { Events.Log.Add("dict.readonly:" + readOnly); return readOnly; } }
    public bool IsFixedSize { get { Events.Log.Add("dict.fixed"); return true; } }
    public object? this[object key] { get => entries[key]; set => throw new NotSupportedException(); }
    public ICollection Keys => entries.Keys; public ICollection Values => entries.Values; public int Count => entries.Count;
    public bool IsSynchronized => false; public object SyncRoot => this;
    public void Add(object key, object? value) => throw new NotSupportedException(); public void Clear() => throw new NotSupportedException();
    public bool Contains(object key) => entries.Contains(key); public void Remove(object key) => throw new NotSupportedException();
    public IDictionaryEnumerator GetEnumerator() { Events.Log.Add("dict.enumerate"); return entries.GetEnumerator(); }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); public void CopyTo(Array array, int index) => entries.CopyTo(array, index);
}
public class MethodCollectionHost { [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public MethodCollection Items { get; } = new(); }
public class MethodCollection
{
    public void Add(string value) => throw new NotSupportedException();
    public IEnumerator GetEnumerator() { Events.Log.Add("method.enumerate"); return new[] { "method-item" }.GetEnumerator(); }
}
public class ChangingHost { public ChangingRequest A { get; set; } = null!; public ChangingNamed B { get; set; } = null!; public ChangingNamed C { get; set; } = null!; }
[RuntimeNameProperty(nameof(Name))] public class ChangingNamed { public string? Name { get; set; } public string Text { get; set; } = "changed"; }
[TypeConverter(typeof(ChangingRequestConverter))] public class ChangingRequest { public ChangingNamed Target { get; set; } = null!; }
public class ChangingRequestConverter : ReversibleConverter
{
    public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        var provider = (IXamlNameProvider)context!.GetService(typeof(IXamlNameProvider))!;
        var target = ((ChangingRequest)value!).Target;
        Events.Log.Add("allocated:" + provider.GetName(target)); target.Name = "changed-name";
        Events.Log.Add("known:" + provider.GetName(target)); return "changed-request";
    }
}
public class UnnamedHost { public NameRequest A { get; set; } = null!; public Poco B { get; set; } = null!; public Poco C { get; set; } = null!; }
[TypeConverter(typeof(ReversibleConverter)), ValueSerializer(typeof(RuntimeSerializer))] public class RuntimeSerialized { }
public class RuntimeSerializer : ValueSerializer
{
    public override bool CanConvertToString(object? value, IValueSerializerContext? context) { Events.Log.Add("runtime.can:" + value?.GetType().Name); return true; }
    public override string ConvertToString(object? value, IValueSerializerContext? context) { Events.Log.Add("runtime.convert"); return "runtime-serialized"; }
}
[TypeConverter(typeof(ServiceConverter))] public class ServiceValue { }
public class ServiceConverter : ReversibleConverter
{
    public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        var serializerContext = (IValueSerializerContext)context!.GetService(typeof(IValueSerializerContext))!;
        foreach (var type in new[] { typeof(int), typeof(RuntimeSerialized) })
        {
            var serializer = serializerContext.GetValueSerializerFor(type);
            Events.Log.Add("service.serializer:" + type.Name + ":" + serializer?.GetType().Name);
            if (serializer is not null) Events.Log.Add("service.can:" + serializer.CanConvertToString(type == typeof(int) ? 7 : new RuntimeSerialized(), serializerContext));
        }
        return "services";
    }
}
[TypeConverter(typeof(DescriptorConverter))] public class DescriptorValue { public object? Unserialized { get; set; } public int ReadOnly => 9; }
public class DescriptorConverter : ReversibleConverter
{
    public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        var serializerContext = (IValueSerializerContext)context!.GetService(typeof(IValueSerializerContext))!;
        foreach (PropertyDescriptor property in TypeDescriptor.GetProperties(typeof(DescriptorValue)))
        {
            var serializer = serializerContext.GetValueSerializerFor(property);
            Events.Log.Add("descriptor:" + property.Name + ":readonly=" + property.IsReadOnly + ":serializer=" + serializer?.GetType().Name);
        }
        return "descriptors";
    }
}
public class MixedProtected
{
    protected string WriteOnly { set { Events.Log.Add("writeonly.set"); } }
    private string Private { get; set; } = "private";
    private protected string PrivateProtected { get; set; } = "private-protected";
    protected string Protected { get; set; } = "protected";
    public string Visible { get; set; } = "visible";
}

public class ProtectedSchema : XamlSchemaContext
{
    public override XamlType GetXamlType(Type type) => type == typeof(MixedProtected) ? new ProtectedType(this) : base.GetXamlType(type);
}
public class ProtectedType(XamlSchemaContext schema) : XamlType(typeof(MixedProtected), schema)
{
    protected override IEnumerable<XamlMember> LookupAllMembers() => base.LookupAllMembers().Concat(new[] { new XamlMember(typeof(MixedProtected).GetProperty("PrivateProtected", BindingFlags.Instance | BindingFlags.NonPublic)!, SchemaContext) });
}
public class StageHost { public string Ordinary { get; set; } = "stage-value"; }
public class StageSchema : XamlSchemaContext
{
    private int count;
    public override XamlType GetXamlType(Type type)
    {
        if (type != typeof(StageHost)) return base.GetXamlType(type);
        var id = ++count; Events.Log.Add("stage.get:" + id); return new StageType(this, id);
    }
}
public class StageType(XamlSchemaContext schema, int id) : XamlType(typeof(StageHost), schema)
{
    public override IList<string> GetXamlNamespaces() => new[] { "urn:stage:" + id };
    protected override IEnumerable<XamlMember> LookupAllMembers()
    {
        Events.Log.Add("stage.members:" + id);
        return new[] { new SyntheticMember("FromStage" + id, this) };
    }
}
