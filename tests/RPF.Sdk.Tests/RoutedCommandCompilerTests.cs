// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks ordered routed-command registrations, key bindings, and static command references.</summary>
public sealed class RoutedCommandCompilerTests
{
    /// <summary>Preserves command registration order and strongly typed preview and bubbling event adapters.</summary>
    /// <param name="owner">The collection's visual owner.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("Window")]
    [Arguments("UserControl")]
    public async Task CommandBindingsOrderedHandlersEmitCanonicalRegistrations(string owner)
    {
        var emitter = Emit($$"""
            <{{owner}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                       xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                       xmlns:local="clr-namespace:CommandFixture">
              <{{owner}}.CommandBindings>
                <CommandBinding Command="{x:Static local:Commands.Save}" PreviewCanExecute="PreviewSave"
                                CanExecute="CanSave" PreviewExecuted="PreviewExecute" Executed="Save" />
                <CommandBinding Command="{x:Static local:Commands.Clear}" Executed="Clear" />
              </{{owner}}.CommandBindings>
            </{{owner}}>
            """);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Input.CommandBinding(global::CommandFixture.Commands.Save)");
        await Assert.That(generated).Contains(".PreviewCanExecute += (rpfSender, rpfEventArgs) => this.PreviewSave(");
        await Assert.That(generated).Contains(".CanExecute += (rpfSender, rpfEventArgs) => this.CanSave(");
        await Assert.That(generated).Contains(".PreviewExecuted += (rpfSender, rpfEventArgs) => this.PreviewExecute(");
        await Assert.That(generated).Contains(".Executed += (rpfSender, rpfEventArgs) => this.Save(");
        var first = generated.IndexOf("rpf0.CommandBindings.Add(rpf1);", StringComparison.Ordinal);
        var second = generated.IndexOf("rpf0.CommandBindings.Add(rpf2);", StringComparison.Ordinal);
        await Assert.That(first).IsGreaterThan(-1);
        await Assert.That(second).IsGreaterThan(first);
    }

    /// <summary>Assigns key-binding attributes in order before insertion and preserves literal command parameters.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task InputBindingsCompositeModifiersAndParametersEmitOrderedKeyBindings()
    {
        var emitter = Emit("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:local="clr-namespace:CommandFixture">
              <UserControl.InputBindings>
                <KeyBinding Command="{x:Static local:Commands.Save}" Key="S" Modifiers="Control+Shift" CommandParameter="keyboard-save" />
                <KeyBinding Command="{x:Static Member=local:Commands.Clear}" Key="F8" />
                <KeyBinding Command="{x:Static local:Commands.Clear}" Key="Escape" />
              </UserControl.InputBindings>
            </UserControl>
            """);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("var rpf1 = new global::System.Windows.Input.KeyBinding();");
        await Assert.That(generated).Contains("rpf1.Command = global::CommandFixture.Commands.Save;");
        await Assert.That(generated).Contains("rpf1.Key = global::System.Windows.Input.Key.S;");
        await Assert.That(generated).Contains("rpf1.Modifiers = global::System.Windows.Input.ModifierKeys.Control | global::System.Windows.Input.ModifierKeys.Shift;");
        await Assert.That(generated).Contains("rpf1.CommandParameter = \"keyboard-save\";");
        await Assert.That(generated).Contains("rpf2.Key = global::System.Windows.Input.Key.F8;");
        await Assert.That(generated).Contains("rpf3.Key = global::System.Windows.Input.Key.Escape;");
        var first = generated.IndexOf("rpf0.InputBindings.Add(rpf1);", StringComparison.Ordinal);
        var second = generated.IndexOf("rpf0.InputBindings.Add(rpf2);", StringComparison.Ordinal);
        await Assert.That(first).IsGreaterThan(-1);
        await Assert.That(second).IsGreaterThan(first);
    }

    /// <summary>Allows empty or omitted commands and incomplete key gestures as XAML property assignments.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task KeyBindingsAllowEmptyCommandsAndUnmodifiedKeys()
    {
        var emitter = Emit("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Grid.InputBindings>
                <KeyBinding Command="" Key="A" />
                <KeyBinding Key="F9" />
                <KeyBinding Command="Copy" />
                <KeyBinding Modifiers="Control" />
              </Grid.InputBindings>
            </Grid>
            """);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("rpf1.Command = global::RPF.CompiledCommandResolver.Resolve(\"\", null, \"Command\", ");
        await Assert.That(generated).Contains("rpf1.Key = global::System.Windows.Input.Key.A;");
        await Assert.That(generated).Contains("rpf2.Key = global::System.Windows.Input.Key.F9;");
        await Assert.That(generated).Contains("rpf3.Command = global::RPF.CompiledCommandResolver.Resolve(\"Copy\", null, \"Command\", ");
        await Assert.That(generated).Contains("rpf4.Modifiers = global::System.Windows.Input.ModifierKeys.Control;");
        await Assert.That(generated).Contains("rpf0.InputBindings.Add(rpf4);");
    }

