// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Requires native inline callback ordering rather than eventual final values.</summary>
public sealed partial class ForcedEnabledWalkTests
{
    /// <summary>Expands accepted descendants and maintains input before derived metadata and End.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ForcedNativeMetadataExpandsAndMaintainsInputBeforeDerivedMetadataAndEnd()
    {
        var parent = new VisualHost();
        var middle = new OrderedHost();
        var leaf = new UIElement();
        middle.Add(leaf);
        parent.Add(middle);
        List<string> order = [];
        middle.Leaf = leaf;
        middle.Order = order;
        middle.RecordNextInput = true;
        middle.IsEnabledChanged += (_, _) => order.Add("event");
        leaf.IsEnabledChanged += (_, _) => order.Add("leaf");
        parent.IsEnabled = false;
        var observed = string.Join(",", order);
        await Assert.That(observed).IsEqualTo("event,leaf,input,metadata:False:True,end:False:True");
    }

    /// <summary>Keeps accepted descendants and stops later siblings after metadata or End fails.</summary>
    /// <param name="failEnd">Whether End fails instead of derived metadata.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LaterMetadataOrEndFailureKeepsInlineAcceptedDescendantsAndStopsLaterSibling(bool failEnd)
    {
        var parent = new VisualHost();
        var middle = new OrderedHost();
        var leaf = new UIElement();
        var sibling = new UIElement();
        middle.Add(leaf);
        parent.Add(middle);
        parent.Add(sibling);
        middle.Leaf = leaf;
        middle.Order = [];
        middle.RecordNextInput = true;
        middle.FailMetadata = !failEnd;
        middle.FailEnd = failEnd;
        var thrown = CaptureFailure(() => parent.IsEnabled = false);
        var childValue = middle.IsEnabled;
        var leafValue = leaf.IsEnabled;
        var siblingValue = sibling.IsEnabled;
        var order = string.Join(",", middle.Order);
        var failure = middle.Failure;
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(childValue).IsFalse();
        await Assert.That(leafValue).IsFalse();
        await Assert.That(siblingValue).IsTrue();
        await Assert.That(order).IsEqualTo("input,metadata:False:True,end:False:True");
    }

    /// <summary>Records actual derived metadata, input cleanup and End ordering.</summary>
    private sealed class OrderedHost : VisualHost
    {
        /// <summary>Initializes static members of the <see cref="OrderedHost"/> class.</summary>
        static OrderedHost() => IsEnabledProperty.OverrideMetadata(
            typeof(OrderedHost),
            new UIPropertyMetadata(true, static (owner, _) => ((OrderedHost)owner).RecordMetadata()));

        /// <summary>Gets or sets the descendant observed during metadata and End.</summary>
        public UIElement? Leaf { get; set; }

        /// <summary>Gets or sets the recorded callback order.</summary>
        public List<string>? Order { get; set; }

        /// <summary>Gets or sets whether the next input cleanup should be recorded.</summary>
        public bool RecordNextInput { get; set; }

        /// <summary>Gets whether input cleanup has been observed.</summary>
        public bool InputObserved { get; private set; }

        /// <summary>Gets or sets whether derived metadata throws.</summary>
        public bool FailMetadata { get; set; }

        /// <summary>Gets or sets whether End throws.</summary>
        public bool FailEnd { get; set; }

        /// <summary>Gets the exact late callback failure.</summary>
        public InvalidOperationException Failure { get; } = new("late native metadata/end failure");

        /// <inheritdoc/>
        protected override void OnPointerCanceled()
        {
            if (RecordNextInput)
            {
                RecordNextInput = false;
                InputObserved = true;
                Order?.Add("input");
            }

            base.OnPointerCanceled();
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            base.EndPropertyChange(args, state);
            if (!ReferenceEquals(args.Property, IsEnabledProperty))
            {
                return;
            }

            Order?.Add($"end:{Leaf?.IsEnabled}:{InputObserved}");
            if (!FailEnd)
            {
                return;
            }

            throw Failure;
        }

        /// <summary>Records derived metadata after native enabled notification completes.</summary>
        private void RecordMetadata()
        {
            Order?.Add($"metadata:{Leaf?.IsEnabled}:{InputObserved}");
            if (!FailMetadata)
            {
                return;
            }

            throw Failure;
        }
    }
}
