// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks binding resource lookups execute after their ancestors become available.</summary>
public sealed class AttributeEmitterTests
{
    /// <summary>Compiles lifetime event attributes into the exact routed delegate event surface.</summary>
    /// <param name="eventName">The lifetime event.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments("Loaded")]
    [Arguments("Unloaded")]
    public async Task LifetimeEventAttributesUseRoutedHandlers(string eventName)
    {
        var root = new XElement(
            XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml/presentation") + "UserControl",
            new XAttribute(eventName, "HandleLifetime"));
        var emitter = new XamlEmitter(new("Lifetime.xaml"));
        _ = emitter.Emit(root, "this", false);
        await Assert.That(emitter.Statements.ToString()).Contains($"this.{eventName} +=");
        await Assert.That(emitter.Statements.ToString()).Contains("HandleLifetime");
    }

    /// <summary>Defers a converter lookup until the child has been attached to its resource owner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BindingConverterResourceWaitsForAttachedVisualTree()
    {
        var root = XElement.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:local="clr-namespace:Example">
              <UserControl.Resources><ResourceDictionary><local:StatusConverter x:Key="Status" /></ResourceDictionary></UserControl.Resources>
              <Border><TextBlock Text="{Binding Done, Converter={StaticResource Status}}" /></Border>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("TaskCard.xaml"));
        _ = emitter.Emit(root, "this", false);
        var construction = emitter.Statements.ToString();
        await Assert.That(construction).Contains("var rpfResourceTarget1 = this.Resources;");
        await Assert.That(construction).Contains("rpfResourceTarget1[\"Status\"] = rpf0;");
        await Assert.That(construction).Contains("((global::System.Windows.Markup.IAddChild)this).AddChild(rpf1);");
        await Assert.That(construction).DoesNotContain("FindResource(\"Status\")");
        await Assert.That(emitter.DeferredStatements.ToString()).Contains("FindResource(\"Status\")");
        await Assert.That(emitter.DeferredStatements.ToString()).Contains("SetBinding(\"Text\"");
    }

    /// <summary>Keeps dictionary-backed template converters inside their factory scope.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplateConverterUsesCapturedDictionaryImmediately()
    {
        var root = XElement.Parse("""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                       Text="{Binding Done, Converter={StaticResource Status}}" />
            """);
        var emitter = new XamlEmitter(new("CardTemplate.xaml")) { ResourceLookup = "resources" };
        _ = emitter.Emit(root, null, true);
        await Assert.That(emitter.Statements.ToString()).Contains("SetTemplateBinding(\"Text\"");
        await Assert.That(emitter.Statements.ToString()).Contains("resources[\"Status\"]");
        await Assert.That(emitter.DeferredStatements.Length).IsEqualTo(0);
    }

    /// <summary>Keeps simple bindings available during ordinary element construction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BindingWithoutResourceRemainsImmediate()
    {
        var root = XElement.Parse("""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Text="{Binding Title}" />
            """);
        var emitter = new XamlEmitter(new("Title.xaml"));
        _ = emitter.Emit(root, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("SetBinding(\"Text\"");
        await Assert.That(emitter.DeferredStatements.Length).IsEqualTo(0);
    }
}
