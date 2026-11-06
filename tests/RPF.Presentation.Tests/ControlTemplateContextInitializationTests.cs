// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual control-template ancestry before initialization events.</summary>
[NotInParallel]
public sealed class ControlTemplateContextInitializationTests
{
    /// <summary>Canonical control nodes inherit owner context before either initialization event.</summary>
    /// <param name="deferred">Whether to use deferred XAML instead of a framework-element factory.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RootAndChildInheritOwnerContextDuringInitialization(bool deferred)
    {
        var item = new object();
        var template = CreateTemplate(deferred);
        var owner = new Control { DataContext = item, Template = template };
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        var root = (DataTemplateContextProbe)VisualTreeHelper.GetChild(owner, 0);
        var child = (DataTemplateContextProbe)root.Child;

        await Assert.That(root.ContextAtInitialization).IsSameReferenceAs(item);
        await Assert.That(child.ContextAtInitialization).IsSameReferenceAs(item);
        await Assert.That(root.ContextSourceAtInitialization).IsEqualTo(BaseValueSource.Inherited);
        await Assert.That(child.ContextSourceAtInitialization).IsEqualTo(BaseValueSource.Inherited);
        await Assert.That(root.LocalContextAtInitialization).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(child.LocalContextAtInitialization).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(root.ParentAtInitialization).IsSameReferenceAs(owner);
        await Assert.That(child.ParentAtInitialization).IsSameReferenceAs(root);
        await Assert.That(root.TemplatedParent).IsSameReferenceAs(owner);
        await Assert.That(child.TemplatedParent).IsSameReferenceAs(owner);
    }

    /// <summary>Builds equivalent canonical control definitions for the two construction engines.</summary>
    /// <param name="deferred">Whether to use retained deferred XAML.</param>
    /// <returns>The control template containing the root and child probes.</returns>
    private static ControlTemplate CreateTemplate(bool deferred)
    {
        if (deferred)
        {
            return (ControlTemplate)XamlReader.Parse(
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests'>" +
                "<local:DataTemplateContextProbe><local:DataTemplateContextProbe /></local:DataTemplateContextProbe></ControlTemplate>");
        }

        var factory = new FrameworkElementFactory(typeof(DataTemplateContextProbe));
        factory.AppendChild(new(typeof(DataTemplateContextProbe)));
        return new(typeof(Control)) { VisualTree = factory };
    }
}
