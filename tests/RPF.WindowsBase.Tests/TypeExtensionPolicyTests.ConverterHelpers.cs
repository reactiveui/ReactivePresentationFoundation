// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Supplies independent public extension states and real descriptor contexts.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>Separates the seven independently observed descriptor input states.</summary>
    private enum ConverterState
    {
        /// <summary>No type or name is assigned.</summary>
        Default,

        /// <summary>A name is assigned without resolution.</summary>
        Named,

        /// <summary>A CLR type is assigned.</summary>
        Direct,

        /// <summary>A real user provider has resolved the name.</summary>
        Resolved,

        /// <summary>A new name invalidates a successful resolution.</summary>
        ResetName,

        /// <summary>A new CLR type replaces a successful resolution.</summary>
        ResetType,

        /// <summary>A consumer derives from the open extension.</summary>
        Derived,
    }

    /// <summary>Creates independent states through the public API and real resolver services.</summary>
    /// <param name="state">The desired state.</param>
    /// <returns>The actual extension and provider counters.</returns>
    private static (TypeExtension Extension, Resolver Resolver) ConverterInstance(ConverterState state)
    {
        var resolver = new Resolver(typeof(string));
        if (state == ConverterState.Default)
        {
            return (new(), resolver);
        }

        if (state == ConverterState.Direct)
        {
            return (new(typeof(string)), resolver);
        }

        if (state == ConverterState.Derived)
        {
            return (new ConverterDerived(typeof(string)), resolver);
        }

        var extension = new TypeExtension(OriginalName);
        if (state == ConverterState.Named)
        {
            return (extension, resolver);
        }

        _ = extension.ProvideValue(resolver);
        if (state == ConverterState.ResetName)
        {
            extension.TypeName = ChangedName;
        }

        if (state == ConverterState.ResetType)
        {
            extension.Type = typeof(int);
        }

        return (extension, resolver);
    }

    /// <summary>An own public construction target for the inherited ConvertFrom positive control.</summary>
    public sealed class ConverterText
    {
        /// <summary>Gets the deterministic own public string representation.</summary>
        public static string Text { get; } = "own-object-text";

        /// <inheritdoc/>
        public override string ToString() => Text;
    }

    /// <summary>Exercises inherited conversion through a real virtual override.</summary>
    /// <param name="type">The current CLR type.</param>
    private sealed class ConverterDerived(Type type) : TypeExtension(type)
    {
        /// <summary>The deterministic derived public string representation.</summary>
        public const string Text = "own-derived-type-text";

        /// <inheritdoc/>
        public override string ToString() => Text;
    }

    /// <summary>Throws an actual user exception from the BCL fallback call.</summary>
    /// <param name="error">The original consumer exception.</param>
    private sealed class ConverterThrowingText(Exception error)
    {
        /// <inheritdoc/>
        [SuppressMessage("Style", "SST1485", Justification = "The real throwing consumer ToString verifies the observed original exception identity through BCL converter fallback.")]
        public override string ToString() => throw error;
    }

    /// <summary>A real descriptor context records every member access and can reject unexpected services.</summary>
    /// <param name="extension">The actual public instance.</param>
    /// <param name="throwOnService">Whether a service request should throw.</param>
    private sealed class ConverterContext(TypeExtension extension, bool throwOnService = false) : ITypeDescriptorContext
    {
        /// <summary>Gets the actual context member access count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container
        {
            get
            {
                Calls++;
                return null;
            }
        }

        /// <inheritdoc/>
        public object? Instance
        {
            get
            {
                Calls++;
                return extension;
            }
        }

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor
        {
            get
            {
                Calls++;
                return TypeDescriptor.GetProperties(typeof(TypeExtension))[nameof(TypeExtension.Type)];
            }
        }

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            Calls++;
            if (!throwOnService)
            {
                return null;
            }

            throw new InvalidOperationException("Unexpected converter context service.");
        }

        /// <inheritdoc/>
        public bool OnComponentChanging()
        {
            Calls++;
            return true;
        }

        /// <inheritdoc/>
        public void OnComponentChanged() => Calls++;
    }
}
