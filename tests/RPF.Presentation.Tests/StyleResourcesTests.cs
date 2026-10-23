// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks ambient resources and the observable source sealing phases.</summary>
public sealed class StyleResourcesTests
{
    /// <summary>The ordinary width stored in setter probes.</summary>
    private const double StyledWidth = 42D;

    /// <summary>The key for values exercising resource sealing callbacks.</summary>
    private const string CallbackKey = "callback";

    /// <summary>The new resource property retains WPF-oblivious public nullability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesMetadataMatchesTheReferenceProperty()
    {
        var property = typeof(Style).GetProperty(nameof(Style.Resources))!;
        var annotations = new NullabilityInfoContext().Create(property);
        await Assert.That(annotations.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(annotations.WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(property.GetCustomAttribute<System.Windows.Markup.AmbientAttribute>() is not null).IsTrue();
        await Assert.That(property.GetCustomAttribute<System.Diagnostics.CodeAnalysis.AllowNullAttribute>()).IsNull();
        await Assert.That(typeof(Style).GetProperty(nameof(Style.IsSealed))!.SetMethod).IsNull();
    }

    /// <summary>Ambient queries inspect existing values without creating dictionaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientAvailabilityTracksBackingValuesAndAllowsNullReplacement()
    {
        var style = new Style();
        var ambient = (System.Windows.Markup.IQueryAmbient)style;
        await Assert.That(ambient.IsAmbientPropertyAvailable(nameof(Style.Resources))).IsFalse();
        await Assert.That(ambient.IsAmbientPropertyAvailable(nameof(Style.BasedOn))).IsFalse();
        await Assert.That(ambient.IsAmbientPropertyAvailable(nameof(Style.TargetType))).IsTrue();
        await Assert.That(ambient.IsAmbientPropertyAvailable("Unknown")).IsTrue();
        var first = style.Resources;
        await Assert.That(ambient.IsAmbientPropertyAvailable(nameof(Style.Resources))).IsTrue();
        await Assert.That(ReferenceEquals(first, style.Resources)).IsTrue();
        style.Resources = null;
        await Assert.That(ambient.IsAmbientPropertyAvailable(nameof(Style.Resources))).IsFalse();
        var second = style.Resources;
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        var replacement = new ResourceDictionary();
        style.Resources = replacement;
        style.BasedOn = new();
        await Assert.That(ReferenceEquals(style.Resources, replacement)).IsTrue();
        await Assert.That(ambient.IsAmbientPropertyAvailable(nameof(Style.BasedOn))).IsTrue();
    }

    /// <summary>Late dictionary creation after successful sealing returns an immutable dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesCreatedAfterSealAreReadOnlyAndReplacementIsRejected()
    {
        var style = new Style();
        var ambient = (System.Windows.Markup.IQueryAmbient)style;
        style.Seal();
        await Assert.That(ambient.IsAmbientPropertyAvailable(nameof(Style.Resources))).IsFalse();
        var resources = style.Resources;
        await Assert.That(resources.IsReadOnly).IsTrue();
        await Assert.That(() => resources.Add("late", StyledWidth)).Throws<InvalidOperationException>();
        var failure = await Assert.That(() => style.Resources = new()).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("After a 'Style' is in use (sealed), it cannot be modified.");
        await Assert.That(() => style.Resources = null).Throws<InvalidOperationException>();
        await Assert.That(style.Setters.IsSealed).IsTrue();
        await Assert.That(() => style.Triggers.Clear()).Throws<InvalidOperationException>();
    }

    /// <summary>Setter failure occurs before trigger, inheritance and resource sealing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetterFailureLeavesLaterPhasesMutable()
    {
        var inherited = new Style(typeof(FrameworkElement));
        var inheritedSetter = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        inherited.Setters.Add(inheritedSetter);
        var style = new Style(typeof(FrameworkElement), inherited);
        var completed = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        var failing = new Setter();
        style.Setters.Add(completed);
        style.Setters.Add(failing);
        var resources = style.Resources;
        var failure = await Assert.That(() => style.Seal()).Throws<ArgumentException>();
        await Assert.That(failure!.Message).IsEqualTo("Must have non-null value for 'Setter.Property'.");
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(!style.IsSealed && style.Setters.IsSealed && completed.IsSealed && !failing.IsSealed).IsTrue();
        await Assert.That(!inherited.IsSealed && !inherited.Setters.IsSealed && !inheritedSetter.IsSealed && !resources.IsReadOnly).IsTrue();
        style.Triggers.Add(new Trigger { Property = FrameworkElement.HeightProperty, Value = StyledWidth });
        resources.Add("stillMutable", StyledWidth);
        failing.Property = FrameworkElement.HeightProperty;
        failing.Value = StyledWidth;
        style.Seal();
        await Assert.That(style.IsSealed && inherited.IsSealed && resources.IsReadOnly).IsTrue();
    }

    /// <summary>Resource callbacks see sealed definitions and inheritance before the containing style seals.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceCallbackFailureRetainsReadOnlyDictionaryAndCompletedDefinitions()
    {
        var inherited = new Style(typeof(FrameworkElement));
        var style = new Style(typeof(FrameworkElement), inherited);
        var setter = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        style.Setters.Add(setter);
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = StyledWidth };
        style.Triggers.Add(trigger);
        var resources = style.Resources;
        var original = new InvalidOperationException("The resource freeze callback failed.");
        var expectedPhase = false;
        var value = new CallbackResource();
        resources.Add(CallbackKey, value);
        value.OnFreeze = () =>
        {
            expectedPhase = inherited.IsSealed && !style.IsSealed && setter.IsSealed && style.Setters.IsSealed &&
                resources.IsReadOnly && style.Dispatcher is not null;
            style.TargetType = typeof(FrameworkElement);
            throw original;
        };
        Exception? actual = null;
        try
        {
            style.Seal();
        }
        catch (Exception error)
        {
            actual = error;
        }

        await Assert.That(ReferenceEquals(actual, original) && expectedPhase && !style.IsSealed && resources.IsReadOnly).IsTrue();
        await Assert.That(() => trigger.Value = 0D).Throws<InvalidOperationException>();
        await Assert.That(() => resources.Clear()).Throws<InvalidOperationException>();
        value.OnFreeze = null;
        style.Seal();
        await Assert.That(style.IsSealed && style.Dispatcher is null && value.IsFrozen).IsTrue();
    }

    /// <summary>The containing style remains mutable during dictionary callbacks, including resource replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceCallbackCanReplaceDictionaryBeforeStyleIsSealed()
    {
        var style = new Style();
        var original = style.Resources;
        var replacement = new ResourceDictionary();
        var value = new CallbackResource { OnFreeze = () => style.Resources = replacement };
        original.Add(CallbackKey, value);
        style.Seal();
        await Assert.That(style.IsSealed && original.IsReadOnly && !replacement.IsReadOnly).IsTrue();
        await Assert.That(ReferenceEquals(style.Resources, replacement)).IsTrue();
        replacement.Add("accepted", StyledWidth);
        await Assert.That(() => style.Resources = original).Throws<InvalidOperationException>();
    }

    /// <summary>Shared setter processing follows inheritance replaced during the resource phase.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceCallbackReplacementBaseIsVisitedDuringSharedSetterProcessing()
    {
        var validations = 0;
        var property = DependencyProperty.RegisterAttached($"LiveResourceBase{Guid.NewGuid():N}", typeof(double), typeof(StyleResourcesTests), new(0D), _ =>
        {
            validations++;
            return true;
        });
        var originalBase = new Style(typeof(FrameworkElement));
        var replacementBase = new Style(typeof(FrameworkElement));
        var replacementSetter = new Setter(property, StyledWidth);
        replacementBase.Setters.Add(replacementSetter);
        var style = new Style(typeof(FrameworkElement), originalBase);
        style.Resources.Add(CallbackKey, new CallbackResource { OnFreeze = () => style.BasedOn = replacementBase });
        validations = 0;

        style.Seal();

        await Assert.That(validations).IsEqualTo(1);
        await Assert.That(style.IsSealed && originalBase.IsSealed && !replacementBase.IsSealed).IsTrue();
        await Assert.That(replacementBase.Setters.IsSealed && replacementSetter.IsSealed).IsTrue();
        await Assert.That(ReferenceEquals(style.BasedOn, replacementBase)).IsTrue();
        replacementBase.Resources.Add("stillMutable", StyledWidth);
    }

    /// <summary>Dictionary sealing treats arbitrary setter and trigger definitions as ordinary resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesSealSupportedStylesAndFreezablesWithoutSealingArbitraryDefinitions()
    {
        var nested = new Style();
        var brush = new SolidColorBrush(Colors.Red);
        var setter = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = StyledWidth };
        var style = new Style();
        style.Resources.Add("style", nested);
        style.Resources.Add("brush", brush);
        style.Resources.Add("setter", setter);
        style.Resources.Add("trigger", trigger);
        style.Seal();
        setter.Value = 0D;
        trigger.Value = 0D;
        await Assert.That(nested.IsSealed && brush.IsFrozen && !setter.IsSealed).IsTrue();
    }

