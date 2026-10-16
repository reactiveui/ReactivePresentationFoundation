using System.Reflection;
using System.Text.Json;
using System.Windows.Markup;
using System.Xml;

var observations = new SortedDictionary<string, object?>(StringComparer.Ordinal);
var type = typeof(XData);
observations["metadata"] = new
{
    type.IsSealed,
    attributes = type.GetCustomAttributesData().Select(a => a.ToString()).ToArray(),
    properties = type.GetProperties().Select(p => new { p.Name, type = p.PropertyType.FullName, attributes = p.GetCustomAttributesData().Select(a => a.ToString()).ToArray() }).ToArray(),
};
void Run(string name, Func<object?> action)
{
    try { observations[name] = action(); }
    catch (Exception error) { observations[name] = new { error = error.GetType().FullName, error.Message, parameter = (error as ArgumentException)?.ParamName }; }
}

Run("default.text", () => new XData().Text);
Run("default.reader", () => new XData().XmlReader);
Run("reader.invalidSetter", () => { var data = new XData { Text = "<a/>" }; data.XmlReader = new object(); return data.Text; });
Run("reader.invalidGetter", () => { var data = new XData { Text = "<a/>" }; var value = new object(); data.XmlReader = value; return ReferenceEquals(value, data.XmlReader); });
Run("reader.settings", () =>
{
    var data = new XData { Text = "<a/>" };
    var reader = (XmlReader)data.XmlReader;
    var settings = reader.Settings!;
    return new { settings.CloseInput, settings.ConformanceLevel, settings.DtdProcessing, settings.IgnoreComments, settings.IgnoreWhitespace, settings.IgnoreProcessingInstructions, settings.CheckCharacters, settings.Async };
});
Run("reader.closedGenerated", () => { var data = new XData { Text = "<a/>" }; var reader = (XmlReader)data.XmlReader; reader.Close(); return new { same = ReferenceEquals(reader, data.XmlReader), data.Text, state = State(reader) }; });
Run("text.sameAssignment", () => { var data = new XData { Text = "<a/>" }; var reader = (XmlReader)data.XmlReader; data.Text = data.Text; return new { same = ReferenceEquals(reader, data.XmlReader), original = State(reader), data.Text }; });
Run("text.identity", () => { var text = new string("<a/>".ToCharArray()); return ReferenceEquals(text, new XData { Text = text }.Text); });
Run("reader.sameAssignment", () => { var data = new XData { Text = "<a/>" }; var reader = (XmlReader)data.XmlReader; data.XmlReader = reader; return new { same = ReferenceEquals(reader, data.XmlReader), data.Text, state = State(reader) }; });
foreach (var text in new string?[] { null, "", "plain", "<a/>", "<a>one</a><b/>", "<a>", "<!-- c --><a/>" })
{
    Run("text.assignment:" + (text ?? "NULL"), () =>
    {
        var data = new XData { Text = text };
        var reader = data.XmlReader as XmlReader;
        return new { data.Text, readerType = reader?.GetType().FullName, same = ReferenceEquals(reader, data.XmlReader), state = reader?.ReadState.ToString(), nodes = Nodes(reader) };
    });
}
foreach (var start in new[] { 0, 1, 2, 3, 4, 5 })
{
    Run("reader.position:" + start, () =>
    {
        using var reader = XmlReader.Create(new StringReader("<root><a>one</a><b/></root>"));
        for (var i = 0; i < start; i++) { reader.Read(); }
        var before = State(reader);
        var data = new XData { XmlReader = reader };
        var afterSet = State(reader);
        var text = data.Text;
        var afterText = State(reader);
        var again = data.Text;
        return new { before, afterSet, text, afterText, again, afterAgain = State(reader), same = ReferenceEquals(reader, data.XmlReader) };
    });
}
Run("reader.invalidObject", () => { var data = new XData { XmlReader = new object() }; return new { data.Text, data.XmlReader }; });
Run("reader.null", () => { var data = new XData { Text = "<a/>" }; data.XmlReader = null; return new { data.Text, data.XmlReader }; });
Run("reader.disposed", () => { var reader = XmlReader.Create(new StringReader("<a/>")); reader.Close(); var data = new XData { XmlReader = reader }; return new { data.Text, same = ReferenceEquals(reader, data.XmlReader), state = State(reader) }; });
Run("text.reassignment", () =>
{
    using var reader = XmlReader.Create(new StringReader("<root><a/></root>"));
    reader.Read();
    var data = new XData { XmlReader = reader };
    data.Text = "<other/>";
    var generated = data.XmlReader as XmlReader;
    return new { data.Text, original = State(reader), same = ReferenceEquals(reader, generated), generated = Nodes(generated) };
});
Run("reader.overwrite", () =>
{
    using var first = XmlReader.Create(new StringReader("<first/>"));
    using var second = XmlReader.Create(new StringReader("<second><item/></second>"));
    second.Read();
    var data = new XData { XmlReader = first };
    data.XmlReader = second;
    return new { first = State(first), text = data.Text, same = ReferenceEquals(second, data.XmlReader), second = State(second) };
});
Run("text.afterReaderRead", () =>
{
    var data = new XData { Text = "<a>one</a>" };
    var reader = (XmlReader)data.XmlReader;
    reader.Read();
    reader.Read();
    return new { data.Text, state = State(reader) };
});
Run("text.nullAfterGenerated", () => { var data = new XData { Text = "<a/>" }; var reader = (XmlReader)data.XmlReader; data.Text = null; return new { original = State(reader), data.Text, data.XmlReader }; });
Run("text.malformedReader", () => { using var reader = XmlReader.Create(new StringReader("<root><a></root>")); reader.Read(); var data = new XData { XmlReader = reader }; return data.Text; });
Console.WriteLine(JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));

static object State(XmlReader reader) => new { readState = reader.ReadState.ToString(), node = reader.NodeType.ToString(), reader.Name, reader.Value, reader.Depth };
static object? Nodes(XmlReader? reader)
{
    if (reader is null) { return null; }
    var result = new List<object>();
    while (reader.Read()) { result.Add(State(reader)); }
    return result;
}
