// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF;

/// <summary>Opts an exact value type out of generated broad serializer-attribute registration.</summary>
/// <remarks>
/// Apply this attribute to the consuming assembly only when it supplies a suitable attribute reader or explicit
/// metadata registration before registered-only serializer discovery. It does not remove converter, schema or other
/// registrations, including registrations generated in other assemblies. Without a reader, reflection-enabled discovery
/// continues to use the current type descriptor.
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class XamlValueSerializerReaderOnlyAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="XamlValueSerializerReaderOnlyAttribute"/> class.</summary>
    /// <param name="valueType">The exact value type managed by the application.</param>
    public XamlValueSerializerReaderOnlyAttribute(Type valueType) => ValueType = valueType ?? throw new ArgumentNullException(nameof(valueType));

    /// <summary>Gets the exact value type managed by the application.</summary>
    public Type ValueType { get; }
}
