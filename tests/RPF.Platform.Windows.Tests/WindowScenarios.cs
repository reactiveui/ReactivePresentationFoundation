// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Sends window messages to real windows and describes the answers as text.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
[SupportedOSPlatform("windows")]
internal static partial class WindowScenarios
{
    /// <summary>The message <c>WM_TABLET_QUERYSYSTEMGESTURESTATUS</c>.</summary>
    private const int QueryGestureStatus = 0x02CC;

    /// <summary>The message <c>WM_QUERYENDSESSION</c>.</summary>
    private const int QueryEndSession = 0x0011;

    /// <summary>The flag <c>ENDSESSION_LOGOFF</c>.</summary>
    private const long EndSessionLogoff = 0x80000000;

    /// <summary>The parent that selects the message windows, <c>HWND_MESSAGE</c>.</summary>
    private const nint MessageParent = -3;

    /// <summary>The coordinate of the middle of a test window, as the low and high word of a point.</summary>
    private const int Center = Position + (Extent / 2);

    /// <summary>The position of the test windows.</summary>
    private const int Position = 120;

    /// <summary>The size of the test windows.</summary>
    private const int Extent = 240;

    /// <summary>Runs the scenarios of the gesture status query.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> RunStylus()
    {
        List<string> lines = [];
        var window = new Window { Left = Position, Top = Position, Width = Extent, Height = Extent, ShowInTaskbar = false, Content = new Border { Background = System.Windows.Media.Brushes.White } };
        window.Show();
        var handle = new WindowInteropHelper(window).Handle;
        lines.Add($"gesture default: {Query(handle)}");
        Stylus.SetIsFlicksEnabled(window, false);
        lines.Add($"gesture flicks off: {Query(handle)}");
        Stylus.SetIsPressAndHoldEnabled(window, false);
        lines.Add($"gesture press off: {Query(handle)}");
        Stylus.SetIsTapFeedbackEnabled(window, false);
        lines.Add($"gesture tap off: {Query(handle)}");
        Stylus.SetIsTouchFeedbackEnabled(window, false);
        lines.Add($"gesture touch off: {Query(handle)}");
        Stylus.SetIsFlicksEnabled(window, true);
        Stylus.SetIsPressAndHoldEnabled(window, true);
        Stylus.SetIsTapFeedbackEnabled(window, true);
        Stylus.SetIsTouchFeedbackEnabled(window, true);
        lines.Add($"gesture all on: {Query(handle)}");
        window.Close();
        return lines;
    }

    /// <summary>Runs the scenarios of the end of the session.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> RunSession()
    {
        List<string> lines = [];
        var application = new Application();
        var window = new Window { Left = Position, Top = Position, Width = Extent, Height = Extent, ShowInTaskbar = false };
        window.Show();
        application.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        List<string> seen = [];
        var cancel = false;
        application.SessionEnding += (_, e) =>
        {
            seen.Add($"{e.ReasonSessionEnding}");
            e.Cancel = cancel;
        };
        _ = application.Dispatcher.BeginInvoke(() =>
        {
            _ = Broadcast(0);
            lines.Add($"session shutdown: {string.Join(',', seen)}");
            seen.Clear();
            _ = Broadcast(unchecked((nint)EndSessionLogoff));
            lines.Add($"session logoff: {string.Join(',', seen)}");
            seen.Clear();
            cancel = true;
            lines.Add($"session cancelled: {Broadcast(0)} {string.Join(',', seen)}");
            application.Shutdown();
        });
        _ = application.Run();
        return lines;
    }

    /// <summary>Sends the query to every top level and message window of the calling thread and combines the answers.</summary>
    /// <param name="flags">The flags of the message.</param>
    /// <returns>The answers, which are one when every window agreed to end the session.</returns>
    private static nint Broadcast(nint flags)
    {
        var thread = NativeMethods.GetCurrentThreadId();
        nint answer = 1;
        foreach (var parent in new nint[] { 0, MessageParent })
        {
            nint window = 0;
            while ((window = NativeMethods.FindWindowEx(parent, window, null, null)) != 0)
            {
                if (NativeMethods.GetWindowThreadProcessId(window, out _) == thread && NativeMethods.SendMessage(window, QueryEndSession, 0, flags) == 0)
                {
                    answer = 0;
                }
            }
        }

        return answer;
    }

    /// <summary>Asks a window for its system gesture status.</summary>
    /// <param name="handle">The window.</param>
    /// <returns>The answer in hexadecimal.</returns>
    private static string Query(nint handle) =>
        NativeMethods.SendMessage(handle, QueryGestureStatus, 0, Center | (Center << 16)).ToString("X", CultureInfo.InvariantCulture);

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

        /// <summary>Finds a window of a parent.</summary>
        /// <param name="parent">The parent.</param>
        /// <param name="after">The window after which to look.</param>
        /// <param name="className">The class, or null.</param>
        /// <param name="title">The title, or null.</param>
        /// <returns>The window, or zero.</returns>
        [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint FindWindowEx(nint parent, nint after, string? className, string? title);

        /// <summary>Gets the thread of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="process">Receives the process.</param>
        /// <returns>The thread.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetWindowThreadProcessId(nint window, out uint process);

        /// <summary>Gets the identifier of the calling thread.</summary>
        /// <returns>The identifier.</returns>
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetCurrentThreadId();
    }
}