    /// <summary>Uses explicit canonical collection owners even when a custom control hides the CLR property.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task CanonicalOwnerCustomControlUsesDeclaredOwnerCast()
    {
        var emitter = Emit("""
            <local:Workspace xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:local="clr-namespace:CommandFixture">
              <UIElement.CommandBindings><CommandBinding Command="{x:Static local:Commands.Save}" /></UIElement.CommandBindings>
              <UIElement.InputBindings><KeyBinding Command="{x:Static local:Commands.Save}" Key="S" Modifiers="Control" /></UIElement.InputBindings>
            </local:Workspace>
            """);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("((global::System.Windows.UIElement)rpf0).CommandBindings.Add(rpf1);");
        await Assert.That(generated).Contains("((global::System.Windows.UIElement)rpf0).InputBindings.Add(rpf2);");
    }

    /// <summary>Resolves static command references directly on normal and template command sources.</summary>
    /// <param name="template">Whether the source belongs to a control template.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StaticCommandNormalAndTemplateSourcesUsesQualifiedMember(bool template)
    {
        var emitter = new XamlEmitter(new("RoutedCommands.xaml"));
        var root = Parse("""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:language="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:local="clr-namespace:CommandFixture"
                    Command="{language:Static local:Commands.Save}" CommandParameter="{language:Static local:Commands.Parameter}" />
            """);

        _ = emitter.Emit(root, null, template);

        var generated = emitter.Statements.ToString();
        var expected = template
            ? "rpf0.SetTemplateValue(global::System.Windows.Controls.Button.CommandProperty, global::CommandFixture.Commands.Save);"
            : "rpf0.Command = global::CommandFixture.Commands.Save;";
        await Assert.That(generated).Contains(expected);
        await Assert.That(generated).Contains("global::CommandFixture.Commands.Parameter");
    }

