// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the composition target of a window source and its resolution messages and describes what happens as text.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
internal static partial class HostingScenarios
{
    /// <summary>The message <c>WM_DPICHANGED</c>.</summary>
    private const int DpiChanged = 0x02E0;

    /// <summary>The resolution of the default scale.</summary>
    private const int DefaultDpi = 96;

    /// <summary>The resolution that the scenario announces.</summary>
    private const int DoubleDpi = 192;

    /// <summary>The integers in a rectangle.</summary>
    private const int RectFields = 4;

    /// <summary>The bytes in a rectangle.</summary>
    private const int RectBytes = RectFields * sizeof(int);

    /// <summary>The factor of the larger window.</summary>
    private const int Doubled = 2;

    /// <summary>The width of the window.</summary>
    private const int WindowWidth = 120;

    /// <summary>The height of the window.</summary>
    private const int WindowHeight = 80;

    /// <summary>A render mode that does not exist.</summary>
    private const int UnknownRenderMode = 7;

    /// <summary>The style <c>WS_POPUP</c>.</summary>
    private const int PopupStyle = unchecked((int)0x80000000);

    /// <summary>The format of a matrix.</summary>
    private const string Number = "0.###";

    /// <summary>Runs the scenarios of the composition target.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> RunTarget()
    {
        List<string> lines = [];
        HwndSourceParameters parameters = new("target", WindowWidth, WindowHeight) { WindowStyle = PopupStyle };
        using var source = new HwndSource(parameters);
        var target = source.CompositionTarget;
        lines.Add($"target same: {ReferenceEquals(target, source.CompositionTarget)}");
        lines.Add($"target defaults: {Mode(target)} {target.BackgroundColor} perpixel={target.UsesPerPixelOpacity} root={target.RootVisual is null}");
        lines.Add($"target device: {Matrix(target.TransformToDevice)} {Matrix(target.TransformFromDevice)}");
        target.RenderMode = RenderMode.SoftwareOnly;
        target.BackgroundColor = Colors.Red;
        DrawingVisual root = new();
        target.RootVisual = root;
        lines.Add($"target set: {Mode(target)} {target.BackgroundColor} root={ReferenceEquals(target.RootVisual, root)}");
        target.RootVisual = null;
        lines.Add($"target cleared: {target.RootVisual is null}");
        Check("target bad mode", target, static t => t.RenderMode = (RenderMode)UnknownRenderMode, lines);
        Check("target zero handle", target, static _ => new HwndTarget(IntPtr.Zero).Dispose(), lines);
        source.DpiChanged += (_, e) => lines.Add($"target dpi event: {e.OldDpi.PixelsPerInchX} {e.NewDpi.PixelsPerInchX} {e.SuggestedRect.Width} handled={e.Handled}");
        var suggested = Marshal.AllocHGlobal(RectBytes);
        try
        {
            int[] rectangle = [0, 0, WindowWidth * Doubled, WindowHeight * Doubled];
            Marshal.Copy(rectangle, 0, suggested, RectFields);
            _ = NativeMethods.SendMessage(source.Handle, DpiChanged, (nint)((DoubleDpi << 16) | DoubleDpi), suggested);
        }
        finally
        {
            Marshal.FreeHGlobal(suggested);
        }

        lines.Add($"target after dpi message: {Matrix(target.TransformToDevice)} {Matrix(target.TransformFromDevice)}");
        lines.Add($"target dpi default: {DefaultDpi}");
        source.Dispose();
        Check("target disposed mode", target, static t => _ = t.RenderMode, lines);
        Check("target disposed root", target, static t => _ = t.RootVisual, lines);
        Check("target disposed transform", target, static t => _ = t.TransformToDevice, lines);
        target.Dispose();
        lines.Add("target dispose twice: ok");
        return lines;
    }

    /// <summary>Describes the render mode of a target.</summary>
    /// <param name="target">The target.</param>
    /// <returns>The text.</returns>
    private static string Mode(HwndTarget target) => target.RenderMode.ToString();

    /// <summary>Describes the scale and offset of a matrix.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>The text.</returns>
    private static string Matrix(Matrix matrix)
    {
        var culture = CultureInfo.InvariantCulture;
        return $"[{matrix.M11.ToString(Number, culture)},{matrix.M22.ToString(Number, culture)},{matrix.OffsetX.ToString(Number, culture)},{matrix.OffsetY.ToString(Number, culture)}]";
    }

    /// <summary>Runs an action and records whether and how it throws.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <typeparam name="T">The type of the argument.</typeparam>
    /// <param name="argument">The argument of the action.</param>
    /// <param name="action">The action.</param>
    /// <param name="lines">Receives the observation.</param>
    private static void Check<T>(string name, T argument, Action<T> action, List<string> lines)
    {
        try
        {
            action(argument);
            lines.Add($"{name}: no exception");
        }
        catch (Exception exception)
        {
            lines.Add($"{name}: {exception.GetType().Name}");
        }
    }

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sends a message to a window and waits for the result.</summary>
        /// <param name="window">The window.</param>
        /// <param name="message">The message.</param>
        /// <param name="wide">The first parameter.</param>
        /// <param name="narrow">The second parameter.</param>
        /// <returns>The result.</returns>
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SendMessage(nint window, int message, nint wide, nint narrow);
    }
}
