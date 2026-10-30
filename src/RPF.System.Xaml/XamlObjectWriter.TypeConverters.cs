// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Offers scalar member conversions to their destination receivers.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Determines whether ordinary conversion must bypass receiver dispatch.</summary>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The original input value.</param>
    /// <returns>Whether the member or value is ineligible for receiver dispatch.</returns>
    private static bool MustBypassTypeConverterReceiver(XamlMember member, object value) =>
        member.IsDirective || value is null || value is MarkupExtension ||
        (value is not string && member.Type.UnderlyingType?.IsInstanceOfType(value) != false);

    /// <summary>Dispatches a converter to the actual owner or attached declaring type.</summary>
    /// <param name="frame">The destination object frame.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="converter">The actual converter instance.</param>
    /// <param name="value">The original input value.</param>
    /// <param name="service">The context shared with conversion.</param>
    /// <returns>Whether the receiver handled the assignment.</returns>
    private static bool ReceiveTypeConverter(ObjectFrame frame, XamlMember member, TypeConverter converter, object value, WriterServiceProvider service)
    {
        var receiverType = member.IsAttachable ? member.DeclaringType : frame.Type;
        var handler = receiverType?.SetTypeConverterHandler;
        if (handler is null)
        {
            return false;
        }

        var args = new XamlSetTypeConverterEventArgs(member, converter, value, service, CultureInfo.InvariantCulture)
        {
            CurrentType = receiverType,
            TargetObject = frame.Instance,
        };
        handler(frame.Instance, args);
        return args.Handled;
    }

    /// <summary>Converts a positional value through the parameter type without member receiver dispatch.</summary>
    /// <param name="frame">The markup extension containing the positional member.</param>
    /// <param name="parameterType">The schema-selected parameter type.</param>
    /// <param name="value">The original value node.</param>
    /// <returns>The converted value or original input when conversion is unavailable.</returns>
    private object ConvertPositionalValue(ObjectFrame frame, XamlType parameterType, object value) =>
        ConvertConstructionValue(frame, parameterType.TypeConverter, value, XamlLanguage.PositionalParameters, parameterType.Name);

    /// <summary>Runs construction conversion using the native contextless capability check.</summary>
    /// <param name="frame">The construction target.</param>
    /// <param name="descriptor">The selected type converter descriptor.</param>
    /// <param name="value">The original value.</param>
    /// <param name="member">The construction directive.</param>
    /// <param name="targetName">The type name used in conversion errors.</param>
    /// <param name="capturedService">The saved context for delayed initialization conversion.</param>
    /// <returns>The converted or original value.</returns>
    private object ConvertConstructionValue(
        ObjectFrame frame,
        Schema.XamlValueConverter<TypeConverter> descriptor,
        object value,
        XamlMember member,
        string targetName,
        WriterServiceProvider capturedService = null)
    {
        try
        {
            if (descriptor is null || descriptor == XamlLanguage.String.TypeConverter || descriptor == XamlLanguage.Object.TypeConverter)
            {
                return value;
            }

            var converter = descriptor.ConverterInstance;
            if (converter is null ||
                !CanConvertConstructionValue(converter, value))
            {
                return value;
            }

            var service = capturedService ?? WriterServiceProvider.Create(this, frame, member);
            var converted = converter.ConvertFrom(service, CultureInfo.InvariantCulture, value);
            if (member == XamlLanguage.Initialization && converted is NameFixup fixup)
            {
                fixup.IsInitializationValueFixup = !fixup.Direct;
                fixup.InitializationType = frame.Type;
                fixup.InitializationFrame = frame;
                fixup.ConverterInput = value;
            }

            return converted;
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"Failed to create a '{targetName}' from the text '{value}'.", error);
        }
    }

    /// <summary>Checks construction conversion support with the configured string override.</summary>
    /// <param name="converter">The selected converter.</param>
    /// <param name="value">The original construction input.</param>
    /// <returns>Whether conversion should be attempted.</returns>
    private bool CanConvertConstructionValue(TypeConverter converter, object value) =>
        (_settings.IgnoreCanConvert && value is string) || converter.CanConvertFrom(value.GetType());

    /// <summary>Converts a member value unless its receiver owns the assignment.</summary>
    /// <param name="frame">The destination object frame.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The resulting value when ordinary assignment remains necessary.</param>
    /// <returns>Whether a receiver took responsibility for assignment.</returns>
    private bool ConvertMemberValue(ObjectFrame frame, XamlMember member, out object value)
    {
        value = frame.Value;
        if (MustBypassTypeConverterReceiver(member, value))
        {
            value = ConvertValue(frame, member, value, member.Type);
            return false;
        }

        // Unknown members expose no TypeConverter, so they cannot reach receiver dispatch.
        var descriptor = member.TypeConverter;
        if (descriptor?.ConverterType is null || descriptor == XamlLanguage.String.TypeConverter)
        {
            value = ConvertValue(frame, member, value, member.Type);
            return false;
        }

        var converter = descriptor.ConverterInstance;
        if (converter is null)
        {
            return false;
        }

        using var scope = new AmbientValueScope(this, value);
        var service = WriterServiceProvider.Create(this, frame, member);
        if (ReceiveTypeConverter(frame, member, converter, value, service))
        {
            return true;
        }

        value = ConvertScalar(converter, service, member, value);
        return false;
    }
}
