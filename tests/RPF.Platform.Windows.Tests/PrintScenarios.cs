// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows.Controls;

namespace RPF.Platform.Windows.Tests;

/// <summary>Shows the real print dialog and presses its buttons from another thread, without any input from a person.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
[SupportedOSPlatform("windows")]
internal static partial class PrintScenarios
{
    /// <summary>The time that the driver waits for the dialog.</summary>
    private const int DialogTimeoutMilliseconds = 30_000;

    /// <summary>The time between two looks for the dialog.</summary>
    private const int PollMilliseconds = 50;

    /// <summary>The time that the dialog gets to settle after it appeared.</summary>
    private const int SettleMilliseconds = 1_000;

    /// <summary>The message <c>WM_COMMAND</c>.</summary>
    private const int CommandMessage = 0x0111;

    /// <summary>The identifier of the Print button, <c>IDOK</c>.</summary>
    private const int PrintId = 1;

    /// <summary>The identifier of the Cancel button, <c>IDCANCEL</c>.</summary>
    private const int CancelId = 2;

    /// <summary>The number of pages that the scenario gives to the dialog.</summary>
    private const int LastPage = 5;

    /// <summary>Runs the scenarios.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        PrintDialog dialog = new() { MinPage = 1, MaxPage = LastPage, UserPageRangeEnabled = true };
        lines.Add($"before: queue={dialog.PrintQueue is null} ticket={dialog.PrintTicket is null} range={dialog.PageRangeSelection} min={dialog.MinPage} max={dialog.MaxPage}");
        foreach (var id in new[] { CancelId, PrintId })
        {
            var driver = StartDriver(id);
            var result = dialog.ShowDialog();
            lines.Add($"press {id}: {driver.Finish()} result={result} queue={dialog.PrintQueue is not null} ticket={dialog.PrintTicket is not null} range={dialog.PageRangeSelection}");
        }

        return lines;
    }

    /// <summary>Starts the thread that drives the dialog.</summary>
    /// <param name="press">The identifier of the button to press.</param>
    /// <returns>The driver.</returns>
    private static Driver StartDriver(int press)
    {
        Driver driver = new();
        driver.Start(() => Drive(press));
        return driver;
    }

    /// <summary>Finds the dialog and presses a button.</summary>
    /// <param name="press">The identifier of the button to press.</param>
    /// <returns>A description of the dialog.</returns>
    private static string Drive(int press)
    {
        var deadline = Environment.TickCount64 + DialogTimeoutMilliseconds;
        nint dialog = 0;
        while (dialog == 0 && Environment.TickCount64 < deadline)
        {
            dialog = FindOwnDialog();
            if (dialog == 0)
            {
                Thread.Sleep(PollMilliseconds);
            }
        }

        if (dialog == 0)
        {
            return "no dialog";
        }

        Thread.Sleep(SettleMilliseconds);
        var button = NativeMethods.GetDlgItem(dialog, press);
        _ = NativeMethods.PostMessage(dialog, CommandMessage, press, button);
        return $"dialog button={button != 0}";
    }

    /// <summary>Finds the print dialog that belongs to this process.</summary>
    /// <returns>The dialog, or zero.</returns>
    private static nint FindOwnDialog()
    {
        var current = (uint)Environment.ProcessId;
        nint window = 0;
        while ((window = NativeMethods.FindWindowEx(0, window, "#32770", null)) != 0)
        {
            _ = NativeMethods.GetWindowThreadProcessId(window, out var process);
            if (process == current && NativeMethods.IsWindowVisible(window))
            {
                return window;
            }
        }

        return 0;
    }

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Finds a top level window after another one.</summary>
        /// <param name="parent">The parent, zero for the desktop.</param>
        /// <param name="after">The window after which to look.</param>
        /// <param name="className">The class.</param>
        /// <param name="title">The title, or null for any.</param>
        /// <returns>The window, or zero.</returns>
        [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint FindWindowEx(nint parent, nint after, string className, string? title);

        /// <summary>Gets the process of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="process">Receives the process.</param>
        /// <returns>The thread.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetWindowThreadProcessId(nint window, out uint process);

        /// <summary>Gets a control of a dialog.</summary>
        /// <param name="dialog">The dialog.</param>
        /// <param name="id">The identifier of the control.</param>
        /// <returns>The control, or zero.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetDlgItem(nint dialog, int id);

        /// <summary>Posts a message to a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="message">The message.</param>
        /// <param name="wide">The first parameter.</param>
        /// <param name="narrow">The second parameter.</param>
        /// <returns>True when the message was posted.</returns>
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, int message, nint wide, nint narrow);

        /// <summary>Tells whether a window is visible.</summary>
        /// <param name="window">The window.</param>
        /// <returns>True when it is.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowVisible(nint window);
    }

    /// <summary>Runs the driver on a thread of its own and keeps what it saw, or the exception that stopped it.</summary>
    private sealed class Driver
    {
        /// <summary>The thread of the driver.</summary>
        private Thread? _thread;

        /// <summary>What the driver saw.</summary>
        private string _text = string.Empty;

        /// <summary>Starts the driver.</summary>
        /// <param name="work">The work of the driver.</param>
        internal void Start(Func<string> work)
        {
            _thread = new(() =>
            {
                try
                {
                    _text = work();
                }
                catch (Exception exception)
                {
                    _text = exception.GetType().Name;
                }
            })
            {
                IsBackground = true,
            };
            _thread.Start();
        }

        /// <summary>Waits for the driver.</summary>
        /// <returns>What the driver saw.</returns>
        internal string Finish()
        {
            _thread!.Join();
            return _text;
        }
    }
}
