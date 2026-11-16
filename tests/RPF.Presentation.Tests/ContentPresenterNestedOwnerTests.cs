// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
namespace RPF.Presentation.Tests;

/// <summary>Checks that a content presenter nested in a template part takes the content of its templated control when the template is applied.</summary>
[NotInParallel]
public sealed class ContentPresenterNestedOwnerTests
{
    /// <summary>The name of the presenter in the templates of the tests.</summary>
    private const string PresenterName = "presenter";

    /// <summary>A presenter below a border has the content of the control as soon as the template is applied, without any measure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NestedPresenterTakesTheContentWhenTheTemplateIsApplied()
    {
        var content = new Border();
        var control = new ContentControl { Content = content, Template = CreateTemplate(1) };
        _ = control.ApplyTemplate();
        var presenter = (ContentPresenter)control.Template!.FindName(PresenterName, control)!;
        await Assert.That(presenter.Content).IsSameReferenceAs(content);
        await Assert.That(presenter.TemplatedParent).IsSameReferenceAs(control);
    }

    /// <summary>A presenter nested several parts deep follows later changes of the content of the control.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeeplyNestedPresenterFollowsTheContent()
    {
        const int depth = 3;
        var control = new ContentControl { Content = "first", Template = CreateTemplate(depth) };
        _ = control.ApplyTemplate();
        var presenter = (ContentPresenter)control.Template!.FindName(PresenterName, control)!;
        await Assert.That(presenter.Content).IsEqualTo("first");
        control.Content = "second";
        await Assert.That(presenter.Content).IsEqualTo("second");
    }

    /// <summary>A presenter that is the root of the template takes the content too.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RootPresenterTakesTheContent()
    {
        var control = new ContentControl { Content = "root", Template = CreateTemplate(0) };
        _ = control.ApplyTemplate();
        var presenter = (ContentPresenter)control.Template!.FindName(PresenterName, control)!;
        await Assert.That(presenter.Content).IsEqualTo("root");
    }

    /// <summary>Creates a template with a presenter below a chain of borders.</summary>
    /// <param name="depth">The number of borders above the presenter.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(int depth)
    {
        var current = new FrameworkElementFactory(typeof(ContentPresenter), PresenterName);
        for (var i = 0; i < depth; i++)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.AppendChild(current);
            current = border;
        }

        return new(typeof(ContentControl)) { VisualTree = current };
    }
}
#endif
