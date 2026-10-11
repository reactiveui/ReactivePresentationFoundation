// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides legal C# method attributes and native descriptor owner shapes.</summary>
public sealed partial class DescriptorAttributeTests
{
    /// <summary>The real public attached-property owner.</summary>
    public static class AttachedOwner
    {
        /// <summary>The property with conflicting getter/type attributes.</summary>
        public static readonly DependencyProperty RawProperty = DependencyProperty.RegisterAttached("Raw", typeof(Payload), typeof(AttachedOwner));

        /// <summary>The imported type identity.</summary>
        public static readonly DependencyProperty ProvidedProperty = Register(nameof(Provided));

        /// <summary>The imported property identity.</summary>
        public static readonly DependencyProperty NamedProperty = Register("Named");

        /// <summary>The imported method identity.</summary>
        public static readonly DependencyProperty MethodProperty = Register("Method");

        /// <summary>The imported field identity.</summary>
        public static readonly DependencyProperty FieldProperty = Register("Field");

        /// <summary>The empty member-name identity.</summary>
        public static readonly DependencyProperty EmptyProperty = Register("Empty");

        /// <summary>The missing member-name identity.</summary>
        public static readonly DependencyProperty AbsentProperty = Register("Absent");

        /// <summary>Gets the attributed payload.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The payload.</returns>
        [System.ComponentModel.Category(GetterCategory)]
        [ReadOnly(true)]
        public static Payload GetRaw(DependencyObject owner) => (Payload)owner.GetValue(RawProperty);

        /// <summary>Sets the payload.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The payload.</param>
        public static void SetRaw(DependencyObject owner, Payload value) => owner.SetValue(RawProperty, value);

        /// <summary>Gets the type-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        [MethodProvider(typeof(Provided))]
        public static int GetProvided(DependencyObject owner) => (int)owner.GetValue(ProvidedProperty);

        /// <summary>Sets the type-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetProvided(DependencyObject owner, int value) => owner.SetValue(ProvidedProperty, value);

        /// <summary>Gets the member-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        [MethodProvider(nameof(Provided.Member))]
        public static int GetNamed(DependencyObject owner) => (int)owner.GetValue(NamedProperty);

        /// <summary>Sets the member-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetNamed(DependencyObject owner, int value) => owner.SetValue(NamedProperty, value);

        /// <summary>Gets the method-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        [MethodProvider(nameof(Provided.Method))]
        public static int GetMethod(DependencyObject owner) => (int)owner.GetValue(MethodProperty);

        /// <summary>Sets the method-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetMethod(DependencyObject owner, int value) => owner.SetValue(MethodProperty, value);

        /// <summary>Gets the field-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        [MethodProvider(nameof(Provided.Field))]
        public static int GetField(DependencyObject owner) => (int)owner.GetValue(FieldProperty);

        /// <summary>Sets the field-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetField(DependencyObject owner, int value) => owner.SetValue(FieldProperty, value);

        /// <summary>Gets the empty member-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        [MethodProvider("")]
        public static int GetEmpty(DependencyObject owner) => (int)owner.GetValue(EmptyProperty);

        /// <summary>Sets the empty member-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetEmpty(DependencyObject owner, int value) => owner.SetValue(EmptyProperty, value);

        /// <summary>Gets the absent member-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The value.</returns>
        [MethodProvider("Absent")]
        public static int GetAbsent(DependencyObject owner) => (int)owner.GetValue(AbsentProperty);

        /// <summary>Sets the absent member-provider value.</summary>
        /// <param name="owner">The target.</param>
        /// <param name="value">The value.</param>
        public static void SetAbsent(DependencyObject owner, int value) => owner.SetValue(AbsentProperty, value);

        /// <summary>Registers an integer provider property.</summary>
        /// <param name="name">The identity name.</param>
        /// <returns>The property.</returns>
        private static DependencyProperty Register(string name) => DependencyProperty.RegisterAttached(name, typeof(int), typeof(AttachedOwner), new(Default));
    }

    /// <summary>Provides property-type attributes after the getter declarations.</summary>
    [System.ComponentModel.Category(TypeCategory)]
    [ReadOnly(false)]
    public sealed class Payload
    {
        /// <summary>Gets or sets the payload value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Provides raw attributes for type and member import.</summary>
    [System.ComponentModel.Category(ProviderCategory)]
    [ReadOnly(true)]
    public sealed class Provided
    {
        /// <summary>The attributed field.</summary>
        [System.ComponentModel.Category(nameof(Field))]
        public static readonly int Field = Default;

        /// <summary>Gets or sets an attributed member.</summary>
        [System.ComponentModel.Category(nameof(Member))]
        [ReadOnly(false)]
        public int Member { get; set; }

        /// <summary>Provides method attributes.</summary>
        [System.ComponentModel.Category(nameof(Method))]
        public void Method()
        {
        }
    }

    /// <summary>Permits the provider contract on attached getter methods using ordinary C#.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MethodProviderAttribute : AttributeProviderAttribute
    {
        /// <summary>Initializes a new instance of the <see cref="MethodProviderAttribute"/> class.</summary>
        /// <param name="type">The attribute provider.</param>
        public MethodProviderAttribute(Type type)
            : base(type)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MethodProviderAttribute"/> class.</summary>
        /// <param name="member">The provider member, or empty for the type.</param>
        public MethodProviderAttribute(string member)
            : base(typeof(Provided).AssemblyQualifiedName!, member)
        {
        }
    }
}
