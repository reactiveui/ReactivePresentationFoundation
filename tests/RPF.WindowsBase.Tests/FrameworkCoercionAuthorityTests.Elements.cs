// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the real native enabled property on fresh input and framework owners.</summary>
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>Actual implicit transitions retire their layer while preserving independent local setters and explicit styles.</summary>
    /// <param name="content">Whether the target uses content style selection.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ImplicitStyleTransitionsRetainIndependentValues(bool content)
    {
        const string FirstTag = "first";
        const string LocalTag = "local";
        DependencyObject owner = content ? new FrameworkContentElement() : new FrameworkElement();
        var resources = content ? ((FrameworkContentElement)owner).Resources : ((FrameworkElement)owner).Resources;
        var styleProperty = content ? FrameworkContentElement.StyleProperty : FrameworkElement.StyleProperty;
        var tagProperty = content ? FrameworkContentElement.TagProperty : FrameworkElement.TagProperty;
        var first = new Style(owner.GetType());
        first.Setters.Add(new Setter(tagProperty, FirstTag));
        var replacement = new Style(owner.GetType());
        replacement.Setters.Add(new Setter(tagProperty, "replacement"));
        resources[owner.GetType()] = first;
        var firstStyle = owner.GetValue(styleProperty);
        var firstTag = owner.GetValue(tagProperty);
        resources[owner.GetType()] = replacement;
        var replacementStyle = owner.GetValue(styleProperty);
        var replacementTag = owner.GetValue(tagProperty);
        owner.SetValue(tagProperty, LocalTag);
        resources.Remove(owner.GetType());
        var clearedStyle = owner.GetValue(styleProperty);
        var retainedTag = owner.GetValue(tagProperty);
        var clearedSource = owner.ReadStoredStyleValueSource(styleProperty);
        owner.SetValue(styleProperty, first);
        resources["unrelated"] = new();
        var explicitStyle = owner.GetValue(styleProperty);
        var explicitTag = owner.GetValue(tagProperty);
        owner.ClearValue(tagProperty);
        var restoredTag = owner.GetValue(tagProperty);

        await Assert.That(firstStyle).IsSameReferenceAs(first);
        await Assert.That(firstTag).IsEqualTo(FirstTag);
        await Assert.That(replacementStyle).IsSameReferenceAs(replacement);
        await Assert.That(replacementTag).IsEqualTo("replacement");
        await Assert.That(clearedStyle).IsNull();
        await Assert.That(clearedSource).IsEqualTo(BaseValueSourceInternal.Unknown);
        await Assert.That(retainedTag).IsEqualTo(LocalTag);
        await Assert.That(explicitStyle).IsSameReferenceAs(first);
        await Assert.That(explicitTag).IsEqualTo(LocalTag);
        await Assert.That(restoredTag).IsEqualTo(FirstTag);
    }

    /// <summary>A missing implicit style is a read and cannot manufacture a guarded style-layer write.</summary>
    /// <param name="content">Whether the owner is framework content.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FreshGuardedFrameworkStyleMissDoesNotManufactureMutation(bool content)
    {
        DependencyObject owner = content ? new GuardedFrameworkContent() : new GuardedFrameworkVisual();
        var property = content ? FrameworkContentElement.StyleProperty : FrameworkElement.StyleProperty;
        var value = owner.GetValue(property);
        var local = owner.ReadLocalValue(property);
        var publicWrite = Capture(() => owner.SetValue(property, null));
        var publicCoerce = Capture(() => owner.CoerceValue(property));

        await Assert.That(value).IsNull();
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(publicWrite is InvalidOperationException).IsTrue();
        await Assert.That(publicCoerce is InvalidOperationException).IsTrue();
    }

    /// <summary>Fresh input owners accept explicit framework contribution while their application mutation guard rejects.</summary>
    /// <param name="kind">The actual native owner family.</param>
    /// <param name="initialize">Whether explicit initialization supplies the contribution.</param>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    [Arguments("visual", false)]
    [Arguments("visual", true)]
    [Arguments("content", false)]
    [Arguments("content", true)]
    [Arguments("framework-visual", false)]
    [Arguments("framework-visual", true)]
    [Arguments("framework-content", false)]
    [Arguments("framework-content", true)]
    public async Task GuardedNativeEnabledOwnerAcceptsOnlyExplicitFrameworkEntry(string kind, bool initialize)
    {
        DependencyObject owner = kind switch
        {
            "visual" => new GuardedVisual(),
            "content" => new GuardedContent(),
            "framework-visual" => new GuardedFrameworkVisual(),
            "framework-content" => new GuardedFrameworkContent(),
            _ => throw new ArgumentException("Unknown enabled owner family.", nameof(kind)),
        };
        var property = owner is ContentElement ? ContentElement.IsEnabledProperty : UIElement.IsEnabledProperty;
        var accepted = initialize
            ? owner.TryInitializeFrameworkValue(property, static () => true)
            : owner.TryCoerceFrameworkValue(property, static () => true);
        var value = (bool)owner.GetValue(property);
        var local = owner.ReadLocalValue(property);
        var publicWrite = Capture(() => owner.SetValue(property, true));
        var publicCoerce = Capture(() => owner.CoerceValue(property));

        await Assert.That(property).IsSameReferenceAs(UIElement.IsEnabledProperty);
        await Assert.That(accepted).IsTrue();
        await Assert.That(value).IsFalse();
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(publicWrite is InvalidOperationException).IsTrue();
        await Assert.That(publicCoerce is InvalidOperationException).IsTrue();
    }

    /// <summary>Provides a real visual native contribution with a rejecting application policy.</summary>
    private sealed class GuardedVisual : UIElement
    {
        /// <inheritdoc/>
        protected override bool IsEnabledCore => false;

        /// <inheritdoc/>
        protected override void VerifyMutationAccess() => throw new InvalidOperationException("Application visual writes are rejected.");
    }

    /// <summary>Provides a real shared content owner with a rejecting application policy.</summary>
    private sealed class GuardedContent : ContentElement
    {
        /// <inheritdoc/>
        protected override bool IsEnabledCore => false;

        /// <inheritdoc/>
        protected override void VerifyMutationAccess() => throw new InvalidOperationException("Application content writes are rejected.");
    }

    /// <summary>Retains actual framework theme/default source resolution during the admitted visual operation.</summary>
    private sealed class GuardedFrameworkVisual : FrameworkElement
    {
        /// <inheritdoc/>
        protected override bool IsEnabledCore => false;

        /// <inheritdoc/>
        protected override void VerifyMutationAccess() => throw new InvalidOperationException("Application framework visual writes are rejected.");
    }

    /// <summary>Retains actual framework content default source resolution during the admitted operation.</summary>
    private sealed class GuardedFrameworkContent : FrameworkContentElement
    {
        /// <inheritdoc/>
        protected override bool IsEnabledCore => false;

        /// <inheritdoc/>
        protected override void VerifyMutationAccess() => throw new InvalidOperationException("Application framework content writes are rejected.");
    }
}
