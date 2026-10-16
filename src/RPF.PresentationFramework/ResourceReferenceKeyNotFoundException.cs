// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Reports an unresolved resource key while retaining the original key object.</summary>
[SuppressMessage(
    "StyleSharp",
    "SST1488",
    Justification = "WPF declares parameterless and (string, object) public constructors. Adding (string, Exception) changes an Exception-valued resource key's overload.")]
[SuppressMessage(
    "StyleSharp",
    "SST1426",
    Justification = "WPF formatter ABI has no Obsolete annotations. Only required inherited formatter calls and the override declaration use compiler exclusions.")]
public class ResourceReferenceKeyNotFoundException : InvalidOperationException
{
    /// <summary>The original unresolved key, including a supplied null.</summary>
    private readonly object _key;

    /// <summary>Initializes a new instance of the <see cref="ResourceReferenceKeyNotFoundException"/> class.</summary>
    public ResourceReferenceKeyNotFoundException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ResourceReferenceKeyNotFoundException"/> class.</summary>
    /// <param name="message">The diagnostic message.</param>
    /// <param name="resourceKey">The unresolved resource key.</param>
    public ResourceReferenceKeyNotFoundException(string message, object resourceKey)
        : base(message) => _key = resourceKey;

    /// <summary>Initializes a new instance of the <see cref="ResourceReferenceKeyNotFoundException"/> class from legacy formatter data.</summary>
    /// <param name="info">The serialized exception information.</param>
    /// <param name="context">The serialization context.</param>
    [SuppressMessage(
        "StyleSharp",
        "SST1489",
        Justification = "The protected serialization constructor belongs to the independently audited WPF public/protected declaration set.")]
#pragma warning disable SYSLIB0051
    protected ResourceReferenceKeyNotFoundException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        : base(info, context) => _key = info.GetValue(nameof(Key), typeof(object));
#pragma warning restore SYSLIB0051

    /// <summary>Gets the unresolved key, or null when the parameterless constructor supplied no key.</summary>
    public object Key => _key;

    /// <summary>Writes the inherited exception state and original resource key to legacy formatter data.</summary>
    /// <param name="info">The receiving exception information.</param>
    /// <param name="context">The serialization context.</param>
    [SuppressMessage(
        "StyleSharp",
        "SST1489",
        Justification = "The audited WPF GetObjectData override preserves the inherited exception state and key.")]
#pragma warning disable CS0672
    public override void GetObjectData(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
#pragma warning restore CS0672
    {
        ArgumentNullException.ThrowIfNull(info);
#pragma warning disable SYSLIB0051
        base.GetObjectData(info, context);
#pragma warning restore SYSLIB0051
        info.AddValue(nameof(Key), Key);
    }
}
