// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace RPF.UIAutomationClient.Tests;

/// <summary>A shown window with a button, a check box, a list box and a text box that the automation tests drive.</summary>
internal sealed class UiaScene : IDisposable
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The height of the single line controls.</summary>
    private const double RowHeight = 24;

    /// <summary>The largest value of the slider.</summary>
    private const double SliderMaximum = 10;

    /// <summary>The first value of the slider.</summary>
    private const double SliderStart = 3;

    /// <summary>The number of rows of the list box.</summary>
    private const int ListRows = 4;

    /// <summary>Initializes a new instance of the <see cref="UiaScene"/> class and shows its window.</summary>
    internal UiaScene()
    {
        Button = new() { Content = "OK", Height = RowHeight };
        System.Windows.Automation.AutomationProperties.SetAutomationId(Button, UiaFind.ButtonId);
        CheckBox = new() { Content = "Remember", Height = RowHeight };
        System.Windows.Automation.AutomationProperties.SetAutomationId(CheckBox, UiaFind.CheckBoxId);
        ListBox = new() { Height = RowHeight * ListRows };
        _ = ListBox.Items.Add("Alpha");
        _ = ListBox.Items.Add("Beta");
        _ = ListBox.Items.Add("Gamma");
        System.Windows.Automation.AutomationProperties.SetAutomationId(ListBox, UiaFind.ListId);
        TextBox = new() { Text = "hello", Height = RowHeight };
        System.Windows.Automation.AutomationProperties.SetAutomationId(TextBox, UiaFind.EditId);
        Slider = new() { Minimum = 0, Maximum = SliderMaximum, Value = SliderStart, Height = RowHeight };
        System.Windows.Automation.AutomationProperties.SetAutomationId(Slider, UiaFind.SliderId);
        StackPanel panel = new();
        _ = panel.Children.Add(Button);
        _ = panel.Children.Add(CheckBox);
        _ = panel.Children.Add(ListBox);
        _ = panel.Children.Add(TextBox);
        _ = panel.Children.Add(Slider);
        Window = new() { Title = "Scene", Content = panel, Width = WindowWidth, Height = WindowHeight };
        Window.Show();
        Handle = new WindowInteropHelper(Window).Handle;
    }

    /// <summary>Gets the window.</summary>
    internal Window Window { get; }

    /// <summary>Gets the native handle of the window.</summary>
    internal IntPtr Handle { get; }

    /// <summary>Gets the button.</summary>
    internal Button Button { get; }

    /// <summary>Gets the check box.</summary>
    internal CheckBox CheckBox { get; }

    /// <summary>Gets the list box.</summary>
    internal ListBox ListBox { get; }

    /// <summary>Gets the text box.</summary>
    internal TextBox TextBox { get; }

    /// <summary>Gets the slider.</summary>
    internal Slider Slider { get; }

    /// <summary>Closes the window.</summary>
    public void Dispose() => Window.Close();

    /// <summary>Runs the part of a test that works with a scene on a thread of its own, so that the dispatcher belongs to the test.</summary>
    /// <typeparam name="T">The type of what the test reads.</typeparam>
    /// <param name="body">Creates the scene, drives it and reads the values to assert.</param>
    /// <returns>The values that were read.</returns>
    internal static Task<T> Run<T>(Func<T> body) =>
        Task.Factory.StartNew(body, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    /// <summary>Runs queued dispatcher operations of this thread.</summary>
    internal static void Pump()
    {
        DispatcherFrame frame = new();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);
    }
}
