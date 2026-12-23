// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Shows real message boxes and presses their buttons from another thread, without any input from a person.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
[SupportedOSPlatform("windows")]
internal static partial class MessageBoxScenarios
{
    /// <summary>The time that the driver waits for a dialog.</summary>
    private const int DialogTimeoutMilliseconds = 10_000;

    /// <summary>The time between two looks for a dialog.</summary>
    private const int PollMilliseconds = 25;

    /// <summary>The time that the dialog gets to handle a request to close.</summary>
    private const int CloseMilliseconds = 100;

    /// <summary>The message <c>WM_CLOSE</c>.</summary>
    private const int CloseMessage = 0x0010;

    /// <summary>The message <c>WM_COMMAND</c>.</summary>
    private const int CommandMessage = 0x0111;

    /// <summary>The window style bit of a default push button, <c>BS_DEFPUSHBUTTON</c>.</summary>
    private const int DefaultButtonStyle = 1;

    /// <summary>The index of the window style, <c>GWL_STYLE</c>.</summary>
    private const int StyleIndex = -16;

    /// <summary>The relation of a dialog to its owner, <c>GW_OWNER</c>.</summary>
    private const uint OwnerRelation = 4;

    /// <summary>The identifier of the first button, <c>IDOK</c>.</summary>
    private const int FirstButtonId = 1;

    /// <summary>The identifier of the last button of a message box, <c>IDCONTINUE</c>.</summary>
    private const int LastButtonId = 11;

    /// <summary>The identifier of the static text of a dialog, <c>IDC_STATIC</c>.</summary>
    private const int StaticId = 0xFFFF;

    /// <summary>The position of the owner window.</summary>
    private const int OwnerPosition = 100;

    /// <summary>The size of the owner window.</summary>
    private const int OwnerExtent = 200;

    /// <summary>The caption of the message boxes.</summary>
    private const string Caption = "Scenario caption";

    /// <summary>The text of the message boxes.</summary>
    private const string Text = "Scenario text";

    /// <summary>The message boxes that the scenario shows, with the index of the button to press and whether to close the box first.</summary>
    private static readonly (MessageBoxButton Button, MessageBoxImage Icon, MessageBoxResult Default, int Press, bool Close)[] Cases =
    [
        (MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, 0, false),
        (MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, 0, true),
        (MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.None, 1, false),
        (MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel, 0, false),
        (MessageBoxButton.OKCancel, MessageBoxImage.None, MessageBoxResult.None, 1, true),
        (MessageBoxButton.YesNo, MessageBoxImage.Error, MessageBoxResult.No, 0, false),
        (MessageBoxButton.YesNo, MessageBoxImage.None, MessageBoxResult.None, 1, false),
        (MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.None, 2, false),
        (MessageBoxButton.YesNoCancel, MessageBoxImage.None, MessageBoxResult.Cancel, 1, false),
        (MessageBoxButton.YesNoCancel, MessageBoxImage.Information, MessageBoxResult.None, 0, true),
    ];

    /// <summary>Compares physical button and icon placement under both reading directions.</summary>
    /// <returns>Relative coordinates independent of DPI and language.</returns>
    internal static List<string> ReadingDirections()
    {
        List<string> lines = [];
        foreach (var options in new[] { MessageBoxOptions.None, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign })
        {
            Driver driver = new();
            driver.Start(MeasureDialog);
            var result = MessageBox.Show(Text, Caption, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No, options);
            lines.Add($"{driver.Finish()} result={result}");
        }

        return lines;
    }

    /// <summary>Runs the scenarios.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        foreach (var (button, icon, defaultResult, press, close) in Cases)
        {
            var driver = StartDriver(press, close, 0);
            var result = MessageBox.Show(Text, Caption, button, icon, defaultResult);
            lines.Add($"{button}/{icon}/{defaultResult}: {driver.Finish()} result={result}");
        }

