// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies runtime name metadata and generic XAML object construction.</summary>
public sealed class RuntimeNamePropertyMetadataTests
{
    /// <summary>The button runtime name used by the generic object writer.</summary>
    private const string ButtonName = "buttonRoot";

    /// <summary>The run runtime name used by the generic object writer.</summary>
    private const string RunName = "runRoot";

    /// <summary>The framework base types declare runtime name metadata inherited by concrete types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkTypesDeclareRuntimeNameMetadata()
    {
        var frameworkElement = typeof(FrameworkElement).GetCustomAttribute<RuntimeNamePropertyAttribute>(inherit: false);
        var frameworkContentElement = typeof(FrameworkContentElement).GetCustomAttribute<RuntimeNamePropertyAttribute>(inherit: false);
        var button = typeof(Button).GetCustomAttribute<RuntimeNamePropertyAttribute>();
        var run = typeof(Run).GetCustomAttribute<RuntimeNamePropertyAttribute>();

        await Assert.That(frameworkElement?.Name).IsEqualTo(nameof(FrameworkElement.Name));
        await Assert.That(frameworkContentElement?.Name).IsEqualTo(nameof(FrameworkContentElement.Name));
        await Assert.That(button?.Name).IsEqualTo(nameof(FrameworkElement.Name));
        await Assert.That(run?.Name).IsEqualTo(nameof(FrameworkContentElement.Name));
    }

    /// <summary>The generic writer assigns x:Name to a button and registers it in its writer scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericWriterSetsButtonNameAndRegistersItInItsScope()
    {
        const string markup = "<Button xmlns=\"clr-namespace:System.Windows.Controls;assembly=PresentationFramework\" " +
            $"xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Name=\"{ButtonName}\" />";
        using var reader = new XamlXmlReader(new StringReader(markup));
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer, closeWriter: false);
        var button = (Button)writer.Result!;

        await Assert.That(button.Name).IsEqualTo(ButtonName);
        await Assert.That(writer.RootNameScope.FindName(ButtonName)).IsSameReferenceAs(button);
    }

    /// <summary>The generic writer assigns x:Name to a run and registers it in its isolated writer scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericWriterSetsRunNameAndRegistersItInItsScope()
    {
        const string markup = $"<Run xmlns=\"clr-namespace:System.Windows.Documents;assembly=PresentationFramework\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Name=\"{RunName}\" />";
        using var reader = new XamlXmlReader(new StringReader(markup));
        using var writer = new XamlObjectWriter(reader.SchemaContext);
        XamlServices.Transform(reader, writer, closeWriter: false);
        var run = (Run)writer.Result!;

        await Assert.That(run.Name).IsEqualTo(RunName);
        await Assert.That(writer.RootNameScope.FindName(RunName)).IsSameReferenceAs(run);
        await Assert.That(writer.RootNameScope.FindName(ButtonName)).IsNull();
    }
}
