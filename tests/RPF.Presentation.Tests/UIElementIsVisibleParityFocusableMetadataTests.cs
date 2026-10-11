// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF focusable dependency-property metadata on its owner.</summary>
public sealed class UIElementIsVisibleParityFocusableMetadataTests
{
    /// <summary>The registered metadata has WPF's type, default and callback contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FocusableHasWpfOwnerMetadata()
    {
        var metadata = UIElement.FocusableProperty.GetMetadata(typeof(UIElement));
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        var uiMetadata = (UIPropertyMetadata)metadata;
        await Assert.That((bool)uiMetadata.DefaultValue!).IsFalse();
        await Assert.That(uiMetadata.PropertyChangedCallback).IsNotNull();
        await Assert.That(uiMetadata.CoerceValueCallback).IsNull();
        await Assert.That(uiMetadata.IsAnimationProhibited).IsFalse();
        await Assert.That(() => uiMetadata.IsAnimationProhibited = true).Throws<InvalidOperationException>();
    }

    /// <summary>Setting and clearing focusability retain the keyboard reevaluation callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearingFocusableRestoresDefaultAndReevaluatesFocus()
    {
        var element = new UIElement();
        var initial = element.Focusable;
        element.Focusable = true;
        var local = element.ReadLocalValue(UIElement.FocusableProperty);
        bool focused;
        bool pending;
        bool cleared;
        object clearedLocal;
        IInputElement? afterPump;
        try
        {
            focused = ReferenceEquals(Keyboard.Focus(element), element);
            element.ClearValue(UIElement.FocusableProperty);
            cleared = !element.Focusable;
            clearedLocal = element.ReadLocalValue(UIElement.FocusableProperty);
            pending = ReferenceEquals(Keyboard.FocusedElement, element);
            element.Dispatcher.Pump();
            afterPump = Keyboard.FocusedElement;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            element.Dispatcher.Pump();
        }

        await Assert.That(initial).IsFalse();
        await Assert.That((bool)local).IsTrue();
        await Assert.That(focused).IsTrue();
        await Assert.That(cleared).IsTrue();
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(pending).IsTrue();
        await Assert.That(afterPump).IsNull();
    }
}
