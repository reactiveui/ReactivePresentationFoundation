// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Supplies event data for a type converter assignment.</summary>
public class XamlSetTypeConverterEventArgs : XamlSetValueEventArgs
{
    /// <summary>Retains the converter supplied for the assignment.</summary>
    private readonly TypeConverter _typeConverter;

    /// <summary>Retains the service context supplied for the assignment.</summary>
    private readonly ITypeDescriptorContext _serviceProvider;

    /// <summary>Retains the culture supplied for the assignment.</summary>
    private readonly CultureInfo _cultureInfo;

    /// <summary>Initializes a new instance of the <see cref="XamlSetTypeConverterEventArgs"/> class.</summary>
    /// <param name="member">The member being assigned.</param>
    /// <param name="typeConverter">The converter used for the value.</param>
    /// <param name="value">The proposed value.</param>
    /// <param name="serviceProvider">The service context.</param>
    /// <param name="cultureInfo">The conversion culture.</param>
    public XamlSetTypeConverterEventArgs(XamlMember member, TypeConverter typeConverter, object value, ITypeDescriptorContext serviceProvider, CultureInfo cultureInfo)
        : base(member, value)
    {
        _typeConverter = typeConverter;
        _serviceProvider = serviceProvider;
        _cultureInfo = cultureInfo;
    }

    /// <summary>Gets the converter used for the value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public TypeConverter TypeConverter
    {
        get => _typeConverter;
    }

    /// <summary>Gets the service context.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public ITypeDescriptorContext ServiceProvider
    {
        get => _serviceProvider;
    }

    /// <summary>Gets the conversion culture.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical accessor metadata without CompilerGenerated attributes.")]
    public CultureInfo CultureInfo
    {
        get => _cultureInfo;
    }

    /// <summary>Gets or sets the current callback position in the type hierarchy.</summary>
    internal XamlType CurrentType { get; set; }

    /// <summary>Gets or sets the object receiving the assignment.</summary>
    internal object TargetObject { get; set; }

    /// <summary>Invokes the handler on the next base XAML type.</summary>
    public override void CallBase()
    {
        if (CurrentType is null)
        {
            return;
        }

        var baseType = CurrentType.BaseType;
        if (baseType is null)
        {
            return;
        }

        CurrentType = baseType;
        baseType.Invoker.SetTypeConverterHandler?.Invoke(TargetObject, this);
    }
}
