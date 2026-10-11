// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks deferred enumeration against inherited and style value topology.</summary>
public sealed partial class DependencyPropertyRecoveryPublicationParity
{
    /// <summary>The local value introduced by reentrant mutation.</summary>
    private const string Added = "added";

    /// <summary>The value supplied by a style setter.</summary>
    private const string StyledValue = "styled";

    /// <summary>The value initially contributed by the ancestor.</summary>
    private const string InheritedValue = "inherited";

    /// <summary>Matches native snapshots while deferred resolution mutates inherited or styled owners.</summary>
    /// <param name="topology">The initial inherited or style storage shape.</param>
    /// <param name="mutation">The reentrant change made by the deferred factory.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("borrowed", "none")]
    [Arguments("borrowed", "add-after")]
    [Arguments("borrowed", "add-before")]
    [Arguments("borrowed", "clear-parent")]
    [Arguments("promoted", "none")]
    [Arguments("promoted", "add-after")]
    [Arguments("promoted", "add-before")]
    [Arguments("promoted", "clear-parent")]
    [Arguments("style", "none")]
    [Arguments("style", "add-after")]
    [Arguments("style", "add-before")]
    [Arguments("style", "clear-style")]
    public async Task DeferredEnumerationPreservesInheritedAndStyleTopology(string topology, string mutation)
    {
        var parent = new InheritanceEnumerationOwner();
        var owner = CreateInheritanceEnumerationOwner(parent, topology);
        var styled = topology == "style";
        var observedProperty = styled ? InheritanceEnumerationOwner.Styled : InheritanceEnumerationOwner.Inherited;
        var value = owner.GetValue(observedProperty);
        var source = owner.ReadValueSource(observedProperty, out _);
        var local = owner.ReadLocalValue(observedProperty);
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(InheritanceEnumerationOwner.DeferredEntry, () =>
        {
            calls++;
            MutateInheritanceEnumeration(parent, owner, mutation);
            return Deferred;
        });

        var entries = CaptureEntries(owner);
        var expectedEntries = ExpectedInheritanceEntries(topology);
        var mutationResult = mutation switch
        {
            "add-before" => owner.ReadLocalValue(InheritanceEnumerationOwner.Before),
            "add-after" => owner.ReadLocalValue(InheritanceEnumerationOwner.After),
            "clear-parent" => owner.GetValue(InheritanceEnumerationOwner.Inherited),
            "clear-style" => owner.GetValue(InheritanceEnumerationOwner.Styled),
            _ => null,
        };

        await Assert.That(value).IsEqualTo(styled ? StyledValue : InheritedValue);
        await Assert.That(source).IsEqualTo(styled ? BaseValueSourceInternal.Style : BaseValueSourceInternal.Inherited);
        await Assert.That(ReferenceEquals(local, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(entries).IsEqualTo(expectedEntries);
        if (mutation is "add-before" or "add-after")
        {
            await Assert.That(mutationResult).IsEqualTo(Added);
        }
        else if (mutation is "clear-parent" or "clear-style")
        {
            await Assert.That(mutationResult).IsEqualTo(topology == "promoted" ? InheritedValue : "default");
        }
    }

    /// <summary>A later style-only slot can cause the shifted deferred entry to be visited twice.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DeferredEnumerationCountsLaterStyleSlotAfterInsertion()
    {
        var owner = new FrameworkElement();
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(LateStyleEnumeration.Styled, StyledValue));
        owner.Style = style;
        var value = owner.GetValue(LateStyleEnumeration.Styled);
        var local = owner.ReadLocalValue(LateStyleEnumeration.Styled);
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(LateStyleEnumeration.DeferredEntry, () =>
        {
            calls++;
            owner.SetValue(LateStyleEnumeration.Before, Added);
            return Deferred;
        });

        var entries = CaptureEntries(owner);
        var inserted = owner.ReadLocalValue(LateStyleEnumeration.Before);
        await Assert.That(value).IsEqualTo(StyledValue);
        await Assert.That(ReferenceEquals(local, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(calls).IsEqualTo(TwoFactoryCalls);
        await Assert.That(entries).IsEqualTo("Style=System.Windows.Style,LateStyleEnumerationDeferred=deferred,LateStyleEnumerationDeferred=deferred");
        await Assert.That(inserted).IsEqualTo(Added);
    }

    /// <summary>Creates the native probe's inherited or style-backed owner.</summary>
    /// <param name="parent">The source of inherited values.</param>
    /// <param name="topology">The requested initial storage shape.</param>
    /// <returns>The prepared receiver.</returns>
    private static InheritanceEnumerationOwner CreateInheritanceEnumerationOwner(InheritanceEnumerationOwner parent, string topology)
    {
        var owner = new InheritanceEnumerationOwner();
        if (topology == "style")
        {
            var style = new Style(typeof(InheritanceEnumerationOwner));
            style.Setters.Add(new Setter(InheritanceEnumerationOwner.Styled, StyledValue));
            owner.Style = style;
        }
        else
        {
            parent.SetValue(InheritanceEnumerationOwner.Inherited, InheritedValue);
            parent.Attach(owner);
        }

        if (topology == "promoted")
        {
            owner.SetValue(InheritanceEnumerationOwner.Inherited, "override");
            owner.ClearValue(InheritanceEnumerationOwner.Inherited);
            owner.SetValue(InheritanceEnumerationOwner.Before, Original);
        }

        return owner;
    }

    /// <summary>Applies the reentrant mutation during projection.</summary>
    /// <param name="parent">The inheritance source.</param>
    /// <param name="owner">The receiver being enumerated.</param>
    /// <param name="mutation">The mutation requested by the scenario.</param>
    private static void MutateInheritanceEnumeration(InheritanceEnumerationOwner parent, InheritanceEnumerationOwner owner, string mutation)
    {
        if (mutation == "add-before")
        {
            owner.SetValue(InheritanceEnumerationOwner.Before, Added);
        }
        else if (mutation == "add-after")
        {
            owner.SetValue(InheritanceEnumerationOwner.After, Added);
        }
        else if (mutation == "clear-parent")
        {
            parent.ClearValue(InheritanceEnumerationOwner.Inherited);
        }
        else if (mutation == "clear-style")
        {
            owner.ClearValue(FrameworkElement.StyleProperty);
        }
    }

    /// <summary>Returns the native snapshot for the receiver's initial shape.</summary>
    /// <param name="topology">The initial storage shape.</param>
    /// <returns>The ordered local entries.</returns>
    private static string ExpectedInheritanceEntries(string topology) => topology switch
    {
        "style" => "Style=System.Windows.Style,InheritanceEnumerationDeferred=deferred",
        "promoted" => "InheritanceEnumerationBefore=original,InheritanceEnumerationDeferred=deferred",
        _ => "InheritanceEnumerationDeferred=deferred",
    };

    /// <summary>Registers a style-only identity after the deferred entry.</summary>
    private static class LateStyleEnumeration
    {
        /// <summary>The local identity inserted before the deferred entry.</summary>
        internal static readonly DependencyProperty Before = DependencyProperty.RegisterAttached("LateStyleEnumerationBefore", typeof(string), typeof(LateStyleEnumeration), new("default"));

        /// <summary>The deferred local identity.</summary>
        internal static readonly DependencyProperty DeferredEntry = DependencyProperty.RegisterAttached("LateStyleEnumerationDeferred", typeof(string), typeof(LateStyleEnumeration), new("default"));

        /// <summary>The later style-sourced identity.</summary>
        internal static readonly DependencyProperty Styled = DependencyProperty.RegisterAttached("LateStyleEnumerationStyled", typeof(string), typeof(LateStyleEnumeration), new("default"));
    }

    /// <summary>Registers properties in the order used by the native inheritance and style probe.</summary>
    private sealed class InheritanceEnumerationOwner : FrameworkElement
    {
        /// <summary>The ancestor's inheritable contribution.</summary>
        internal static readonly DependencyProperty Inherited = DependencyProperty.RegisterAttached(
            "InheritanceEnumerationInherited",
            typeof(string),
            typeof(InheritanceEnumerationOwner),
            new FrameworkPropertyMetadata("default", FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>The style-sourced value, which is not itself local.</summary>
        internal static readonly DependencyProperty Styled = DependencyProperty.RegisterAttached(
            "InheritanceEnumerationStyled",
            typeof(string),
            typeof(InheritanceEnumerationOwner),
            new FrameworkPropertyMetadata("default"));

        /// <summary>The local identity preceding the deferred property.</summary>
        internal static readonly DependencyProperty Before = DependencyProperty.RegisterAttached(
            "InheritanceEnumerationBefore",
            typeof(string),
            typeof(InheritanceEnumerationOwner),
            new FrameworkPropertyMetadata("default"));

        /// <summary>The deferred local identity.</summary>
        internal static readonly DependencyProperty DeferredEntry = DependencyProperty.RegisterAttached(
            "InheritanceEnumerationDeferred",
            typeof(string),
            typeof(InheritanceEnumerationOwner),
            new FrameworkPropertyMetadata("default"));

        /// <summary>The local identity following the deferred property.</summary>
        internal static readonly DependencyProperty After = DependencyProperty.RegisterAttached(
            "InheritanceEnumerationAfter",
            typeof(string),
            typeof(InheritanceEnumerationOwner),
            new FrameworkPropertyMetadata("default"));

        /// <summary>Attaches the child to the logical inheritance tree.</summary>
        /// <param name="child">The child receiving inheritance.</param>
        internal void Attach(DependencyObject child) => AddLogicalChild(child);
    }
}
