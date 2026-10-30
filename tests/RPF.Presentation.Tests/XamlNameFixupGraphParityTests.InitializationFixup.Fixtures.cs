// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Supplies per-test initialization converters without shared mutable state.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Captures original and replayed initialization conversion.</summary>
    private sealed class InitializationFixupState
    {
        /// <summary>Gets a distinct textual input identity.</summary>
        public object Input { get; } = new string("initialization scalar".ToCharArray());

        /// <summary>Gets the converted object.</summary>
        public InitializationFixupValue Result { get; } = new();

        /// <summary>Gets or sets the conversion count.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the first context.</summary>
        public ITypeDescriptorContext? InitialContext { get; set; }

        /// <summary>Gets or sets the replay context.</summary>
        public ITypeDescriptorContext? ReplayContext { get; set; }

        /// <summary>Gets or sets the original replay input.</summary>
        public object? ReplayInput { get; set; }

        /// <summary>Gets or sets the resolved dependency.</summary>
        public object? Resolved { get; set; }

        /// <summary>Gets or sets replay token availability.</summary>
        public bool Available { get; set; }
    }

    /// <summary>Replays conversion after a name dependency becomes available.</summary>
    /// <param name="state">The test-local observations.</param>
    private sealed class InitializationFixupConverter(InitializationFixupState state) : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var resolver = (IXamlNameResolver)context!.GetService(typeof(IXamlNameResolver))!;
            state.Calls++;
            if (state.Calls == 1)
            {
                state.InitialContext = context;
                return resolver.GetFixupToken([RequestedName], false);
            }

            state.ReplayInput = value;
            state.ReplayContext = context;
            state.Available = resolver.IsFixupTokenAvailable;
            state.Resolved = resolver.Resolve(RequestedName);
            return state.Result;
        }
    }

    /// <summary>Provides a descriptor backed by the test-local converter.</summary>
    /// <param name="target">The converted XAML type.</param>
    /// <param name="state">The test-local observations.</param>
    private sealed class InitializationFixupDescriptor(XamlType target, InitializationFixupState state)
        : XamlValueConverter<TypeConverter>(typeof(InitializationFixupConverter), target)
    {
        /// <inheritdoc/>
        protected override TypeConverter CreateInstance() => new InitializationFixupConverter(state);
    }

    /// <summary>Changes only initialization converter lookup.</summary>
    /// <param name="schema">The writer schema.</param>
    /// <param name="state">The test-local observations.</param>
    private sealed class InitializationFixupType(XamlSchemaContext schema, InitializationFixupState state)
        : XamlType(typeof(InitializationFixupValue), schema)
    {
        /// <inheritdoc/>
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => new InitializationFixupDescriptor(this, state);
    }
}
