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
    /// <summary>The attribute name that the wrapping tests report.</summary>
    private const string CommandAttribute = "Command";

    /// <summary>The markup file that the wrapping tests report.</summary>
    private const string MarkupFile = "View.xaml";

    /// <summary>The line that the check of a missing member reports.</summary>
    private const int MissingLine = 7;

    /// <summary>The position that the check of a missing member reports.</summary>
    private const int MissingPosition = 13;

    /// <summary>The line that the check of an unknown name reports.</summary>
    private const int UnknownLine = 3;

    /// <summary>The position that the check of an unknown name reports.</summary>
    private const int UnknownPosition = 5;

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
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var converter = new CommandConverter();

            await Assert.That(converter.ConvertFrom("Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
            await Assert.That(converter.ConvertFrom("BrowseBack")).IsSameReferenceAs(NavigationCommands.BrowseBack);
            await Assert.That(converter.ConvertFrom("MoveToLineEnd")).IsSameReferenceAs(EditingCommands.MoveToLineEnd);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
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
                ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, fallback);
                await CheckCommands(converter, typeof(ScrollBar), scrollCommands);
                await CheckCommands(converter, typeof(Slider), sliderCommands);
            }
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>The compiled-XAML resolver preserves standard and custom converter behavior without reflection fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledCommandResolverSupportsRegisteredOnlyCustomOwners()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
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
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>The compiled-XAML resolver reports a literal that names no command as a parse error with the position, the file and the converter's exception inside.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledCommandResolverWrapsFailuresWithTheSourcePosition()
    {
        var missing = await Assert.That(static () => RPF.CompiledCommandResolver.Resolve("local:Owner.Missing", typeof(CompiledOwner), CommandAttribute, MarkupFile, MissingLine, MissingPosition))
            .Throws<System.Windows.Markup.XamlParseException>();
        var unknown = await Assert.That(static () => RPF.CompiledCommandResolver.Resolve("NoSuchCommand", null, CommandAttribute, MarkupFile, UnknownLine, UnknownPosition))
            .Throws<System.Windows.Markup.XamlParseException>();

        await Assert.That(missing?.LineNumber).IsEqualTo(MissingLine);
        await Assert.That(missing?.LinePosition).IsEqualTo(MissingPosition);
        await Assert.That(missing?.InnerException).IsTypeOf<NotSupportedException>();
        await Assert.That(missing?.Message).Contains("Cannot convert string 'local:Owner.Missing' in attribute 'Command' to object of type 'System.Windows.Input.ICommand'.");
        await Assert.That(missing?.Message).Contains($"Error in markup file '{MarkupFile}' Line {MissingLine} Position {MissingPosition}.");
        Uri expectedUri = new(MarkupFile, UriKind.RelativeOrAbsolute);
        await Assert.That(missing?.BaseUri).IsEqualTo(expectedUri);
        await Assert.That(unknown?.LineNumber).IsEqualTo(UnknownLine);
        await Assert.That(unknown?.Message).Contains("'NoSuchCommand'");
    }

    /// <summary>The wrapping resolver returns the commands that the plain one returns, and null for an empty literal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompiledCommandResolverWithContextResolvesLikeThePlainOne()
    {
        await Assert.That(RPF.CompiledCommandResolver.Resolve("Copy", null, CommandAttribute, MarkupFile, 1, 1)).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(RPF.CompiledCommandResolver.Resolve(string.Empty, null, CommandAttribute, MarkupFile, 1, 1)).IsNull();
        await Assert.That(RPF.CompiledCommandResolver.Resolve("local:Owner.Property", typeof(CompiledOwner), CommandAttribute, MarkupFile, 1, 1)).IsSameReferenceAs(CompiledOwner.Property);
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
