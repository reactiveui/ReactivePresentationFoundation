using System.Xaml;

namespace Rpf.Xaml.ReaderLoaderParity;

public static class ReaderLoaderParityCases
{
    public static Dictionary<string, object> Run()
    {
        var result = new Dictionary<string, object>();
        void Record(string key, Func<object> action)
        {
            try { result.Add(key, action()); }
            catch (Exception error) { result.Add(key, Error(error)); }
        }
        var simple = new[] { XamlNodeType.StartObject, XamlNodeType.StartMember, XamlNodeType.Value, XamlNodeType.EndMember, XamlNodeType.EndObject, XamlNodeType.Value };
        var member = new[] { XamlNodeType.StartMember, XamlNodeType.StartObject, XamlNodeType.StartMember, XamlNodeType.Value, XamlNodeType.EndMember, XamlNodeType.EndObject, XamlNodeType.EndMember, XamlNodeType.Value };
        var nested = new[] { XamlNodeType.StartObject, XamlNodeType.StartMember, XamlNodeType.GetObject, XamlNodeType.StartMember, XamlNodeType.StartObject, XamlNodeType.EndObject, XamlNodeType.EndMember, XamlNodeType.EndObject, XamlNodeType.EndMember, XamlNodeType.EndObject, XamlNodeType.NamespaceDeclaration };
        foreach (var kind in Enum.GetValues<XamlNodeType>().Concat(new[] { (XamlNodeType)255 }))
        {
            Record("skip.single." + kind, () => Skip(new[] { kind, XamlNodeType.Value, XamlNodeType.EndObject, XamlNodeType.EndMember }, true));
            Record("subtree.single." + kind, () => Subtree(new[] { kind, XamlNodeType.Value, XamlNodeType.EndObject, XamlNodeType.EndMember }, true, false));
        }
        Record("skip.object", () => Skip(simple, true));
        Record("skip.member", () => Skip(member, true));
        Record("skip.nested", () => Skip(nested, true));
        Record("skip.same.object", () => Skip(new[] { XamlNodeType.StartObject, XamlNodeType.StartObject, XamlNodeType.EndObject, XamlNodeType.EndObject, XamlNodeType.Value }, true));
        Record("skip.initial", () => Skip(simple, false));
        Record("skip.empty", () => Skip(Array.Empty<XamlNodeType>(), false));
        Record("skip.truncated.object", () => Skip(new[] { XamlNodeType.StartObject, XamlNodeType.Value }, true));
        Record("skip.truncated.member", () => Skip(new[] { XamlNodeType.StartMember, XamlNodeType.Value }, true));
        Record("subtree.object", () => Subtree(simple, true, false));
        Record("subtree.member", () => Subtree(member, true, false));
        Record("subtree.nested", () => Subtree(nested, true, false));
        Record("subtree.initial", () => Subtree(simple, false, false));
        Record("subtree.empty", () => Subtree(Array.Empty<XamlNodeType>(), false, false));
        Record("subtree.at.eof", () => Subtree(Array.Empty<XamlNodeType>(), true, false));
        Record("subtree.truncated.object", () => Subtree(new[] { XamlNodeType.StartObject, XamlNodeType.Value }, true, false));
        Record("subtree.truncated.member", () => Subtree(new[] { XamlNodeType.StartMember, XamlNodeType.Value }, true, false));
        Record("subtree.lineinfo", () => Subtree(simple, true, true));
        Record("subtree.earlyclose", () =>
        {
            var parent = new LineReader(simple); parent.Read(); var child = parent.ReadSubtree(); child.Read(); child.Close(); child.Close();
            return new object[] { Shape(child), Shape(parent), Safe(() => child.Read()), parent.Disposed, parent.DisposeCalls, Safe(() => { child.Skip(); return true; }) };
        });
        Record("subtree.close.before.read", () =>
        {
            var parent = new Reader(simple); parent.Read(); var child = parent.ReadSubtree(); child.Close();
            return new object[] { Shape(child), Shape(parent), Safe(() => child.Read()), parent.Disposed };
        });
        Record("subtree.nested.readers", () =>
        {
            var parent = new Reader(simple); parent.Read(); var outer = parent.ReadSubtree(); outer.Read(); var inner = outer.ReadSubtree();
            var states = Drain(inner); states.Add(Shape(outer)); states.Add(Shape(parent)); states.Add(Safe(() => outer.Read()));
            inner.Close(); outer.Close(); states.Add(parent.Disposed); return states;
        });
        Record("subtree.skip", () =>
        {
            var parent = new Reader(simple); parent.Read(); var child = parent.ReadSubtree(); child.Read(); child.Skip();
            return new object[] { Shape(child), Shape(parent), child.Read(), parent.Disposed };
        });
        Record("dispose.calls", () =>
        {
            var reader = new Reader(simple); reader.DisposeCore(false); reader.Close(); ((IDisposable)reader).Dispose(); reader.Close();
            return new object[] { reader.Disposed, reader.DisposeCalls, reader.Disposing.ToArray(), reader.Read(), Shape(reader) };
        });
        Record("dispose.throw", () =>
        {
            var reader = new Reader(simple) { ThrowOnDispose = true }; var first = Safe(() => { reader.Close(); return true; });
            reader.ThrowOnDispose = false; reader.Close(); return new object[] { first, reader.Disposed, reader.DisposeCalls };
        });
        Record("loader.contract", () =>
        {
            var loader = new Loader(); var reader = new Reader(simple); var services = new Services();
            var value = loader.Load(reader, services); var saved = loader.Save(value, services);
            return new object[] { ReferenceEquals(value, reader), ReferenceEquals(saved, reader), ReferenceEquals(loader.Services, services), loader.Load(null, null), loader.Save(null, null) };
        });
        return result;
    }

