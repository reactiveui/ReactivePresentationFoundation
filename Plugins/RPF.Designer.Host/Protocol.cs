namespace RPF.Designer.Host;

/// <summary>A request from the IDE. Commands: <c>render</c>, <c>shutdown</c>.</summary>
public sealed class RenderRequest
{
    public int Id { get; set; }
    public string Command { get; set; } = "render";
    public string Xaml { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? ProjectDirectory { get; set; }
    public string[] References { get; set; } = [];
    public int Width { get; set; }
    public int Height { get; set; }
    public double Scale { get; set; } = 1;
    public bool Dark { get; set; }
}

public sealed record Diagnostic(string Severity, string Message, int Line, int Column);

/// <summary>A designable element: its source range and rectangle in design-surface coordinates.</summary>
public sealed record ElementInfo(int Index, string Type, string? Name, int Line, int Column, double X, double Y, double Width, double Height, int Depth, int Parent)
{
    /// <summary>Current runtime values of the editable properties, as XAML text.</summary>
    public Dictionary<string, string> Values { get; init; } = [];
}

public sealed class RenderResponse
{
    public int Id { get; set; }
    public bool Ok { get; set; }
    public string? Png { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string? RootType { get; set; }
    public List<ElementInfo> Elements { get; set; } = [];
    public List<Diagnostic> Diagnostics { get; set; } = [];

    /// <summary>Editable properties for each element type present in the document.</summary>
    public Dictionary<string, List<PropInfo>> Types { get; set; } = [];
}
