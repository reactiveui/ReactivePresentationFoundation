// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises public static markup values and the independently observed metadata/conversion policies.</summary>
[NotInParallel]
public sealed partial class StaticExtensionTests
{
    /// <summary>Default state and rejected null assignments preserve the public member/type contract.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task StateAndNullBoundaries()
    {
        var empty = new StaticExtension();
        Require(empty.Member is null && empty.MemberType is null, "Default construction leaves both values unset.");
        Require(Capture(static () => _ = new StaticExtension(null!)) is ArgumentNullException { ParamName: "member" }, "Constructor names member.");
        var extension = Typed(nameof(Members.Reference));
        Require(Capture(() => extension.Member = null!) is ArgumentNullException { ParamName: "value" }, "Member setter names value.");
        Require(Capture(() => extension.MemberType = null!) is ArgumentNullException { ParamName: "value" }, "Type setter names value.");
        Require(extension.Member == nameof(Members.Reference) && extension.MemberType == typeof(Members), "Failed setters preserve state.");
        Require(Capture(() => empty.ProvideValue(null!)) is InvalidOperationException, "Unset member wins before provider validation.");
        Require(Capture(static () => Qualified().ProvideValue(null!)) is ArgumentNullException { ParamName: "serviceProvider" }, "Qualified work needs services.");
        Require(ReferenceEquals(extension.ProvideValue(null!), Members.Reference), "An explicit type bypasses null services.");
        return Task.CompletedTask;
    }

    /// <summary>Static fields, properties and boxed/null values retain ordinary reflection behavior.</summary>
    /// <param name="member">The selected public member.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(nameof(Members.Reference))]
    [Arguments(nameof(Members.Number))]
    [Arguments(nameof(Members.NullValue))]
    [Arguments(nameof(Members.Property))]
    public Task TypedValues(string member)
    {
        Members.Reset();
        var value = Typed(member).ProvideValue(null!);
        var matches = member switch
        {
            nameof(Members.Number) => value is SampleNumber,
            nameof(Members.NullValue) => value is null,
            _ => ReferenceEquals(value, Members.Reference),
        };
        Require(matches, "The selected value retains reference, integer or null identity.");
        Require(Members.Reads == (member == nameof(Members.Property) ? 1 : 0), "Only the selected getter executes.");
        return Task.CompletedTask;
    }

    /// <summary>The resolver route supplies its qualified type text once without caching the provider.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ResolverAndGetterRepeat()
    {
        Members.Reset();
        var services = new Services(typeof(Members));
        var extension = new StaticExtension("probe:Members.Property");
        Require(ReferenceEquals(extension.ProvideValue(services), Members.Reference), "First getter value.");
        Require(ReferenceEquals(extension.ProvideValue(services), Members.Reference), "Second getter value.");
        Require(services.ServiceCalls == RepeatedCalls && services.ResolveCalls == RepeatedCalls && services.LastName == "probe:Members", "Each call uses current services.");
        Require(Members.Reads == RepeatedCalls && extension.MemberType is null, "Getter executes twice without changing explicit type state.");
        var nested = new Services(typeof(Members.Nested));
        Require(ReferenceEquals(new StaticExtension("probe:Members+Nested.Reference").ProvideValue(nested), Members.Reference), "Nested type is resolver-owned.");
        Require(nested.LastName == "probe:Members+Nested", "Nested type spelling reaches the resolver unchanged.");
        return Task.CompletedTask;
    }