    /// <summary>Ambient probing does not add dispatcher checks while resource access retains them until sealing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientQueriesRemainNonMaterializingAcrossThreads()
    {
        var style = new Style { BasedOn = new() };
        var ambient = (System.Windows.Markup.IQueryAmbient)style;
        Exception? queryFailure = null;
        Exception? getterFailure = null;
        var basedOnAvailable = false;
        var resourcesAvailable = true;
        var worker = new Thread(() =>
        {
            try
            {
                basedOnAvailable = ambient.IsAmbientPropertyAvailable(nameof(Style.BasedOn));
                resourcesAvailable = ambient.IsAmbientPropertyAvailable(nameof(Style.Resources));
            }
            catch (Exception error)
            {
                queryFailure = error;
            }

            try
            {
                _ = style.Resources;
            }
            catch (Exception error)
            {
                getterFailure = error;
            }
        });
        worker.Start();
        worker.Join();
        await Assert.That(queryFailure is null && basedOnAvailable && !resourcesAvailable).IsTrue();
        await Assert.That(getterFailure is InvalidOperationException).IsTrue();
    }

    /// <summary>Inheritance loop checks preserve WPF's object equality callbacks for derived styles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedStyleEqualityParticipatesInLoopDetection()
    {
        var inherited = new Style();
        var style = new EqualityStyle { BasedOn = inherited };
        var setter = new Setter(FrameworkElement.WidthProperty, StyledWidth);
        style.Setters.Add(setter);
        var failure = await Assert.That(() => style.Seal()).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("This Style's hierarchy of BasedOn references contains a loop.");
        await Assert.That(style.EqualityCalls).IsEqualTo(1);
        await Assert.That(setter.IsSealed && !style.IsSealed && !inherited.IsSealed).IsTrue();
    }

    /// <summary>Exposes the non-reference equality behavior observed by canonical loop detection.</summary>
    private sealed class EqualityStyle : Style
    {
        /// <summary>Gets the number of equality callbacks.</summary>
        internal int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            return obj is Style;
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>Runs a callback during the actual freeze phase of a resource value.</summary>
    private sealed class CallbackResource : Freezable
    {
        /// <summary>Gets or sets the callback executed after the dictionary becomes read-only.</summary>
        internal Action? OnFreeze { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CallbackResource();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                return true;
            }

            OnFreeze?.Invoke();
            return true;
        }
    }
}