    /// <summary>Converts key names and modifier aliases consistently before generating typed expressions.</summary>
    /// <param name="key">The source key spelling.</param>
    /// <param name="expected">The canonical key field.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("s", "S")]
    [Arguments("5", "D5")]
    [Arguments("d2", "D2")]
    [Arguments("f24", "F24")]
    [Arguments("numpad1", "NumPad1")]
    [Arguments("PageDown", "PageDown")]
    public async Task KeyLiteralsKnownNamesEmitCanonicalFields(string key, string expected)
    {
        var emitter = Emit($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  xmlns:local="clr-namespace:CommandFixture">
              <Grid.InputBindings><KeyBinding Command="{x:Static local:Commands.Save}" Key="{{key}}" Modifiers="Ctrl+Win" /></Grid.InputBindings>
            </Grid>
            """);

        const string modifiers = "global::System.Windows.Input.ModifierKeys.Control | global::System.Windows.Input.ModifierKeys.Windows";
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains($".Key = global::System.Windows.Input.Key.{expected};");
        await Assert.That(generated).Contains($".Modifiers = {modifiers};");
    }

    /// <summary>Reports malformed collection and command declarations at their source location.</summary>
    /// <param name="content">The malformed command collection.</param>
    /// <param name="detail">The expected diagnostic detail.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("<Grid.CommandBindings><CommandBinding /></Grid.CommandBindings>", "requires a Command attribute")]
    [Arguments("<Grid.CommandBindings><CommandBinding Command=\"{Binding Save}\" /></Grid.CommandBindings>", "Unsupported command markup extension")]
    [Arguments("<Grid.CommandBindings><CommandBinding Command=\"{x:Static local:Commands.Save}\" Executed=\"Bad.Handler\" /></Grid.CommandBindings>", "requires a method name")]
    [Arguments("<Grid.CommandBindings><CommandBinding Command=\"{x:Static local:Commands.Save}\" Unknown=\"value\" /></Grid.CommandBindings>", "Unsupported CommandBinding attribute")]
    [Arguments("<Grid.CommandBindings><KeyBinding /></Grid.CommandBindings>", "requires canonical CommandBinding objects")]
    [Arguments("<Grid.InputBindings><CommandBinding /></Grid.InputBindings>", "requires canonical KeyBinding objects")]
    [Arguments("<Grid.CommandBindings>unexpected</Grid.CommandBindings>", "cannot contain text")]
    [Arguments("<Button.CommandBindings />", "require their owning element")]
    [Arguments("<Grid.CommandBindings /><Grid.CommandBindings />", "can be declared only once")]
    [Arguments("<Grid.InputBindings><KeyBinding Gesture=\"Ctrl+S\" /></Grid.InputBindings>", "Unsupported KeyBinding attribute")]
    [Arguments("<Grid.InputBindings><KeyBinding Command=\"{x:Static local:Commands.Save}\" Key=\"UnknownKey\" /></Grid.InputBindings>", "requires a defined keyboard key name")]
    [Arguments("<Grid.InputBindings><KeyBinding Command=\"{x:Static local:Commands.Save}\" Key=\"S\" Modifiers=\"Super\" /></Grid.InputBindings>", "KeyBinding.Modifiers requires")]
    [Arguments("<Grid.CommandBindings><CommandBinding Command=\"{x:Static local:Commands.Save}\"><Button /></CommandBinding></Grid.CommandBindings>", "does not support child elements")]
    public async Task InvalidCommandTreesReportSourceDiagnostics(string content, string detail)
    {
        var root = Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  xmlns:local="clr-namespace:CommandFixture">{{content}}</Grid>
            """);
        var emitter = new XamlEmitter(new("InvalidRoutedCommands.xaml"));

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("InvalidRoutedCommands.xaml(");
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Compiles plain command text on controls and command collection entries through the runtime converter.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task CommandLiteralsResolveOwnersInTheirXamlNamespace()
    {
        var emitter = Emit("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:ui="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:local="clr-namespace:CommandFixture">
              <Grid.CommandBindings><CommandBinding Command="local:Commands.Save" /></Grid.CommandBindings>
              <Grid.InputBindings><KeyBinding Command="Copy" Key="S" Modifiers="Control" /></Grid.InputBindings>
              <Button Command="Slider.IncreaseLarge" />
              <Button Command="ScrollBar.PageDownCommand" />
              <Button Command="ApplicationCommands.Copy" />
              <Button Command="EditingCommands.ApplyFontSize" />
              <Button Command="ui:Slider.IncreaseLarge" />
            </Grid>
            """);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("global::RPF.CompiledCommandResolver.Resolve(\"local:Commands.Save\", typeof(global::CommandFixture.Commands), \"Command\", ");
        await Assert.That(generated).Contains("global::RPF.CompiledCommandResolver.Resolve(\"Copy\", null, \"Command\", ");
        await Assert.That(generated).Contains("global::RPF.CompiledCommandResolver.Resolve(\"Slider.IncreaseLarge\", typeof(global::System.Windows.Controls.Slider), \"Command\", ");
        await Assert.That(generated).Contains("global::RPF.CompiledCommandResolver.Resolve(\"ScrollBar.PageDownCommand\", typeof(global::System.Windows.Controls.Primitives.ScrollBar), \"Command\", ");
        await Assert.That(generated).Contains("global::RPF.CompiledCommandResolver.Resolve(\"ApplicationCommands.Copy\", typeof(global::System.Windows.Input.ApplicationCommands), \"Command\", ");
        await Assert.That(generated).Contains("global::RPF.CompiledCommandResolver.Resolve(\"EditingCommands.ApplyFontSize\", typeof(global::System.Windows.Documents.EditingCommands), \"Command\", ");
        await Assert.That(generated).Contains("global::RPF.CompiledCommandResolver.Resolve(\"ui:Slider.IncreaseLarge\", typeof(global::System.Windows.Controls.Slider), \"Command\", ");
    }

    /// <summary>Reports unresolved namespace prefixes on command owners at the source attribute.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task CommandLiteralUnknownNamespaceIsRejected()
    {
        var root = Parse("""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Command="missing:Commands.Save" />
            """);
        var emitter = new XamlEmitter(new("InvalidCommandOwner.xaml"));
        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        await Assert.That(failure!.Message).Contains("InvalidCommandOwner.xaml(");
        await Assert.That(failure.Message).Contains("Unsupported XML namespace");
    }

    /// <summary>Rejects malformed static references instead of emitting invalid C# expressions.</summary>
    /// <param name="value">The invalid static extension.</param>
    /// <param name="detail">The expected source diagnostic.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("{x:Static local:Commands}", "requires a Type.Member reference")]
    [Arguments("{x:Static local:Commands.Save", "requires a type member and a closing brace")]
    [Arguments("{x:Static missing:Commands.Save}", "Unsupported XML namespace")]
    [Arguments("{local:Static local:Commands.Save}", "must use the XAML language namespace")]
    [Arguments("{x:Static local:Commands.Save, Extra=1}", "requires a Type.Member reference")]
    public async Task InvalidStaticMarkupReportSourceDiagnostics(string value, string detail)
    {
        var root = Parse($$"""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:local="clr-namespace:CommandFixture" Command="{{value}}" />
            """);
        var emitter = new XamlEmitter(new("InvalidStaticCommand.xaml"));

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("InvalidStaticCommand.xaml(");
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Emits a complete test declaration with source positions.</summary>
    /// <param name="source">The XAML source.</param>
    /// <returns>The generated output buffers.</returns>
    private static XamlEmitter Emit(string source)
    {
        var emitter = new XamlEmitter(new("RoutedCommands.xaml"));
        _ = emitter.Emit(Parse(source), null, false);
        return emitter;
    }

    /// <summary>Parses a declaration while preserving diagnostic line information.</summary>
    /// <param name="source">The declaration text.</param>
    /// <returns>The source root.</returns>
    private static XamlElement Parse(string source) => XamlDocument.Parse(source);
}
