using System.Windows.Markup;
using System.Windows.Markup.Primitives;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Windows.Data;
using System.ComponentModel;
using System.Collections;
using SerializerContext;
using SerializerDirect;
#if RPF_PORTABLE
using RPF.CompiledBindings;
[assembly: RPF.XamlValueSerializerReaderOnly(typeof(OperationsDashboard.App.ValueSerializationWindow.ReaderDistance))]
#endif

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
        Height = 440;
        Background = Brushes.White;
        Foreground = Brushes.Black;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Value serialization", FontSize = 22 });
        panel.Children.Add(new TextBlock { Text = "Round-trip a timestamp, a custom distance and a context-provided reference.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        var run = new Button { Content = "Run serialization", Margin = new Thickness(0, 12, 0, 0) };
        run.Click += (_, _) => RunScenario();
        panel.Children.Add(run);
        var compare = new Button { Content = "Compare resource serialization", Margin = new Thickness(0, 8, 0, 0) };
        compare.Click += (_, _) => CompareResourceSerialization();
        panel.Children.Add(compare);
        var binding = new Button { Content = "Compare binding serialization", Margin = new Thickness(0, 8, 0, 0) };
        binding.Click += (_, _) => CompareBindingSerialization();
        panel.Children.Add(binding);
        var multiBinding = new Button { Content = "Compare multi-binding serialization", Margin = new Thickness(0, 8, 0, 0) };
        multiBinding.Click += (_, _) => CompareMultiBindingSerialization();
        panel.Children.Add(multiBinding);
        var priorityBinding = new Button { Content = "Compare priority-binding serialization", Margin = new Thickness(0, 8, 0, 0) };
        priorityBinding.Click += (_, _) => ComparePriorityBindingSerialization();
        panel.Children.Add(priorityBinding);
        var templateBinding = new Button { Content = "Serialize template binding", Margin = new Thickness(0, 8, 0, 0) };
        templateBinding.Click += (_, _) => ShowTemplateBindingSerialization();
        panel.Children.Add(templateBinding);
        var provider = new Button { Content = "Compare property provider", Margin = new Thickness(0, 8, 0, 0) };
        provider.Click += (_, _) => ComparePropertyProvider();
        panel.Children.Add(provider);
        var typeAttributes = new Button { Content = "Compare type attributes", Margin = new Thickness(0, 8, 0, 0) };
        typeAttributes.Click += (_, _) => CompareTypeAttributes();
        panel.Children.Add(typeAttributes);
#if RPF_PORTABLE
        var namedConverter = new Button { Content = "Inspect named converter metadata", Margin = new Thickness(0, 8, 0, 0) };
        namedConverter.Click += (_, _) => ShowNamedConverter();
        panel.Children.Add(namedConverter);
        var attributeReader = new Button { Content = "Read registered serializer attributes", Margin = new Thickness(0, 8, 0, 0) };
        attributeReader.Click += (_, _) => ShowRegisteredAttributeReader();
        panel.Children.Add(attributeReader);
#endif
        var collection = new Button { Content = "Serialize null-default collection", Margin = new Thickness(0, 8, 0, 0) };
        collection.Click += (_, _) => ShowNullDefaultCollection();
        panel.Children.Add(collection);
        var array = new Button { Content = "Serialize array", Margin = new Thickness(0, 8, 0, 0) };
        array.Click += (_, _) => ShowArraySerialization();
        panel.Children.Add(array);
        var dictionary = new Button { Content = "Serialize typed dictionary", Margin = new Thickness(0, 8, 0, 0) };
        dictionary.Click += (_, _) => ShowTypedDictionary();
        panel.Children.Add(dictionary);
        var factory = new Button { Content = "Create with XAML factory", Margin = new Thickness(0, 8, 0, 0) };
        factory.Click += (_, _) => ShowFactoryCreation();
        panel.Children.Add(factory);
        var blocks = new Button { Content = "Inspect block serialization", Margin = new Thickness(0, 8, 0, 0) };
        blocks.Click += (_, _) => ShowBlockSerialization();
        panel.Children.Add(blocks);
#if RPF_PORTABLE
        var compiledBinding = new Button { Content = "Compare compiled-binding serialization", Margin = new Thickness(0, 8, 0, 0) };
        compiledBinding.Click += (_, _) => CompareCompiledBindingSerialization();
        panel.Children.Add(compiledBinding);
#endif
        panel.Children.Add(_result);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    /// <summary>Shows the expression and resolved-value forms of a dynamic resource.</summary>
    private void CompareResourceSerialization()
    {
        try
        {
            _result.Text = $"Expression: {SerializeResource(XamlWriterMode.Expression)}\nValue: {SerializeResource(XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Serializes a control using the selected writing mode.</summary>
    /// <param name="mode">Whether to retain expressions or write their values.</param>
    /// <returns>The serialized XAML.</returns>
    private static string SerializeResource(XamlWriterMode mode)
    {
        var border = new Border();
        border.Resources.Add("sampleWidth", 42d);
        border.SetResourceReference(FrameworkElement.WidthProperty, "sampleWidth");
        return SerializeObject(border, mode);
    }

    /// <summary>Shows the expression and resolved-value forms of a bound text value.</summary>
    private void CompareBindingSerialization()
    {
        try
        {
            _result.Text = $"Expression: {SerializeBinding(XamlWriterMode.Expression)}\nValue: {SerializeBinding(XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Serializes a bound text value using the selected writing mode.</summary>
    /// <param name="mode">Whether to retain expressions or write their values.</param>
    /// <returns>The serialized XAML.</returns>
    private static string SerializeBinding(XamlWriterMode mode)
    {
        var text = new TextBlock();
        _ = BindingOperations.SetBinding(text, TextBlock.TextProperty, new Binding { Source = "bound-value", Mode = BindingMode.OneTime });
        return SerializeObject(text, mode);
    }

    /// <summary>Shows the expression and resolved-value forms of a multi-binding.</summary>
    private void CompareMultiBindingSerialization()
    {
        try
        {
            _result.Text = $"Expression: {SerializeMultiBinding(XamlWriterMode.Expression)}\nValue: {SerializeMultiBinding(XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Serializes a two-source multi-binding using the selected writing mode.</summary>
    /// <param name="mode">Whether to retain expressions or write their values.</param>
    /// <returns>The serialized XAML.</returns>
    private static string SerializeMultiBinding(XamlWriterMode mode)
    {
        var text = new TextBlock();
        var binding = new MultiBinding { StringFormat = "{0} / {1}" };
        binding.Bindings.Add(new Binding { Source = "north", Mode = BindingMode.OneTime });
        binding.Bindings.Add(new Binding { Source = "south", Mode = BindingMode.OneTime });
        _ = text.SetBinding(TextBlock.TextProperty, binding);
        return SerializeObject(text, mode);
    }

    /// <summary>Shows the expression and resolved-value forms of a priority binding.</summary>
    private void ComparePriorityBindingSerialization()
    {
        try
        {
            _result.Text = $"Expression: {SerializePriorityBinding(XamlWriterMode.Expression)}\nValue: {SerializePriorityBinding(XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Serializes a priority binding whose second child supplies the value.</summary>
    /// <param name="mode">Whether to retain expressions or write their values.</param>
    /// <returns>The serialized XAML.</returns>
    private static string SerializePriorityBinding(XamlWriterMode mode)
    {
        var text = new TextBlock();
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding("Missing") { Source = new(), Mode = BindingMode.OneTime });
        binding.Bindings.Add(new Binding { Source = "available", Mode = BindingMode.OneTime });
        _ = text.SetBinding(TextBlock.TextProperty, binding);
        return SerializeObject(text, mode);
    }

    /// <summary>Shows a control template with a template-binding expression.</summary>
    private void ShowTemplateBindingSerialization()
    {
        try
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            _result.Text = $"Template: {SerializeObject(template, XamlWriterMode.Expression)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

#if RPF_PORTABLE
    /// <summary>Shows the resolved forms of an RPF compiled binding.</summary>
    private void CompareCompiledBindingSerialization()
    {
        try
        {
            _result.Text = $"Expression: {SerializeCompiledBinding(XamlWriterMode.Expression)}\nValue: {SerializeCompiledBinding(XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Serializes an RPF compiled binding using the selected mode.</summary>
    /// <param name="mode">The writing mode.</param>
    /// <returns>The serialized XAML.</returns>
    private static string SerializeCompiledBinding(XamlWriterMode mode)
    {
        var text = new TextBlock();
        var binding = CompiledBinding.Create<string, string>(static value => new(value), null, null);
        binding.Source = "compiled-value";
        binding.Mode = BindingMode.OneTime;
        _ = BindingOperations.SetBinding(text, TextBlock.TextProperty, binding);
        return SerializeObject(text, mode);
    }
#endif

    /// <summary>Shows how an instance-specific provider changes serialized properties.</summary>
    private void ComparePropertyProvider()
    {
        try
        {
            var border = new Border { Width = 42, Height = 24 };
            var before = SerializeObject(border, XamlWriterMode.Value);
            var provider = new HiddenWidthProvider(TypeDescriptor.GetProvider(border));
            TypeDescriptor.AddProvider(provider, border);
            try
            {
                _result.Text = $"Before: {before}\nWith provider: {SerializeObject(border, XamlWriterMode.Value)}";
            }
            finally
            {
                TypeDescriptor.RemoveProvider(provider, border);
            }
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Shows how a non-null collection with a null default is written.</summary>
    private void ShowNullDefaultCollection()
    {
        try
        {
            var value = new CollectionEnvelope { Items = new ArrayList { "alpha", "beta" } };
            _result.Text = $"Collection: {SerializeObject(value, XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Shows how a temporary type provider changes markup attributes.</summary>
    private void CompareTypeAttributes()
    {
        try
        {
            var value = new TypeAttributeEnvelope();
            var before = GetDescription(value);
            var provider = TypeDescriptor.AddAttributes(typeof(TypeAttributeEnvelope), new DescriptionAttribute("Temporary"));
            try
            {
                _result.Text = $"Before: {before}\nWith provider: {GetDescription(value)}";
            }
            finally
            {
                TypeDescriptor.RemoveProvider(provider, typeof(TypeAttributeEnvelope));
            }
        }
        catch (Exception error)
        {
            _result.Text = $"Attribute lookup failed: {error.Message}";
        }
    }

    /// <summary>Reads the current type-level description from a markup object.</summary>
    /// <param name="value">The described value.</param>
    /// <returns>The current description.</returns>
    private static string? GetDescription(TypeAttributeEnvelope value) =>
        (MarkupWriter.GetMarkupObjectFor(value).Attributes[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description;

#if RPF_PORTABLE
    /// <summary>Resolves the same named converter on a type and a member.</summary>
    private void ShowNamedConverter()
    {
        try
        {
            RPF.XamlAttributeTypeNameRegistry.Register(NamedConverterExample.ConverterName, typeof(NamedConverterExample).Assembly, typeof(ShowcaseStringConverter));
            RPF.XamlAttributeTypeNameRegistry.Register(NamedConverterExample.ConverterName, null, typeof(ShowcaseStringConverter));
            var type = new System.Xaml.XamlSchemaContext().GetXamlType(typeof(NamedConverterExample));
            var member = type.GetMember(nameof(NamedConverterExample.Value));
            var lookup = RPF.XamlAttributeTypeNameRegistry.ReflectionFallbackEnabled ? "reflection" : "registered";
            _result.Text = $"Type converter: {type.TypeConverter.ConverterType.Name}\nMember converter: {member.TypeConverter.ConverterType.Name}\nLookup: {lookup}";
        }
        catch (Exception error)
        {
            _result.Text = $"Converter metadata lookup failed: {error.Message}";
        }
    }

    /// <summary>Shows live serializer selection through a registered attribute reader.</summary>
    private void ShowRegisteredAttributeReader()
    {
        var type = typeof(ReaderDistance);
        try
        {
            RPF.XamlValueSerializerRegistry.RegisterSerializerType(typeof(ReaderDistanceSerializer));
            RPF.XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(
                type, static () => new AttributeCollection(new ValueSerializerAttribute(typeof(ReaderDistanceSerializer))));
            var serializer = ValueSerializer.GetSerializerFor(typeof(ReaderDistance));
            var sample = new ReaderDistance(12.5);
            var text = serializer?.CanConvertToString(sample, null) == true ? serializer.ConvertToString(sample, null) : "unsupported";
            var direct = new ReaderDistanceSerializer().ConvertToString(sample, null);
            RPF.XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, static () => AttributeCollection.Empty);
            var removed = ValueSerializer.GetSerializerFor(type) is null;
            _result.Text = $"Registered reader: {text}\nDirect: {direct}\nWithout serializer attribute: {(removed ? "none" : "unexpected")}";
        }
        catch (Exception error)
        {
            _result.Text = $"Registered serializer lookup failed: {error.Message}";
        }
        finally
        {
            _ = RPF.XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
        }
    }

    /// <summary>A value used only by the registered-reader example.</summary>
    /// <param name="Meters">The sample distance.</param>
    internal sealed record ReaderDistance(double Meters);

    /// <summary>Serializes the registered-reader example's distance.</summary>
    public sealed class ReaderDistanceSerializer : ValueSerializer
    {
        /// <inheritdoc/>
        public override bool CanConvertToString(object? value, IValueSerializerContext? context) => value is ReaderDistance;

        /// <inheritdoc/>
        public override string ConvertToString(object? value, IValueSerializerContext? context) => value is ReaderDistance distance
            ? distance.Meters.ToString("R", CultureInfo.InvariantCulture)
            : throw GetConvertToException(value, typeof(string));
    }
#endif

    /// <summary>Shows how a populated array is represented in XAML.</summary>
    private void ShowArraySerialization()
    {
        try
        {
            var value = new ArrayEnvelope { Items = ["alpha", "beta"] };
            _result.Text = $"Array: {SerializeObject(value, XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Shows a dictionary whose keys are integers.</summary>
    private void ShowTypedDictionary()
    {
        try
        {
            var value = new DictionaryEnvelope();
            value.Items.Add(1, "north");
            value.Items.Add(2, "south");
            _result.Text = $"Dictionary: {SerializeObject(value, XamlWriterMode.Value)}";
        }
        catch (Exception error)
        {
            _result.Text = $"Serialization failed: {error.Message}";
        }
    }

    /// <summary>Creates an object using an overloaded XAML factory method.</summary>
    private void ShowBlockSerialization()
    {
        var empty = new ListItem();
        var populated = new ListItem(new Paragraph());
        var figure = new Figure(new Paragraph());
        var withoutWriter = new XamlDesignerSerializationManager(null!);
        using var text = new StringWriter();
        using var writer = XmlWriter.Create(text);
        var withWriter = new XamlDesignerSerializationManager(writer);
        _result.Text = $"List, no writer: {empty.ShouldSerializeBlocks(withoutWriter)} / {populated.ShouldSerializeBlocks(withoutWriter)}\n" +
            $"List, XML writer: {empty.ShouldSerializeBlocks(withWriter)} / {populated.ShouldSerializeBlocks(withWriter)}\n" +
            $"Figure, no writer: {figure.ShouldSerializeBlocks(withoutWriter)}\nFigure, XML writer: {figure.ShouldSerializeBlocks(withWriter)}";
    }

    private void ShowFactoryCreation()
    {
        try
        {
            var schema = new System.Xaml.XamlSchemaContext();
            var type = schema.GetXamlType(typeof(FactoryCreationExample));
            using var writer = new System.Xaml.XamlObjectWriter(schema);
            writer.WriteStartObject(type);
            writer.WriteStartMember(System.Xaml.XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(FactoryCreationExample.Create));
            writer.WriteEndMember();
            writer.WriteStartMember(System.Xaml.XamlLanguage.Arguments);
            writer.WriteValue("showcase value");
            writer.WriteEndMember();
            writer.WriteEndObject();
            _result.Text = $"Factory result: {((FactoryCreationExample)writer.Result).Text}";
        }
        catch (Exception error)
        {
            _result.Text = $"Factory creation failed: {error.Message}";
        }
    }

    /// <summary>Serializes an object using the selected writing mode.</summary>
    /// <param name="element">The object to serialize.</param>
    /// <param name="mode">The writing mode.</param>
    /// <returns>The serialized XAML.</returns>
    private static string SerializeObject(object element, XamlWriterMode mode)
    {
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        using (var xml = XmlWriter.Create(output, new XmlWriterSettings { OmitXmlDeclaration = true }))
        {
            XamlWriter.Save(element, new XamlDesignerSerializationManager(xml) { XamlWriterMode = mode });
        }

        return output.ToString();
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

    /// <summary>Supplies a descriptor that hides Width for one instance.</summary>
    /// <param name="parent">The preceding instance provider.</param>
    private sealed class HiddenWidthProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) =>
            new HiddenWidthDescriptor(parent.GetTypeDescriptor(objectType, instance)!);
    }

    /// <summary>Filters Width while retaining the parent descriptor's other metadata.</summary>
    /// <param name="parent">The preceding instance descriptor.</param>
    private sealed class HiddenWidthDescriptor(ICustomTypeDescriptor parent) : CustomTypeDescriptor(parent)
    {
        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetProperties()
        {
            var filtered = new List<PropertyDescriptor>();
            foreach (PropertyDescriptor property in base.GetProperties())
            {
                if (property.Name != nameof(FrameworkElement.Width))
                {
                    filtered.Add(property);
                }
            }

            return new(filtered.ToArray(), true);
        }
    }
}
