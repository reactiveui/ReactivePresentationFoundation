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

    /// <summary>Gets a per-runtime converter through an explicitly authorized constructor.</summary>
    /// <param name="descriptor">The selected converter descriptor.</param>
    /// <param name="runtime">The successfully initialized authorized runtime.</param>
    /// <returns>The elevated converter instance, or null when no type is configured.</returns>
    private static TypeConverter GetElevatedConstructionConverter(
        Schema.XamlValueConverter<TypeConverter> descriptor,
        FactoryAccessRuntime runtime)
    {
        var instances = runtime.ConverterInstances;
        var converterType = descriptor.ConverterType;
        if (converterType is null)
        {
            return null;
        }

        return instances.TryGetValue(converterType, out var instance)
            ? (TypeConverter)instance
            : CreateElevatedConstructionConverter(converterType, runtime, instances);
    }

    /// <summary>Creates and publishes a converter only after its constructor succeeds.</summary>
    /// <param name="converterType">The converter implementation type.</param>
    /// <param name="runtime">The initialized authorized runtime.</param>
    /// <param name="instances">The runtime's converter cache.</param>
    /// <returns>The newly constructed converter.</returns>
    private static TypeConverter CreateElevatedConstructionConverter(
        Type converterType,
        FactoryAccessRuntime runtime,
        Dictionary<Type, object> instances)
    {
        if (!typeof(TypeConverter).IsAssignableFrom(converterType))
        {
            throw new MethodAccessException($"Converter type '{converterType}' is outside the supported authorized converter scope.");
        }

        var constructor = GetAuthorizedConstructor(converterType, null, runtime.Assembly, runtime.PrivateAccessType);
        var instance = InvokeAuthorizedConstructor(constructor, null);
        instances.Add(converterType, instance);
        return (TypeConverter)instance;
    }

    /// <summary>Gets the converter offered to a member's type-converter handler.</summary>
    /// <param name="descriptor">The selected converter descriptor.</param>
    /// <returns>The transparent or authorized converter instance.</returns>
    private TypeConverter GetConverterInstanceWithAccess(Schema.XamlValueConverter<TypeConverter> descriptor)
    {
        if (_settings.AccessLevel is not null && _memberAccessPermissionDenied &&
            descriptor.ConverterType is { IsVisible: false } &&
            descriptor.GetType() == typeof(Schema.XamlValueConverter<TypeConverter>))
        {
            return GetElevatedConstructionConverter(descriptor, _factoryAccessRuntime);
        }

        try
        {
            return descriptor.ConverterInstance;
        }
        catch (MissingMethodException) when (_settings.AccessLevel is not null)
        {
            EnsureFactoryAccessRuntime();
            return GetElevatedConstructionConverter(descriptor, _factoryAccessRuntime);
        }
        catch (MethodAccessException) when (_settings.AccessLevel is not null)
        {
            _memberAccessPermissionDenied = true;
            EnsureFactoryAccessRuntime();
            return GetElevatedConstructionConverter(descriptor, _factoryAccessRuntime);
        }
        catch (System.Security.SecurityException) when (_settings.AccessLevel is not null)
        {
            _memberAccessPermissionDenied = true;
            EnsureFactoryAccessRuntime();
            return GetElevatedConstructionConverter(descriptor, _factoryAccessRuntime);
        }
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

            var service = capturedService;
            var result = ConvertConstructionWithAccess(frame, descriptor, value, member, ref service);
            var converted = result.Value;
            if (result.WasConverted && member == XamlLanguage.Initialization && converted is NameFixup fixup)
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

    /// <summary>Runs the full construction conversion through the selected access runtime.</summary>
    /// <param name="frame">The construction target.</param>
    /// <param name="descriptor">The selected converter descriptor.</param>
    /// <param name="value">The original conversion input.</param>
    /// <param name="member">The construction directive.</param>
    /// <param name="service">The context reused if conversion is retried.</param>
    /// <returns>The value and whether a converter processed it.</returns>
    private (object Value, bool WasConverted) ConvertConstructionWithAccess(
        ObjectFrame frame,
        Schema.XamlValueConverter<TypeConverter> descriptor,
        object value,
        XamlMember member,
        ref WriterServiceProvider service)
    {
        if (_settings.AccessLevel is not null && _memberAccessPermissionDenied &&
            descriptor.ConverterType is { IsVisible: false } &&
            descriptor.GetType() == typeof(Schema.XamlValueConverter<TypeConverter>))
        {
            return ConvertWithConstructionConverter(frame, GetElevatedConstructionConverter(descriptor, _factoryAccessRuntime), value, member, ref service);
        }

        try
        {
            return ConvertWithConstructionConverter(frame, descriptor.ConverterInstance, value, member, ref service);
        }
        catch (MissingMethodException) when (_settings.AccessLevel is not null)
        {
            EnsureFactoryAccessRuntime();
            return ConvertWithConstructionConverter(frame, GetElevatedConstructionConverter(descriptor, _factoryAccessRuntime), value, member, ref service);
        }
        catch (MethodAccessException) when (_settings.AccessLevel is not null)
        {
            _memberAccessPermissionDenied = true;
            EnsureFactoryAccessRuntime();
            return ConvertWithConstructionConverter(frame, GetElevatedConstructionConverter(descriptor, _factoryAccessRuntime), value, member, ref service);
        }
    }

    /// <summary>Converts one input with the supplied converter.</summary>
    /// <param name="frame">The construction target.</param>
    /// <param name="converter">The selected converter instance.</param>
    /// <param name="value">The original input value.</param>
    /// <param name="member">The construction directive.</param>
    /// <param name="service">The context reused if conversion is retried.</param>
    /// <returns>The value and whether a converter processed it.</returns>
    private (object Value, bool WasConverted) ConvertWithConstructionConverter(
        ObjectFrame frame,
        TypeConverter converter,
        object value,
        XamlMember member,
        ref WriterServiceProvider service)
    {
        if (converter is null || !CanConvertConstructionValue(converter, value))
        {
            return (value, false);
        }

        service ??= WriterServiceProvider.Create(this, frame, member);
        return (converter.ConvertFrom(service, CultureInfo.InvariantCulture, value), true);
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
        if (member.IsDirective || value is null || value is MarkupExtension)
        {
            value = ConvertValue(frame, member, value, member.Type);
            return false;
        }

        var valueType = GetConstructionXamlType(value.GetType());
        if (valueType != XamlLanguage.String && valueType.CanAssignTo(member.Type))
        {
            return false;
        }

        return ConvertEligibleMemberValue(frame, member, ref value);
    }

    /// <summary>Offers a scalar requiring conversion to its receiver and converter.</summary>
    /// <param name="frame">The destination object frame.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="value">The original or converted scalar value.</param>
    /// <returns>Whether a receiver took responsibility for assignment.</returns>
    private bool ConvertEligibleMemberValue(ObjectFrame frame, XamlMember member, ref object value)
    {
        // Unknown members expose no TypeConverter, so they cannot reach receiver dispatch.
        var descriptor = member.TypeConverter;
        if (descriptor is null)
        {
            return false;
        }

        if (descriptor.ConverterType is null || descriptor == XamlLanguage.String.TypeConverter)
        {
            using var conversionScope = new AmbientValueScope(this, value);
            var conversionService = WriterServiceProvider.Create(this, frame, member);
            value = ConvertScalar(frame, descriptor, conversionService, member, value);
            return false;
        }

        var converter = GetConverterInstanceWithAccess(descriptor);

        using var scope = new AmbientValueScope(this, value);
        var service = WriterServiceProvider.Create(this, frame, member);
        if (converter is not null && ReceiveTypeConverter(frame, member, converter, value, service))
        {
            return true;
        }

        value = ConvertScalar(frame, descriptor, service, member, value);
        return false;
    }
}
