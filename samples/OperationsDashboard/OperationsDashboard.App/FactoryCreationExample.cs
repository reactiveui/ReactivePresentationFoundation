namespace OperationsDashboard.App;

/// <summary>A value created by a XAML factory method.</summary>
public sealed class FactoryCreationExample
{
    /// <summary>Gets or sets the text supplied to the factory.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Creates a value from the supplied text.</summary>
    /// <param name="text">The text to retain.</param>
    /// <returns>The created value.</returns>
    public static FactoryCreationExample Create(string text) => new() { Text = text };
}
