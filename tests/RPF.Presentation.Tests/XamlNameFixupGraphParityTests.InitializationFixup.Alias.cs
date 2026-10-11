// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks initialization-token name handling against WPF writer lines 548-554 and 1625-1631.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The text that starts pending alias initialization.</summary>
    private const string PendingAliasInitialization = "pending";

    /// <summary>The name assigned through the converted alias.</summary>
    private const string ConvertedAliasName = "converted";

    /// <summary>A name directive still converts and assigns its alias on the pending token.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationFixupNameStillConvertsAndSetsAlias()
    {
        var state = new InitializationAliasState();
        using var writer = new XamlObjectWriter(new());
        writer.WriteStartObject(new InitializationAliasType(writer.SchemaContext, state));
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(PendingAliasInitialization);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(ConvertedAliasName);
        writer.WriteEndMember();
        await Assert.That(state.AliasConversions).IsEqualTo(1);
        await Assert.That(state.AssignedInstance).IsSameReferenceAs(state.Token);
        await Assert.That(state.AssignedValue).IsSameReferenceAs(state.ConvertedAlias);
        await Assert.That(writer.RootNameScope.FindName(ConvertedAliasName)).IsNull();
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
        await Assert.That(writer.RootNameScope.FindName(ConvertedAliasName)).IsSameReferenceAs(state.Result);
    }

    /// <summary>An ordinary alias property is rejected after type-converted initialization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationFixupRejectsOrdinaryAliasProperty()
    {
        var state = new InitializationAliasState();
        using var writer = new XamlObjectWriter(new());
        var type = new InitializationAliasType(writer.SchemaContext, state);
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(PendingAliasInitialization);
        writer.WriteEndMember();
        await Assert.That(() => writer.WriteStartMember(type.Alias)).Throws<XamlObjectWriterException>();
        await Assert.That(state.AliasConversions).IsEqualTo(0);
        writer.Clear();
    }

    /// <summary>WPF lines 548-554 save the name only for tokens requiring converter replay.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializationDirectFixupDoesNotRegisterItsName()
    {
        var state = new InitializationAliasState { Direct = true };
        using var writer = new XamlObjectWriter(new());
        var rootType = writer.SchemaContext.GetXamlType(typeof(InitializationFixupRoot));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(InitializationFixupRoot.Reference)));
        writer.WriteStartObject(new InitializationAliasType(writer.SchemaContext, state));
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(PendingAliasInitialization);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(ConvertedAliasName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteStartMember(rootType.GetMember(nameof(InitializationFixupRoot.Trigger)));
        writer.WriteStartObject(XamlLanguage.Object);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(RequestedName);
        writer.WriteEndMember();
        var expected = writer.RootNameScope.FindName(RequestedName);
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(((InitializationFixupRoot)writer.Result).Reference).IsSameReferenceAs(expected);
        await Assert.That(state.Calls).IsEqualTo(1);
        await Assert.That(writer.RootNameScope.FindName(ConvertedAliasName)).IsNull();
    }

    /// <summary>Provides a real alias property for custom invocation.</summary>
    public sealed class InitializationAliasValue
    {
        /// <summary>Gets or sets its name alias.</summary>
        public object? Name { get; set; }
    }

    /// <summary>Retains observations local to one writer.</summary>
    private sealed class InitializationAliasState
    {
        /// <summary>Gets a value indicating whether the token resolves directly.</summary>
        public bool Direct { get; init; }

        /// <summary>Gets or sets the number of initialization conversions.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the number of alias conversions.</summary>
        public int AliasConversions { get; set; }

        /// <summary>Gets or sets the pending initialization token.</summary>
        public object? Token { get; set; }

        /// <summary>Gets or sets the instance receiving the alias.</summary>
        public object? AssignedInstance { get; set; }

        /// <summary>Gets or sets the assigned alias value.</summary>
        public object? AssignedValue { get; set; }

        /// <summary>Gets the converted alias value.</summary>
        public object ConvertedAlias { get; } = new();

        /// <summary>Gets the resolved initialization result.</summary>
        public InitializationAliasValue Result { get; } = new();
    }

    /// <summary>Supplies test-local initialization conversion and the name alias.</summary>
    private sealed class InitializationAliasType : XamlType
    {
        /// <summary>The observations retained for this writer.</summary>
        private readonly InitializationAliasState _state;

        /// <summary>Initializes a new instance of the <see cref="InitializationAliasType"/> class.</summary>
        /// <param name="schema">The writer schema context.</param>
        /// <param name="state">The writer observations.</param>
        public InitializationAliasType(XamlSchemaContext schema, InitializationAliasState state)
            : base(typeof(InitializationAliasValue), schema)
        {
            _state = state;
            Alias = new InitializationAliasMember(schema, state);
        }

        /// <summary>Gets the name alias member.</summary>
        public XamlMember Alias { get; }

        /// <inheritdoc/>
        protected override XamlMember LookupAliasedProperty(XamlDirective directive)
            => directive == XamlLanguage.Name ? Alias : base.LookupAliasedProperty(directive);

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter()
            => new InitializationAliasDescriptor(this, _state, false);
    }

    /// <summary>Captures alias assignment without imposing a CLR target-type restriction on the token.</summary>
    /// <param name="schema">The writer schema context.</param>
    /// <param name="state">The writer observations.</param>
    private sealed class InitializationAliasMember(XamlSchemaContext schema, InitializationAliasState state)
        : XamlMember(typeof(InitializationAliasValue).GetProperty(nameof(InitializationAliasValue.Name))!, schema)
    {
        /// <inheritdoc/>
        protected override XamlMemberInvoker LookupInvoker() => new InitializationAliasInvoker(this, state);

        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter()
            => new InitializationAliasDescriptor(Type, state, true);
    }

    /// <summary>Records the instance and value passed to the alias setter.</summary>
    /// <param name="member">The alias member.</param>
    /// <param name="state">The writer observations.</param>
    private sealed class InitializationAliasInvoker(XamlMember member, InitializationAliasState state) : XamlMemberInvoker(member)
    {
        /// <inheritdoc/>
        public override void SetValue(object instance, object value)
        {
            state.AssignedInstance = instance;
            state.AssignedValue = value;
        }
    }

    /// <summary>Creates a converter for initialization or alias assignment.</summary>
    /// <param name="type">The converted XAML type.</param>
    /// <param name="state">The writer observations.</param>
    /// <param name="alias">Whether to convert the alias value.</param>
    private sealed class InitializationAliasDescriptor(XamlType type, InitializationAliasState state, bool alias)
        : XamlValueConverter<TypeConverter>(typeof(InitializationAliasConverter), type)
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance() => new InitializationAliasConverter(state, alias);
    }

    /// <summary>Returns pending initialization tokens and converted alias values.</summary>
    /// <param name="state">The writer observations.</param>
    /// <param name="alias">Whether to convert the alias value.</param>
    private sealed class InitializationAliasConverter(InitializationAliasState state, bool alias) : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (alias)
            {
                state.AliasConversions++;
                return state.ConvertedAlias;
            }

            state.Calls++;
            if (state.Calls == 1)
            {
                var resolver = (IXamlNameResolver)context!.GetService(typeof(IXamlNameResolver))!;
                state.Token = resolver.GetFixupToken([RequestedName], state.Direct);
                return state.Token;
            }

            return state.Result;
        }
    }
}
