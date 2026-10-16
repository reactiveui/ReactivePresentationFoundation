// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Identifies an attachable member by its declaring type and member name.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2301", Justification = "The reference contract permits inheritance while implementing typed equality.")]
public class AttachableMemberIdentifier : IEquatable<AttachableMemberIdentifier>
{
    /// <summary>The declaring type supplied by the caller.</summary>
    private readonly Type _declaringType;

    /// <summary>The member name supplied by the caller.</summary>
    private readonly string _memberName;

    /// <summary>Initializes a new instance of the <see cref="AttachableMemberIdentifier"/> class.</summary>
    /// <param name="declaringType">The type that declares the attachable member, or null.</param>
    /// <param name="memberName">The name of the attachable member, or null.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "An explicit constructor preserves the public reference constructor metadata.")]
    public AttachableMemberIdentifier(Type declaringType, string memberName)
    {
        _declaringType = declaringType;
        _memberName = memberName;
    }

    /// <summary>Gets the declaring type of the attachable member.</summary>
    public Type DeclaringType => _declaringType;

    /// <summary>Gets the name of the attachable member.</summary>
    public string MemberName => _memberName;

    /// <summary>Determines whether two identifiers describe the same attachable member.</summary>
    /// <param name="left">The first identifier, or null.</param>
    /// <param name="right">The second identifier, or null.</param>
    /// <returns>True when the identifiers have equal component values.</returns>
    public static bool operator ==(AttachableMemberIdentifier left, AttachableMemberIdentifier right) =>
        left is null ? right is null : left.Equals(right);

    /// <summary>Determines whether two identifiers describe different attachable members.</summary>
    /// <param name="left">The first identifier, or null.</param>
    /// <param name="right">The second identifier, or null.</param>
    /// <returns>True when the identifiers do not have equal component values.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1172", Justification = "Using the inequality operator here would recursively invoke this operator.")]
    public static bool operator !=(AttachableMemberIdentifier left, AttachableMemberIdentifier right) => !(left == right);

    /// <inheritdoc/>
    public override bool Equals(object obj) => Equals(obj as AttachableMemberIdentifier);

    /// <summary>Determines whether another identifier has the same component values.</summary>
    /// <param name="other">The identifier to compare, or null.</param>
    /// <returns>True when the declaring types and member names are equal.</returns>
    public bool Equals(AttachableMemberIdentifier other) =>
        other is not null && DeclaringType == other.DeclaringType && MemberName == other.MemberName;

    /// <inheritdoc/>
    public override int GetHashCode() => unchecked(((DeclaringType?.GetHashCode() ?? 0) * 33) ^ (MemberName?.GetHashCode() ?? 0));

    /// <inheritdoc/>
    public override string ToString() => DeclaringType is null ? MemberName : $"{DeclaringType}.{MemberName}";
}
