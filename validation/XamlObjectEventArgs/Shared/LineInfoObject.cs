using System.Xaml;

internal sealed class LineInfoObject(bool available, int line, int position) : IXamlLineInfo
{
    public int Reads { get; private set; }

    public bool HasLineInfo
    {
        get
        {
            Reads++;
            return available;
        }
    }

    public int LineNumber
    {
        get
        {
            Reads++;
            return line;
        }
    }

    public int LinePosition
    {
        get
        {
            Reads++;
            return position;
        }
    }
}
