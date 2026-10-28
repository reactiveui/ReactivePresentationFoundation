// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Native-backed initialization ordering for logical-child detachment and reentry.</summary>
public sealed class FrameworkElementChildDetachInitializationTests
{
    /// <summary>A failed context refresh stops initialization; a successful detach completes it.</summary>
    /// <param name="contentParent">Whether the logical owner is a content element.</param>
    /// <param name="failDetach">Whether the detach context notification also fails.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DetachAfterFailedAttachmentRespectsContextFailure(bool contentParent, bool failDetach)
    {
        var actual = Observe(() =>
        {
            var (parent, add, remove) = CreateParent(contentParent);
            var child = new FrameworkElement();
            var marker = new InvalidOperationException("inherited");
            var changes = 0;
            var initialized = 0;
            var initializedWithParent = true;
            DependencyPropertyChangedEventHandler handler = (_, _) =>
            {
                changes++;
                throw marker;
            };
            child.DataContextChanged += handler;
            child.Initialized += (_, _) =>
            {
                initialized++;
                initializedWithParent = child.Parent is not null;
            };

            var first = CaptureFailure(() => add(child));
            var afterAdd = $"{ReferenceEquals(first, marker)}:{ReferenceEquals(child.Parent, parent)}:{child.IsInitialized}:{initialized}:{changes}";
            if (!failDetach)
            {
                child.DataContextChanged -= handler;
            }

            var second = CaptureFailure(() => remove(child));
            var outcome = ReferenceEquals(second, marker) ? "marker" : "other";
            if (second is null)
            {
                outcome = "none";
            }

            return $"{afterAdd}|{outcome}:"
                + $"{child.Parent is null}:{child.IsInitialized}:{initialized}:{changes}:{initializedWithParent}";
        });

        var expected = failDetach
            ? "True:True:False:0:1|marker:True:False:0:2:True"
            : "True:True:False:0:1|none:True:True:1:1:False";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>A same-parent add from the inherited callback initializes before that callback returns.</summary>
    /// <param name="contentParent">Whether the logical owner is a content element.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SameParentReentryInitializesDuringInheritedCallback(bool contentParent)
    {
        var actual = Observe(() =>
        {
            var (parent, add, _) = CreateParent(contentParent);
            var child = new FrameworkElement();
            var events = new List<string>();
            child.Initialized += (_, _) => events.Add($"initialized:{child.IsInitialized}:{ReferenceEquals(child.Parent, parent)}");
            child.DataContextChanged += (_, _) =>
            {
                events.Add($"before:{child.IsInitialized}");
                add(child);
                events.Add($"after:{child.IsInitialized}");
            };

            var failure = CaptureFailure(() => add(child));
            return $"{string.Join('|', events)}|{failure is null}:{child.IsInitialized}:{ReferenceEquals(child.Parent, parent)}";
        });

        await Assert.That(actual).IsEqualTo("before:False|initialized:True:True|after:True|True:True:True");
    }

    /// <summary>Creates either logical owner with an inherited context value.</summary>
    /// <param name="contentParent">Whether to create a content element owner.</param>
    /// <returns>The owner and its logical attachment operations.</returns>
    private static (DependencyObject Parent, Action<object> Add, Action<object> Remove) CreateParent(bool contentParent)
    {
        if (contentParent)
        {
            var parent = new ContentParent { DataContext = "value" };
            return (parent, parent.Add, parent.Remove);
        }

        var visualParent = new Parent { DataContext = "value" };
        return (visualParent, visualParent.Add, visualParent.Remove);
    }

    /// <summary>Captures the original operation failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The thrown exception, or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs a presentation observation on an STA thread.</summary>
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

    /// <summary>Exposes logical attachment on a visual framework owner.</summary>
    private sealed class Parent : FrameworkElement
    {
        /// <summary>Attaches a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Add(object child) => AddLogicalChild(child);

        /// <summary>Detaches a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Remove(object child) => RemoveLogicalChild(child);
    }

    /// <summary>Exposes logical attachment on a content framework owner.</summary>
    private sealed class ContentParent : FrameworkContentElement
    {
        /// <summary>Attaches a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Add(object child) => AddLogicalChild(child);

        /// <summary>Detaches a logical child.</summary>
        /// <param name="child">The child.</param>
        internal void Remove(object child) => RemoveLogicalChild(child);
    }
}
