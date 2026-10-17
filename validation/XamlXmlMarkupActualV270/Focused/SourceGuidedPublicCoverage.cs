using System.Text;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;
using System.Xml.Linq;

namespace SourceGuidedXmlCoverage;

// These supplemental invariants are guided by the writer's public transition and
// metadata contracts. They are intentionally separate from the 359 frozen rows;
// no expected value is learned from a candidate run or added to a golden file.
internal static class SourceGuidedPublicCoverage
{
    internal static void Run(string output)
    {
        var completed = new List<string>();
        var schema = new XamlSchemaContext();

        // A schema descriptor can identify a markup extension without a CLR type.
        // Its positional text therefore has no constructor property to target.
        var schemaOnly = new SchemaOnlyExtensionType(schema);
        XElement schemaOnlyXml = Write(schema, writer => WritePositional(writer, schemaOnly, "schema-only"));
        Require(schemaOnlyXml.Name == XName.Get("SchemaOnly", SchemaOnlyExtensionType.Namespace) &&
            schemaOnlyXml.Value == "schema-only" && !schemaOnlyXml.HasElements,
            "A schema-only extension must preserve positional text as initialization.");
        completed.Add("schema-only-extension-positional-initialization");

        // A real one-argument constructor with an unannotated property must also
        // preserve the positional value as initialization after metadata search.
        XamlType unmapped = schema.GetXamlType(typeof(UnmappedExtension));
        XElement unmappedXml = Write(schema, writer => WritePositional(writer, unmapped, "unmapped"));
        Require(unmappedXml.Name.LocalName == "Unmapped" && unmappedXml.Value == "unmapped" &&
            !unmappedXml.HasElements && unmappedXml.Attributes().All(attribute => attribute.IsNamespaceDeclaration),
            "An unannotated constructor must preserve positional text without inventing a property.");
        completed.Add("unannotated-constructor-positional-initialization");

        XamlType owner = schema.GetXamlType(typeof(Owner));
        XamlMember valueMember = owner.GetMember(nameof(Owner.Value));

        // Initialization is text content, so ending that member commits a
        // speculative nested extension through the public WriteEndMember call.
        XElement initializationXml = Write(schema, writer =>
        {
            writer.WriteStartObject(owner);
            writer.WriteStartMember(valueMember);
            writer.WriteStartObject(unmapped);
            writer.WriteStartMember(XamlLanguage.Initialization);
            writer.WriteValue("nested-text");
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            writer.WriteEndObject();
        });
        XElement wrapper = initializationXml.Elements().Single();
        XElement extension = wrapper.Elements().Single();
        Require(wrapper.Name.LocalName == "Owner.Value" && extension.Name.LocalName == "Unmapped" &&
            extension.Value == "nested-text" && initializationXml.Attribute(nameof(Owner.Value)) is null,
            "Initialization must commit the buffered extension as an object with literal content.");
        completed.Add("nested-initialization-commits-at-end-member");

        // A default namespace binding is a valid binding for an attachable
        // argument's declaring type in the buffered markup expression.
        var attached = new XamlMember("Attached", owner, true);
        XElement attachedXml = Write(schema, writer =>
        {
            writer.WriteStartObject(owner);
            writer.WriteStartMember(valueMember);
            writer.WriteStartObject(unmapped);
            writer.WriteStartMember(attached);
            writer.WriteValue("attached-value");
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            writer.WriteEndObject();
        });
        Require(attachedXml.Attribute(nameof(Owner.Value))?.Value == "{Unmapped Owner.Attached=attached-value}" &&
            !attachedXml.HasElements,
            "An attachable argument in the default namespace must retain its owner-qualified name.");
        completed.Add("buffered-attachable-argument-default-namespace");

        Guard.Save(output, new
        {
            sourceGuidedSupplement = true,
            frozenComparisonRows = 359,
            countedAsFrozenRows = false,
            publicWriterCallsOnly = true,
            cases = completed,
            pass = true,
        });
    }

    private static XElement Write(XamlSchemaContext schema, Action<XamlXmlWriter> action)
    {
        var text = new StringBuilder();
        using (XmlWriter xml = XmlWriter.Create(text, new XmlWriterSettings { OmitXmlDeclaration = true }))
        {
            using var writer = new XamlXmlWriter(xml, schema);
            action(writer);
            writer.Flush();
        }

        return XElement.Parse(text.ToString());
    }

    private static void WritePositional(XamlXmlWriter writer, XamlType type, string value)
    {
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.PositionalParameters);
        writer.WriteValue(value);
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    private static void Require(bool condition, string message) => Guard.Require(condition, "Source-guided public XML supplement: " + message);
}

internal sealed class SchemaOnlyExtensionType(XamlSchemaContext schema) : XamlType("SchemaOnlyExtension", null!, schema)
{
    internal const string Namespace = "urn:source-guided:xml-markup";

    public override IList<string> GetXamlNamespaces() => new[] { Namespace };

    protected override bool LookupIsUnknown() => false;

    protected override bool LookupIsMarkupExtension() => true;
}

public sealed class Owner
{
    public object? Value { get; set; }
}

public sealed class UnmappedExtension(string value) : MarkupExtension
{
    public string Value { get; set; } = value;

    public override object ProvideValue(IServiceProvider serviceProvider) => Value;
}
