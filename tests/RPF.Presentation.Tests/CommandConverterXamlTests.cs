// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks command conversion through WPF XAML metadata.</summary>
public sealed class CommandConverterXamlTests
{
    /// <summary>Exposes the converter for command interfaces and command-valued members in the WPF schema.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WpfSchemaExposesCommandConverter()
    {
        Type contextType = typeof(FrameworkElement).Assembly.GetType("System.Windows.Baml2006.WpfSharedXamlSchemaContext", throwOnError: true)!;
        PropertyInfo instance = contextType.GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic)!;
        var schema = (XamlSchemaContext)instance.GetValue(null)!;
        var interfaceConverter = schema.GetXamlType(typeof(ICommand)).TypeConverter;
        var memberConverter = schema.GetXamlType(typeof(KeyBinding)).GetMember(nameof(KeyBinding.Command)).TypeConverter;

        await Assert.That(interfaceConverter.ConverterInstance).IsTypeOf<CommandConverter>();
        await Assert.That(memberConverter.ConverterInstance).IsTypeOf<CommandConverter>();
    }

    /// <summary>Uses an explicitly declared property converter instead of the command interface converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertyConverterOverridesCommandInterfaceConverter()
    {
        Type contextType = typeof(FrameworkElement).Assembly.GetType("System.Windows.Baml2006.WpfSharedXamlSchemaContext", throwOnError: true)!;
        PropertyInfo instance = contextType.GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic)!;
        var schema = (XamlSchemaContext)instance.GetValue(null)!;
        var converter = schema.GetXamlType(typeof(CustomCommandTarget)).GetMember(nameof(CustomCommandTarget.Command)).TypeConverter;

        await Assert.That(converter.ConverterInstance).IsTypeOf<CustomCommandConverter>();
    }

    /// <summary>Resolves standard command names in an input binding.</summary>
    /// <param name="name">The command text in the XAML attribute.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Copy")]
    [Arguments("ApplicationCommands.Copy")]
    [Arguments("EditingCommands.ApplyFontSize")]
    [Arguments("Slider.IncreaseLarge")]
    [Arguments("ScrollBar.PageDownCommand")]
    public async Task KeyBindingCommandUsesCommandConverter(string name)
    {
        var binding = (KeyBinding)WpfXamlReader.Parse($"<KeyBinding xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Command='{name}'/>");
        var expected = name switch
        {
            "EditingCommands.ApplyFontSize" => new CommandConverter().ConvertFrom("ApplyFontSize"),
            "Slider.IncreaseLarge" => System.Windows.Controls.Slider.IncreaseLarge,
            "ScrollBar.PageDownCommand" => System.Windows.Controls.Primitives.ScrollBar.PageDownCommand,
            _ => ApplicationCommands.Copy,
        };
        await Assert.That(binding.Command).IsSameReferenceAs(expected);
    }

    /// <summary>A built-in control command also resolves from XAML with reflection fallback disabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task KeyBindingControlCommandUsesRegisteredOnlyPath()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;

        // With the general switch off every registry fallback is off, so the key binding is registered the way an application registers it.
        XamlSchemaMemberRegistry.Register(typeof(KeyBinding));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var binding = (KeyBinding)WpfXamlReader.Parse("<KeyBinding xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Command='Slider.IncreaseLarge'/>");
            await Assert.That(binding.Command).IsSameReferenceAs(System.Windows.Controls.Slider.IncreaseLarge);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Exposes a dependency property with a custom command converter.</summary>
    public sealed class CustomCommandTarget : DependencyObject
    {
        /// <summary>Identifies the custom command property.</summary>
        public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(CustomCommandTarget), new((object?)null));

        /// <summary>Gets or sets the command.</summary>
        [TypeConverter(typeof(CustomCommandConverter))]
        public ICommand? Command
        {
            get => (ICommand?)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }
    }

    /// <summary>Distinguishes a custom property converter from the framework converter.</summary>
    public sealed class CustomCommandConverter : TypeConverter;
}
