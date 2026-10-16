using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;

namespace XamlIndexingReaderContracts;

public static class Calls
{
    public static int Control() => typeof(IComponentConnector).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int SeekActualXml()
    {
        const string xml = "<root>\n  <child />\n</root>";
        using var text = new StringReader(xml);
        using var reader = XmlReader.Create(text);
        var nodes = new List<Node>();
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element) continue;
            var coordinates = (IXmlLineInfo)reader;
            if (!coordinates.HasLineInfo()) throw new InvalidOperationException("Expected actual XML line information.");
            nodes.Add(new Node(reader.Name, coordinates.LineNumber, coordinates.LinePosition));
        }

        var external = new ExternalNodes(nodes);
        IXamlIndexingReader cursor = external;
        IXamlLineInfo source = external;
        if (cursor.Count != 2 || cursor.CurrentIndex != 0 || external.Name != "root") return -1;
        cursor.CurrentIndex = 1;
        if (cursor.CurrentIndex != 1 || external.Name != "child" || !source.HasLineInfo
            || source.LineNumber != 2 || source.LinePosition != 4) return -2;
        cursor.CurrentIndex = 0;
        return cursor.Count == 2 && cursor.CurrentIndex == 0 && external.Name == "root" && source.LineNumber == 1 ? 31 : -3;
    }

    public static int EmptyExternalSet()
    {
        var external = new ExternalNodes(new List<Node>());
        IXamlIndexingReader cursor = external;
        IXamlLineInfo source = external;
        return cursor.Count == 0 && !source.HasLineInfo ? 31 : -1;
    }

    private sealed record Node(string Name, int Line, int Position);

    private sealed class ExternalNodes(List<Node> nodes) : IXamlIndexingReader, IXamlLineInfo
    {
        public int Count => nodes.Count;

        public int CurrentIndex { get; set; }

        public bool HasLineInfo => nodes.Count != 0;

        public int LineNumber => nodes[CurrentIndex].Line;

        public int LinePosition => nodes[CurrentIndex].Position;

        public string Name => nodes[CurrentIndex].Name;
    }
}
