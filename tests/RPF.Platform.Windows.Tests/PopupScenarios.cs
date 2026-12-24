// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;

namespace RPF.Platform.Windows.Tests;

/// <summary>Opens popups beside a real window and describes where Windows placed them.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
[SupportedOSPlatform("windows")]
internal static partial class PopupScenarios
{
    /// <summary>The position of the owner window.</summary>
    private const int OwnerPosition = 200;

    /// <summary>The size of the owner window.</summary>
    private const int OwnerExtent = 300;

    /// <summary>The size of the popup content.</summary>
    private const int ChildExtent = 60;

    /// <summary>The place over the owner window to which the scenario moves the cursor.</summary>
    private const int CursorOverWindow = 420;

    /// <summary>The place to which the scenarios move the cursor.</summary>
    private const int CursorPosition = 640;

    /// <summary>The left of the placement rectangle.</summary>
    private const int RectangleLeft = 10;

    /// <summary>The top of the placement rectangle.</summary>
    private const int RectangleTop = 5;

    /// <summary>The width of the placement rectangle.</summary>
    private const int RectangleWidth = 20;

    /// <summary>The height of the placement rectangle.</summary>
    private const int RectangleHeight = 10;

    /// <summary>The width of the target.</summary>
    private const int TargetWidth = 100;

    /// <summary>The height of the target.</summary>
    private const int TargetHeight = 50;

    /// <summary>The offset that the scenarios give to a popup.</summary>
    private const int Offset = 13;

    /// <summary>The placements that the scenario opens in turn.</summary>
    private static readonly PlacementMode[] Placements =
    [
        PlacementMode.Bottom,
        PlacementMode.Top,
        PlacementMode.Right,
        PlacementMode.Left,
        PlacementMode.Center,
        PlacementMode.Relative,
        PlacementMode.Absolute,
        PlacementMode.AbsolutePoint,
        PlacementMode.RelativePoint,
        PlacementMode.Mouse,
        PlacementMode.MousePoint,
    ];