    /// <summary>Public lookup gives fields hierarchy priority and permits a readable public property with a private own getter.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "Reflection executes the selected private getter and changes its actual counter.")]
    public Task FieldAndPropertyHierarchy()
    {
        Require(Typed(nameof(Members.Number), typeof(DerivedMembers)).ProvideValue(null!) is DerivedNumber, "Derived field wins same-kind hiding.");
        Require(ReferenceEquals(Typed(nameof(Members.Reference), typeof(DerivedMembers)).ProvideValue(null!), Members.Reference), "Inherited public field.");
        Members.Reset();
        Require(ReferenceEquals(Typed(nameof(Members.Property), typeof(DerivedMembers)).ProvideValue(null!), Members.Reference), "Inherited public property.");
        Require(Typed("Conflict", typeof(DerivedProperty)).ProvideValue(null!) is BaseFieldNumber, "Base field wins over a hidden derived property.");
        Require(Typed("Conflict", typeof(DerivedField)).ProvideValue(null!) is DerivedFieldNumber, "Derived field wins over inherited property.");
        PrivateGetter.Reads = 0;
        Require(Typed(nameof(PrivateGetter.Restricted), typeof(PrivateGetter)).ProvideValue(null!) is PrivateGetterNumber, "Public property allows private own getter.");
        Require(PrivateGetter.Reads == 1, "The private own getter actually ran.");
        foreach (var member in new[] { "Hidden", nameof(Members.Instance), nameof(Members.WriteOnly), "Missing" })
        {
            Require(Capture(() => Typed(member).ProvideValue(null!)) is ArgumentException { ParamName: null }, "Unsupported static lookup has no parameter name.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Named, combined and numeric enum values follow the observed public behavior.</summary>
    /// <param name="member">The enum text.</param>
    /// <param name="expected">The observed underlying value.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("A", 1)]
    [Arguments("A, B", 3)]
    [Arguments("1", 1)]
    public Task EnumValues(string member, int expected)
    {
        Require(Typed(member, typeof(SampleOptions)).ProvideValue(null!) is SampleOptions value && (int)value == expected, "Enum text retains its value.");
        Require(Capture(static () => Typed("Missing", typeof(SampleOptions)).ProvideValue(null!)) is ArgumentException { ParamName: null }, "Bad enum text remains an argument error.");
        return Task.CompletedTask;
    }

    /// <summary>Reference-visible and verified runtime-only metadata stay separately identifiable.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task RuntimeMetadataAndBaseSlot()
    {
        var type = typeof(StaticExtension);
        Require(!type.IsSealed && type.BaseType == typeof(MarkupExtension), "The canonical class remains open.");
        MarkupExtension extension = new OverrideExtension();
        Require(extension.ProvideValue(null!) is SampleNumber, "ProvideValue retains the inherited virtual slot.");
        var provide = type.GetMethod(nameof(StaticExtension.ProvideValue))!;
        Require(provide.GetBaseDefinition().DeclaringType == typeof(MarkupExtension) && !provide.IsFinal, "Override reuses the base slot.");
        Require(type.GetCustomAttribute<MarkupExtensionReturnTypeAttribute>()!.ReturnType == typeof(object), "Reference return-type attribute.");
        Require(type.GetCustomAttribute<TypeForwardedFromAttribute>()!.AssemblyFullName == ForwardedAssembly, "Verified runtime history attribute.");
        var member = type.GetProperty(nameof(StaticExtension.Member))!;
        Require(member.GetCustomAttribute<ConstructorArgumentAttribute>()!.ArgumentName == "member", "Canonical constructor argument metadata.");
        CustomAttributeData? defaultValue = null;
        foreach (var attribute in type.GetProperty(nameof(StaticExtension.MemberType))!.GetCustomAttributesData())
        {
            if (attribute.AttributeType == typeof(DefaultValueAttribute))
            {
                Require(defaultValue is null, "Only one DefaultValue attribute exists.");
                defaultValue = attribute;
            }
        }

        Require(defaultValue is not null, "The DefaultValue attribute exists.");
        var parameters = defaultValue.Constructor.GetParameters();
        Require(
            parameters.Length == 1 && parameters[0].ParameterType == typeof(string)
                && defaultValue.ConstructorArguments.Count == 1 && defaultValue.ConstructorArguments[0].Value is null,
            "DefaultValue retains the string-null overload.");
        return Task.CompletedTask;
    }

    /// <summary>Public discovery reaches the internal converter and exposes the current-member constructor descriptor without invoking it.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DescriptorAndBaseConversion()
    {
        var converter = TypeDescriptor.GetConverter(typeof(StaticExtension));
        Require(converter.GetType().FullName == "System.Windows.Markup.StaticExtensionConverter" && !converter.GetType().IsVisible, "Actual attributed converter.");
        Require(converter.CanConvertTo(typeof(InstanceDescriptor)) && converter.CanConvertFrom(typeof(InstanceDescriptor)), "Descriptor/base capabilities.");
        Require(!converter.CanConvertFrom(typeof(string)) && converter.CanConvertTo(typeof(string)), "Base string capabilities remain available.");
        foreach (var extension in new[] { new StaticExtension(), new StaticExtension(string.Empty), Typed(nameof(Members.Reference)) })
        {
            var descriptor = converter.ConvertTo(null, CultureInfo.InvariantCulture, extension, typeof(InstanceDescriptor)) as InstanceDescriptor;
            Require(descriptor is not null, "A real descriptor is returned.");
            Require(
                descriptor.MemberInfo is ConstructorInfo { IsPublic: true } constructor && constructor.DeclaringType == typeof(StaticExtension),
                "Descriptor selects a public owned constructor.");
            var parameters = ((ConstructorInfo)descriptor.MemberInfo!).GetParameters();
            Require(parameters.Length == 1 && parameters[0].ParameterType == typeof(string), "Descriptor signature is string.");
            Require(descriptor.Arguments.Count == 1 && descriptor.IsComplete, "One current Member argument is complete.");
            foreach (var argument in descriptor.Arguments)
            {
                Require(Equals(argument, extension.Member), "Only current Member is serialized.");
            }
        }

        Require(Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(InstanceDescriptor))) is ArgumentException { ParamName: null }, "Null value error.");
        Require(Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new(), typeof(InstanceDescriptor))) is ArgumentException { ParamName: null }, "Wrong value error.");
        var destinationError = Capture(() => converter.ConvertTo(null, CultureInfo.InvariantCulture, new StaticExtension(), null!));
        Require(destinationError is ArgumentNullException { ParamName: "destinationType" }, "Null destination error.");
        Require(Capture(() => converter.ConvertFromInvariantString("probe:Members.Reference")) is NotSupportedException, "No added string parser.");
        return Task.CompletedTask;
    }
}
