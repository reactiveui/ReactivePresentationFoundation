// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.Validation.FrameworkParentChangeWpfOracle;

/// <summary>Observes shutdown during a detached child's context notification on genuine WPF.</summary>
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var parent = new StackPanel { DataContext = new object() };
        var branch = new StackPanel();
        var leaf = new Button();
        branch.Children.Add(leaf);
        parent.Children.Add(branch);
        var window = new Window { Content = parent, Width = 160, Height = 100, ShowInTaskbar = false };
        var events = new List<string>();
        var contextError = new InvalidOperationException("context error");
        var unloadError = new InvalidOperationException("unload error");
        var closed = false;
        window.Closed += (_, _) => { closed = true; events.Add("window-closed"); };
        window.Show();
        var frame = new DispatcherFrame();
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        var initiallyLoaded = window.IsLoaded && branch.IsLoaded && leaf.IsLoaded;
        var detachedAtContext = false;
        var loadedAfterShutdown = false;
        var closedAtBranchUnload = false;
        branch.DataContextChanged += (_, _) =>
        {
            events.Add("context-enter");
            detachedAtContext = branch.Parent is null && VisualTreeHelper.GetParent(branch) is null && parent.Children.Count == 0 && branch.IsLoaded && leaf.IsLoaded;
            window.Dispatcher.InvokeShutdown();
            loadedAfterShutdown = branch.IsLoaded && leaf.IsLoaded;
            events.Add("context-throw");
            throw contextError;
        };
        branch.Unloaded += (_, args) =>
        {
            if (!ReferenceEquals(args.OriginalSource, branch))
            {
                return;
            }

            events.Add("branch-unloaded");
            closedAtBranchUnload = closed;
            throw unloadError;
        };
        leaf.Unloaded += (_, args) =>
        {
            if (ReferenceEquals(args.OriginalSource, leaf))
            {
                events.Add("leaf-unloaded");
            }
        };
        Exception? failure = null;
        try
        {
            parent.Children.Remove(branch);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            initiallyLoaded,
            detachedAtContext,
            loadedAfterShutdown,
            closedAtBranchUnload,
            contextErrorWon = ReferenceEquals(failure, contextError),
            unloadErrorWon = ReferenceEquals(failure, unloadError),
            failureType = failure?.GetType().FullName,
            branchLoaded = branch.IsLoaded,
            leafLoaded = leaf.IsLoaded,
            shutdownFinished = window.Dispatcher.HasShutdownFinished,
            events,
        }));
        return initiallyLoaded ? 0 : 1;
    }
}
