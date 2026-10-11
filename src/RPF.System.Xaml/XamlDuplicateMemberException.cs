// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Serialization;

namespace System.Xaml;

/// <summary>Represents an attempt to assign a XAML member more than once.</summary>
#nullable disable annotations
public class XamlDuplicateMemberException : XamlException
{
    /// <summary>The member recorded by this exception.</summary>
    private XamlMember _duplicateMember;

    /// <summary>The type recorded by this exception.</summary>
    private XamlType _parentType;

    /// <summary>Initializes a new instance of the <see cref="XamlDuplicateMemberException"/> class.</summary>
    public XamlDuplicateMemberException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlDuplicateMemberException"/> class with an error message.</summary>
    /// <param name="message">The error message.</param>
    public XamlDuplicateMemberException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlDuplicateMemberException"/> class with an error message and cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused the error.</param>
    public XamlDuplicateMemberException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlDuplicateMemberException"/> class for a repeated member assignment.</summary>
    /// <param name="member">The member assigned more than once.</param>
    /// <param name="type">The type on which the member was assigned.</param>
    public XamlDuplicateMemberException(XamlMember member, XamlType type)
        : base($"'{member?.Name}' property has already been set on '{type?.Name}'.")
    {
        _duplicateMember = member;
        _parentType = type;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlDuplicateMemberException"/> class from serialized exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
    protected XamlDuplicateMemberException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
        _duplicateMember = (XamlMember)info.GetValue(nameof(DuplicateMember), typeof(XamlMember));
        _parentType = (XamlType)info.GetValue(nameof(ParentType), typeof(XamlType));
    }

    /// <summary>Gets or sets the member assigned more than once.</summary>
    public XamlMember DuplicateMember
    {
        get => _duplicateMember;
        set => _duplicateMember = value;
    }

    /// <summary>Gets or sets the type on which the member was assigned.</summary>
    public XamlType ParentType
    {
        get => _parentType;
        set => _parentType = value;
    }

    /// <summary>Writes the exception data and duplicate member information to a serialization record.</summary>
    /// <param name="info">The serialization record to populate.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical public contract.")]
#pragma warning disable CS0672 // Preserve the canonical override without adding an Obsolete attribute.
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
#pragma warning restore CS0672
    {
        ArgumentNullException.ThrowIfNull(info);
        info.AddValue(nameof(DuplicateMember), _duplicateMember);
        info.AddValue(nameof(ParentType), _parentType);
#pragma warning disable SYSLIB0051 // Preserve the canonical serialization contract without adding public attributes.
        base.GetObjectData(info, context);
#pragma warning restore SYSLIB0051
    }
}
#nullable restore annotations
