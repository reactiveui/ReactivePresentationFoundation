// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;

namespace System.Xaml;

/// <summary>Converts scalar values and assigns ordinary object members.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Finds the converter declared by the initialization type or member.</summary>
    /// <param name="member">The destination member.</param>
    /// <param name="destination">The destination schema type.</param>
    /// <returns>The declared converter descriptor, if available.</returns>
    private static Schema.XamlValueConverter<TypeConverter> ValueConverterDescriptor(XamlMember member, XamlType destination) =>
        member == XamlLanguage.Initialization ? destination.TypeConverter : member.TypeConverter;

    /// <summary>Gets the converter instance used by existing directive conversions.</summary>
    /// <param name="member">The destination member.</param>
    /// <param name="destination">The destination schema type.</param>
    /// <returns>The converter instance, if available.</returns>
    private static TypeConverter ValueConverter(XamlMember member, XamlType destination) =>
        ValueConverterDescriptor(member, destination)?.ConverterInstance;

    /// <summary>Applies an initialization value or completes a scalar assignment.</summary>
    /// <param name="frame">The object whose member is completing.</param>
    /// <returns>Whether initialization conversion already consumed the value scope.</returns>
    private bool CompleteMemberValue(ObjectFrame frame)
    {
        var member = frame.Member;
        if (member == XamlLanguage.Initialization)
        {
            var instance = ConvertInitializationValue();
            PopCurrentFrame();
            frame = Current ?? _emptyFrame;
            frame.Instance = instance;
            frame.IsTypeConvertedObject = true;
            return true;
        }

        if (ConvertMemberValue(frame, member, out var value))
        {
            return false;
        }

        _result = value;
        if (value is NameFixup fixup)
        {
            fixup.Target = frame;
            fixup.Member = member;
            AddNameFixup(fixup);
            return false;
        }

        AssignMember(frame, member, value, null);
        return false;
    }

    /// <summary>Validates initialization syntax before invoking the declared type converter.</summary>
    /// <returns>The converted instance or original value.</returns>
    private object ConvertInitializationValue()
    {
        var frame = ReadParentFrame();
        var type = frame.Type;
        var descriptor = type.TypeConverter;
        var value = (Current ?? _emptyFrame).Instance;
        if (type.IsUnknown)
        {
            throw WriterError($"Cannot create unknown type '{ConstructionTypeName(type)}'.");
        }

        if (descriptor is null)
        {
            throw WriterError($"Type '{ConstructionTypeName(type)}' cannot be initialized from text (XamlLanguage.Initialization).  " +
                "Add a TypeConverter to this type or change the XAML to use a constructor or factory method.");
        }

        return ConvertConstructionValue(frame, descriptor, value, XamlLanguage.Initialization, type.Name);
    }

    /// <summary>Converts a scalar through the destination's declared converter.</summary>
    /// <param name="frame">The object receiving the value.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The original scalar value.</param>
    /// <param name="destination">The destination schema type.</param>
    /// <returns>The converted or original value.</returns>
    private object ConvertValue(ObjectFrame frame, XamlMember member, object value, XamlType destination)
    {
        var type = destination.UnderlyingType;
        if (value is null || type?.IsInstanceOfType(value) != false)
        {
            return value;
        }

        var descriptor = ValueConverterDescriptor(member, destination);
        if (descriptor is null)
        {
            return value;
        }

        using var scope = new AmbientValueScope(this, value);
        var service = WriterServiceProvider.Create(this, frame, member);
        return ConvertScalar(frame, descriptor, service, member, value);
    }

    /// <summary>Runs a scalar converter and reports failures with the destination member.</summary>
    /// <param name="frame">The object receiving the value.</param>
    /// <param name="descriptor">The destination's declared converter descriptor.</param>
    /// <param name="service">The context supplied to the converter.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The original scalar value.</param>
    /// <returns>The converted value.</returns>
    private object ConvertScalar(ObjectFrame frame, Schema.XamlValueConverter<TypeConverter> descriptor, WriterServiceProvider service, XamlMember member, object value)
    {
        try
        {
            if (descriptor == XamlLanguage.String.TypeConverter || descriptor == XamlLanguage.Object.TypeConverter)
            {
                return value;
            }

            var result = ConvertConstructionWithAccess(frame, descriptor, value, member, ref service);
            var converted = result.Value;
            if (result.WasConverted && converted is NameFixup { Direct: false } fixup)
            {
                fixup.IsPropertyValueFixup = true;
                fixup.ConverterInput = value;
            }

            return converted;
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"Failed to create a '{member.Name}' from the text '{value}'.", error);
        }
    }

    /// <summary>Runs the previously captured converter during delayed fixup replay.</summary>
    /// <param name="converter">The destination's declared converter.</param>
    /// <param name="service">The captured conversion context.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The original scalar value.</param>
    /// <returns>The converted or original value.</returns>
    private object ConvertScalar(TypeConverter converter, WriterServiceProvider service, XamlMember member, object value)
    {
        try
        {
            if (!(_settings.IgnoreCanConvert && value is string) && !converter.CanConvertFrom(value.GetType()))
            {
                return value;
            }

            var converted = converter.ConvertFrom(service, CultureInfo.InvariantCulture, value);
            if (converted is NameFixup { Direct: false } fixup)
            {
                fixup.IsPropertyValueFixup = true;
                fixup.ConverterInput = value;
            }

            return converted;
        }
        catch (Exception error)
        {
            throw WriterError($"Failed to create a '{member.Name}' from the text '{value}'.", Unwrap(error));
        }
    }

    /// <summary>Applies directives, event handlers and ordinary property values.</summary>
    /// <param name="frame">The object receiving the assignment.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The value to assign.</param>
    /// <param name="key">The dictionary entry key, if any.</param>
    private void AssignMember(ObjectFrame frame, XamlMember member, object value, object key)
    {
        if (member.IsDirective)
        {
            AssignDirective(frame, member, value, key);
            return;
        }

        if (frame.Instance is null)
        {
            throw new XamlInternalException("Bad state in ObjectWriter. Non directive missing instance.");
        }

        if (OnSetValue(frame.Instance, member, value))
        {
            return;
        }

        SetMemberWithAccess(member, frame.Instance, value);
    }
}
