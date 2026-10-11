// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Native-backed initialization retry through a visual logical parent.</summary>
public sealed class FrameworkElementChildInitializationRetryTests
{
    /// <summary>A same-parent retry initializes an attached child after inheritance notification fails.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SameParentRetryAfterInheritedPropertyFailureInitializesChildOnce()
    {
        var actual = Observe(static () =>
        {
            var parent = new Parent { DataContext = "value" };
            var child = new Child();
            var changes = 0;
            var initialized = 0;
            var callbackParent = false;
            var callbackInitialized = true;
            var eventParent = false;
            var eventInitialized = false;
            child.DataContextChanged += (_, _) =>
            {
                changes++;
                callbackParent = ReferenceEquals(child.Parent, parent);
                callbackInitialized = child.IsInitialized;
                throw new InvalidOperationException("inherited");
            };
            child.Initialized += (_, _) =>
            {
                initialized++;
                eventParent = ReferenceEquals(child.Parent, parent);
                eventInitialized = child.IsInitialized;
            };

            var first = Failure(() => parent.Add(child));
            var afterFailure = $"{first}:{parent.IsInitialized}:{ReferenceEquals(child.Parent, parent)}:{child.IsInitialized}:{changes}:"
                + $"{initialized}:{child.DataContext}:{callbackParent}:{callbackInitialized}";
            var retry = Failure(() => parent.Add(child));
            var afterRetry = $"{retry}:{ReferenceEquals(child.Parent, parent)}:{child.IsInitialized}:{changes}:{initialized}:{eventParent}:{eventInitialized}";
            var third = Failure(() => parent.Add(child));
            return $"{afterFailure}|{afterRetry}|{third}:{changes}:{initialized}";
        });

        await Assert.That(actual).IsEqualTo("InvalidOperationException:True:True:False:1:0:value:True:False|none:True:True:1:1:True:True|none:1:1");
    }

    /// <summary>A same-parent retry initializes an attached child after inheritance notification fails.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentParentRetryAfterInheritedPropertyFailureInitializesChildOnce()
    {
        var actual = Observe(static () =>
        {
            var parent = new ContentParent { DataContext = "value" };
            var child = new Child();
            var changes = 0;
            var initialized = 0;
            var callbackParent = false;
            var callbackInitialized = true;
            var eventParent = false;
            var eventInitialized = false;
            child.DataContextChanged += (_, _) =>
            {
                changes++;
                callbackParent = ReferenceEquals(child.Parent, parent);
                callbackInitialized = child.IsInitialized;
                throw new InvalidOperationException("inherited");
            };
            child.Initialized += (_, _) =>
            {
                initialized++;
                eventParent = ReferenceEquals(child.Parent, parent);
                eventInitialized = child.IsInitialized;
            };

            var first = Failure(() => parent.Add(child));
            var afterFailure = $"{first}:{parent.IsInitialized}:{ReferenceEquals(child.Parent, parent)}:{child.IsInitialized}:{changes}:"
                + $"{initialized}:{child.DataContext}:{callbackParent}:{callbackInitialized}";
            var retry = Failure(() => parent.Add(child));
            var afterRetry = $"{retry}:{ReferenceEquals(child.Parent, parent)}:{child.IsInitialized}:{changes}:{initialized}:{eventParent}:{eventInitialized}";
            var third = Failure(() => parent.Add(child));
            return $"{afterFailure}|{afterRetry}|{third}:{changes}:{initialized}";
        });

        await Assert.That(actual).IsEqualTo("InvalidOperationException:True:True:False:1:0:value:True:False|none:True:True:1:1:True:True|none:1:1");
    }

    /// <summary>Captures an operation exception type.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception type or none.</returns>
    private static string Failure(Action action)
    {
        try
        {
            action();
            return "none";
        }
        catch (Exception exception)
        {
            return exception.GetType().Name;
        }
    }

    /// <summary>Observes WPF behavior on an STA thread.</summary>
    /// <param name="action">The observation.</param>
    /// <returns>The observation result.</returns>
    private static string Observe(Func<string> action)
    {
        string? result = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Exposes logical attachment.</summary>
    private sealed class Parent : FrameworkElement
    {
        /// <summary>Attaches a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Add(object child) => AddLogicalChild(child);
    }

    /// <summary>Exposes logical attachment from a content owner.</summary>
    private sealed class ContentParent : FrameworkContentElement
    {
        /// <summary>Attaches a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Add(object child) => AddLogicalChild(child);
    }

    /// <summary>Represents a visual framework child.</summary>
    private sealed class Child : FrameworkElement;
}
