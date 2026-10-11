// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Shell;

/// <summary>Represents the customization of a window's non-client area.</summary>
/// <remarks>
/// The chrome description is stored and validated like WPF. The window hosts use the caption height, the resize border and the
/// attached properties to move and resize the window; the Windows host also applies <see cref="GlassFrameThickness"/>,
/// <see cref="NonClientFrameEdges"/> and <see cref="UseAeroCaptionButtons"/> to the native frame, while macOS and Wayland have no frame
/// of the system to change. Defaults are the static values and are not bound to system parameters.
/// </remarks>
public class WindowChrome : Freezable
{
    /// <summary>Identifies the WindowChrome attached property.</summary>
    public static readonly DependencyProperty WindowChromeProperty = DependencyProperty.RegisterAttached(
        nameof(WindowChrome),
        typeof(WindowChrome),
        typeof(WindowChrome),
        new(null, OnWindowChromeChanged));

    /// <summary>Identifies the IsHitTestVisibleInChrome attached property.</summary>
    public static readonly DependencyProperty IsHitTestVisibleInChromeProperty = DependencyProperty.RegisterAttached(
        "IsHitTestVisibleInChrome",
        typeof(bool),
        typeof(WindowChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the ResizeGripDirection attached property.</summary>
    public static readonly DependencyProperty ResizeGripDirectionProperty = DependencyProperty.RegisterAttached(
        nameof(ResizeGripDirection),
        typeof(ResizeGripDirection),
        typeof(WindowChrome),
        new FrameworkPropertyMetadata(ResizeGripDirection.None, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the <see cref="CaptionHeight"/> dependency property.</summary>
    public static readonly DependencyProperty CaptionHeightProperty = DependencyProperty.Register(
        nameof(CaptionHeight),
        typeof(double),
        typeof(WindowChrome),
        new(0D, OnRepaintPropertyChanged),
        static value => (double)value >= 0D);

    /// <summary>Identifies the <see cref="ResizeBorderThickness"/> dependency property.</summary>
    public static readonly DependencyProperty ResizeBorderThicknessProperty = DependencyProperty.Register(
        nameof(ResizeBorderThickness),
        typeof(Thickness),
        typeof(WindowChrome),
        new(default(Thickness)),
        static value => IsThicknessNonNegative((Thickness)value));

    /// <summary>Identifies the <see cref="GlassFrameThickness"/> dependency property.</summary>
    public static readonly DependencyProperty GlassFrameThicknessProperty = DependencyProperty.Register(
        nameof(GlassFrameThickness),
        typeof(Thickness),
        typeof(WindowChrome),
        new(default(Thickness), OnRepaintPropertyChanged, static (_, value) => CoerceGlassFrameThickness((Thickness)value)));

    /// <summary>Identifies the <see cref="UseAeroCaptionButtons"/> dependency property.</summary>
    public static readonly DependencyProperty UseAeroCaptionButtonsProperty = DependencyProperty.Register(
        nameof(UseAeroCaptionButtons),
        typeof(bool),
        typeof(WindowChrome),
        new(true));

    /// <summary>Identifies the <see cref="CornerRadius"/> dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius),
        typeof(CornerRadius),
        typeof(WindowChrome),
        new(default(CornerRadius), OnRepaintPropertyChanged),
        static value => IsCornerRadiusValid((CornerRadius)value));

    /// <summary>Identifies the <see cref="NonClientFrameEdges"/> dependency property.</summary>
    public static readonly DependencyProperty NonClientFrameEdgesProperty = DependencyProperty.Register(
        nameof(NonClientFrameEdges),
        typeof(NonClientFrameEdges),
        typeof(WindowChrome),
        new(NonClientFrameEdges.None, OnRepaintPropertyChanged),
        static value => AreEdgesValid((NonClientFrameEdges)value));

    /// <summary>The union of every edge flag.</summary>
    private const NonClientFrameEdges AllEdges = NonClientFrameEdges.Left | NonClientFrameEdges.Top | NonClientFrameEdges.Right | NonClientFrameEdges.Bottom;

    /// <summary>Occurs when a property changes in a way that requires the frame to be repainted.</summary>
    internal event EventHandler? PropertyChangedThatRequiresRepaint;

    /// <summary>Gets the thickness that extends the glass frame over the entire window.</summary>
    public static Thickness GlassFrameCompleteThickness => new(-1);

    /// <summary>Gets or sets the height of the caption area at the top of the window.</summary>
    public double CaptionHeight
    {
        get => (double)GetValue(CaptionHeightProperty)!;
        set => SetValue(CaptionHeightProperty, value);
    }

    /// <summary>Gets or sets the thickness of the border that resizes the window.</summary>
    public Thickness ResizeBorderThickness
    {
        get => (Thickness)GetValue(ResizeBorderThicknessProperty)!;
        set => SetValue(ResizeBorderThicknessProperty, value);
    }

    /// <summary>Gets or sets the thickness of the glass frame.</summary>
    public Thickness GlassFrameThickness
    {
        get => (Thickness)GetValue(GlassFrameThicknessProperty)!;
        set => SetValue(GlassFrameThicknessProperty, value);
    }

    /// <summary>Gets or sets whether the system caption buttons are used.</summary>
    public bool UseAeroCaptionButtons
    {
        get => (bool)GetValue(UseAeroCaptionButtonsProperty)!;
        set => SetValue(UseAeroCaptionButtonsProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the window frame.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty)!;
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets or sets the frame edges that are drawn by the system instead of the client.</summary>
    public NonClientFrameEdges NonClientFrameEdges
    {
        get => (NonClientFrameEdges)GetValue(NonClientFrameEdgesProperty)!;
        set => SetValue(NonClientFrameEdgesProperty, value);
    }

    /// <summary>Gets the chrome that is applied to a window.</summary>
    /// <param name="window">The window to query.</param>
    /// <returns>The chrome, or null when none is set.</returns>
    public static WindowChrome? GetWindowChrome(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return (WindowChrome?)window.GetValue(WindowChromeProperty);
    }

    /// <summary>Applies chrome to a window.</summary>
    /// <param name="window">The window to change.</param>
    /// <param name="chrome">The chrome to apply.</param>
    public static void SetWindowChrome(Window window, WindowChrome? chrome)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.SetValue(WindowChromeProperty, chrome);
    }

    /// <summary>Gets whether an element receives input inside the chrome area.</summary>
    /// <param name="inputElement">The element to query.</param>
    /// <returns>True when the element is hit-test visible in the chrome.</returns>
    public static bool GetIsHitTestVisibleInChrome(IInputElement inputElement) => (bool)AsObject(inputElement).GetValue(IsHitTestVisibleInChromeProperty)!;

    /// <summary>Sets whether an element receives input inside the chrome area.</summary>
    /// <param name="inputElement">The element to change.</param>
    /// <param name="hitTestVisible">True to make the element hit-test visible in the chrome.</param>
    public static void SetIsHitTestVisibleInChrome(IInputElement inputElement, bool hitTestVisible) => AsObject(inputElement).SetValue(IsHitTestVisibleInChromeProperty, hitTestVisible);

    /// <summary>Gets the resize direction of an element.</summary>
    /// <param name="inputElement">The element to query.</param>
    /// <returns>The resize grip direction.</returns>
    public static ResizeGripDirection GetResizeGripDirection(IInputElement inputElement) => (ResizeGripDirection)AsObject(inputElement).GetValue(ResizeGripDirectionProperty)!;

    /// <summary>Sets the resize direction of an element.</summary>
    /// <param name="inputElement">The element to change.</param>
    /// <param name="direction">The resize grip direction.</param>
    public static void SetResizeGripDirection(IInputElement inputElement, ResizeGripDirection direction) => AsObject(inputElement).SetValue(ResizeGripDirectionProperty, direction);

    /// <summary>Creates a new instance of the chrome.</summary>
    /// <returns>A new <see cref="WindowChrome"/>.</returns>
    protected override Freezable CreateInstanceCore() => new WindowChrome();

    /// <summary>Tells a window that its chrome changed. A change inside the same chrome has equal old and new values and is left to the repaint event.</summary>
    /// <param name="target">The object the chrome was set on.</param>
    /// <param name="args">The change description.</param>
    private static void OnWindowChromeChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Window window || ReferenceEquals(args.OldValue, args.NewValue))
        {
            return;
        }

        window.OnWindowChromeChanged(args.NewValue as WindowChrome);
    }

    /// <summary>Raises the repaint notification when a frame property changes.</summary>
    /// <param name="target">The chrome whose property changed.</param>
    /// <param name="args">The change description.</param>
    private static void OnRepaintPropertyChanged(DependencyObject target, DependencyPropertyChangedEventArgs args) =>
        ((WindowChrome)target).PropertyChangedThatRequiresRepaint?.Invoke(target, EventArgs.Empty);

    /// <summary>Converts an input element to its dependency object.</summary>
    /// <param name="inputElement">The element to convert.</param>
    /// <returns>The dependency object.</returns>
    private static DependencyObject AsObject(IInputElement inputElement)
    {
        ArgumentNullException.ThrowIfNull(inputElement);
        return inputElement as DependencyObject ?? throw new ArgumentException("The element must be a DependencyObject", nameof(inputElement));
    }

    /// <summary>Replaces a thickness with a negative side by the complete glass thickness.</summary>
    /// <param name="thickness">The requested thickness.</param>
    /// <returns>The effective thickness.</returns>
    private static Thickness CoerceGlassFrameThickness(Thickness thickness) => IsThicknessNonNegative(thickness) ? thickness : GlassFrameCompleteThickness;

    /// <summary>Checks that a thickness has only finite nonnegative sides.</summary>
    /// <param name="thickness">The thickness to check.</param>
    /// <returns>True when every side is finite and nonnegative.</returns>
    private static bool IsThicknessNonNegative(Thickness thickness) =>
        IsNonNegative(thickness.Left) && IsNonNegative(thickness.Top) && IsNonNegative(thickness.Right) && IsNonNegative(thickness.Bottom);

    /// <summary>Checks that a corner radius has only finite nonnegative corners.</summary>
    /// <param name="radius">The radius to check.</param>
    /// <returns>True when every corner is finite and nonnegative.</returns>
    private static bool IsCornerRadiusValid(CornerRadius radius) =>
        IsNonNegative(radius.TopLeft) && IsNonNegative(radius.TopRight) && IsNonNegative(radius.BottomLeft) && IsNonNegative(radius.BottomRight);

    /// <summary>Checks that a length is finite and nonnegative.</summary>
    /// <param name="value">The length.</param>
    /// <returns>True when the length is finite and at least zero.</returns>
    private static bool IsNonNegative(double value) => double.IsFinite(value) && value >= 0;

    /// <summary>Checks that the frame edges contain only known flags and do not sacrifice every edge.</summary>
    /// <param name="edges">The edges to check.</param>
    /// <returns>True when the combination is valid.</returns>
    private static bool AreEdgesValid(NonClientFrameEdges edges) => (edges | AllEdges) == AllEdges && edges != AllEdges;
}
