using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

// Independent SOURCE-GUIDED public API assertions, excluded from the genuine
// 200-case corpus and its frozen differential result.
internal static class WriterCoverageSupplement
{
    internal static void Run()
    {
        UnknownAndSchemaOnlyTypes();
        OpaqueDictionaryKeys();
        StringBaseDirective();
        CollectionFailure();
        ConverterFixups(false);
        ConverterFixups(true);
        Console.WriteLine("writer: independent SOURCE-GUIDED schema/directive/name coverage supplements passed; excluded from genuine 200-case counts");
    }

    private static void Require(bool condition, string message) =>
        Guard.Require(condition, "SOURCE-GUIDED writer coverage: " + message);

    private static T Failure<T>(XamlObjectWriter writer, Action action) where T : Exception
    {
        try { action(); }
        catch (T error)
        {
            // A failed completion may retain an open frame. Clear before Dispose
            // so disposal cannot retry the operation whose failure was asserted.
            writer.Clear();
            return error;
        }
        throw new InvalidOperationException("SOURCE-GUIDED expected " + typeof(T).Name);
    }

    private static void Set(XamlObjectWriter writer, XamlMember member, object? value)
    {
        writer.WriteStartMember(member);
        writer.WriteValue(value!);
        writer.WriteEndMember();
    }

    private static void UnknownAndSchemaOnlyTypes()
    {
        var schema = new XamlSchemaContext();
        using (var writer = new XamlObjectWriter(schema))
        {
            var unknown = new XamlType("urn:source-guided", "MissingType", null!, schema);
            var error = Failure<XamlObjectWriterException>(writer, () => writer.WriteStartObject(unknown));
            Require(error.Message.Contains("Cannot create unknown type", StringComparison.Ordinal), "unknown object rejected at StartObject");
            writer.WriteStartObject(schema.GetXamlType(typeof(object)));
            writer.WriteEndObject();
            Require(writer.Result?.GetType() == typeof(object), "writer can start a known graph after unknown type rejection");
        }

        // Public schema subclasses can describe a known, non-CLR type. IsUnknown
        // therefore does not imply that UnderlyingType is non-null.
        var schemaOnly = new CoverageSchemaOnlyType(schema);
        Require(!schemaOnly.IsUnknown && schemaOnly.UnderlyingType is null, "known schema-only descriptor has no CLR type");
        using (var writer = new XamlObjectWriter(schema, new() { RootObjectInstance = new object() }))
        {
            writer.WriteStartObject(schemaOnly);
            var error = Failure<XamlParseException>(writer, writer.WriteEndObject);
            Require(error.Message.Contains("Cannot assign root instance", StringComparison.Ordinal), "CLR root is incompatible with schema-only type");
        }
    }

    private static void OpaqueDictionaryKeys()
    {
        var schema = new XamlSchemaContext();
        var type = new CoverageDictionaryType(schema);
        Require(type.IsDictionary && type.KeyType.UnderlyingType is null, "dictionary has schema-only key metadata");
        using var writer = new XamlObjectWriter(schema);
        object key = new();
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteStartObject(schema.GetXamlType(typeof(object)));
        Set(writer, XamlLanguage.Key, key);
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var dictionary = (Dictionary<object, object>)writer.Result;
        Require(dictionary.Count == 1 && ReferenceEquals(dictionary.Keys.Single(), key), "opaque key retains identity without CLR conversion");
        Require(dictionary[key].GetType() == typeof(object), "dictionary value attached with opaque key");
    }