    /// <summary>Moves capture from a popup to its owner without moving the desktop pointer.</summary>
    /// <returns>The physical capture and dismissal observations.</returns>
    internal static List<string> Capture()
    {
        var target = new Border { Width = TargetWidth, Height = TargetHeight, Background = Brushes.Gray };
        var owner = new Window { Width = OwnerExtent, Height = OwnerExtent, Content = target, ShowInTaskbar = false };
        var child = new Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Gray };
        var popup = new Popup { PlacementTarget = target, Child = child, StaysOpen = false };
        try
        {
            owner.Show();
            owner.UpdateLayout();
            popup.IsOpen = true;
            Pump(owner);
            var captured = NativeMethods.GetCapture();
            var ownerHandle = new WindowInteropHelper(owner).Handle;
            var hasPopup = popup.IsOpen && captured != 0 && captured != ownerHandle;
            _ = System.Windows.Input.Mouse.Capture(target);
            Pump(owner);
            return [$"popup={hasPopup} closed={!popup.IsOpen} owner={NativeMethods.GetCapture() == ownerHandle}"];
        }
        finally
        {
            _ = System.Windows.Input.Mouse.Capture(null);
            popup.IsOpen = false;
            owner.Close();
        }
    }

    /// <summary>Runs the scenarios.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        var target = new Border { Width = TargetWidth, Height = TargetHeight, Background = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        var window = new Window { Left = OwnerPosition, Top = OwnerPosition, Width = OwnerExtent, Height = OwnerExtent, ShowInTaskbar = false, Content = new Grid { Children = { target } } };
        window.Show();
        window.UpdateLayout();
        var origin = target.PointToScreen(default);
        lines.Add($"target: {Format(origin.X)} {Format(origin.Y)}");
        _ = NativeMethods.SetCursorPos(CursorPosition, CursorPosition);
        foreach (var placement in Placements)
        {
            lines.Add($"placement {placement}: {Open(target, placement, 0, 0)}");
        }

        _ = NativeMethods.SetCursorPos(CursorOverWindow, CursorOverWindow);
        Pump(window);
        lines.Add($"mouse over window: {Open(target, PlacementMode.Mouse, 0, 0)}");
        lines.Add($"offset: {Open(target, PlacementMode.Bottom, Offset, Offset)}");
        lines.Add($"rectangle: {Open(target, PlacementMode.Bottom, 0, 0, new Rect(RectangleLeft, RectangleTop, RectangleWidth, RectangleHeight))}");
        lines.Add($"custom: {OpenCustom(target)}");
        window.Close();
        return lines;
    }

    /// <summary>Lets the dispatcher of a window handle the messages that wait for it.</summary>
    /// <param name="window">The window.</param>
    private static void Pump(Window window) => window.Dispatcher.Invoke(static () => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);

    /// <summary>Formats a coordinate.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string Format(double value) => Math.Round(value).ToString(CultureInfo.InvariantCulture);

    /// <summary>Opens a popup and reads the rectangle of its window.</summary>
    /// <param name="target">The target.</param>
    /// <param name="placement">The placement.</param>
    /// <param name="horizontal">The horizontal offset.</param>
    /// <param name="vertical">The vertical offset.</param>
    /// <param name="rectangle">The placement rectangle, or null.</param>
    /// <returns>The text.</returns>
    private static string Open(FrameworkElement target, PlacementMode placement, double horizontal, double vertical, Rect? rectangle = null)
    {
        var child = new Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        var popup = new Popup { Child = child, PlacementTarget = target, Placement = placement, HorizontalOffset = horizontal, VerticalOffset = vertical };
        if (rectangle is { } value)
        {
            popup.PlacementRectangle = value;
        }

        return Show(popup, child);
    }

    /// <summary>Opens a popup and describes the window that hosts its child, or the exception that opening raised.</summary>
    /// <param name="popup">The popup.</param>
    /// <param name="child">The child.</param>
    /// <returns>The text.</returns>
    private static string Show(Popup popup, Visual child)
    {
        try
        {
            popup.IsOpen = true;
            var text = Describe(child);
            popup.IsOpen = false;
            return text;
        }
        catch (Exception exception)
        {
            return exception.GetType().Name;
        }
    }

    /// <summary>Opens a popup with a custom placement callback.</summary>
    /// <param name="target">The target.</param>
    /// <returns>The text.</returns>
    private static string OpenCustom(FrameworkElement target)
    {
        var child = new Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        var popup = new Popup
        {
            Child = child,
            PlacementTarget = target,
            Placement = PlacementMode.Custom,
            CustomPopupPlacementCallback = static (popupSize, targetSize, _) => [new CustomPopupPlacement(new Point(targetSize.Width - popupSize.Width, 0), PopupPrimaryAxis.Horizontal)],
        };
        return Show(popup, child);
    }

    /// <summary>Describes the window that hosts the child of a popup.</summary>
    /// <param name="child">The child.</param>
    /// <returns>The rectangle of the window.</returns>
    private static string Describe(Visual child)
    {
        if (PresentationSource.FromVisual(child) is not HwndSource source)
        {
            return "no source";
        }

        return NativeMethods.GetWindowRect(source.Handle, out var rect)
            ? $"{rect.Left},{rect.Top} {rect.Right - rect.Left}x{rect.Bottom - rect.Top}"
            : "no rectangle";
    }

    /// <summary>The rectangle of a window.</summary>
    /// <param name="Left">The left edge.</param>
    /// <param name="Top">The top edge.</param>
    /// <param name="Right">The right edge.</param>
    /// <param name="Bottom">The bottom edge.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Rectangle(int Left, int Top, int Right, int Bottom);

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads the native handle with mouse capture on this thread.</summary>
        /// <returns>The captured window handle.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetCapture();

        /// <summary>Moves the cursor.</summary>
        /// <param name="x">The x coordinate.</param>
        /// <param name="y">The y coordinate.</param>
        /// <returns>True when it succeeded.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetCursorPos(int x, int y);

        /// <summary>Gets the outer rectangle of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="rectangle">Receives the rectangle.</param>
        /// <returns>True when it succeeded.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetWindowRect(nint window, out Rectangle rectangle);
    }
}
