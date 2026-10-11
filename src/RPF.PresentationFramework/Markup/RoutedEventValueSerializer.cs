// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/RoutedEventValueSerializer.cs.
namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Writes a routed event as its owner type and name, such as Button.Click, and reads it back.</summary>
internal sealed class RoutedEventValueSerializer : ValueSerializer
{
    /// <summary>Reports whether a routed event can be written, which needs a type serializer in the context.</summary>
    /// <param name="value">The routed event.</param>
    /// <param name="context">The serializer context.</param>
    /// <returns>Whether the context supplies a type serializer.</returns>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => GetSerializerFor(typeof(Type), context) is not null;

    /// <summary>Reports whether a routed event can be read, which needs a type serializer in the context.</summary>
    /// <param name="value">The text.</param>
    /// <param name="context">The serializer context.</param>
    /// <returns>Whether the context supplies a type serializer.</returns>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => GetSerializerFor(typeof(Type), context) is not null;

    /// <summary>Writes a routed event as the name of its owner type, a dot and its name.</summary>
    /// <param name="value">The routed event.</param>
    /// <param name="context">The serializer context.</param>
    /// <returns>The text of the routed event.</returns>
    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        return value is RoutedEvent routedEvent && GetSerializerFor(typeof(Type), context) is { } typeSerializer
            ? $"{typeSerializer.ConvertToString(routedEvent.OwnerType, context)}.{routedEvent.Name}"
            : base.ConvertToString(value, context);
    }

    /// <summary>Reads a routed event from the name of its owner type, a dot and its name.</summary>
    /// <param name="value">The text.</param>
    /// <param name="context">The serializer context.</param>
    /// <returns>The registered routed event.</returns>
    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (GetSerializerFor(typeof(Type), context) is { } typeSerializer)
        {
            var index = value.IndexOf('.', StringComparison.Ordinal);
            if (index > 0)
            {
                var type = typeSerializer.ConvertFromString(value[..index], context) as Type;
                var name = value[(index + 1)..].Trim();

                // Registering the events of the owner and its base types happens in their static initializers.
                for (var current = type; current is not null; current = current.BaseType)
                {
                    RPF.RuntimeTypeRegistry.EnsureInitialized(current);
                }

                if (type is not null)
                {
                    return EventManager.GetRoutedEventFromName(name, type);
                }
            }
        }

        return base.ConvertFromString(value, context);
    }
}

#nullable restore annotations
