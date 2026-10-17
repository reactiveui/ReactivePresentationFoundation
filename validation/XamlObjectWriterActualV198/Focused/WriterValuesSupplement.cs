using System.ComponentModel;
using System.Globalization;
using System.Xaml;

// Independent SOURCE-GUIDED extras. These assertions are not frozen/genuine corpus rows.
public static class WriterValuesSupplement
{
    internal static void Run()
    {
        var schema = new XamlSchemaContext();
        XamlObjectWriter Writer(Type type, XamlObjectWriterSettings? settings = null)
        {
            var writer = new XamlObjectWriter(schema, settings ?? new());
            writer.WriteStartObject(schema.GetXamlType(type));
            return writer;
        }
        void Member(XamlObjectWriter writer, XamlMember member, object? value)
        {
            writer.WriteStartMember(member);
            writer.WriteValue(value!);
            writer.WriteEndMember();
        }
        void Require(bool condition, string message) => Guard.Require(condition, "SOURCE-GUIDED writer values: " + message);
        void Fails(XamlObjectWriter writer, Action action, string message)
        {
            try { action(); }
            catch (XamlObjectWriterException)
            {
                // A failed completion retains its frame/member. Clear only after the
                // expected failure so Dispose does not retry that same operation.
                writer.Clear();
                return;
            }
            throw new InvalidOperationException("SOURCE-GUIDED expected writer failure: " + message);
        }
        using (var writer = Writer(typeof(string)))
        {
            writer.WriteEndObject();
            Require(Equals(writer.Result, ""), "empty string construction");
        }
        using (var writer = Writer(typeof(Product)))
        {
            Member(writer, XamlLanguage.FactoryMethod, nameof(Product.Create));
            Member(writer, XamlLanguage.Arguments, "factory");
            writer.WriteEndObject();
            Require(((Product)writer.Result).Text == "factory", "factory arguments create graph");
        }
        using (var writer = Writer(typeof(Product)))
        {
            Member(writer, XamlLanguage.PositionalParameters, "positional");
            writer.WriteEndObject();
            Require(((Product)writer.Result).Text == "positional", "positional constructor arguments");
        }
        using (var writer = Writer(typeof(Product)))
        {
            Member(writer, XamlLanguage.FactoryMethod, nameof(Product.Throw));
            Fails(writer, writer.WriteEndObject, "factory failure");
        }
        var existing = new Receiver();
        using (var writer = Writer(typeof(Receiver), new() { RootObjectInstance = existing }))
        {
            Member(writer, schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Text)), "existing");
            writer.WriteEndObject();
            Require(ReferenceEquals(writer.Result, existing) && existing.Text == "existing", "existing root identity and assignment");
        }
        using (var writer = Writer(typeof(int)))
        {
            Member(writer, XamlLanguage.Initialization, "37");
            writer.WriteEndObject();
            Require(Equals(writer.Result, 37), "root initialization conversion");
        }
        using (var writer = Writer(typeof(Opaque)))
        {
            Member(writer, XamlLanguage.Initialization, "unconverted");
            writer.WriteEndObject();
            Require(Equals(writer.Result, "unconverted"), "converterless initialization preserves scalar");
        }
        using (var writer = Writer(typeof(Receiver)))
        {
            writer.WriteStartMember(schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Number)));
            writer.WriteStartObject(schema.GetXamlType(typeof(int)));
            Member(writer, XamlLanguage.Initialization, "41");
            writer.WriteEndObject();
            writer.WriteEndMember();
            Member(writer, schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Text)), null);
            Member(writer, XamlLanguage.Base, new Uri("relative", UriKind.Relative));
            Member(writer, XamlLanguage.Lang, "en");
            writer.WriteEndObject();
            Require(((Receiver)writer.Result).Number == 41 && ((Receiver)writer.Result).Text is null, "nested initialization and null scalar");
        }
        foreach (var key in new object[] { "7", 7 })
        {
            using var writer = Writer(typeof(Dictionary<int, object>));
            writer.WriteStartMember(XamlLanguage.Items);
            writer.WriteStartObject(schema.GetXamlType(typeof(Receiver)));
            Member(writer, XamlLanguage.Key, key);
            writer.WriteEndObject();
            writer.WriteEndMember();
            writer.WriteEndObject();
            Require(((Dictionary<int, object>)writer.Result)[7] is Receiver, "typed dictionary key and object attachment");
        }
        using (var writer = Writer(typeof(Dictionary<string, object>)))
        {
            writer.WriteStartMember(XamlLanguage.Items);
            writer.WriteStartObject(schema.GetXamlType(typeof(Receiver)));
            Fails(writer, writer.WriteEndObject, "null dictionary key");
        }
        using (var writer = Writer(typeof(Receiver)))
        {
            Member(writer, schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Fired)), nameof(Receiver.Handle));
            writer.WriteEndObject();
            var receiver = (Receiver)writer.Result;
            receiver.Raise();
            Require(receiver.Calls == 1, "event delegate bound to root");
        }
        using (var writer = Writer(typeof(Receiver)))
            Fails(writer, () => Member(writer, schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Fired)), "Absent"), "missing event method");
        // Public schema customization suppresses the ordinary event converter so
        // the writer receives a handler name and performs its own event binding.
        var rawEvent = new RawEventMember(schema);
        using (var writer = Writer(typeof(Receiver)))
        {
            Member(writer, rawEvent, nameof(Receiver.Handle));
            writer.WriteEndObject();
            var receiver = (Receiver)writer.Result;
            receiver.Raise();
            Require(receiver.Calls == 1, "converterless event handler bound to root");
        }
        using (var writer = Writer(typeof(Receiver)))
            Fails(writer, () => Member(writer, rawEvent, "Absent"), "converterless event missing handler");
        using (var writer = Writer(typeof(Receiver)))
        {
            Member(writer, XamlLanguage.FactoryMethod, nameof(Receiver.CreateNull));
            Fails(writer, () => Member(writer, rawEvent, nameof(Receiver.Handle)), "event handler on null factory root");
        }
        using (var writer = Writer(typeof(Receiver)))
        {
            Member(writer, new UnknownDestinationMember(schema), "schema scalar");
            writer.WriteEndObject();
            Require(((Receiver)writer.Result).Text == "schema scalar", "unknown schema destination preserves assignable scalar");
        }
        using (var writer = Writer(typeof(Receiver)))
        {
            Fails(writer, () => Member(writer, schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Opaque)), "cannot convert"), "converterless incompatible assignment");
        }
        foreach (bool ignore in new[] { false, true })
        {
            DecliningConverter.Calls = 0;
            using var writer = Writer(typeof(Receiver), new() { IgnoreCanConvert = ignore });
            if (ignore)
            {
                Member(writer, schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Converted)), "forced");
                writer.WriteEndObject();
                Require(((Receiver)writer.Result).Converted?.Text == "forced" && DecliningConverter.Calls == 1, "IgnoreCanConvert forces converter");
            }
            else
            {
                Fails(writer, () => Member(writer, schema.GetXamlType(typeof(Receiver)).GetMember(nameof(Receiver.Converted)), "declined"), "declining converter preserves original incompatible scalar");
                Require(DecliningConverter.Calls == 0, "declining converter not invoked");
            }
        }
        Console.WriteLine("writer: independent SOURCE-GUIDED values/construction/directive assertions passed; excluded from genuine 200-case counts");
    }

    public sealed class Product
    {
        public Product(string text) => Text = text;
        public string Text { get; }
        public static Product Create(string text) => new(text);
        public static Product Throw() => throw new InvalidOperationException("factory sentinel");
    }
    public sealed class Receiver
    {
        public string? Text { get; set; }
        public int Number { get; set; }
        public Opaque? Opaque { get; set; }
        public Converted? Converted { get; set; }
        public event EventHandler? Fired;
        public int Calls { get; private set; }
        public void Handle(object? sender, EventArgs args) => Calls++;
        public void Raise() => Fired?.Invoke(this, EventArgs.Empty);
        public static Receiver? CreateNull() => null;
    }
    public sealed class Opaque { }
    private sealed class RawEventMember(XamlSchemaContext schema)
        : XamlMember(typeof(Receiver).GetEvent(nameof(Receiver.Fired))!, schema)
    {
        protected override System.Xaml.Schema.XamlValueConverter<TypeConverter> LookupTypeConverter() => null!;
    }
    private sealed class UnknownDestinationMember(XamlSchemaContext schema)
        : XamlMember(typeof(Receiver).GetProperty(nameof(Receiver.Text))!, schema)
    {
        protected override XamlType LookupType() => new("urn:source-guided", "UnresolvedScalar", null!, DeclaringType.SchemaContext);
    }
    [TypeConverter(typeof(DecliningConverter))]
    public sealed class Converted(string text) { public string Text { get; } = text; }
    public sealed class DecliningConverter : TypeConverter
    {
        public static int Calls;
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => false;
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            Calls++;
            return new Converted((string)value);
        }
    }
}
