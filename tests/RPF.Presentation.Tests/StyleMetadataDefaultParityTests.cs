// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks native shared-style sealing at dependency-property metadata admission.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class StyleMetadataDefaultParityTests
{
    /// <summary>A content Style metadata default is sealed before any instance is constructed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentStyleDefaultSealsBeforeConstruction()
    {
        RuntimeHelpers.RunClassConstructor(typeof(ContentOwner).TypeHandle);
        await Assert.That(ContentOwner.DefaultStyle.IsSealed).IsTrue();
        await Assert.That(ContentOwner.DefaultStyle.Dispatcher).IsNull();
        await Assert.That(ContentOwner.DefaultStyle.BasedOn!.IsSealed).IsTrue();
        await Assert.That(ContentOwner.DefaultStyle.Resources.IsReadOnly).IsTrue();
        var owner = new ContentOwner();
        await Assert.That(owner.Style).IsSameReferenceAs(ContentOwner.DefaultStyle);
        await Assert.That(owner.Tag).IsEqualTo("default");
    }

    /// <summary>Registration, overrides and added owners all seal their shared style default.</summary>
    /// <param name="route">The metadata admission route.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("register")]
    [Arguments("attached")]
    [Arguments("override")]
    [Arguments("owner")]
    public async Task AllMetadataAdmissionRoutesSealStyleDefaults(string route)
    {
        var style = new Style(typeof(FrameworkContentElement));
        DependencyProperty property;
        DependencyObject owner = new BaseOwner();
        var ownerType = typeof(BaseOwner);
        var name = $"Default{Guid.NewGuid():N}";
        if (route == "register")
        {
            property = DependencyProperty.Register(name, typeof(Style), typeof(BaseOwner), new(style));
        }
        else if (route == "attached")
        {
            property = DependencyProperty.RegisterAttached(name, typeof(Style), typeof(BaseOwner), new(style));
        }
        else
        {
            property = DependencyProperty.Register(name, typeof(Style), typeof(BaseOwner));
            if (route == "override")
            {
                ownerType = typeof(DerivedOwner);
                property.OverrideMetadata(ownerType, new(style));
                owner = new DerivedOwner();
            }
            else
            {
                ownerType = typeof(AddedOwner);
                _ = property.AddOwner(ownerType, new(style));
                owner = new AddedOwner();
            }
        }

        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(style.Dispatcher).IsNull();
        await Assert.That(property.GetMetadata(ownerType).DefaultValue).IsSameReferenceAs(style);
        await Assert.That(owner.GetValue(property)).IsSameReferenceAs(style);
        await Assert.That(() => style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, "late"))).Throws<InvalidOperationException>();
    }

    /// <summary>Value validation receives the sealed shared default even when it rejects that value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatorObservesSealedDefaultBeforeRejection()
    {
        var style = new Style(typeof(FrameworkContentElement));
        var observations = new List<bool>();
        await Assert.That(() => DependencyProperty.RegisterAttached(
            $"Rejected{Guid.NewGuid():N}",
            typeof(object),
            typeof(BaseOwner),
            new(style),
            value =>
            {
                if (!ReferenceEquals(value, style))
                {
                    return false;
                }

                observations.Add(style.IsSealed && style.Dispatcher is null);
                return false;
            })).Throws<ArgumentException>();
        await Assert.That(style.IsSealed).IsTrue();
        await Assert.That(observations.Count > 0).IsTrue();
        await Assert.That(observations.TrueForAll(static value => value)).IsTrue();
    }

    /// <summary>An incompatible property type is rejected before the style can seal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrongPropertyTypeDoesNotSealStyle()
    {
        var style = new Style(typeof(FrameworkContentElement));
        await Assert.That(() => DependencyProperty.RegisterAttached(
            $"Wrong{Guid.NewGuid():N}",
            typeof(int),
            typeof(BaseOwner),
            new(style))).Throws<ArgumentException>();
        await Assert.That(style.IsSealed).IsFalse();
        await Assert.That(style.Dispatcher).IsNotNull();
    }

    /// <summary>An ordinary mutable dispatcher object cannot become a shared default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryDispatcherObjectRemainsRejected()
    {
        await Assert.That(static () => DependencyProperty.RegisterAttached(
            $"Affine{Guid.NewGuid():N}",
            typeof(object),
            typeof(BaseOwner),
            new(new DependencyObject()))).Throws<ArgumentException>();
    }

    /// <summary>A sealing failure preserves the prior metadata instead of publishing an affine default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedStyleSealingDoesNotPublishOverride()
    {
        var property = DependencyProperty.Register($"Cycle{Guid.NewGuid():N}", typeof(Style), typeof(BaseOwner));
        var previous = property.GetMetadata(typeof(DerivedOwner));
        var first = new Style(typeof(FrameworkContentElement));
        first.BasedOn = new(typeof(FrameworkContentElement), first);
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), new(first))).Throws<InvalidOperationException>();
        await Assert.That(property.GetMetadata(typeof(DerivedOwner))).IsSameReferenceAs(previous);
        await Assert.That(first.IsSealed).IsFalse();
        await Assert.That(first.Dispatcher).IsNotNull();
    }

    /// <summary>Admission cannot seal a mutable style belonging to a different thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadStyleCannotBeSealedByMetadataAdmission()
    {
        Style? style = null;
        var worker = new Thread(() => style = new(typeof(FrameworkContentElement)));
        worker.Start();
        worker.Join();
        await Assert.That(() => DependencyProperty.RegisterAttached(
            $"Foreign{Guid.NewGuid():N}",
            typeof(Style),
            typeof(BaseOwner),
            new(style))).Throws<InvalidOperationException>();
    }

    /// <summary>Owns the independently registered test property identities.</summary>
    private class BaseOwner : DependencyObject;

    /// <summary>Provides a metadata override target.</summary>
    private sealed class DerivedOwner : BaseOwner;

    /// <summary>Provides an independent added owner target.</summary>
    private sealed class AddedOwner : DependencyObject;

    /// <summary>Applies an initially mutable Style through native content metadata.</summary>
    private sealed class ContentOwner : FrameworkContentElement
    {
        /// <summary>The original mutable style installed as a shared metadata default.</summary>
        internal static readonly Style DefaultStyle = new(typeof(ContentOwner), new(typeof(ContentOwner)));

        /// <summary>Initializes static members of the <see cref="ContentOwner"/> class.</summary>
        static ContentOwner()
        {
            DefaultStyle.Setters.Add(new Setter(TagProperty, "default"));
            StyleProperty.OverrideMetadata(typeof(ContentOwner), new FrameworkPropertyMetadata(DefaultStyle));
        }
    }
}