    private static object[] Skip(XamlNodeType[] nodes, bool advance)
    {
        var reader = new Reader(nodes); if (advance) reader.Read(); var first = Shape(reader); var outcome = Safe(() => { reader.Skip(); return true; });
        return new object[] { first, outcome, Shape(reader), reader.ReadCalls };
    }

    private static List<object> Subtree(XamlNodeType[] nodes, bool advance, bool lineInfo)
    {
        Reader parent = lineInfo ? new LineReader(nodes) : new Reader(nodes); if (advance) parent.Read(); var child = parent.ReadSubtree();
        var states = Drain(child); states.Add(Shape(parent)); states.Add(parent.ReadCalls); child.Close(); states.Add(parent.Disposed); return states;
    }

    private static List<object> Drain(XamlReader reader)
    {
        var states = new List<object> { Shape(reader) };
        for (var i = 0; i < 40; ++i) { var next = reader.Read(); states.Add(next); states.Add(Shape(reader)); if (!next) break; }
        states.Add(reader.Read()); return states;
    }

    private static object[] Shape(XamlReader reader)
    {
        var line = reader as IXamlLineInfo;
        return new object[] { reader.NodeType.ToString(), reader.IsEof, reader.Namespace?.Prefix, reader.Type?.Name, reader.Value, reader.Member?.Name, reader.SchemaContext != null, line?.HasLineInfo, line?.LineNumber, line?.LinePosition };
    }

    private static object Safe(Func<object> action) { try { return action(); } catch (Exception error) { return Error(error); } }
    private static object Error(Exception error) => new { error = error.GetType().FullName, param = (error as ArgumentException)?.ParamName, objectName = (error as ObjectDisposedException)?.ObjectName };

    private class Reader : XamlReader
    {
        private readonly XamlNodeType[] _nodes;
        private readonly XamlSchemaContext _context = new();
        private int _index = -1;
        public Reader(XamlNodeType[] nodes) { _nodes = nodes; }
        public int ReadCalls { get; private set; }
        public int DisposeCalls { get; private set; }
        public List<bool> Disposing { get; } = new();
        public bool Disposed => IsDisposed;
        public bool ThrowOnDispose { get; set; }
        public override bool Read() { if (++ReadCalls > 50) throw new InvalidOperationException("bounded malformed reader"); return ++_index < _nodes.Length; }
        public override XamlNodeType NodeType => _index < 0 || IsEof ? XamlNodeType.None : _nodes[_index];
        public override bool IsEof => _index >= _nodes.Length;
        public override NamespaceDeclaration Namespace => new("urn:reader-loader-fixture", "rl");
        public override XamlType Type => XamlLanguage.String;
        public override object Value => "fixture-value";
        public override XamlMember Member => XamlLanguage.Initialization;
        public override XamlSchemaContext SchemaContext => _context;
        public void DisposeCore(bool disposing) => Dispose(disposing);
        protected override void Dispose(bool disposing) { ++DisposeCalls; Disposing.Add(disposing); if (ThrowOnDispose) throw new InvalidOperationException(); base.Dispose(disposing); }
    }

    private sealed class LineReader : Reader, IXamlLineInfo
    {
        public LineReader(XamlNodeType[] nodes) : base(nodes) { }
        public bool HasLineInfo => ReadCalls % 2 == 0;
        public int LineNumber => 10 + ReadCalls;
        public int LinePosition => 20 + ReadCalls;
    }

    private sealed class Loader : XamlDeferringLoader
    {
        public IServiceProvider Services { get; private set; }
        public override object Load(XamlReader xamlReader, IServiceProvider serviceProvider) { Services = serviceProvider; return xamlReader; }
        public override XamlReader Save(object value, IServiceProvider serviceProvider) { Services = serviceProvider; return (XamlReader)value; }
    }

    private sealed class Services : IServiceProvider
    {
        public object GetService(Type serviceType) => null;
    }
}
