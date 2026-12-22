// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies command conversion against the WPF 10.0.13 contract.</summary>
public sealed class CommandConverterTests
{
    /// <summary>A deliberately unknown command name.</summary>
    private const string InventedCommandName = "Invented";

    /// <summary>A numeric value unsupported by command conversion.</summary>
    private const int InvalidNumericValue = 42;

    /// <summary>Capability checks do not inherit TypeConverter's instance descriptor support.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapabilitiesRequireStringsAndKnownOwnerContext()
    {
        var converter = new CommandConverter();
        await Assert.That(converter.CanConvertFrom(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertFrom(null, typeof(object))).IsFalse();
        await Assert.That(converter.CanConvertFrom(null, null!)).IsFalse();
        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsFalse();
        await Assert.That(converter.CanConvertTo(new CommandConverterContext(ApplicationCommands.Copy), typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(new CommandConverterContext(new RoutedCommand(InventedCommandName, typeof(MediaCommands))), typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(new CommandConverterContext(new RoutedCommand("Custom", typeof(CommandConverterTests))), typeof(string))).IsFalse();
        await Assert.That(converter.CanConvertTo(new CommandConverterContext(ApplicationCommands.Copy), typeof(object))).IsFalse();
        await Assert.That(converter.CanConvertTo(new CommandConverterContext(ApplicationCommands.Copy), null!)).IsFalse();
    }

    /// <summary>Standard lookup is case sensitive, trims outer whitespace and uses WPF owner precedence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandardCommandsAndQualifiedNamesResolveWithoutContext()
    {
        var converter = new CommandConverter();
        await Assert.That(converter.ConvertFrom(" Copy ")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(converter.ConvertFrom("n:Ignored.Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(converter.ConvertFrom("a.b.c.Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(converter.ConvertFrom("Delete")).IsSameReferenceAs(ApplicationCommands.Delete);
        await Assert.That(converter.ConvertFrom("Stop")).IsSameReferenceAs(ApplicationCommands.Stop);
        await Assert.That(converter.ConvertFrom("MoveUp")).IsSameReferenceAs(ComponentCommands.MoveUp);
        await Assert.That(converter.ConvertFrom("BrowseBack")).IsSameReferenceAs(NavigationCommands.BrowseBack);
        await Assert.That(converter.ConvertFrom("ToggleBold")).IsSameReferenceAs(EditingCommands.ToggleBold);
        await Assert.That(converter.ConvertFrom("Play")).IsSameReferenceAs(MediaCommands.Play);
        await Assert.That(() => converter.ConvertFrom("copy")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(" ")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom("Copy.")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(InvalidNumericValue)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(null!)).Throws<NotSupportedException>();
        await Assert.That(converter.ConvertFrom(string.Empty)).IsNull();
    }

    /// <summary>Only the explicit owner is searched when XAML resolves a type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverReceivesLastDotPrefixAndRestrictsLookup()
    {
        var converter = new CommandConverter();
        var context = new CommandConverterContext(null, typeof(EditingCommands));
        await Assert.That(converter.ConvertFrom(context, null, " ns:Outer.Inner.Delete ")).IsSameReferenceAs(EditingCommands.Delete);
        await Assert.That(context.ResolvedName).IsEqualTo("ns:Outer.Inner");
        await Assert.That(() => converter.ConvertFrom(context, null, "ns:EditingCommands.Copy")).Throws<NotSupportedException>();
        context.ResolvedName = null;
        await Assert.That(converter.ConvertFrom(context, null, "Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(context.ResolvedName).IsNull();
    }

    /// <summary>All public standard commands round trip through qualified conversion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EveryPublicStandardCommandResolvesByExactOwner()
    {
        var converter = new CommandConverter();
        foreach (var owner in new[] { typeof(NavigationCommands), typeof(ApplicationCommands), typeof(ComponentCommands), typeof(EditingCommands), typeof(MediaCommands) })
        {
            var context = new CommandConverterContext(null, owner);
            foreach (var property in owner.GetProperties(BindingFlags.Public | BindingFlags.Static))
            {
                var command = (RoutedCommand)property.GetValue(null)!;
                await Assert.That(converter.ConvertFrom(context, null, $"owner.{property.Name}")).IsSameReferenceAs(command);
                await Assert.That(converter.ConvertTo(command, typeof(string))).IsEqualTo(command.Name);
            }
        }
    }

    /// <summary>Legacy editing commands remain accessible only through conversion.</summary>
    /// <param name="name">The internal WPF command name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ApplyFontSize")]
    [Arguments("ApplyFontFamily")]
    [Arguments("ApplyForeground")]
    [Arguments("ApplyBackground")]
    public async Task LegacyEditingCommandsMatchNativeWpf(string name)
    {
        var converter = new CommandConverter();
        var command = (RoutedUICommand)converter.ConvertFrom(name)!;
        await Assert.That(command.Name).IsEqualTo(name);
        await Assert.That(command.Text).IsEqualTo(name);
        await Assert.That(command.OwnerType).IsEqualTo(typeof(EditingCommands));
        await Assert.That(command.InputGestures.Count).IsEqualTo(0);
        await Assert.That(converter.ConvertFrom(new CommandConverterContext(null, typeof(EditingCommands)), null, $"owner.{name}")).IsSameReferenceAs(command);
        await Assert.That(typeof(EditingCommands).GetProperty(name)).IsNull();
    }

    /// <summary>Custom static members use public properties before fields and preserve getter failures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomOwnerMembersPreserveWpfReflectionSemantics()
    {
        RPF.XamlStaticMemberRegistry.Register(typeof(CommandConverterOwner));
        var context = new CommandConverterContext(null, typeof(CommandConverterOwner));
        var converter = new CommandConverter();
        await Assert.That(converter.ConvertFrom(context, null, "owner.Property")).IsSameReferenceAs(CommandConverterOwner.Property);
        await Assert.That(converter.ConvertFrom(context, null, "owner.Field")).IsSameReferenceAs(CommandConverterOwner.Field);
        await Assert.That(() => converter.ConvertFrom(context, null, "owner.WrongType")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(context, null, "owner.NullCommand")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(context, null, "owner.Copy")).Throws<NotSupportedException>();
        var error = await Assert.That(() => converter.ConvertFrom(context, null, "owner.Throwing")).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>WPF command reflection does not flatten inherited static members.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InheritedStaticCommandsAreNotDiscovered()
    {
        RPF.XamlStaticMemberRegistry.Register(typeof(CommandConverterDerivedOwner));
        var converter = new CommandConverter();
        var context = new CommandConverterContext(null, typeof(CommandConverterDerivedOwner));
        await Assert.That(() => converter.ConvertFrom(context, null, "owner.InheritedProperty")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(context, null, "owner.InheritedField")).Throws<NotSupportedException>();
        await Assert.That(new CommandConverterDerivedOwner().InstanceProperty).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(() => converter.ConvertFrom(context, null, "owner.InstanceProperty")).Throws<NotSupportedException>();
    }

    /// <summary>Command metadata exposes the canonical converter without a Core-to-Framework assembly reference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedCommandMetadataIdentifiesTheConverter()
    {
        var routed = typeof(RoutedCommand).GetCustomAttribute<TypeConverterAttribute>(false);
        var ui = typeof(RoutedUICommand).GetCustomAttribute<TypeConverterAttribute>(false);
        var binding = typeof(InputBinding).GetProperty(nameof(InputBinding.Command))!.GetCustomAttribute<TypeConverterAttribute>();
        await Assert.That(routed!.ConverterTypeName).IsEqualTo(ui!.ConverterTypeName);
        await Assert.That(routed.ConverterTypeName).IsEqualTo(binding!.ConverterTypeName);
        await Assert.That(TypeDescriptor.GetConverter(typeof(RoutedCommand))).IsTypeOf<CommandConverter>();
        await Assert.That(TypeDescriptor.GetConverter(typeof(RoutedUICommand))).IsTypeOf<CommandConverter>();
        await Assert.That(TypeDescriptor.GetProperties(typeof(InputBinding))[nameof(InputBinding.Command)]!.Converter).IsTypeOf<CommandConverter>();
    }

    /// <summary>Preserved custom metadata supports lookup while standard missing members remain unsupported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task RegisteredOnlyLookupUsesPreservedCustomMembers()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        RPF.XamlStaticMemberRegistry.Register(typeof(CommandConverterOwner));
        RPF.XamlStaticMemberRegistry.Register(typeof(CommandConverterDerivedOwner));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var converter = new CommandConverter();
            var custom = new CommandConverterContext(null, typeof(CommandConverterOwner));
            var inherited = new CommandConverterContext(null, typeof(CommandConverterDerivedOwner));
            var standard = new CommandConverterContext(null, typeof(EditingCommands));
            var unregistered = new CommandConverterContext(null, typeof(CommandConverterContext));
            await Assert.That(converter.ConvertFrom(custom, null, "owner.Property")).IsSameReferenceAs(CommandConverterOwner.Property);
            await Assert.That(converter.ConvertFrom(custom, null, "owner.Field")).IsSameReferenceAs(CommandConverterOwner.Field);
            await Assert.That(() => converter.ConvertFrom(inherited, null, "owner.InheritedProperty")).Throws<NotSupportedException>();
            await Assert.That(() => converter.ConvertFrom(standard, null, "owner.Copy")).Throws<NotSupportedException>();
            await Assert.That(() => converter.ConvertFrom(unregistered, null, "owner.Text")).Throws<NotSupportedException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>String conversion depends on value ownership and never on the context instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StringSerializationPreservesWpfEmptyFallback()
    {
        var converter = new CommandConverter();
        await Assert.That(converter.ConvertTo(null, CultureInfo.InvariantCulture, ApplicationCommands.Copy, typeof(string))).IsEqualTo("Copy");
        await Assert.That(converter.ConvertTo(null, null, new RoutedCommand(InventedCommandName, typeof(MediaCommands)), typeof(string))).IsEqualTo(InventedCommandName);
        await Assert.That(converter.ConvertTo(null, null, new RoutedCommand("Custom", typeof(CommandConverterTests)), typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(converter.ConvertTo(null, null, null, typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(converter.ConvertTo(null, null, InvalidNumericValue, typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(() => converter.ConvertTo(null, null, ApplicationCommands.Copy, typeof(int))).Throws<NotSupportedException>();
        var error = await Assert.That(() => converter.ConvertTo(null, null, null, null!)).Throws<ArgumentNullException>();
        await Assert.That(error!.ParamName).IsEqualTo("destinationType");
    }
}
