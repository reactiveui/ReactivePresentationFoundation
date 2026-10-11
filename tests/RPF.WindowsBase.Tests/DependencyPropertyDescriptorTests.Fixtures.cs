// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides native descriptor contract owners.</summary>
public sealed partial class DependencyPropertyDescriptorTests
{
    /// <summary>The public attached-property accessors.</summary>
    public static class Attached
    {
        /// <summary>The attached identity.</summary>
        public static readonly DependencyProperty LevelProperty = DependencyProperty.RegisterAttached("Level", typeof(int), typeof(Attached), new(AttachedDefault));

        /// <summary>Reads the attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        public static int GetLevel(DependencyObject owner) => (int)owner.GetValue(LevelProperty);

        /// <summary>Writes the attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetLevel(DependencyObject owner, int value) => owner.SetValue(LevelProperty, value);
    }

    /// <summary>The actual direct DP owner with observable CLR wrappers.</summary>
    public class Owner : DependencyObject
    {
        /// <summary>The direct property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(Owner), new(Default));

        /// <summary>An intentionally inaccessible identity.</summary>
        public static readonly DependencyProperty HiddenProperty = DependencyProperty.Register("Hidden", typeof(int), typeof(Owner));

        /// <summary>The read-only authorization key.</summary>
        public static readonly DependencyPropertyKey FlagKey = DependencyProperty.RegisterReadOnly(nameof(Flag), typeof(bool), typeof(Owner), new(false));

        /// <summary>The publicly readable identity.</summary>
        public static readonly DependencyProperty FlagProperty = FlagKey.DependencyProperty;

        /// <summary>Gets the number of CLR reads.</summary>
        public int GetterCalls { get; private set; }

        /// <summary>Gets the number of CLR writes.</summary>
        public int SetterCalls { get; private set; }

        /// <summary>Gets or sets the direct value.</summary>
        [System.ComponentModel.Category(Group)]
        [System.ComponentModel.DisplayName(Shown)]
        public int Value
        {
            get
            {
                GetterCalls++;
                return (int)GetValue(ValueProperty);
            }

            set
            {
                SetterCalls++;
                SetValue(ValueProperty, value);
            }
        }

        /// <summary>Gets the read-only value.</summary>
        public bool Flag => (bool)GetValue(FlagProperty);
    }

    /// <summary>The derived owner whose initialization changes metadata.</summary>
    public sealed class DerivedOwner : Owner
    {
        /// <summary>Initializes static members of the <see cref="DerivedOwner"/> class.</summary>
        static DerivedOwner() => ValueProperty.OverrideMetadata(typeof(DerivedOwner), new(DerivedDefault));
    }

    /// <summary>The independently coerced designer property.</summary>
    public sealed class DesignerOwner : DependencyObject
    {
        /// <summary>The property identity.</summary>
        public static readonly DependencyProperty AmountProperty = DependencyProperty.Register(nameof(Amount), typeof(int), typeof(DesignerOwner), new(Default, null, Coerce));

        /// <summary>Gets or sets the design value.</summary>
        public int Amount { get => (int)GetValue(AmountProperty); set => SetValue(AmountProperty, value); }

        /// <summary>Applies ordinary metadata coercion.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The input.</param>
        /// <returns>The constrained input.</returns>
        private static object Coerce(DependencyObject owner, object value) => (int)value + Default;
    }

    /// <summary>A property with no dependency-property identity.</summary>
    public sealed class Plain
    {
        /// <summary>Gets or sets the ordinary property.</summary>
        public int Value { get; set; }
    }
}
