using System.IO;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;

namespace XamlLineInfoContracts;

public static class Calls
{
    public static int Control() => typeof(IComponentConnector).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int TransferXml()
    {
        const string xml = "<root>\n  <child />\n</root>";
        using var text = new StringReader(xml);
        using var reader = XmlReader.Create(text);
        var source = new XmlLineAdapter((IXmlLineInfo)reader);
        var consumer = new Consumer(true);
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.Name == "child")
            {
                Transfer(source, consumer);
                return consumer.Calls == 1 && consumer.Line == 2 && consumer.Position == 4 ? 31 : -1;
            }
        }

        return -2;
    }

    public static int Unavailable()
    {
        var source = new UnavailableLineInfo();
        var consumer = new Consumer(true);
        Transfer(source, consumer);
        return consumer.Calls == 0 && source.CoordinateReads == 0 ? 31 : -1;
    }

    public static int OptOut()
    {
        const string xml = "<root />";
        using var text = new StringReader(xml);
        using var reader = XmlReader.Create(text);
        reader.Read();
        var source = new XmlLineAdapter((IXmlLineInfo)reader);
        var consumer = new Consumer(false);
        Transfer(source, consumer);
        return source.HasLineInfo && consumer.Calls == 0 ? 31 : -1;
    }

    private static void Transfer(IXamlLineInfo source, IXamlLineInfoConsumer consumer)
    {
        if (consumer.ShouldProvideLineInfo && source.HasLineInfo)
        {
            consumer.SetLineInfo(lineNumber: source.LineNumber, linePosition: source.LinePosition);
        }
    }

    private sealed class XmlLineAdapter(IXmlLineInfo source) : IXamlLineInfo
    {
        public bool HasLineInfo => source.HasLineInfo();

        public int LineNumber => source.LineNumber;

        public int LinePosition => source.LinePosition;
    }

    private sealed class Consumer(bool enabled) : IXamlLineInfoConsumer
    {
        public bool ShouldProvideLineInfo => enabled;

        public int Calls { get; private set; }

        public int Line { get; private set; }

        public int Position { get; private set; }

        public void SetLineInfo(int lineNumber, int linePosition)
        {
            Calls++;
            Line = lineNumber;
            Position = linePosition;
        }
    }

    private sealed class UnavailableLineInfo : IXamlLineInfo
    {
        public bool HasLineInfo => false;

        public int CoordinateReads { get; private set; }

        public int LineNumber => ReadCoordinate();

        public int LinePosition => ReadCoordinate();

        private int ReadCoordinate()
        {
            CoordinateReads++;
            throw new InvalidOperationException("An unavailable source must not be asked for coordinates.");
        }
    }
}
