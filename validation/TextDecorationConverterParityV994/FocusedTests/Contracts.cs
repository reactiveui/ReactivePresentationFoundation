using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows;

public sealed class Contracts
{
    [Test]
    public void ActualProducerContract() => Scenarios.Run();

    [Test]
    public void CollectionConverterIsDiscoveredAndReconstructsParsedValues()
    {
        TypeConverter converter = TypeDescriptor.GetConverter(typeof(TextDecorationCollection));
        VerifyDiscoveredConverter(converter);
    }

    [Test]
    public void PropertyContextDiscoversCollectionConverterAttribute()
    {
        PropertyDescriptor property = TypeDescriptor.GetProperties(typeof(DecorationOwner))[nameof(DecorationOwner.Decorations)]!;
        var attribute = (TypeConverterAttribute)TypeDescriptor.GetAttributes(property.PropertyType)[typeof(TypeConverterAttribute)]!;
        if (attribute.ConverterTypeName != typeof(TextDecorationCollectionConverter).AssemblyQualifiedName)
        {
            throw new InvalidOperationException("Collection TypeConverterAttribute did not identify the canonical converter.");
        }

        VerifyDiscoveredConverter(property.Converter);
    }

    private static void VerifyDiscoveredConverter(TypeConverter converter)
    {
        if (converter.GetType() != typeof(TextDecorationCollectionConverter) || !converter.CanConvertFrom(typeof(string)))
        {
            throw new InvalidOperationException("TextDecorationCollection converter discovery failed.");
        }

        var parsed = (TextDecorationCollection)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "Underline, Baseline")!;
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, parsed, typeof(InstanceDescriptor))!;
        var reconstructed = (TextDecorationCollection)descriptor.Invoke()!;
        if (parsed.Count != 2 || reconstructed.Count != 2 ||
            reconstructed[0].Location != TextDecorationLocation.Underline ||
            reconstructed[1].Location != TextDecorationLocation.Baseline ||
            !ReferenceEquals(parsed[0], reconstructed[0]) || !ReferenceEquals(parsed[1], reconstructed[1]))
        {
            throw new InvalidOperationException("Discovered converter failed string parsing and constructor round trip.");
        }
    }

    public sealed class DecorationOwner
    {
        public TextDecorationCollection Decorations { get; set; } = new();
    }
}
