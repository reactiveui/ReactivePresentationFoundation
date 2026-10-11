// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that showing a window as a dialog makes the thread modal for the components that listen to <see cref="ComponentDispatcher"/>.</summary>
[NotInParallel]
public sealed class WindowShowDialogModalTests
{
    /// <summary>The dialog tells the thread that it is modal while it is shown and that it is not once it is closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowDialogMakesTheThreadModalWhileItIsShown()
    {
        var outcome = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var trace = new List<string>();
            ComponentDispatcher.EnterThreadModal += (_, _) => trace.Add("enter");
            ComponentDispatcher.LeaveThreadModal += (_, _) => trace.Add("leave");
            var window = new Window();
            _ = window.Dispatcher.BeginInvoke(() =>
            {
                trace.Add($"inside:{ComponentDispatcher.IsThreadModal}");
                window.DialogResult = true;
            });

            var result = window.ShowDialog();

            trace.Add($"after:{ComponentDispatcher.IsThreadModal}:{result}");
            return string.Join(',', trace);
        });

        await Assert.That(outcome).IsEqualTo("enter,inside:True,leave,after:False:True");
    }

    /// <summary>Nested dialogs raise the enter event once and the leave event when the last one closes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedDialogsRaiseTheModalEventsOnce()
    {
        var outcome = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var trace = new List<string>();
            ComponentDispatcher.EnterThreadModal += (_, _) => trace.Add("enter");
            ComponentDispatcher.LeaveThreadModal += (_, _) => trace.Add("leave");
            var outer = new Window();
            var inner = new Window();
            _ = outer.Dispatcher.BeginInvoke(() =>
            {
                _ = outer.Dispatcher.BeginInvoke(() => inner.DialogResult = false);
                _ = inner.ShowDialog();
                trace.Add($"inner-closed:{ComponentDispatcher.IsThreadModal}");
                outer.DialogResult = true;
            });

            _ = outer.ShowDialog();

            trace.Add($"after:{ComponentDispatcher.IsThreadModal}");
            return string.Join(',', trace);
        });

        await Assert.That(outcome).IsEqualTo("enter,inner-closed:True,leave,after:False");
    }
}
