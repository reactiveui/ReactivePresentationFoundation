// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Window"/> to automation clients.</summary>
/// <remarks>RPF addition: WPF gets the window and transform patterns of a window from the native window proxy of Windows, which does not exist on Linux and macOS, so the peer supplies them.</remarks>
public class WindowAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>The provider of the window and transform patterns.</summary>
    private readonly WindowPatterns _patterns;

    /// <summary>Initializes a new instance of the <see cref="WindowAutomationPeer"/> class.</summary>
    /// <param name="owner">The window.</param>
    public WindowAutomationPeer(Window owner)
        : base(owner) => _patterns = new(owner);

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.Window or PatternInterface.Transform ? _patterns : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Window;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Window);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : ((Window)Owner).Title;

    /// <inheritdoc/>
    protected override bool IsDialogCore()
    {
        var window = (Window)Owner;
        return DependencyPropertyHelper.GetValueSource(window, AutomationProperties.IsDialogProperty).BaseValueSource == BaseValueSource.Default
            ? window.IsModalDialog
            : AutomationProperties.GetIsDialog(window);
    }

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => base.IsOffscreenCore() || !((Window)Owner).IsVisible;

    /// <summary>Implements the window and transform patterns over a window.</summary>
    private sealed class WindowPatterns : IWindowProvider, ITransformProvider
    {
        /// <summary>The window.</summary>
        private readonly Window _window;

        /// <summary>Initializes a new instance of the <see cref="WindowPatterns"/> class.</summary>
        /// <param name="window">The window.</param>
        internal WindowPatterns(Window window) => _window = window;

        /// <inheritdoc/>
        public bool Maximizable => _window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;

        /// <inheritdoc/>
        public bool Minimizable => _window.ResizeMode != ResizeMode.NoResize;

        /// <inheritdoc/>
        public bool IsModal => _window.IsModalDialog;

        /// <inheritdoc/>
        public WindowVisualState VisualState => _window.WindowState switch
        {
            WindowState.Minimized => WindowVisualState.Minimized,
            WindowState.Maximized => WindowVisualState.Maximized,
            _ => WindowVisualState.Normal,
        };

        /// <inheritdoc/>
        public WindowInteractionState InteractionState => WindowInteractionState.ReadyForUserInteraction;

        /// <inheritdoc/>
        public bool IsTopmost => _window.Topmost;

        /// <inheritdoc/>
        public bool CanMove => true;

        /// <inheritdoc/>
        public bool CanResize => Maximizable;

        /// <inheritdoc/>
        public bool CanRotate => false;

        /// <inheritdoc/>
        public void SetVisualState(WindowVisualState state)
        {
            if ((state == WindowVisualState.Maximized && !Maximizable) || (state == WindowVisualState.Minimized && !Minimizable))
            {
                throw new InvalidOperationException("The window does not allow that visual state.");
            }

            _window.WindowState = state switch
            {
                WindowVisualState.Maximized => WindowState.Maximized,
                WindowVisualState.Minimized => WindowState.Minimized,
                _ => WindowState.Normal,
            };
        }

        /// <inheritdoc/>
        public void Close() => _window.Close();

        /// <inheritdoc/>
        public bool WaitForInputIdle(int milliseconds) => true;

        /// <inheritdoc/>
        public void Move(double x, double y)
        {
            _window.Left = x;
            _window.Top = y;
        }

        /// <inheritdoc/>
        public void Resize(double width, double height)
        {
            if (!CanResize)
            {
                throw new InvalidOperationException("The window cannot be resized.");
            }

            _window.Width = width;
            _window.Height = height;
        }

        /// <inheritdoc/>
        public void Rotate(double degrees) => throw new InvalidOperationException("A window cannot be rotated.");
    }
}
