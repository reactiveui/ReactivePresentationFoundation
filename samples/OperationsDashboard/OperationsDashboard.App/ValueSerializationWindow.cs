using System.Windows.Markup;
using SerializerContext;
using SerializerDirect;

namespace OperationsDashboard.App;

/// <summary>Demonstrates direct, discovered and context-provided value serializers.</summary>
internal sealed class ValueSerializationWindow : Window
{
    private readonly TextBlock _result = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0) };

    /// <summary>Initializes the serialization workspace.</summary>
    internal ValueSerializationWindow()
    {
        Title = "Value serialization";
        Width = 660;
        Height = 390;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Value serialization", FontSize = 22 });
        panel.Children.Add(new TextBlock { Text = "Round-trip a timestamp, a custom distance and a context-provided reference.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        var run = new Button { Content = "Run serialization", Margin = new Thickness(0, 12, 0, 0) };
        run.Click += (_, _) => RunScenario();
        panel.Children.Add(run);
        panel.Children.Add(_result);
        Content = panel;
    }

    /// <summary>Gets the most recent scenario output.</summary>
    internal string ResultText => _result.Text;

    /// <summary>Executes the three sample round trips and reports their serialized forms.</summary>
    private void RunScenario()
    {
        try
        {
            var date = new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(1_234_567);
            ValueSerializer direct = new DateTimeValueSerializer();
            var discovered = ValueSerializer.GetSerializerFor(typeof(DateTime)) ?? throw new InvalidOperationException("Date serializer was not found.");
            var directText = direct.ConvertToString(date, null);
            var discoveredText = discovered.ConvertToString(date, null);
            var directDate = (DateTime)direct.ConvertFromString(directText, null);
            var discoveredDate = (DateTime)discovered.ConvertFromString(discoveredText, null);
            var directPassed = directDate.Ticks == date.Ticks && directDate.Kind == date.Kind;
            var discoveredPassed = discoveredDate.Ticks == date.Ticks && discoveredDate.Kind == date.Kind;

            var distance = new Distance(12.5);
            var distanceSerializer = ValueSerializer.GetSerializerFor(typeof(Distance)) ?? throw new InvalidOperationException("Distance serializer was not found.");
            var distanceText = distanceSerializer.ConvertToString(distance, null);
            var distancePassed = distanceSerializer.CanConvertToString(distance, null) && distanceSerializer.CanConvertFromString(distanceText, null) &&
                Equals(distanceSerializer.ConvertFromString(distanceText, null), distance);

            var envelope = new Envelope(new ReferenceValue(7));
            var context = new ReferenceContext(envelope, "ref:");
            var descriptor = context.PropertyDescriptor ?? throw new InvalidOperationException("Reference descriptor was not found.");
            var referenceSerializer = ValueSerializer.GetSerializerFor(descriptor, context) ?? throw new InvalidOperationException("Reference serializer was not found.");
            var referenceText = referenceSerializer.ConvertToString(envelope.Value, context);
            var referencePassed = Equals(referenceSerializer.ConvertFromString(referenceText, context), envelope.Value);
            _result.Text = $"Date direct: {directText} · {directPassed}\nDate discovered: {discoveredText} · {discoveredPassed}\n" +
                $"Distance: {distanceText} · {distancePassed}\nReference: {referenceText} · {referencePassed}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }
}
