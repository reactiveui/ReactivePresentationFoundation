// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how <see cref="CommandConverter"/> is discovered and how it finds commands without reflection over unknown types.</summary>
[NotInParallel]
public sealed class CommandConverterDiscoveryTests
{
    /// <summary>Verifies the BCL command interface resolves to the converter through the type descriptor.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CommandInterfaceResolvesToTheConverter()
    {
        await Assert.That(TypeDescriptor.GetConverter(typeof(ICommand))).IsTypeOf<CommandConverter>();
    }

    /// <summary>Verifies the commands of the framework resolve while reflection fallback is disabled.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FrameworkCommandsResolveWithoutReflectionFallback()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var converter = new CommandConverter();

            await Assert.That(converter.ConvertFrom("Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
            await Assert.That(converter.ConvertFrom("BrowseBack")).IsSameReferenceAs(NavigationCommands.BrowseBack);
            await Assert.That(converter.ConvertFrom("MoveToLineEnd")).IsSameReferenceAs(EditingCommands.MoveToLineEnd);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Built-in control commands resolve by their public member names with or without reflection fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ControlCommandsResolveWithoutRegisteredMetadata()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        (string Name, RoutedCommand Command)[] scrollCommands =
        [
            (nameof(ScrollBar.LineUpCommand), ScrollBar.LineUpCommand),
            (nameof(ScrollBar.LineDownCommand), ScrollBar.LineDownCommand),
            (nameof(ScrollBar.LineLeftCommand), ScrollBar.LineLeftCommand),
            (nameof(ScrollBar.LineRightCommand), ScrollBar.LineRightCommand),
            (nameof(ScrollBar.PageUpCommand), ScrollBar.PageUpCommand),
            (nameof(ScrollBar.PageDownCommand), ScrollBar.PageDownCommand),
            (nameof(ScrollBar.PageLeftCommand), ScrollBar.PageLeftCommand),
            (nameof(ScrollBar.PageRightCommand), ScrollBar.PageRightCommand),
            (nameof(ScrollBar.ScrollToEndCommand), ScrollBar.ScrollToEndCommand),
            (nameof(ScrollBar.ScrollToHomeCommand), ScrollBar.ScrollToHomeCommand),
            (nameof(ScrollBar.ScrollToRightEndCommand), ScrollBar.ScrollToRightEndCommand),
            (nameof(ScrollBar.ScrollToLeftEndCommand), ScrollBar.ScrollToLeftEndCommand),
            (nameof(ScrollBar.ScrollToTopCommand), ScrollBar.ScrollToTopCommand),
            (nameof(ScrollBar.ScrollToBottomCommand), ScrollBar.ScrollToBottomCommand),
            (nameof(ScrollBar.ScrollToHorizontalOffsetCommand), ScrollBar.ScrollToHorizontalOffsetCommand),
            (nameof(ScrollBar.ScrollToVerticalOffsetCommand), ScrollBar.ScrollToVerticalOffsetCommand),
            (nameof(ScrollBar.DeferScrollToHorizontalOffsetCommand), ScrollBar.DeferScrollToHorizontalOffsetCommand),
            (nameof(ScrollBar.DeferScrollToVerticalOffsetCommand), ScrollBar.DeferScrollToVerticalOffsetCommand),
            (nameof(ScrollBar.ScrollHereCommand), ScrollBar.ScrollHereCommand),
        ];
        (string Name, RoutedCommand Command)[] sliderCommands =
        [
            (nameof(Slider.DecreaseLarge), Slider.DecreaseLarge),
            (nameof(Slider.DecreaseSmall), Slider.DecreaseSmall),
            (nameof(Slider.IncreaseLarge), Slider.IncreaseLarge),
            (nameof(Slider.IncreaseSmall), Slider.IncreaseSmall),
            (nameof(Slider.MaximizeValue), Slider.MaximizeValue),
            (nameof(Slider.MinimizeValue), Slider.MinimizeValue),
        ];
        try
        {
            var converter = new CommandConverter();
            foreach (var fallback in new[] { false, true })
            {
                AppContext.SetSwitch(ReflectionSwitch, fallback);
                await CheckCommands(converter, typeof(ScrollBar), scrollCommands);
                await CheckCommands(converter, typeof(Slider), sliderCommands);
            }
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>The compiled-XAML resolver preserves standard and custom converter behavior without reflection fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledCommandResolverSupportsRegisteredOnlyCustomOwners()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(RPF.CompiledCommandResolver.Resolve("Copy", null)).IsSameReferenceAs(ApplicationCommands.Copy);
            await Assert.That(RPF.CompiledCommandResolver.Resolve(string.Empty, null)).IsNull();
            await Assert.That(RPF.CompiledCommandResolver.Resolve("Slider.IncreaseLarge", typeof(Slider))).IsSameReferenceAs(Slider.IncreaseLarge);
            await Assert.That(RPF.CompiledCommandResolver.Resolve("local:Owner.Property", typeof(CompiledOwner))).IsSameReferenceAs(CompiledOwner.Property);
            await Assert.That(RPF.CompiledCommandResolver.Resolve("local:Owner.Field", typeof(CompiledOwner))).IsSameReferenceAs(CompiledOwner.Field);
            await Assert.That(static () => RPF.CompiledCommandResolver.Resolve("local:Owner.Missing", typeof(CompiledOwner))).Throws<NotSupportedException>();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Checks command identity for each member of a control owner.</summary>
    /// <param name="converter">The converter.</param>
    /// <param name="owner">The resolved control owner.</param>
    /// <param name="commands">The public names and expected commands.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckCommands(CommandConverter converter, Type owner, (string Name, RoutedCommand Command)[] commands)
    {
        var context = new CommandConverterContext(null, owner);
        foreach (var (name, command) in commands)
        {
            await Assert.That(converter.ConvertFrom(context, null, $"owner.{name}")).IsSameReferenceAs(command);
        }
    }

    /// <summary>Provides custom static members for compiled command resolution.</summary>
    public static class CompiledOwner
    {
        /// <summary>A command field.</summary>
        public static readonly ICommand Field = new RoutedCommand(nameof(Field), typeof(CompiledOwner));

        /// <summary>Gets a command property.</summary>
        public static ICommand Property { get; } = new RoutedCommand(nameof(Property), typeof(CompiledOwner));
    }
}
