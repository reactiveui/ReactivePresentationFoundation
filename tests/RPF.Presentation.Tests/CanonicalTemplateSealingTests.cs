// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks native template sealing boundaries while retaining the portable factory extension.</summary>
[NotInParallel]
public sealed class CanonicalTemplateSealingTests
{
    /// <summary>Standalone deferred content seals automatically while framework-element factories require an explicit seal.</summary>
    /// <param name="controlTemplate">Whether the definition is a control template.</param>
    /// <param name="deferred">Whether the definition contains deferred XAML.</param>
    /// <returns>The native-matched template and content assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task StandaloneContentHonorsDefinitionSealingContract(bool controlTemplate, bool deferred)
    {
        var template = CreateTemplate(controlTemplate, deferred);
        await Assert.That(template.IsSealed).IsFalse();
        if (!deferred)
        {
            var failure = await Assert.That(() => template.LoadContent()).Throws<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo("FrameworkElementFactory must be in a sealed template for this operation.");
            await Assert.That(template.IsSealed).IsFalse();
            template.Seal();
        }

        var root = (Border)template.LoadContent();

        await Assert.That(template.IsSealed).IsTrue();
        await Assert.That(root.IsInitialized).IsTrue();
        await Assert.That(root.TemplatedParent).IsNull();
        await Assert.That(root.Parent).IsNull();
        await Assert.That(() => template.VisualTree = new(typeof(Border))).Throws<InvalidOperationException>();
    }

    /// <summary>Canonical control-template assignment seals the definition before ApplyTemplate runs.</summary>
    /// <param name="deferred">Whether the definition contains deferred XAML.</param>
    /// <returns>The native-matched assignment assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ControlAssignmentSealsBeforeApplication(bool deferred)
    {
        var template = (ControlTemplate)CreateTemplate(true, deferred);
        await Assert.That(template.IsSealed).IsFalse();
        var owner = new Control { Template = template };

        await Assert.That(owner.Template).IsSameReferenceAs(template);
        await Assert.That(template.IsSealed).IsTrue();
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        await Assert.That(template.IsSealed).IsTrue();
    }

    /// <summary>The additive handwritten control factory retains its existing mutable definition contract.</summary>
    /// <returns>The portable extension assertions.</returns>
    [Test]
    public async Task HandwrittenFactoryRetainsMutableExtensionContract()
    {
        var template = new ControlTemplate { Factory = static _ => new Border() };
        var owner = new Control { Template = template };
        await Assert.That(template.IsSealed).IsFalse();
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        await Assert.That(template.IsSealed).IsFalse();
        template.Factory = static _ => new Border();
        await Assert.That(template.IsSealed).IsFalse();
    }

    /// <summary>Creates a fresh native-style template without applying it.</summary>
    /// <param name="controlTemplate">Whether the definition is a control template.</param>
    /// <param name="deferred">Whether its content is deferred XAML.</param>
    /// <returns>The fresh canonical definition.</returns>
    private static FrameworkTemplate CreateTemplate(bool controlTemplate, bool deferred)
    {
        if (deferred)
        {
            var name = controlTemplate ? nameof(ControlTemplate) : nameof(DataTemplate);
            return (FrameworkTemplate)XamlReader.Parse($"<{name} xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Border /></{name}>");
        }

        var root = new FrameworkElementFactory(typeof(Border));
        return controlTemplate ? new ControlTemplate { VisualTree = root } : new DataTemplate { VisualTree = root };
    }
}
