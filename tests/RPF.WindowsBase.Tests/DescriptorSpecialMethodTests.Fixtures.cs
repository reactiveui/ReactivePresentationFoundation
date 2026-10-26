// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides public direct and attached special-method shapes.</summary>
public sealed partial class DescriptorSpecialMethodTests
{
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
}
