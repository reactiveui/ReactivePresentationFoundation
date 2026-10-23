// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks explicit content properties accepted by native WPF.</summary>
public sealed class XamlEmitterTests
{
    /// <summary>Emits the explicit content property required by native ContentPresenter XAML.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentPresenterContentPropertyCreatesItsVisual()
    {
        var root = XamlDocument.Parse("""
            <ContentPresenter xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <ContentPresenter.Content><TextBlock Text="Hosted title" /></ContentPresenter.Content>
            </ContentPresenter>
            """);
        var emitter = new XamlEmitter(new("Presenter.xaml"));
        _ = emitter.Emit(root, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Controls.TextBlock()");
        await Assert.That(generated).Contains(".Text = \"Hosted title\"");
        await Assert.That(generated).Contains(".Content = rpf1;");
    }

    /// <summary>Preserves template property precedence inside an explicit content property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentPropertyPreservesTemplateContext()
    {
        var root = XamlDocument.Parse("""
            <ContentPresenter xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <ContentPresenter.Content><TextBlock Text="{TemplateBinding Content}" /></ContentPresenter.Content>
            </ContentPresenter>
            """);
        var emitter = new XamlEmitter(new("PresenterTemplate.xaml"));
        _ = emitter.Emit(root, null, true);
        await Assert.That(emitter.Statements.ToString()).Contains("SetTemplateBinding(\"Text\"");
    }

    /// <summary>Rejects multiple visuals in a single-valued content property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentPropertyRejectsMultipleVisuals()
    {
        var root = XamlDocument.Parse("""
            <ContentPresenter xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <ContentPresenter.Content><TextBlock Text="First" /><TextBlock Text="Second" /></ContentPresenter.Content>
            </ContentPresenter>
            """);
        var emitter = new XamlEmitter(new("InvalidPresenter.xaml"));
        await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
    }
}
