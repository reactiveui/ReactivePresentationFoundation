// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/Command/CommandValueSerializer.cs.
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Writes a routed command as its name for a standard command, or as its owner type and member name for any other command.</summary>
internal sealed class CommandValueSerializer : ValueSerializer
{
    /// <summary>The suffix of the member that holds a command.</summary>
    private const string CommandSuffix = "Command";

    /// <summary>Reports whether a routed command can be written, which needs a known owner and a type serializer in the context.</summary>
    /// <param name="value">The command.</param>
    /// <param name="context">The serializer context.</param>
    /// <returns>Whether the command can be written.</returns>
    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        if (context?.GetValueSerializerFor(typeof(Type)) is null || value is not RoutedCommand { OwnerType: { } owner } command)
        {
            return false;
        }

        // A command of the standard owners is written by name, any other needs a public static member that holds it.
        return CommandConverter.IsKnownType(owner) || CommandConverter.HasCommandMember(owner, command.Name + CommandSuffix);
    }

    /// <summary>Reports that every text can be read.</summary>
    /// <param name="value">The text.</param>
    /// <param name="context">The serializer context.</param>
    /// <returns>Always true.</returns>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <summary>Writes a command as its name, or as the owner type and the member name.</summary>
    /// <param name="value">The command, or null for the empty text.</param>
    /// <param name="context">The serializer context, which must supply a type serializer for a command that is not a standard command.</param>
    /// <returns>The text of the command.</returns>
    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is null)
        {
            return string.Empty;
        }

        if (value is RoutedCommand { OwnerType: { } owner } command)
        {
            // Standard commands are written in the shorter form.
            if (CommandConverter.IsKnownType(owner))
            {
                return command.Name;
            }

            var typeSerializer = GetTypeSerializer(context);
            return $"{typeSerializer.ConvertToString(owner, context)}.{command.Name}{CommandSuffix}";
        }

        throw GetConvertToException(value, typeof(string));
    }

    /// <summary>Lists the owner type that a written command refers to, as that type must be known to the writer.</summary>
    /// <param name="value">The command.</param>
    /// <param name="context">The serializer context.</param>
    /// <returns>The owner type of a command that is not a standard command; otherwise the base answer.</returns>
    public override IEnumerable<Type> TypeReferences(object value, IValueSerializerContext context)
    {
        return value is RoutedCommand { OwnerType: { } owner } && !CommandConverter.IsKnownType(owner)
            ? new Type[] { owner }
            : base.TypeReferences(value, context);
    }

    /// <summary>Reads a command from its name, or from an owner type and a member name.</summary>
    /// <param name="value">The text.</param>
    /// <param name="context">The serializer context, which must supply a type serializer when the text names an owner type.</param>
    /// <returns>The command, or null for empty text.</returns>
    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (value is null)
        {
            return base.ConvertFromString(value, context);
        }

        if (value.Length == 0)
        {
            // The empty text and null are the same, so that a null command round-trips.
            return null;
        }

        Type owner = null;
        var commandName = value.Trim();
        var dotIndex = value.IndexOf('.', StringComparison.Ordinal);
        if (dotIndex >= 0)
        {
            owner = GetTypeSerializer(context).ConvertFromString(value[..dotIndex], context) as Type;
            commandName = value[(dotIndex + 1)..].Trim();
        }

        return CommandConverter.ConvertFromHelper(owner, commandName) ?? base.ConvertFromString(value, context);
    }

    /// <summary>Gets the serializer for types from a context.</summary>
    /// <param name="context">The serializer context.</param>
    /// <returns>The type serializer.</returns>
    private static ValueSerializer GetTypeSerializer(IValueSerializerContext context)
    {
        if (context is null)
        {
            throw new InvalidOperationException($"The '{nameof(CommandValueSerializer)}' needs a value serializer context to read or write the owner type of a command.");
        }

        return context.GetValueSerializerFor(typeof(Type))
            ?? throw new InvalidOperationException($"The '{nameof(CommandValueSerializer)}' needs a type serializer to read or write the owner type of a command.");
    }
}

#nullable restore annotations
