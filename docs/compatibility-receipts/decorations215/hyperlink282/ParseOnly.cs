using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using System.Xaml.Schema;

const string Xmlns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
const string Documents = "System.Windows.Documents.";
// This is the first framework operation. There are no concrete document constructors,
// document typeof references, content getters, or static document dependency properties.
Check("root-run", "<Hyperlink><Run>root</Run></Hyperlink>",
    ["0:Hyperlink", "1:Run|root", "2:String|root"]);
Check("nested-siblings", "<FlowDocument><Paragraph><Span><Hyperlink><Run>first</Run></Hyperlink><Run>middle</Run><Hyperlink><Run>last</Run></Hyperlink></Span></Paragraph></FlowDocument>",
    ["0:FlowDocument", "1:Paragraph", "2:Span", "3:Hyperlink", "4:Run|first", "5:String|first", "3:Run|middle", "4:String|middle", "3:Hyperlink", "4:Run|last", "5:String|last"]);
Check("explicit-inlines", "<Hyperlink><Hyperlink.Inlines><Run>explicit</Run></Hyperlink.Inlines></Hyperlink>",
    ["0:Hyperlink", "1:Run|explicit", "2:String|explicit"]);
Console.WriteLine("PASS parse-only: 3 public XAML graphs and 4 Hyperlink schema getters.");

static void Check(string name, string markup, string[] expected)
{
    int position = markup.IndexOf('>');
    var parsed = XamlReader.Parse(markup.Insert(position, " xmlns=\"" + Xmlns + "\""));
    var root = parsed as DependencyObject ?? throw new InvalidOperationException("Root is not a DependencyObject.");
    List<string> graph = [];
    List<DependencyObject> links = [];
    Visit(root, 0, graph, links);
    Require(graph.SequenceEqual(expected), name + " graph mismatch: " + string.Join(" > ", graph));
    Console.WriteLine("GRAPH " + name + ": " + string.Join(" > ", graph));

    // Resolve by XAML name only after parsing. The member invoker must retain a real,
    // publicly readable, read-only collection getter after trimming.
    var type = XamlReader.GetWpfSchemaContext().GetXamlType(new XamlTypeName(Xmlns, "Hyperlink"))
        ?? throw new InvalidOperationException("No Hyperlink schema.");
    Require(!type.IsUnknown && type.UnderlyingType.FullName == Documents + "Hyperlink", "Wrong schema identity.");
    var member = type.GetMember("Inlines") ?? throw new InvalidOperationException("No Inlines member.");
    Require(!member.IsUnknown && member.IsReadOnly && member.IsReadPublic && !member.IsWritePublic && !member.IsWriteOnly, "Wrong read-only getter flags.");
    // Untrimmed reflection exposes the inherited Span owner; the trimmed known-member
    // path uses the Hyperlink owner, as WPF's generated known-member table does.
    Require(member.DeclaringType.UnderlyingType.FullName is Documents + "Hyperlink" or Documents + "Span", "Wrong schema declaring owner.");
    Require(type.ContentProperty?.Name == "Inlines", "Wrong content property.");
    Require(member.Type.IsCollection && member.Type.UnderlyingType.FullName == Documents + "InlineCollection", "Wrong collection type.");
    Require(member.SerializationVisibility == DesignerSerializationVisibility.Content, "Wrong serialization visibility.");
    foreach (var link in links)
    {
        var collection = member.Invoker.GetValue(link);
        Require(collection is IEnumerable && collection.GetType().FullName == Documents + "InlineCollection", "Getter returned wrong collection.");
        Require(ReferenceEquals(collection, member.Invoker.GetValue(link)), "Unstable getter identity.");
        Require(ReferenceEquals(collection, type.ContentProperty?.Invoker.GetValue(link)), "Content getter differs.");
        var children = ((IEnumerable)collection).Cast<object>().ToArray();
        var logical = LogicalTreeHelper.GetChildren(link).Cast<object>().ToArray();
        Require(children.Length == 1 && children.SequenceEqual(logical), "Getter does not return parsed logical child.");
    }
    Console.WriteLine("PASS " + name + ": Hyperlink getters=" + links.Count + "; declaring=" + member.DeclaringType.UnderlyingType.FullName + "; readonly=" + member.IsReadOnly + "; serialization=" + member.SerializationVisibility);
}

static void Visit(DependencyObject node, int depth, List<string> graph, List<DependencyObject> links)
{
    Require(depth < 16 && graph.Count < 40, "Unexpected graph depth/cycle.");
    var fullName = node.GetType().FullName ?? throw new InvalidOperationException("Missing type name.");
    Require(fullName.StartsWith(Documents, StringComparison.Ordinal), "Unexpected logical type " + fullName);
    var name = fullName[Documents.Length..];
    if (name == "Hyperlink") links.Add(node);
    if (name == "Run")
    {
        DependencyProperty? textProperty = null;
        var values = node.GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            var property = values.Current.Property;
            if (property.Name == "Text" && property.OwnerType.FullName == Documents + "Run")
            {
                Require(textProperty is null, "Duplicate local Text property.");
                textProperty = property;
            }
        }
        if (textProperty is null) throw new InvalidOperationException("Parsed Run lacks local Text property.");
        var text = node.GetValue(textProperty) as string ?? throw new InvalidOperationException("Text is not string.");
        name += "|" + text;
    }
    graph.Add(depth + ":" + name);
    foreach (var child in LogicalTreeHelper.GetChildren(node))
    {
        if (child is DependencyObject dependencyChild) Visit(dependencyChild, depth + 1, graph, links);
        else if (child is string text) graph.Add((depth + 1) + ":String|" + text);
        else throw new InvalidOperationException("Unexpected logical child.");
    }
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
