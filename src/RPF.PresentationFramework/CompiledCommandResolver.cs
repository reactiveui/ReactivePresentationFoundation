// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Markup;

namespace RPF;

/// <summary>Resolves command literals emitted by the RPF XAML compiler.</summary>
/// <remarks>This is an additive RPF runtime service for compiled XAML.</remarks>
public static class CompiledCommandResolver
{
    /// <summary>Converts a command literal using its compile-time-resolved owner.</summary>
    /// <param name="text">The original XAML attribute value.</param>
    /// <param name="owner">The resolved owner type, or null for an unqualified command.</param>
    /// <returns>The command, or null for an empty literal.</returns>
    public static ICommand? Resolve(
        string text,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] Type? owner)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (owner is not null)
        {
            XamlStaticMemberRegistry.Register(owner);
        }

        var context = owner is null ? null : new CommandContext(owner);
        return (ICommand?)new CommandConverter().ConvertFrom(context, CultureInfo.InvariantCulture, text);
    }

    /// <summary>Converts a command literal and reports a failed conversion as a parse error with the position of the literal, as the XAML loader of WPF does.</summary>
    /// <param name="text">The original XAML attribute value.</param>
    /// <param name="owner">The resolved owner type, or null for an unqualified command.</param>
    /// <param name="attributeName">The name of the attribute that holds the literal.</param>
    /// <param name="markupFile">The name of the XAML file.</param>
    /// <param name="lineNumber">The line of the literal.</param>
    /// <param name="linePosition">The position of the literal in its line.</param>
    /// <returns>The command, or null for an empty literal.</returns>
    /// <exception cref="XamlParseException">The text does not name a command; the inner exception holds the reason.</exception>
    public static ICommand? Resolve(
        string text,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] Type? owner,
        string attributeName,
        string markupFile,
        int lineNumber,
        int linePosition)
    {
        try
        {
            return Resolve(text, owner);
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or InvalidOperationException or FormatException)
        {
            var where = string.Create(CultureInfo.InvariantCulture, $"Error in markup file '{markupFile}' Line {lineNumber} Position {linePosition}.");
            var message = string.Create(
                CultureInfo.InvariantCulture,
                $"Cannot convert string '{text}' in attribute '{attributeName}' to object of type 'System.Windows.Input.ICommand'. {ex.Message}  {where}");
            throw new XamlParseException(message, lineNumber, linePosition, ex) { BaseUri = new(markupFile, UriKind.RelativeOrAbsolute) };
        }
    }

    /// <summary>Supplies the type already resolved in the XAML namespace context.</summary>
    /// <param name="owner">The owner corresponding to the literal's type name.</param>
    private sealed class CommandContext(Type owner) : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => owner;

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
