// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf CommandConverter.cs, licensed under the MIT license.
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts command names to commands and standard commands to their names.</summary>
public sealed partial class CommandConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) && context?.Instance is RoutedCommand command && IsKnownType(command.OwnerType);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the WPF public parameter name source.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the WPF public parameter name source.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        if (source is not string text)
        {
            throw GetConvertFromException(source);
        }

        if (text.Length == 0)
        {
            return null;
        }

        text = text.Trim();
        var separator = text.LastIndexOf('.');
        Type owner = null;
        if (separator >= 0)
        {
            if (context is not null && (IXamlTypeResolver)context.GetService(typeof(IXamlTypeResolver)) is { } resolver)
            {
                owner = resolver.Resolve(text[..separator]);
            }

            text = text[(separator + 1)..];
        }

        var command = ConvertFromHelper(owner, text);
        if (command is not null)
        {
            return command;
        }

        throw GetConvertFromException(source);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (destinationType == typeof(string))
        {
            return value is RoutedCommand command && IsKnownType(command.OwnerType) ? command.Name : string.Empty;
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Identifies the five standard command owners.</summary>
    /// <param name="owner">The command owner.</param>
    /// <returns>Whether the owner exposes standard commands.</returns>
    internal static bool IsKnownType(Type owner) =>
        owner == typeof(ApplicationCommands) || owner == typeof(NavigationCommands) ||
        owner == typeof(ComponentCommands) || owner == typeof(EditingCommands) || owner == typeof(MediaCommands);

    /// <summary>Finds a command by the name that follows the last dot of its text and the optional owner type that precedes it.</summary>
    /// <param name="owner">The resolved owner type, or null when the text names a standard command.</param>
    /// <param name="name">The command name, or for an owner type that is not a standard owner the name of its static member.</param>
    /// <returns>The command, or null when none is found.</returns>
    internal static ICommand ConvertFromHelper(Type owner, string name) =>
        GetKnownCommand(name, owner) ?? GetControlCommand(owner, name) ?? GetCustomCommand(owner, name);

    /// <summary>Reports whether an owner type declares a public static property or field of the given name that holds a command.</summary>
    /// <param name="owner">The owner type.</param>
    /// <param name="memberName">The member name.</param>
    /// <returns>Whether such a member is declared.</returns>
    internal static bool HasCommandMember(Type owner, string memberName) =>
        RPF.XamlStaticMemberRegistry.GetCommandProperty(owner, memberName) is not null || RPF.XamlStaticMemberRegistry.GetCommandField(owner, memberName) is not null;

    /// <summary>Finds a standard command in WPF precedence order without reflection.</summary>
    /// <param name="name">The command name.</param>
    /// <param name="owner">The optional explicit owner.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand GetKnownCommand(string name, Type owner)
    {
        if (owner is null)
        {
            return GetNavigationCommand(name) ?? GetApplicationCommand(name) ?? GetComponentCommand(name) ??
                GetEditingCommand(name) ?? GetMediaCommand(name);
        }

        if (owner == typeof(NavigationCommands))
        {
            return GetNavigationCommand(name);
        }

        if (owner == typeof(ApplicationCommands))
        {
            return GetApplicationCommand(name);
        }

        return owner == typeof(ComponentCommands) ? GetComponentCommand(name) : GetDocumentCommand(name, owner);
    }

    /// <summary>Finds an editing or media command for an exact owner.</summary>
    /// <param name="name">The command name.</param>
    /// <param name="owner">The command owner.</param>
    /// <returns>The matching command, or null.</returns>
    private static RoutedUICommand GetDocumentCommand(string name, Type owner)
    {
        if (owner == typeof(EditingCommands))
        {
            return GetEditingCommand(name);
        }

        return owner == typeof(MediaCommands) ? GetMediaCommand(name) : null;
    }

    /// <summary>Looks up a custom owner using the existing registered metadata boundary.</summary>
    /// <param name="owner">The resolved command owner.</param>
    /// <param name="name">The static member name.</param>
    /// <returns>The matching command, or null.</returns>
    private static ICommand GetCustomCommand(Type owner, string name)
    {
        if (owner is null || IsKnownType(owner))
        {
            return null;
        }

        // WPF does not flatten the hierarchy when finding command members.
        var property = RPF.XamlStaticMemberRegistry.GetCommandProperty(owner, name);
        if (property?.GetValue(null, null) is ICommand propertyCommand)
        {
            return propertyCommand;
        }

        var field = RPF.XamlStaticMemberRegistry.GetCommandField(owner, name);
        return field?.GetValue(null) as ICommand;
    }
}