    private static void StringBaseDirective()
    {
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(CoverageSupplementNode));
        // Directive identity is its name and ordered namespace sequence. A schema
        // may declare equivalent xml:base metadata whose scalar type is string.
        var directive = new XamlDirective(XamlLanguage.Base.GetXamlNamespaces(), XamlLanguage.Base.Name,
            schema.GetXamlType(typeof(string)), null!, AllowedMemberLocations.Any);
        Require(directive == XamlLanguage.Base, "string-valued base directive has canonical identity");
        using var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(type);
        Set(writer, directive, "views/relative.xaml");
        writer.WriteStartMember(type.GetMember(nameof(CoverageSupplementNode.Value)));
        writer.WriteStartObject(schema.GetXamlType(typeof(CoverageUriExtension)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var uri = ((CoverageSupplementNode)writer.Result).Value as Uri;
        Require(uri is { IsAbsoluteUri: false } && uri.OriginalString == "views/relative.xaml", "string base directive supplies a relative URI to extension services");
    }

    private static void CollectionFailure()
    {
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(schema.GetXamlType(typeof(CoverageRejectingCollection)));
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteStartObject(schema.GetXamlType(typeof(object)));
        var error = Failure<XamlObjectWriterException>(writer, writer.WriteEndObject);
        Require(error.Message.Contains("Add value to collection", StringComparison.Ordinal), "collection failure identifies destination kind");
        Require(error.InnerException is InvalidOperationException { Message: "collection insertion sentinel" }, "collection failure preserves original cause");
    }

    private static void ConverterFixups(bool direct)
    {
        var schema = new XamlSchemaContext();
        var type = schema.GetXamlType(typeof(CoverageSupplementNode));
        var root = new CoverageSupplementNode();
        object? initial = root.Value;
        using var writer = new XamlObjectWriter(schema, new() { RootObjectInstance = root });
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(CoverageSupplementNode.Value)));
        writer.WriteStartObject(schema.GetXamlType(typeof(CoverageDeferredValue)));
        Set(writer, XamlLanguage.Initialization, (direct ? "direct:" : "deferred:") + "first,second");
        writer.WriteEndObject();
        writer.WriteEndMember();
        Require(ReferenceEquals(root.Value, initial) && root.ValueAssignments == 0, "converter token defers assignment while names are absent");

        void Named(string property, string name)
        {
            writer.WriteStartMember(type.GetMember(property));
            writer.WriteStartObject(type);
            Set(writer, XamlLanguage.Name, name);
            writer.WriteEndObject();
            writer.WriteEndMember();
        }

        Named(nameof(CoverageSupplementNode.First), "first");
        Require(ReferenceEquals(root.Value, initial) && root.ValueAssignments == 0, "partial name registration keeps fixup pending");
        Named(nameof(CoverageSupplementNode.Second), "second");
        Require(root.ValueAssignments == 1, "completed converter fixup assigns exactly once");
        // Direct tokens supply the first named object. A non-direct token from a
        // converter has no MarkupExtension reevaluation source and supplies null.
        Require(direct ? ReferenceEquals(root.Value, root.First) : root.Value is null, "converter fixup honors direct mode and absence of extension");
        writer.WriteEndObject();
        Require(ReferenceEquals(writer.Result, root) && root.ValueAssignments == 1, "root completion does not repeat resolved fixup");
    }
}

internal sealed class CoverageSchemaOnlyType(XamlSchemaContext schema)
    : XamlType("SchemaOnly", null!, schema)
{
    protected override bool LookupIsUnknown() => false;
}

internal sealed class CoverageDictionaryType(XamlSchemaContext schema)
    : XamlType(typeof(Dictionary<object, object>), schema)
{
    protected override XamlType LookupKeyType() =>
        new("urn:source-guided", "OpaqueKey", null!, SchemaContext);
}

public sealed class CoverageSupplementNode
{
    private object? _value = new();
    public object? Value { get => _value; set { _value = value; ValueAssignments++; } }
    public int ValueAssignments { get; private set; }
    public object? First { get; set; }
    public object? Second { get; set; }
}

public sealed class CoverageUriExtension : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        ((IUriContext)serviceProvider.GetService(typeof(IUriContext))!).BaseUri;
}

public sealed class CoverageRejectingCollection : Collection<object>
{
    protected override void InsertItem(int index, object item) =>
        throw new InvalidOperationException("collection insertion sentinel");
}

[TypeConverter(typeof(CoverageFixupConverter))]
public sealed class CoverageDeferredValue { }

public sealed class CoverageFixupConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);
    public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        var parts = ((string)value).Split(':', 2);
        var resolver = (IXamlNameResolver)context!.GetService(typeof(IXamlNameResolver))!;
        return resolver.GetFixupToken(parts[1].Split(','), parts[0] == "direct");
    }
}
