// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks native tree-change walk reentry independently of the inherited property identity.</summary>
[NotInParallel]
public sealed class InheritedContextWalkTests
{
    /// <summary>The custom inherited property's native default.</summary>
    private const string DefaultText = "default";

    /// <summary>The destination's actual inherited contribution.</summary>
    private const string DestinationText = "right";

    /// <summary>The current synchronous custom-property observation.</summary>
    private static Action<DependencyObject, DependencyPropertyChangedEventArgs>? _observer;

    /// <summary>Only an active nonleaf tree change skips the already covered nested root.</summary>
    /// <param name="leaf">Whether the branch has no descendants.</param>
    /// <param name="custom">Whether to use an independent inherited attached property.</param>
    /// <param name="throws">Whether the original property callback throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task TreeChangeReentryMatchesNative(bool leaf, bool custom, bool throws)
    {
        var observed = Observe(leaf, custom, throws);
        var fallback = custom ? DefaultText : "null";
        var expectedTrace = $"left>{fallback}";
        if (leaf)
        {
            expectedTrace += $",{fallback}>right";
            if (!throws)
            {
                expectedTrace += ",added:right";
            }
        }
        else
        {
            expectedTrace += custom ? ",added:default" : ",added:";
        }

        await Assert.That(observed.Trace).IsEqualTo(expectedTrace);
        await Assert.That(observed.RightCount).IsEqualTo(leaf && throws ? 0 : 1);
        await Assert.That(observed.LogicalRight).IsTrue();
        await Assert.That(observed.VisualRight).IsEqualTo(!leaf || !throws);
        await Assert.That(observed.Value).IsEqualTo(leaf ? DestinationText : fallback);
        await Assert.That(observed.OriginalFailure).IsEqualTo(throws);
        await Assert.That(observed.Recovered).IsTrue();
    }

    /// <summary>Ordinary recursive local writes are not a tree-change operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecursiveLocalWritesStillPublishBothValues()
    {
        var child = new Border();
        List<string> trace = [];
        var entered = false;
        child.DataContextChanged += (_, args) =>
        {
            trace.Add($"{args.OldValue ?? "null"}>{args.NewValue ?? "null"}");
            if (entered)
            {
                return;
            }

            entered = true;
            child.DataContext = "nested";
        };
        child.DataContext = "outer";
        await Assert.That(string.Join(",", trace)).IsEqualTo("null>outer,outer>nested");
        await Assert.That(child.DataContext).IsEqualTo("nested");
    }

    /// <summary>Runs the actual parent transitions and restores observers before testing a fresh tree walk.</summary>
    /// <param name="leaf">Whether to create a leaf.</param>
    /// <param name="custom">Whether to use the independent inherited property.</param>
    /// <param name="throws">Whether the observer throws.</param>
    /// <returns>The captured native-style observations.</returns>
    private static Observation Observe(bool leaf, bool custom, bool throws)
    {
        var left = new StackPanel();
        var right = new StackPanel();
        FrameworkElement branch = leaf ? new Border() : new StackPanel();
        if (branch is StackPanel panel)
        {
            _ = panel.Children.Add(new Button());
        }

        var property = custom ? PropertyOwner.TextProperty : FrameworkElement.DataContextProperty;
        left.SetValue(property, "left");
        right.SetValue(property, DestinationText);
        _ = left.Children.Add(branch);
        var capture = new ReentryCapture(branch, right, property, throws);
        var previous = _observer;
        void OnContext(object? sender, DependencyPropertyChangedEventArgs args) => capture.OnChanged((DependencyObject)sender!, args);
        _observer = custom ? capture.OnChanged : null;
        if (!custom)
        {
            branch.DataContextChanged += OnContext;
        }

        Exception? failure = null;
        try
        {
            left.Children.Remove(branch);
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            _observer = previous;
            branch.DataContextChanged -= OnContext;
        }

        var observation = new Observation(
            string.Join(",", capture.Trace),
            right.Children.Count,
            ReferenceEquals(branch.Parent, right),
            ReferenceEquals(branch.VisualParent, right),
            branch.GetValue(property)?.ToString() ?? "null",
            ReferenceEquals(failure, capture.Original),
            false);
        right.Children.Remove(branch);
        _ = right.Children.Add(branch);
        return observation with { Recovered = Equals(branch.GetValue(property), DestinationText) };
    }

    /// <summary>Owns a custom inherited attached identity without depending on DataContext handling.</summary>
    private static class PropertyOwner
    {
        /// <summary>The attached identity's registered name.</summary>
        internal const string Text = "Text";

        /// <summary>The independent inherited property and actual metadata callback.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            nameof(Text),
            typeof(string),
            typeof(PropertyOwner),
            new FrameworkPropertyMetadata(DefaultText, FrameworkPropertyMetadataOptions.Inherits, static (sender, args) => _observer?.Invoke(sender, args)));
    }

    /// <summary>Composes the callback's actual reparenting and original exception.</summary>
    /// <param name="branch">The current inherited node.</param>
    /// <param name="right">The destination owner.</param>
    /// <param name="property">The actual inherited property.</param>
    /// <param name="throws">Whether to throw from the property observer.</param>
    private sealed class ReentryCapture(FrameworkElement branch, StackPanel right, DependencyProperty property, bool throws)
    {
        /// <summary>Whether the destination insertion was already attempted.</summary>
        private bool _entered;

        /// <summary>Gets the captured real callback sequence.</summary>
        internal List<string> Trace { get; } = [];

        /// <summary>Gets the exact application error.</summary>
        internal Exception Original { get; } = new InvalidOperationException("tree walk failure");

        /// <summary>Attempts the same reparenting from either inherited property observer.</summary>
        /// <param name="sender">The actual changed node.</param>
        /// <param name="args">The accepted old and new values.</param>
        internal void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (!ReferenceEquals(sender, branch))
            {
                return;
            }

            Trace.Add($"{args.OldValue ?? "null"}>{args.NewValue ?? "null"}");
            if (!_entered)
            {
                _entered = true;
                _ = right.Children.Add(branch);
                Trace.Add($"added:{branch.GetValue(property)}");
            }

            if (!throws)
            {
                return;
            }

            throw Original;
        }
    }

    /// <summary>Captures observations before an independent recovery transition.</summary>
    /// <param name="Trace">The actual notification sequence.</param>
    /// <param name="RightCount">The destination slot count.</param>
    /// <param name="LogicalRight">Whether the logical parent is the destination.</param>
    /// <param name="VisualRight">Whether the visual parent is the destination.</param>
    /// <param name="Value">The accepted effective value.</param>
    /// <param name="OriginalFailure">Whether the original callback exception escaped.</param>
    /// <param name="Recovered">Whether an independent later walk recomputed the inherited value.</param>
    private sealed record Observation(string Trace, int RightCount, bool LogicalRight, bool VisualRight, string Value, bool OriginalFailure, bool Recovered);
}
