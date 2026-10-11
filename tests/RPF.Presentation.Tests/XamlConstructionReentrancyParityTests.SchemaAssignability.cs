// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks scalar assignment against source schema assignability.</summary>
/// <remarks>
/// Expectations derive from XamlObjectWriter.WriteEndMember and
/// Logic_CreatePropertyValueFromValue at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d; these are not native WPF receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>A source schema type decides whether scalar conversion and receiver dispatch run.</summary>
    /// <param name="schemaAccepts">Whether the source schema type accepts the destination.</param>
    /// <param name="clrCompatible">Whether the reported destination CLR type accepts the input.</param>
    /// <param name="handled">Whether the converter receiver consumes the value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    public async Task ScalarAssignmentUsesSourceSchemaCanAssignTo(bool schemaAccepts, bool clrCompatible, bool handled)
    {
        var state = new SchemaAssignmentState(schemaAccepts, handled, blocked: false);
        var schema = new SchemaAssignmentContext(state);
        var root = new SchemaAssignmentRoot(state);
        var destination = schema.GetXamlType(clrCompatible ? typeof(object) : typeof(SchemaAssignmentDestination));
        var member = new SchemaAssignmentMember(schema, state, destination);
        var input = new SchemaAssignmentInput();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            StartSchemaAssignment(writer, schema, member, input);
            state.SourceLookups = 0;
            state.AssignabilityCalls = 0;
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.SourceLookups).IsEqualTo(1);
            await Assert.That(state.AssignabilityCalls).IsEqualTo(1);
            await Assert.That(state.AssignmentTarget).IsSameReferenceAs(destination);
            await Assert.That(state.DescriptorCalls).IsEqualTo(schemaAccepts ? 0 : 1);
            await Assert.That(state.HandlerCalls).IsEqualTo(schemaAccepts ? 0 : 1);
            await Assert.That(state.ConverterCalls).IsEqualTo(!schemaAccepts && !handled ? 1 : 0);
            await Assert.That(state.SetterCalls).IsEqualTo(handled ? 0 : 1);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
            if (!schemaAccepts)
            {
                await Assert.That(state.HandlerValue).IsSameReferenceAs(input);
                await Assert.That(state.HandlerTarget).IsSameReferenceAs(root);
                await Assert.That(state.HandlerConverter).IsSameReferenceAs(state.Converter);
                await Assert.That(state.HandlerContext).IsNotNull();
            }

            if (handled)
            {
                return;
            }

            await Assert.That(state.Assigned).IsSameReferenceAs(schemaAccepts ? input : state.Converted);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A blocked scalar runtime type fails before conversion or assignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScalarAssignmentRejectsSchemaBlockedRuntimeType()
    {
        var state = new SchemaAssignmentState(accepts: true, handled: false, blocked: true);
        var schema = new SchemaAssignmentContext(state);
        var root = new SchemaAssignmentRoot(state);
        var member = new SchemaAssignmentMember(schema, state, schema.GetXamlType(typeof(object)));
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            StartSchemaAssignment(writer, schema, member, new SchemaAssignmentInput());
            state.SourceLookups = 0;
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<InvalidOperationException>();
            var expected = $"'{schema.GetType()}' blocked the use of type '{typeof(SchemaAssignmentInput)}' in XAML. " +
                $"If you want to load this type, change '{schema.GetType()}'.GetXamlType to return a non-null value for this type, " +
                "or pass a different value in the schemaContext parameter of the XamlObjectWriter constructor.";
            await Assert.That(exception!.Message).IsEqualTo(expected);
            await Assert.That(exception.InnerException).IsNull();
            await Assert.That(state.SourceLookups).IsEqualTo(1);
            await Assert.That(state.AssignabilityCalls).IsEqualTo(0);
            await Assert.That(state.HandlerCalls).IsEqualTo(0);
            await Assert.That(state.ConverterCalls).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Null scalar input bypasses schema source lookup and converter dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullScalarBypassesSchemaAssignmentAndConversion()
    {
        var state = new SchemaAssignmentState(accepts: false, handled: false, blocked: false);
        var schema = new SchemaAssignmentContext(state);
        var root = new SchemaAssignmentRoot(state);
        var member = new SchemaAssignmentMember(schema, state, schema.GetXamlType(typeof(object)));
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            StartSchemaAssignment(writer, schema, member, null);
            state.SourceLookups = 0;
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.SourceLookups).IsEqualTo(0);
            await Assert.That(state.AssignabilityCalls).IsEqualTo(0);
            await Assert.That(state.DescriptorCalls).IsEqualTo(0);
            await Assert.That(state.HandlerCalls).IsEqualTo(0);
            await Assert.That(state.ConverterCalls).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(1);
            await Assert.That(state.Assigned).IsNull();
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Text enters conversion even when the destination CLR type accepts strings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StringScalarStillEntersConverterDispatch()
    {
        var state = new SchemaAssignmentState(accepts: true, handled: false, blocked: false);
        var schema = new SchemaAssignmentContext(state);
        var root = new SchemaAssignmentRoot(state);
        var member = new SchemaAssignmentMember(schema, state, schema.GetXamlType(typeof(object)));
        const string input = "source text";
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            StartSchemaAssignment(writer, schema, member, input);
            state.StringLookups = 0;
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.StringLookups).IsEqualTo(1);
            await Assert.That(state.AssignabilityCalls).IsEqualTo(0);
            await Assert.That(state.DescriptorCalls).IsEqualTo(1);
            await Assert.That(state.HandlerCalls).IsEqualTo(1);
            await Assert.That(state.HandlerValue).IsSameReferenceAs(input);
            await Assert.That(state.ConverterCalls).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(1);
            await Assert.That(state.Assigned).IsSameReferenceAs(state.Converted);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A source assignability exception propagates before receiver or converter dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScalarAssignabilityFailurePropagatesBeforeConversion()
    {
        var failure = new InvalidOperationException("source assignability failure");
        var state = new SchemaAssignmentState(accepts: false, handled: false, blocked: false) { AssignabilityFailure = failure };
        var schema = new SchemaAssignmentContext(state);
        var root = new SchemaAssignmentRoot(state);
        var destination = schema.GetXamlType(typeof(object));
        var member = new SchemaAssignmentMember(schema, state, destination);
        var input = new SchemaAssignmentInput();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            StartSchemaAssignment(writer, schema, member, input);
            state.SourceLookups = 0;
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<InvalidOperationException>();
            await Assert.That(exception).IsSameReferenceAs(failure);
            await Assert.That(state.SourceLookups).IsEqualTo(1);
            await Assert.That(state.AssignabilityCalls).IsEqualTo(1);
            await Assert.That(state.AssignmentTarget).IsSameReferenceAs(destination);
            await Assert.That(state.DescriptorCalls).IsEqualTo(0);
            await Assert.That(state.HandlerCalls).IsEqualTo(0);
            await Assert.That(state.ConverterCalls).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A descriptor without a converter type still converts without receiver dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullConverterTypeDescriptorConvertsWithoutReceiverDispatch()
    {
        var state = new SchemaAssignmentState(accepts: false, handled: false, blocked: false) { NullConverterType = true };
        var schema = new SchemaAssignmentContext(state);
        var root = new SchemaAssignmentRoot(state);
        var destination = schema.GetXamlType(typeof(object));
        var member = new SchemaAssignmentMember(schema, state, destination);
        var input = new SchemaAssignmentInput();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            StartSchemaAssignment(writer, schema, member, input);
            state.SourceLookups = 0;
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(member.TypeConverter!.ConverterType).IsNull();
            await Assert.That(member.TypeConverter == XamlLanguage.Object.TypeConverter).IsFalse();
            await Assert.That(state.SourceLookups).IsEqualTo(1);
            await Assert.That(state.AssignabilityCalls).IsEqualTo(1);
            await Assert.That(state.AssignmentTarget).IsSameReferenceAs(destination);
            await Assert.That(state.DescriptorCalls).IsEqualTo(1);
            await Assert.That(state.HandlerCalls).IsEqualTo(0);
            await Assert.That(state.ConverterCalls).IsEqualTo(1);
            await Assert.That(state.ConverterInput).IsSameReferenceAs(input);
            await Assert.That(state.SetterCalls).IsEqualTo(1);
            await Assert.That(state.Assigned).IsSameReferenceAs(state.Converted);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the root, member and original scalar, leaving EndMember pending.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The scalar input.</param>
    private static void StartSchemaAssignment(XamlObjectWriter writer, XamlSchemaContext schema, XamlMember member, object? value)
    {
        writer.WriteStartObject(schema.GetXamlType(typeof(SchemaAssignmentRoot)));
        writer.WriteStartMember(member);
        writer.WriteValue(value);
    }

    /// <summary>Stores one schema assignment scenario's observations.</summary>
    /// <param name="accepts">Whether the source schema type accepts the destination.</param>
    /// <param name="handled">Whether the receiver consumes conversion.</param>
    /// <param name="blocked">Whether schema lookup blocks the input type.</param>
    public sealed class SchemaAssignmentState(bool accepts, bool handled, bool blocked)
    {
        /// <summary>Gets the schema assignment decision.</summary>
        public bool Accepts { get; } = accepts;

        /// <summary>Gets whether the receiver handles conversion.</summary>
        public bool Handled { get; } = handled;

        /// <summary>Gets whether source schema lookup is blocked.</summary>
        public bool Blocked { get; } = blocked;

        /// <summary>Gets or sets the failure raised by source assignability.</summary>
        public InvalidOperationException? AssignabilityFailure { get; set; }

        /// <summary>Gets or sets whether the converter descriptor has no implementation type.</summary>
        public bool NullConverterType { get; set; }

        /// <summary>Gets the distinct converted result.</summary>
        public object Converted { get; } = new();

        /// <summary>Gets or sets the assigned value.</summary>
        public object? Assigned { get; set; }

        /// <summary>Gets or sets the target passed to source assignability.</summary>
        public XamlType? AssignmentTarget { get; set; }

        /// <summary>Gets or sets the converter offered to the handler.</summary>
        public TypeConverter? HandlerConverter { get; set; }

        /// <summary>Gets or sets the converter instance created by the descriptor.</summary>
        public TypeConverter? Converter { get; set; }

        /// <summary>Gets or sets the input supplied to conversion.</summary>
        public object? ConverterInput { get; set; }

        /// <summary>Gets or sets the handler input value.</summary>
        public object? HandlerValue { get; set; }

        /// <summary>Gets or sets the handler target object.</summary>
        public object? HandlerTarget { get; set; }

        /// <summary>Gets or sets the handler service context.</summary>
        public ITypeDescriptorContext? HandlerContext { get; set; }

        /// <summary>Gets or sets input runtime-type lookups.</summary>
        public int SourceLookups { get; set; }

        /// <summary>Gets or sets string runtime-type lookups.</summary>
        public int StringLookups { get; set; }

        /// <summary>Gets or sets source assignability checks.</summary>
        public int AssignabilityCalls { get; set; }

        /// <summary>Gets or sets converter descriptor calls.</summary>
        public int DescriptorCalls { get; set; }

        /// <summary>Gets or sets receiver calls.</summary>
        public int HandlerCalls { get; set; }

        /// <summary>Gets or sets conversion calls.</summary>
        public int ConverterCalls { get; set; }

        /// <summary>Gets or sets setter calls.</summary>
        public int SetterCalls { get; set; }
    }

    /// <summary>Provides a scalar source whose XAML assignability is customized.</summary>
    public sealed class SchemaAssignmentInput
    {
        /// <summary>Gets or sets a source marker.</summary>
        public object? Marker { get; set; }
    }

    /// <summary>Provides a destination CLR type incompatible with the scalar source.</summary>
    public sealed class SchemaAssignmentDestination
    {
        /// <summary>Gets or sets a destination marker.</summary>
        public object? Marker { get; set; }
    }

    /// <summary>Provides an object-valued property that can receive either observed value.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class SchemaAssignmentRoot(SchemaAssignmentState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public SchemaAssignmentState State { get; } = state;

        /// <summary>Gets or sets the assigned value.</summary>
        public object? Value
        {
            get => State.Assigned;
            set
            {
                State.SetterCalls++;
                State.Assigned = value;
            }
        }
    }

    /// <summary>Overrides input and root schema types for one test.</summary>
    /// <param name="state">The per-test observations.</param>
    private sealed class SchemaAssignmentContext(SchemaAssignmentState state) : XamlSchemaContext
    {
        /// <summary>The cached root type.</summary>
        private SchemaAssignmentRootType? _root;

        /// <summary>The cached input type.</summary>
        private SchemaAssignmentSourceType? _source;

        /// <inheritdoc/>
        public override XamlType GetXamlType(Type type)
        {
            if (type == typeof(SchemaAssignmentInput))
            {
                state.SourceLookups++;
                return state.Blocked ? null! : (_source ??= new(this, state));
            }

            if (type == typeof(SchemaAssignmentRoot))
            {
                return _root ??= new(this, state);
            }

            if (type == typeof(string))
            {
                state.StringLookups++;
            }

            return base.GetXamlType(type);
        }
    }

    /// <summary>Reports per-test source assignability.</summary>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class SchemaAssignmentSourceType(XamlSchemaContext schema, SchemaAssignmentState state)
        : XamlType(typeof(SchemaAssignmentInput), schema)
    {
        /// <inheritdoc/>
        public override bool CanAssignTo(XamlType xamlType)
        {
            state.AssignabilityCalls++;
            state.AssignmentTarget = xamlType;
            if (state.AssignabilityFailure is { } failure)
            {
                throw failure;
            }

            return state.Accepts;
        }
    }

    /// <summary>Reports a receiver that observes converter dispatch.</summary>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class SchemaAssignmentRootType(XamlSchemaContext schema, SchemaAssignmentState state)
        : XamlType(typeof(SchemaAssignmentRoot), schema)
    {
        /// <inheritdoc/>
        protected override EventHandler<XamlSetTypeConverterEventArgs> LookupSetTypeConverterHandler() => Receive;

        /// <summary>Records and optionally handles the converter request.</summary>
        /// <param name="sender">The receiving root.</param>
        /// <param name="args">The converter request.</param>
        private void Receive(object? sender, XamlSetTypeConverterEventArgs args)
        {
            state.HandlerCalls++;
            state.HandlerValue = args.Value;
            state.HandlerTarget = sender;
            state.HandlerConverter = args.TypeConverter;
            state.HandlerContext = args.ServiceProvider;
            args.Handled = state.Handled;
        }
    }

    /// <summary>Reports the selected schema destination and converter on a reflected property.</summary>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="destination">The reported destination schema type.</param>
    private sealed class SchemaAssignmentMember(XamlSchemaContext schema, SchemaAssignmentState state, XamlType destination)
        : XamlMember(typeof(SchemaAssignmentRoot).GetProperty(nameof(SchemaAssignmentRoot.Value))!, schema)
    {
        /// <summary>The per-member converter descriptor.</summary>
        private SchemaAssignmentDescriptor? _descriptor;

        /// <inheritdoc/>
        protected override XamlType LookupType() => destination;

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => _descriptor ??= new(destination, state, state.NullConverterType);
    }

    /// <summary>Supplies an observed converter for one member.</summary>
    /// <param name="destination">The reported destination schema type.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="nullConverterType">Whether the descriptor omits the converter type.</param>
    private sealed class SchemaAssignmentDescriptor(XamlType destination, SchemaAssignmentState state, bool nullConverterType)
        : XamlValueConverter<TypeConverter>(nullConverterType ? null! : typeof(SchemaAssignmentConverter), destination, "schema-assignment-observed")
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance()
        {
            state.DescriptorCalls++;
            var converter = new SchemaAssignmentConverter(state);
            state.Converter = converter;
            return converter;
        }
    }

    /// <summary>Returns the test's distinct converted value.</summary>
    /// <param name="state">The per-test observations.</param>
    private sealed class SchemaAssignmentConverter(SchemaAssignmentState state) : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(SchemaAssignmentInput) || sourceType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            state.ConverterCalls++;
            state.ConverterInput = value;
            return state.Converted;
        }
    }
}
