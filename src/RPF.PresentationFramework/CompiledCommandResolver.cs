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
