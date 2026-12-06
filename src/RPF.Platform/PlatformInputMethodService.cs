// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Gives <see cref="InputMethod"/> the dialogs of the native input method of the platform.</summary>
/// <param name="backend">The dialogs of the platform.</param>
internal sealed class PlatformInputMethodService(INativeInputMethodUiBackend backend) : IInputMethodService
{
    /// <inheritdoc />
    public bool CanShowConfigurationUI => backend.CanShowConfigurationUI;

    /// <inheritdoc />
    public bool CanShowRegisterWordUI => backend.CanShowRegisterWordUI;

    /// <inheritdoc />
    public void ShowConfigureUI(UIElement? element) => _ = backend.ShowConfigureUI(OwnerHandle(element));

    /// <inheritdoc />
    public void ShowRegisterWordUI(UIElement? element, string registeredText) => _ = backend.ShowRegisterWordUI(OwnerHandle(element), registeredText ?? string.Empty);

    /// <summary>Gets the native window that owns a dialog for an element.</summary>
    /// <param name="element">The element, or null for the element that has the keyboard focus.</param>
    /// <returns>The window identity, or zero when the element is not in a native window.</returns>
    private static ulong OwnerHandle(UIElement? element)
    {
        var owner = element ?? Keyboard.FocusedElement as DependencyObject;
        return owner is null ? 0 : (Window.GetWindow(owner)?.NativeHost as PlatformWpfWindow)?.WindowIdentity ?? 0;
    }
}
