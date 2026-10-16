using System.Xaml;

namespace Rpf.Xaml.NodePipelineParity;

// Additional original public-call cases; the original 93-case capsule remains frozen.
public static class NodePipelineSupplementalCases
{
    public static Dictionary<string, object> Run()
    {
        var result = new Dictionary<string, object>();
        void Record(string key, Func<object> action) => result.Add(key, Safe(action));
        foreach (var mode in new[] { "list", "queue" })
        {
            Record(mode + ".closed.consumer.properties", () =>
            {
                var p = Pipeline(mode); var consumer = (IXamlLineInfoConsumer)p.Writer;
                var before = consumer.ShouldProvideLineInfo; p.Writer.Close();
                return new object[] { before, Safe(() => consumer.ShouldProvideLineInfo), p.Writer.SchemaContext != null };
            });
            Record(mode + ".trailing.lines", () =>
            {
                var p = Pipeline(mode); var c = (IXamlLineInfoConsumer)p.Writer;
                c.SetLineInfo(1, 2); p.Writer.WriteValue("value"); c.SetLineInfo(8, 9); c.SetLineInfo(-3, 0); p.Writer.Close();
                var r = p.Reader(); return new object[] { Shape(r), r.Read(), Shape(r), r.Read(), Shape(r), r.Read(), Shape(r) };
            });
            Record(mode + ".write.node.copy", () =>
            {
                var source = Pipeline(mode); WriteTree(source.Writer); source.Writer.Close();
                var target = Pipeline(mode); var r = source.Reader();
                for (var i = 0; i < 32 && r.Read(); i++) target.Writer.WriteNode(r);
                target.Writer.Close(); return Drain(target.Reader());
            });
            foreach (var position in new[] { "before", "object", "member", "value", "get" })
            {
                Record(mode + ".skip." + position, () =>
                {
                    var p = Pipeline(mode); WriteTree(p.Writer); p.Writer.Close(); var r = p.Reader();
                    Position(r, position); var before = Shape(r); r.Skip();
                    return new object[] { before, Shape(r), Drain(r) };
                });
            }
            foreach (var position in new[] { "object", "member" })
            {
                Record(mode + ".subtree." + position, () =>
                {
                    var p = Pipeline(mode); WriteTree(p.Writer); p.Writer.Close(); var r = p.Reader();
                    Position(r, position); var child = r.ReadSubtree(); var states = Drain(child);
                    child.Close(); return new object[] { states, Shape(r), r.Read(), Shape(r) };
                });
            }
            Record(mode + ".subtree.close.early", () =>
            {
                var p = Pipeline(mode); WriteTree(p.Writer); p.Writer.Close(); var r = p.Reader();
                r.Read(); var child = r.ReadSubtree(); child.Read(); child.Close();
                return new object[] { Shape(r), r.Read(), Shape(r), Safe(() => child.Read()) };
            });
        }
        Record("list.closed.index.error.order", () =>
        {
            var l = new XamlNodeList(new XamlSchemaContext()); l.Writer.WriteValue("a"); l.Writer.Close();
            var r = l.GetReader(); var i = (IXamlIndexingReader)r; r.Read(); r.Close();
            var result = new List<object>();
            foreach (var index in new[] { -2, 2, -1, 0, 1 })
            {
                result.Add(Safe(() => { i.CurrentIndex = index; return true; })); result.Add(Shape(r));
            }
            return result;
        });
        Record("list.index.trailing.lines", () =>
        {
            var l = new XamlNodeList(new XamlSchemaContext()); var c = (IXamlLineInfoConsumer)l.Writer;
            c.SetLineInfo(1, 2); l.Writer.WriteValue("a"); c.SetLineInfo(3, 4); l.Writer.Close();
            var r = l.GetReader(); var i = (IXamlIndexingReader)r; var states = new List<object>();
            foreach (var index in new[] { 2, 0, 3, 1, -1, 1 }) { i.CurrentIndex = index; states.Add(Shape(r)); }
            return states;
        });
        Record("list.clear.retains.line.flag", () =>
        {
            var l = new XamlNodeList(new XamlSchemaContext()); ((IXamlLineInfoConsumer)l.Writer).SetLineInfo(1, 2);
            l.Clear(); l.Writer.Close(); return new object[] { l.Count, Drain(l.GetReader()) };
        });
        Record("queue.closed.reader.line.flag", () =>
        {
            var q = new XamlNodeQueue(new XamlSchemaContext()); var r = q.Reader; r.Close();
            ((IXamlLineInfoConsumer)q.Writer).SetLineInfo(7, 8); q.Writer.WriteValue("a");
            return new object[] { Shape(r), q.Count, Safe(() => r.Read()), q.Count };
        });
        return result;
    }

    private static (XamlWriter Writer, Func<XamlReader> Reader) Pipeline(string mode)
    {
        if (mode == "list") { var l = new XamlNodeList(new XamlSchemaContext()); return (l.Writer, l.GetReader); }
        var q = new XamlNodeQueue(new XamlSchemaContext()); return (q.Writer, () => q.Reader);
    }

    private static void WriteTree(XamlWriter writer)
    {
        ((IXamlLineInfoConsumer)writer).SetLineInfo(2, 3);
        writer.WriteStartObject(XamlLanguage.String); writer.WriteStartMember(XamlLanguage.Initialization); writer.WriteValue("a");
        writer.WriteStartMember(XamlLanguage.Initialization); writer.WriteValue("nested member"); writer.WriteEndMember();
        writer.WriteEndMember(); writer.WriteStartObject(XamlLanguage.String); writer.WriteEndObject();
        writer.WriteGetObject(); writer.WriteValue("existing"); writer.WriteEndObject(); writer.WriteEndObject(); writer.WriteValue("after");
    }

    private static void Position(XamlReader reader, string position)
    {
        if (position == "before") return;
        for (var i = 0; i < 32 && reader.Read(); i++)
            if ((position == "object" && reader.NodeType == XamlNodeType.StartObject) ||
                (position == "member" && reader.NodeType == XamlNodeType.StartMember) ||
                (position == "value" && reader.NodeType == XamlNodeType.Value) ||
                (position == "get" && reader.NodeType == XamlNodeType.GetObject)) return;
        throw new InvalidOperationException("Fixture position was not found.");
    }

    private static List<object> Drain(XamlReader reader)
    {
        var states = new List<object> { Shape(reader) };
        for (var i = 0; i < 32; i++) { var read = reader.Read(); states.Add(read); states.Add(Shape(reader)); if (!read) return states; }
        throw new InvalidOperationException("Fixture drain exceeded its bound.");
    }

    private static object[] Shape(XamlReader r)
    {
        var l = r as IXamlLineInfo; var i = r as IXamlIndexingReader;
        return new object[] { r.NodeType.ToString(), r.IsEof, r.Namespace?.Prefix, r.Namespace?.Namespace, r.Type?.Name, r.Value, r.Member?.Name, r.SchemaContext != null, l?.HasLineInfo, l?.LineNumber, l?.LinePosition, i?.Count, i?.CurrentIndex };
    }

    private static object Safe(Func<object> action)
    {
        try { return action(); }
        catch (Exception error) { return new { error = error.GetType().FullName, param = (error as ArgumentException)?.ParamName, objectName = (error as ObjectDisposedException)?.ObjectName }; }
    }
}
