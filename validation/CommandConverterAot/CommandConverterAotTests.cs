// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Markup;

namespace CommandConverterAot;

/// <summary>Converts command text through <see cref="CommandConverter"/> in a Native AOT executable with reflection fallback off.</summary>
public sealed class CommandConverterAotTests
{
    /// <summary>The XAML namespace of the presentation elements.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Registers the schema members of the XAML elements that the tests load.</summary>
    static CommandConverterAotTests()
    {
        RPF.XamlSchemaMemberRegistry.Register(typeof(KeyBinding));
        RPF.XamlCollectionSchemaRegistry.Register(typeof(string));
    }

    /// <summary>Standard commands convert with and without an owner type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandardCommandsConvert()
    {
        var converter = new CommandConverter();
        var copyContext = new OwnerContext(typeof(ApplicationCommands));

        await Assert.That(converter.ConvertFrom("Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(converter.ConvertFrom(copyContext, CultureInfo.InvariantCulture, "ApplicationCommands.Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(converter.ConvertFrom("BrowseBack")).IsSameReferenceAs(NavigationCommands.BrowseBack);
        await Assert.That(converter.ConvertFrom("ToggleBold")).IsSameReferenceAs(EditingCommands.ToggleBold);
        await Assert.That(converter.ConvertFrom("Play")).IsSameReferenceAs(MediaCommands.Play);
        await Assert.That(converter.ConvertTo(ApplicationCommands.Copy, typeof(string))).IsEqualTo("Copy");
    }

    /// <summary>The documented public control commands convert through the control owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ControlCommandsConvert()
    {
        var converter = new CommandConverter();

        var slider = new OwnerContext(typeof(Slider));
        var scrollBar = new OwnerContext(typeof(ScrollBar));

        await Assert.That(converter.ConvertFrom(slider, null, "Slider.IncreaseLarge")).IsSameReferenceAs(Slider.IncreaseLarge);
        await Assert.That(converter.ConvertFrom(scrollBar, null, "ScrollBar.PageDownCommand")).IsSameReferenceAs(ScrollBar.PageDownCommand);
    }

    /// <summary>The generator registers owners of the application, so a field and a property resolve by name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedRegistrationResolvesCustomOwners()
    {
        var converter = new CommandConverter();
        var owner = new OwnerContext(typeof(AppCommands));

        var save = (RoutedUICommand?)converter.ConvertFrom(owner, null, "local:AppCommands.Save");
        var export = (RoutedUICommand?)converter.ConvertFrom(owner, null, "local:AppCommands.Export");
        var run = converter.ConvertFrom(new OwnerContext(InternalCommandsType()), null, "InternalCommands.Run") as RoutedCommand;

        await Assert.That(save?.Name).IsEqualTo("Save");
        await Assert.That(export?.Name).IsEqualTo("Export");
        await Assert.That(run?.Name).IsEqualTo("Run");
        await Assert.That(owner.ResolvedName).IsEqualTo("local:AppCommands");
    }

    /// <summary>A missing member, a member that is no command and an owner that was not registered are refused.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnresolvableTextIsRefused()
    {
        var converter = new CommandConverter();

        await Assert.That(() => converter.ConvertFrom(new OwnerContext(typeof(AppCommands)), null, "AppCommands.Missing")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(new OwnerContext(typeof(NotCommands)), null, "NotCommands.Text")).Throws<InvalidOperationException>();
        await Assert.That(() => converter.ConvertFrom("NoSuchCommand")).Throws<NotSupportedException>();
    }

    /// <summary>XAML text converts a standard command name and a qualified one.</summary>
    /// <param name="name">The command text.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Copy")]
    [Arguments("ApplicationCommands.Copy")]
    public async Task XamlConvertsStandardCommands(string name)
    {
        var binding = (KeyBinding)XamlReader.Parse($"<KeyBinding xmlns='{PresentationNamespace}' Command='{name}'/>");

        await Assert.That(binding.Command).IsSameReferenceAs(ApplicationCommands.Copy);
    }

    /// <summary>XAML text converts the command of a control and the commands of a custom owner of the application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlConvertsControlAndCustomCommands()
    {
        const string Local = "xmlns:local='urn:rpf:command-converter-aot'";
        var slider = (KeyBinding)XamlReader.Parse($"<KeyBinding xmlns='{PresentationNamespace}' Command='Slider.IncreaseLarge'/>");
        var field = (KeyBinding)XamlReader.Parse($"<KeyBinding xmlns='{PresentationNamespace}' {Local} Command='local:AppCommands.Save'/>");
        var property = (KeyBinding)XamlReader.Parse($"<KeyBinding xmlns='{PresentationNamespace}' {Local} Command='local:AppCommands.Export'/>");

        await Assert.That(slider.Command).IsSameReferenceAs(Slider.IncreaseLarge);
        await Assert.That(((RoutedUICommand)field.Command).Name).IsEqualTo("Save");
        await Assert.That(((RoutedUICommand)property.Command).Name).IsEqualTo("Export");
    }

    /// <summary>XAML text that names no command fails to load.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlRefusesAnUnknownCommand()
    {
        await Assert.That(static () => XamlReader.Parse($"<KeyBinding xmlns='{PresentationNamespace}' Command='NoSuchCommand'/>")).Throws<XamlParseException>();
    }

    /// <summary>Supplies a type by a runtime call, so that no expression of the test names it.</summary>
    /// <returns>The internal owner type.</returns>
    private static Type InternalCommandsType() => typeof(InternalCommands);

    /// <summary>Resolves every type name to one owner, the way the XAML type resolver does.</summary>
    /// <param name="owner">The owner type.</param>
    private sealed class OwnerContext(Type owner) : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <summary>Gets the name that was last resolved.</summary>
        public string? ResolvedName { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName)
        {
            ResolvedName = qualifiedTypeName;
            return owner;
        }

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
            // The context publishes no changes.
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;
    }
}
