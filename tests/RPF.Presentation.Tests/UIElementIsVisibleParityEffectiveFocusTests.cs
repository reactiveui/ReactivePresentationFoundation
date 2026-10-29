// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the protected WPF effective keyboard-focus contract.</summary>
public sealed class UIElementIsVisibleParityEffectiveFocusTests
{
    /// <summary>The property has a protected-internal virtual getter and no setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectiveFocusMetadataMatchesWpf()
    {
        var property = typeof(UIElement).GetProperty("HasEffectiveKeyboardFocus", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        var getter = property?.GetMethod;
        var hasNoPublicProperty = typeof(UIElement).GetProperty("HasEffectiveKeyboardFocus", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly) is null;
        var isNewSlot = getter is not null && (getter.Attributes & MethodAttributes.NewSlot) != 0;

        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(getter).IsNotNull();
        await Assert.That(getter!.IsFamilyOrAssembly && getter.IsVirtual && !getter.IsFinal && isNewSlot).IsTrue();
        await Assert.That(getter.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(hasNoPublicProperty).IsTrue();
    }

    /// <summary>The base implementation follows keyboard focus through acquisition and loss.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultEffectiveFocusTracksKeyboardFocus()
    {
        var first = new FocusProbe { Focusable = true };
        var second = new FocusProbe { Focusable = true };
        bool firstBefore;
        bool firstAfter;
        bool secondBefore;
        bool secondAfter;
        bool firstAfterTransfer;
        bool firstKeyboardAfter;
        bool secondKeyboardAfter;
        try
        {
            _ = Keyboard.Focus(null);
            firstBefore = first.Effective;
            secondBefore = second.Effective;
            _ = first.Focus();
            firstAfter = first.Effective;
            firstKeyboardAfter = first.IsKeyboardFocused;
            _ = second.Focus();
            firstAfterTransfer = first.Effective;
            secondAfter = second.Effective;
            secondKeyboardAfter = second.IsKeyboardFocused;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(firstBefore || secondBefore).IsFalse();
        await Assert.That(firstAfter && firstKeyboardAfter).IsTrue();
        await Assert.That(firstAfterTransfer).IsFalse();
        await Assert.That(secondAfter && secondKeyboardAfter).IsTrue();
    }

    /// <summary>Derived controls can override the virtual effective-focus decision.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedOverrideControlsVirtualDispatch()
    {
        var element = new OverrideProbe { Focusable = true, Reported = true };
        bool overriddenBefore;
        bool baseBefore;
        bool overriddenAfter;
        bool baseAfter;
        try
        {
            _ = Keyboard.Focus(null);
            overriddenBefore = element.Effective;
            baseBefore = element.BaseEffective;
            _ = element.Focus();
            element.Reported = false;
            overriddenAfter = element.Effective;
            baseAfter = element.BaseEffective;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(overriddenBefore).IsTrue();
        await Assert.That(baseBefore).IsFalse();
        await Assert.That(overriddenAfter).IsFalse();
        await Assert.That(baseAfter).IsTrue();
    }

    /// <summary>Exposes inherited protected virtual dispatch.</summary>
    private class FocusProbe : UIElement
    {
        /// <summary>Gets the effective value through virtual dispatch.</summary>
        internal bool Effective => HasEffectiveKeyboardFocus;
    }

    /// <summary>Overrides the base decision while retaining access to it.</summary>
    private sealed class OverrideProbe : FocusProbe
    {
        /// <summary>Gets or sets the decision supplied by the override.</summary>
        internal bool Reported { get; set; }

        /// <summary>Gets the implementation inherited from UIElement.</summary>
        internal bool BaseEffective => base.HasEffectiveKeyboardFocus;

        /// <inheritdoc/>
        protected override bool HasEffectiveKeyboardFocus => Reported;
    }
}
