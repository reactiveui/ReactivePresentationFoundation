using System.Windows.Controls;
using System.Windows.Data;
using TUnit.Core.Executors;

namespace AdornedElementPlaceholderOracle;

/// <summary>Records genuine WPF null replacement and formatting precedence.</summary>
[STAThreadExecutor]
public sealed class BindingNullFormattingTests
{
    /// <summary>Checks null replacement precedes or bypasses string formatting.</summary>
    /// <param name="databaseNull">Whether the source contains DBNull rather than CLR null.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TargetNullReplacementBypassesFormatting(bool databaseNull)
    {
        var target = new TextBlock();
        target.SetBinding(TextBlock.TextProperty, new Binding("Value")
        {
            Source = new Model { Value = databaseNull ? DBNull.Value : null },
            TargetNullValue = "null",
            StringFormat = "<{0}>",
        });
        await Assert.That(target.Text).IsEqualTo("null");
    }

    private sealed class Model
    {
        public object? Value { get; set; }
    }
}