        Window owner = new() { Left = OwnerPosition, Top = OwnerPosition, Width = OwnerExtent, Height = OwnerExtent, ShowInTaskbar = false };
        owner.Show();
        var ownedDriver = StartDriver(0, false, new WindowInteropHelper(owner).Handle);
        var ownedResult = MessageBox.Show(owner, Text, Caption);
        lines.Add($"owned: {ownedDriver.Finish()} result={ownedResult}");
        owner.Close();
        return lines;
    }

    /// <summary>Reads child screen positions and closes only this process's dialog.</summary>
    /// <returns>The relative positions of the buttons, text and icon.</returns>
    private static string MeasureDialog()
    {
        const int IconId = 20;
        var dialog = WaitForDialog();
        if (dialog == 0)
        {
            return "missing dialog";
        }

        const int Yes = (int)MessageBoxResult.Yes;
        const int No = (int)MessageBoxResult.No;
        try
        {
            var yes = LeftOf(dialog, Yes);
            var no = LeftOf(dialog, No);
            var icon = LeftOf(dialog, IconId);
            var text = LeftOf(dialog, StaticId);
            return $"yesLeft={yes < no} iconLeft={icon < text}";
        }
        finally
        {
            _ = NativeMethods.PostMessage(dialog, CommandMessage, No, NativeMethods.GetDlgItem(dialog, No));
        }
    }

    /// <summary>Reads the left screen coordinate of a child.</summary>
    /// <param name="dialog">The message box.</param>
    /// <param name="id">The child identifier.</param>
    /// <returns>The physical left coordinate.</returns>
    private static int LeftOf(nint dialog, int id)
    {
        var child = NativeMethods.GetDlgItem(dialog, id);
        if (child == 0 || NativeMethods.GetWindowRect(child, out var bounds) == 0)
        {
            throw new InvalidOperationException($"Missing child {id}.");
        }

        return bounds.Left;
    }

    /// <summary>Starts the thread that drives the next dialog.</summary>
    /// <param name="press">The index of the button to press.</param>
    /// <param name="close">Whether to send <c>WM_CLOSE</c> first.</param>
    /// <param name="expectedOwner">The window that must own the dialog, or zero.</param>
    /// <returns>The driver.</returns>
    private static Driver StartDriver(int press, bool close, nint expectedOwner)
    {
        Driver driver = new();
        driver.Start(() => Drive(press, close, expectedOwner));
        return driver;
    }

    /// <summary>Finds the dialog, describes it, and presses a button or closes it.</summary>
    /// <param name="press">The index of the button to press among the buttons in the order of their identifiers.</param>
    /// <param name="close">Whether to send <c>WM_CLOSE</c> first.</param>
    /// <param name="expectedOwner">The window that must own the dialog, or zero.</param>
    /// <returns>The description of the dialog.</returns>
    private static string Drive(int press, bool close, nint expectedOwner)
    {
        var dialog = WaitForDialog();
        if (dialog == 0)
        {
            return "no dialog";
        }

        var buttons = FindButtons(dialog);
        var owner = expectedOwner == 0 ? string.Empty : $" owned={NativeMethods.GetWindow(dialog, OwnerRelation) == expectedOwner}";
        var text = TextOf(NativeMethods.GetDlgItem(dialog, StaticId));
        var description = $"buttons=[{Describe(buttons)}] default={DefaultOf(buttons)} text={text}{owner}";
        if (close)
        {
            _ = NativeMethods.SendMessage(dialog, CloseMessage, 0, 0);
            Thread.Sleep(CloseMilliseconds);
        }

        if (NativeMethods.IsWindow(dialog))
        {
            var target = buttons[Math.Min(press, buttons.Count - 1)];
            _ = NativeMethods.PostMessage(dialog, CommandMessage, target.Id, NativeMethods.GetDlgItem(dialog, target.Id));
        }

        return description;
    }

    /// <summary>Waits for the dialog of this process.</summary>
    /// <returns>The dialog, or zero when none appeared in time.</returns>
    private static nint WaitForDialog()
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

        return dialog;
    }

    /// <summary>Finds the buttons of a message box in the order of their identifiers.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The buttons.</returns>
    private static List<DialogButton> FindButtons(nint dialog)
    {
        List<DialogButton> buttons = [];
        for (var id = FirstButtonId; id <= LastButtonId; id++)
        {
            var item = NativeMethods.GetDlgItem(dialog, id);
            if (item != 0)
            {
                buttons.Add(new(id, $"{id.ToString(CultureInfo.InvariantCulture)}:{TextOf(item)}", (NativeMethods.GetWindowLong(item, StyleIndex) & DefaultButtonStyle) == DefaultButtonStyle));
            }
        }

        return buttons;
    }

    /// <summary>Joins the descriptions of the buttons.</summary>
    /// <param name="buttons">The buttons.</param>
    /// <returns>The descriptions separated by a bar.</returns>
    private static string Describe(List<DialogButton> buttons)
    {
        StringBuilder text = new();
        foreach (var button in buttons)
        {
            _ = text.Length == 0 ? text.Append(button.Description) : text.Append('|').Append(button.Description);
        }

        return text.ToString();
    }

    /// <summary>Finds the identifier of the default button.</summary>
    /// <param name="buttons">The buttons.</param>
    /// <returns>The identifier as text, or none.</returns>
    private static string DefaultOf(List<DialogButton> buttons)
    {
        foreach (var button in buttons)
        {
            if (button.IsDefault)
            {
                return button.Id.ToString(CultureInfo.InvariantCulture);
            }
        }

        return "none";
    }

    /// <summary>Finds a dialog with the caption that belongs to this process.</summary>
    /// <returns>The dialog, or zero.</returns>
    private static nint FindOwnDialog()
    {
        var current = (uint)Environment.ProcessId;
        nint window = 0;
        while ((window = NativeMethods.FindWindowEx(0, window, "#32770", Caption)) != 0)
        {
            _ = NativeMethods.GetWindowThreadProcessId(window, out var process);
            if (process == current)
            {
                return window;
            }
        }

        return 0;
    }

    /// <summary>Reads the text of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The text.</returns>
    private static string TextOf(nint window)
    {
        if (window == 0)
        {
            return string.Empty;
        }

        var length = NativeMethods.GetWindowTextLength(window);
        var buffer = new byte[(length + 1) * sizeof(char)];
        var read = NativeMethods.GetWindowText(window, ref buffer[0], length + 1);
        return Encoding.Unicode.GetString(buffer, 0, read * sizeof(char));
    }

    /// <summary>Physical coordinates of a Win32 RECT.</summary>
    /// <param name="Left">Left coordinate.</param>
    /// <param name="Top">Top coordinate.</param>
    /// <param name="Right">Right coordinate.</param>
    /// <param name="Bottom">Bottom coordinate.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Bounds(int Left, int Top, int Right, int Bottom);

    /// <summary>A button of a message box.</summary>
    /// <param name="Id">The identifier of the button.</param>
    /// <param name="Description">The identifier and the text of the button.</param>
    /// <param name="IsDefault">Whether the button is the default button.</param>
    private readonly record struct DialogButton(int Id, string Description, bool IsDefault);

    /// <summary>The functions of Windows that the scenarios call.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads the physical window rectangle.</summary>
        /// <param name="window">The child handle.</param>
        /// <param name="bounds">The rectangle in screen coordinates.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetWindowRect(nint window, out Bounds bounds);

        /// <summary>Finds a top level window after another one.</summary>
        /// <param name="parent">The parent, zero for the desktop.</param>
        /// <param name="after">The window after which to look.</param>
        /// <param name="className">The class.</param>
        /// <param name="title">The title.</param>
        /// <returns>The window, or zero.</returns>
        [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint FindWindowEx(nint parent, nint after, string className, string title);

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

        /// <summary>Sends a message to a window and waits for the result.</summary>
        /// <param name="window">The window.</param>
        /// <param name="message">The message.</param>
        /// <param name="wide">The first parameter.</param>
        /// <param name="narrow">The second parameter.</param>
        /// <returns>The result.</returns>
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SendMessage(nint window, int message, nint wide, nint narrow);

        /// <summary>Gets the length of the text of a window.</summary>
        /// <param name="window">The window.</param>
        /// <returns>The length in characters.</returns>
        [LibraryImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetWindowTextLength(nint window);

        /// <summary>Gets the text of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="text">The first byte of the buffer.</param>
        /// <param name="count">The size of the buffer in characters.</param>
        /// <returns>The number of characters copied.</returns>
        [LibraryImport("user32.dll", EntryPoint = "GetWindowTextW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetWindowText(nint window, ref byte text, int count);

        /// <summary>Gets a value of a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="index">The index of the value.</param>
        /// <returns>The value.</returns>
        [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetWindowLong(nint window, int index);

        /// <summary>Gets a related window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="relation">The relation.</param>
        /// <returns>The related window.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetWindow(nint window, uint relation);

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

        /// <summary>Tells whether a window still exists.</summary>
        /// <param name="window">The window.</param>
        /// <returns>True when it exists.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindow(nint window);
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
