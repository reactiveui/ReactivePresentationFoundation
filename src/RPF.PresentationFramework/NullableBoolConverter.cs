// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

[assembly: UnconditionalSuppressMessage(
    "Trimming",
    "IL2026",
    Scope = "member",
    Target = "M:System.Windows.NullableBoolConverter.#ctor",
    Justification = "WPF requires the NullableConverter base; its fixed Boolean underlying type and default converter are preserved.")]

namespace System.Windows;

#nullable disable annotations
/// <summary>Converts values to and from nullable Boolean values.</summary>
public class NullableBoolConverter : NullableConverter
{
    /// <summary>The current thread's cached standard values.</summary>
    [ThreadStatic]
    private static StandardValuesCollection _standardValues;

    /// <summary>Initializes a new instance of the <see cref="NullableBoolConverter"/> class.</summary>
    public NullableBoolConverter()
        : base(typeof(bool?))
    {
        PreserveBooleanMetadata();
    }

    /// <summary>Returns whether this converter provides standard values.</summary>
    /// <param name="context">The format context.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => true;

    /// <summary>Returns whether the standard values form an exclusive list.</summary>
    /// <param name="context">The format context.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) => true;

    /// <summary>Returns the standard nullable Boolean values.</summary>
    /// <param name="context">The format context.</param>
    /// <returns>A collection containing true, false, and null in that order.</returns>
    [SuppressMessage("Performance", "PSH1004:Hoist constant arrays", Justification = "WPF creates a distinct cached standard-values collection and backing array for each thread.")]
    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) =>
        _standardValues ??= new StandardValuesCollection(new bool?[] { true, false, null });

    /// <summary>Retains the fixed underlying type and default converter for the WPF base constructor.</summary>
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(bool))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors, typeof(BooleanConverter))]
    private static void PreserveBooleanMetadata()
    {
    }
}
#nullable restore annotations
