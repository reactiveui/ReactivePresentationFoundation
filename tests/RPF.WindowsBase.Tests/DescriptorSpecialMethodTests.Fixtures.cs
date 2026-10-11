// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides public direct and attached special-method shapes.</summary>
public sealed partial class DescriptorSpecialMethodTests
{
    /// <summary>The result of the alternate reset method.</summary>
    private const int AlternateReset = 22;

    /// <summary>Provides the initial attached reflection methods.</summary>
    public static class CacheOwner
    {
        /// <summary>The attached property identity.</summary>
        public static readonly DependencyProperty FooProperty = DependencyProperty.RegisterAttached("Foo", typeof(int), typeof(CacheOwner));

        /// <summary>The second attached property identity.</summary>
        public static readonly DependencyProperty BarProperty = DependencyProperty.RegisterAttached("Bar", typeof(int), typeof(CacheOwner));

        /// <summary>The third attached property identity.</summary>
        public static readonly DependencyProperty BazProperty = DependencyProperty.RegisterAttached("Baz", typeof(int), typeof(CacheOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        public static int GetFoo(DependencyObject target) => (int)target.GetValue(FooProperty);

        /// <summary>Sets the attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <param name="value">The value to store.</param>
        public static void SetFoo(DependencyObject target, int value) => target.SetValue(FooProperty, value);

        /// <summary>Returns the initial serialization decision.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False for the initial owner.</returns>
        public static bool ShouldSerializeFoo(DependencyObject target) => false;

        /// <summary>Performs the initial reset.</summary>
        /// <param name="target">The target object.</param>
        public static void ResetFoo(DependencyObject target) => target.ClearValue(FooProperty);

        /// <summary>Gets the second attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        public static int GetBar(DependencyObject target) => (int)target.GetValue(BarProperty);

        /// <summary>Gets the third attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        public static int GetBaz(DependencyObject target) => (int)target.GetValue(BazProperty);

        /// <summary>Declines serialization of the second value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        public static bool ShouldSerializeBar(DependencyObject target) => false;

        /// <summary>Declines serialization of the third value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        public static bool ShouldSerializeBaz(DependencyObject target) => false;
    }

    /// <summary>Provides alternate methods for a mutable reflection provider.</summary>
    public static class CacheAlternate
    {
        /// <summary>Returns the alternate serialization decision.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>True for the alternate owner.</returns>
        public static bool ShouldSerializeFoo(DependencyObject target) => true;

        /// <summary>Performs the alternate reset.</summary>
        /// <param name="target">The target object.</param>
        public static void ResetFoo(DependencyObject target) => target.SetValue(CacheOwner.FooProperty, AlternateReset);
    }

    /// <summary>Provides no serialization or reset convention methods.</summary>
    public static class CacheEmpty
    {
        /// <summary>Gets a marker for this concrete reflection owner.</summary>
        public static bool Marker => true;
    }

    /// <summary>Provides an invalid serialization return type.</summary>
    public static class CacheWrongReturn
    {
        /// <summary>Returns a non-boolean value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>A value that cannot be used for serialization.</returns>
        public static int ShouldSerializeFoo(DependencyObject target) => 0;
    }

    /// <summary>Offers invalid nonpublic convention methods for retry tests.</summary>
    public static class CacheHidden
    {
        /// <summary>Gets names of the rooted invalid methods.</summary>
        public static string Names => $"{nameof(ShouldSerializeFoo)} {nameof(ResetFoo)}";

        /// <summary>Represents an inaccessible serialization method.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        private static bool ShouldSerializeFoo(DependencyObject target) => false;

        /// <summary>Represents an inaccessible reset method.</summary>
        /// <param name="target">The target object.</param>
        private static void ResetFoo(DependencyObject target) => target.ClearValue(CacheOwner.FooProperty);
    }

    /// <summary>Provides convention methods that may reenter the same descriptor.</summary>
    public static class CacheReentrant
    {
        /// <summary>Gets or sets a callback from serialization.</summary>
        public static Action? OnSerialize { get; set; }

        /// <summary>Gets or sets a callback from reset.</summary>
        public static Action? OnReset { get; set; }

        /// <summary>Invokes the optional callback before declining serialization.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        public static bool ShouldSerializeFoo(DependencyObject target)
        {
            OnSerialize?.Invoke();
            return false;
        }

        /// <summary>Invokes the optional callback before clearing the value.</summary>
        /// <param name="target">The target object.</param>
        public static void ResetFoo(DependencyObject target)
        {
            OnReset?.Invoke();
            target.ClearValue(CacheOwner.FooProperty);
        }
    }

    /// <summary>An attached property whose special methods accept a broader target type.</summary>
    public static class BroadOwner
    {
        /// <summary>The attached property identity.</summary>
        public static readonly DependencyProperty FooProperty = DependencyProperty.RegisterAttached("Foo", typeof(int), typeof(BroadOwner));

        /// <summary>The second attached property identity.</summary>
        public static readonly DependencyProperty BarProperty = DependencyProperty.RegisterAttached("Bar", typeof(int), typeof(BroadOwner));

        /// <summary>The third attached property identity.</summary>
        public static readonly DependencyProperty BazProperty = DependencyProperty.RegisterAttached("Baz", typeof(int), typeof(BroadOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        public static int GetFoo(DependencyObject target) => (int)target.GetValue(FooProperty);

        /// <summary>Sets the attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <param name="value">The value to store.</param>
        public static void SetFoo(DependencyObject target, int value) => target.SetValue(FooProperty, value);

        /// <summary>Declines serialization when the broad parameter is eligible.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        public static bool ShouldSerializeFoo(object target) => false;

        /// <summary>Sets a marker when the broad parameter is eligible.</summary>
        /// <param name="target">The target object.</param>
        public static void ResetFoo(object target) => ((DependencyObject)target).SetValue(FooProperty, AlternateReset);

        /// <summary>Gets the second attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        public static int GetBar(DependencyObject target) => (int)target.GetValue(BarProperty);

        /// <summary>Gets the third attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        public static int GetBaz(DependencyObject target) => (int)target.GetValue(BazProperty);

        /// <summary>Declines serialization for a broad target.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        public static bool ShouldSerializeBar(object target) => false;

        /// <summary>Declines serialization for a broad target.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        public static bool ShouldSerializeBaz(object target) => false;
    }

    /// <summary>An attached owner whose methods require a narrower target.</summary>
    public static class NarrowOwner
    {
        /// <summary>The attached property identity.</summary>
        public static readonly DependencyProperty FooProperty = DependencyProperty.RegisterAttached("Foo", typeof(int), typeof(NarrowOwner));

        /// <summary>Gets the attached value for the narrow target.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        public static int GetFoo(DerivedTarget target) => (int)target.GetValue(FooProperty);

        /// <summary>Declines serialization for the narrow target.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>False.</returns>
        public static bool ShouldSerializeFoo(DerivedTarget target) => false;

        /// <summary>Clears the value for the narrow target.</summary>
        /// <param name="target">The target object.</param>
        public static void ResetFoo(DerivedTarget target) => target.ClearValue(FooProperty);
    }

    /// <summary>The real overloaded attached property owner.</summary>
    public static class Overloaded
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty FooProperty = DependencyProperty.RegisterAttached("Foo", typeof(int), typeof(Overloaded));

        /// <summary>Gets the attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        public static int GetFoo(DependencyObject owner) => (int)owner.GetValue(FooProperty);

        /// <summary>Sets the attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetFoo(DependencyObject owner, int value) => owner.SetValue(FooProperty, value);

        /// <summary>Records the first compatible declaration.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>False to distinguish this overload.</returns>
        public static bool ShouldSerializeFoo(DerivedTarget owner)
        {
            owner.Queried = Derived;
            return false;
        }

        /// <summary>Records the later exact-base declaration.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>True to distinguish this overload.</returns>
        public static bool ShouldSerializeFoo(DependencyObject owner)
        {
            ((DerivedTarget)owner).Queried = Exact;
            return true;
        }

        /// <summary>Records the first compatible reset declaration.</summary>
        /// <param name="owner">The target.</param>
        public static void ResetFoo(DerivedTarget owner) => owner.ResetSelection = Derived;

        /// <summary>Records the later exact-base reset declaration.</summary>
        /// <param name="owner">The target.</param>
        public static void ResetFoo(DependencyObject owner) => ((DerivedTarget)owner).ResetSelection = Exact;
    }

    /// <summary>The direct special-method owner.</summary>
    public sealed class SpecialOwner : DependencyObject
    {
        /// <summary>The direct identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(SpecialOwner), new(1));

        /// <summary>Gets or sets whether serialization is allowed.</summary>
        public bool Allow { get; set; }

        /// <summary>Gets the serialization callback count.</summary>
        public int Queries { get; private set; }

        /// <summary>Gets the reset callback count.</summary>
        public int Resets { get; private set; }

        /// <summary>Gets or sets the real value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Controls persistence of an actual local assignment.</summary>
        /// <returns>The allowed state.</returns>
        public bool ShouldSerializeValue()
        {
            Queries++;
            return Allow;
        }

        /// <summary>Performs a custom reset instead of clearing the local value.</summary>
        public void ResetValue()
        {
            Resets++;
            Value = ResetResult;
        }
    }

    /// <summary>The derived parameter type used for overload selection.</summary>
    public sealed class DerivedTarget : DependencyObject
    {
        /// <summary>Gets or sets the selected serialization marker.</summary>
        public string? Queried { get; set; }

        /// <summary>Gets or sets the selected reset marker.</summary>
        public string? ResetSelection { get; set; }
    }

    /// <summary>The intentionally invalid nonpublic special-method owner.</summary>
    public sealed class HiddenOwner : DependencyObject
    {
        /// <summary>The direct identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(HiddenOwner), new(0));

        /// <summary>Gets or sets the real value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets the rooted private reset name.</summary>
        public string ResetName => nameof(ResetValue);

        /// <summary>Gets the rooted private serialization name.</summary>
        public string SerializeName => nameof(ShouldSerializeValue);

        /// <summary>The intentionally private serialization hook.</summary>
        /// <returns>True if it were callable.</returns>
        private bool ShouldSerializeValue() => Value > 0;

        /// <summary>The intentionally private reset hook.</summary>
        private void ResetValue() => Value = 0;
    }

    /// <summary>Projects one of two reflection owners without refreshing TypeDescriptor.</summary>
    /// <param name="parent">The original provider.</param>
    private sealed class MutableReflectionProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets or sets the returned reflection owner.</summary>
        internal Type ReflectionOwner { get; set; } = typeof(CacheOwner);

        /// <summary>Gets the reflection lookup count.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance)
        {
            Calls++;
            return ReflectionOwner;
        }
    }

    /// <summary>Projects Boolean to a mutable reflection type.</summary>
    /// <param name="parent">The original provider.</param>
    private sealed class BooleanReflectionProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets or sets the projected type.</summary>
        internal Type ReflectionType { get; set; } = typeof(bool);

        /// <summary>Gets or sets a callback invoked during projection.</summary>
        internal Action? OnLookup { get; set; }

        /// <summary>Gets the number of projection calls.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance)
        {
            Calls++;
            var result = ReflectionType;
            OnLookup?.Invoke();
            return result;
        }
    }

    /// <summary>Projects the dependency-object reflection type.</summary>
    /// <param name="parent">The original provider.</param>
    private sealed class DependencyObjectReflectionProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets or sets the projected type.</summary>
        internal Type ReflectionType { get; set; } = typeof(DependencyObject);

        /// <inheritdoc/>
        public override Type GetReflectionType(Type objectType, object? instance) => ReflectionType;
    }
}
