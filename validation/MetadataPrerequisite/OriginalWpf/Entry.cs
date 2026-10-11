// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace MetadataCompatibilityFixture;

/// <summary>Exercises only the documented public WPF metadata contract.</summary>
public static class Entry
{
    /// <summary>The completion marker.</summary>
    private const int Success = 31;

    /// <summary>The registered default value.</summary>
    private const string InitialValue = "base";

    /// <summary>Verifies inherited defaults, callbacks, hooks and post-registration immutability.</summary>
    /// <returns>The completion marker.</returns>
    public static int ProbePropertyMetadata()
    {
        var callbacks = new List<string>();
        var metadata = new ObservedMetadata { DefaultValue = InitialValue, PropertyChangedCallback = (_, _) => callbacks.Add("base") };
        Require(!metadata.Sealed && !metadata.Applied);
        var property = DependencyProperty.Register("Counter", typeof(string), typeof(Owner), metadata);
        Require(metadata.Sealed && metadata.Applied && metadata.ApplyType is null);
        Require(ReferenceEquals(new PropertyMetadata().DefaultValue, DependencyProperty.UnsetValue));
        Reject(() => metadata.DefaultValue = "changed");
        Reject(() => metadata.PropertyChangedCallback = null);
        Reject(() => metadata.CoerceValueCallback = null);
        var derived = new ObservedMetadata { PropertyChangedCallback = (_, _) => callbacks.Add("derived") };
        property.OverrideMetadata(typeof(DerivedOwner), derived);
        Require(derived.Merged && derived.Applied && derived.Sealed && derived.ApplyType == typeof(DerivedOwner));
        Require(Equals(derived.DefaultValue, InitialValue));
        new DerivedOwner().SetValue(property, "next");
        Require(callbacks.Count == 2 && callbacks[0] == "base" && callbacks[1] == "derived");
        _ = property.AddOwner(typeof(AdditionalOwner));
        Require(Equals(new AdditionalOwner().GetValue(property), InitialValue));
        property.OverrideMetadata(typeof(NullOwner), new((object?)null));
        Require(new NullOwner().GetValue(property) is null);
        return Success;
    }

    /// <summary>Requires all six constructors and the real sealed UI flag through the framework inheritance chain.</summary>
    /// <returns>The completion marker.</returns>
    public static int ProbeUIPropertyMetadata()
    {
        PropertyChangedCallback callback = static (_, _) => { };
        CoerceValueCallback coerce = static (_, value) => value;
        UIPropertyMetadata[] constructors = [new(), new(InitialValue), new(callback), new(InitialValue, callback), new(InitialValue, callback, coerce), new(InitialValue, callback, coerce, true)];
        Require(constructors.Length == 6 && constructors[5].IsAnimationProhibited);
        var metadata = new FrameworkPropertyMetadata(InitialValue) { IsAnimationProhibited = true };
        Require(metadata is UIPropertyMetadata);
        _ = DependencyProperty.Register("NoAnimation", typeof(string), typeof(Owner), metadata);
        Reject(() => metadata.IsAnimationProhibited = false);
        Reject(() => metadata.AffectsMeasure = true);
        Reject(() => metadata.AffectsArrange = true);
        Reject(() => metadata.AffectsRender = true);
        Reject(() => metadata.AffectsParentMeasure = true);
        Reject(() => metadata.AffectsParentArrange = true);
        Reject(() => metadata.Inherits = true);
        Reject(() => metadata.BindsTwoWayByDefault = true);
        Reject(() => metadata.DefaultUpdateSourceTrigger = System.Windows.Data.UpdateSourceTrigger.LostFocus);
        return Success;
    }

    /// <summary>Verifies a registered metadata setter rejects mutation.</summary>
    /// <param name="action">The mutation.</param>
    private static void Reject(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("A sealed metadata setter accepted mutation.");
    }

    /// <summary>Stops at the first contract mismatch.</summary>
    /// <param name="condition">The observed condition.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("The Microsoft-reference metadata fixture observed a contract mismatch.");
    }

    /// <summary>Exposes the documented protected extension contract without implementation inspection.</summary>
    private sealed class ObservedMetadata : PropertyMetadata
    {
        /// <summary>Gets the protected sealing state.</summary>
        internal bool Sealed => IsSealed;

        /// <summary>Gets whether the property system invoked the merge extension.</summary>
        internal bool Merged { get; private set; }

        /// <summary>Gets whether the property system invoked the application extension.</summary>
        internal bool Applied { get; private set; }

        /// <summary>Gets the owner supplied to the application extension.</summary>
        internal Type? ApplyType { get; private set; }

        /// <inheritdoc/>
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            base.Merge(baseMetadata, dp);
            Merged = true;
        }

        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type targetType)
        {
            base.OnApply(dp, targetType);
            Applied = true;
            ApplyType = targetType;
        }
    }

    /// <summary>Defines the original owner.</summary>
    private class Owner : DependencyObject;

    /// <summary>Defines a derived override owner.</summary>
    private sealed class DerivedOwner : Owner;

    /// <summary>Defines a separate additional owner.</summary>
    private sealed class AdditionalOwner : DependencyObject;

    /// <summary>Defines an explicit-null override owner.</summary>
    private sealed class NullOwner : Owner;
}
