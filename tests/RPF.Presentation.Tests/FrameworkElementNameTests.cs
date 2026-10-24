// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the Name dependency property across supported value layers and namescope lookups.</summary>
public sealed class FrameworkElementNameTests
{
    /// <summary>The direct name used by property-layer scenarios.</summary>
    private const string DirectName = "DirectName";

    /// <summary>The styled fallback name.</summary>
    private const string StyledName = "StyledName";

    /// <summary>The replacement name.</summary>
    private const string ReplacementName = "ReplacementName";

    /// <summary>The independent namescope alias.</summary>
    private const string RegisteredAlias = "RegisteredAlias";

    /// <summary>Provides a real DP identity with the documented default and animation metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultIdentityAndMetadataMatchTheDocumentedNameContract()
    {
        var property = FrameworkElement.NameProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Border));
        var element = new Border();
        await Assert.That(property.Name).IsEqualTo(nameof(FrameworkElement.Name));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(element.Name).IsEqualTo(string.Empty);
        await Assert.That(metadata.DefaultValue).IsEqualTo(string.Empty);
        await Assert.That(metadata.IsAnimationProhibited).IsTrue();
        await Assert.That(metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsRender || metadata.Inherits || metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(ReferenceEquals(element.ReadLocalValue(property), DependencyProperty.UnsetValue)).IsTrue();
    }

    /// <summary>Direct DP assignment and ClearValue stay coherent with the CLR wrapper and style fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectAndStyledValuesShareTheSameIdentity()
    {
        var element = new Border();
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(FrameworkElement.NameProperty, StyledName));
        element.Style = style;
        await Assert.That(element.Name).IsEqualTo(StyledName);
        element.SetValue(FrameworkElement.NameProperty, DirectName);
        await Assert.That(element.Name).IsEqualTo(DirectName);
        await Assert.That(element.ReadLocalValue(FrameworkElement.NameProperty)).IsEqualTo(DirectName);
        element.ClearValue(FrameworkElement.NameProperty);
        await Assert.That(element.Name).IsEqualTo(StyledName);
        element.Name = ReplacementName;
        element.ClearValue(FrameworkElement.NameProperty);
        await Assert.That(element.Name).IsEqualTo(StyledName);
    }

    /// <summary>Direct values validate the documented name syntax before replacing a valid local value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidValuesCannotReplaceAValidLocalName()
    {
        var element = new Border { Name = DirectName };
        foreach (var value in new object?[] { null, "9Name", "has space", "has-dash", "has.dot", "has:colon", "a\n", 1 })
        {
            Reject<ArgumentException>(() => element.SetValue(FrameworkElement.NameProperty, value));
            await Assert.That(element.Name).IsEqualTo(DirectName);
        }

        foreach (var value in new[] { string.Empty, "_", "_Name9", "Unicodeé9" })
        {
            element.Name = value;
            await Assert.That(element.Name).IsEqualTo(value);
        }
    }

    /// <summary>Name is a supported binding target and observable binding source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingTargetAndSourceObserveNameChanges()
    {
        var source = new TextBlock { Text = DirectName };
        var element = new Border();
        _ = element.SetBinding(FrameworkElement.NameProperty, new Binding(nameof(TextBlock.Text)) { Source = source });
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(FrameworkElement.Name)) { Source = element });
        await Assert.That(element.Name).IsEqualTo(DirectName);
        await Assert.That(target.Text).IsEqualTo(DirectName);
        source.Text = ReplacementName;
        await Assert.That(element.Name).IsEqualTo(ReplacementName);
        await Assert.That(target.Text).IsEqualTo(ReplacementName);
    }

    /// <summary>Changing a name preserves explicit aliases and leaves name-based registrations unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NameChangesPreserveRegisteredAliasesAndExplicitBindingSource()
    {
        var root = new StackPanel();
        NameScope.SetNameScope(root, new NameScope());
        var element = new TextBlock { Name = DirectName, Text = StyledName };
        var target = new TextBlock();
        _ = root.Children.Add(element);
        _ = root.Children.Add(target);
        root.RegisterName(RegisteredAlias, element);
        root.RegisterName(DirectName, element);
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { ElementName = DirectName });
        await Assert.That(target.Text).IsEqualTo(StyledName);
        element.Name = ReplacementName;
        await Assert.That(root.FindName(RegisteredAlias)).IsEqualTo(element);
        await Assert.That(root.FindName(ReplacementName)).IsNull();
        await Assert.That(root.FindName(DirectName)).IsEqualTo(element);
        await Assert.That(target.Text).IsEqualTo(StyledName);
        element.Name = DirectName;
        await Assert.That(target.Text).IsEqualTo(StyledName);
        root.UnregisterName(RegisteredAlias);
        await Assert.That(root.FindName(RegisteredAlias)).IsNull();
    }

    /// <summary>The actual Name metadata rejects matching string animations after AddOwner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NameProhibitsActualAnimationClocksAndHeldSnapshots()
    {
        var property = FrameworkElement.NameProperty.AddOwner(
            typeof(NameAnimationOwner),
            new FrameworkPropertyMetadata(string.Empty) { IsAnimationProhibited = true });
        var owner = new NameAnimationOwner();
        var timeline = new NameAnimation();
        var clock = timeline.CreateClock();
        Reject<ArgumentException>(() => owner.ApplyAnimationClock(property, clock));
        timeline.BeginTime = null;
        Reject<ArgumentException>(() => owner.BeginAnimation(property, timeline));
        Reject<ArgumentException>(() => owner.BeginAnimation(property, timeline, HandoffBehavior.Compose));
        await Assert.That(owner.HasAnimatedProperties).IsFalse();
        await Assert.That(owner.GetValue(property)).IsEqualTo(string.Empty);
        await Assert.That(owner.CanFreeze).IsTrue();
        clock.Controller!.Remove();
    }

    /// <summary>The DP-backed wrapper preserves dispatcher ownership for both accessors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapperAccessorsRejectAnotherThread()
    {
        var element = new Border { Name = DirectName };
        Exception? readFailure = null;
        Exception? writeFailure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = element.Name;
            }
            catch (Exception exception)
            {
                readFailure = exception;
            }

            try
            {
                element.Name = ReplacementName;
            }
            catch (Exception exception)
            {
                writeFailure = exception;
            }
        });
        thread.Start();
        thread.Join();
        await Assert.That(readFailure is InvalidOperationException).IsTrue();
        await Assert.That(writeFailure is InvalidOperationException).IsTrue();
        await Assert.That(element.Name).IsEqualTo(DirectName);
    }

    /// <summary>Rejects invalid values and animation application without accepting unrelated failures.</summary>
    /// <typeparam name="TException">The expected exception.</typeparam>
    /// <param name="action">The rejected operation.</param>
    private static void Reject<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException("The invalid Name operation succeeded.");
    }

    /// <summary>Defines a real animatable additional owner of the Name DP.</summary>
    private sealed class NameAnimationOwner : Animatable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new NameAnimationOwner();
    }

    /// <summary>Produces matching string values so a type mismatch cannot explain rejection.</summary>
    private sealed class NameAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(string);

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => ReplacementName;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new NameAnimation();
    }
}
