// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Threading;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Helpers that walk the provider tree of a window through the public provider interfaces.</summary>
internal static class ProviderSide
{
    /// <summary>The property identifier of the name.</summary>
    internal const int NameProperty = 30_005;

    /// <summary>The property identifier of the automation identifier.</summary>
    internal const int AutomationIdProperty = 30_011;

    /// <summary>Finds the first provider below a provider, depth first, whose automation identifier matches.</summary>
    /// <param name="start">The provider to start from.</param>
    /// <param name="automationId">The automation identifier.</param>
    /// <returns>The provider, or null.</returns>
    internal static IRawElementProviderFragment? FindById(IRawElementProviderFragment start, string automationId)
    {
        if ((string?)start.GetPropertyValue(AutomationIdProperty) == automationId)
        {
            return start;
        }

        for (var child = start.Navigate(NavigateDirection.FirstChild); child is not null; child = child.Navigate(NavigateDirection.NextSibling))
        {
            if (FindById(child, automationId) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Calls a function on another thread while this thread keeps its dispatcher running, as a client in another thread would.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="work">The function.</param>
    /// <returns>The result.</returns>
    internal static T FromOtherThread<T>(Func<T> work)
    {
        DispatcherFrame frame = new();
        var dispatcher = Dispatcher.CurrentDispatcher;
        T result = default!;
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                result = work();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                _ = dispatcher.BeginInvoke(() => frame.Continue = false);
            }
        });
        thread.Start();
        Dispatcher.PushFrame(frame);
        thread.Join();
        return failure is null ? result : throw new InvalidOperationException("The call on the other thread failed.", failure);
    }
}
