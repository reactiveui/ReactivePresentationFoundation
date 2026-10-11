// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Captures one synchronous retained ownership transition without a delegate closure.</summary>
internal readonly struct VisualParentChange : IEquatable<VisualParentChange>
{
    /// <summary>Stores the actual visual owner whose layout must be invalidated.</summary>
    private readonly Visual _owner;

    /// <summary>Stores the changed child for this synchronous transition.</summary>
    private readonly Visual _child;

    /// <summary>Stores the committed parent, or null after removal.</summary>
    private readonly Visual? _parent;

    /// <summary>Stores the exact ownership revision.</summary>
    private readonly ulong _version;

    /// <summary>Initializes a new instance of the <see cref="VisualParentChange"/> struct.</summary>
    /// <param name="owner">The actual retained owner.</param>
    /// <param name="child">The changed child.</param>
    /// <param name="parent">The committed parent.</param>
    /// <param name="version">The exact ownership revision.</param>
    internal VisualParentChange(Visual owner, Visual child, Visual? parent, ulong version)
    {
        _owner = owner;
        _child = child;
        _parent = parent;
        _version = version;
    }

    /// <summary>Gets whether the exact committed physical transition still owns the child.</summary>
    internal bool IsCurrent => _child.ParentChangeVersion == _version && ReferenceEquals(_child.ParentVisual, _parent);

    /// <summary>Compares the same owner, child, parent and revision without invoking visual equality overrides.</summary>
    /// <param name="left">The first captured transition.</param>
    /// <param name="right">The second captured transition.</param>
    /// <returns>Whether both values describe the identical captured transition.</returns>
    public static bool operator ==(VisualParentChange left, VisualParentChange right) => left.Equals(right);

    /// <summary>Compares differing transition identities or revisions.</summary>
    /// <param name="left">The first captured transition.</param>
    /// <param name="right">The second captured transition.</param>
    /// <returns>Whether either reference identity or revision differs.</returns>
    public static bool operator !=(VisualParentChange left, VisualParentChange right) => !left.Equals(right);

    /// <summary>Compares captured reference identities and revision without boxing.</summary>
    /// <param name="other">The other captured transition.</param>
    /// <returns>Whether both values describe the identical captured transition.</returns>
    public bool Equals(VisualParentChange other) => ReferenceEquals(_owner, other._owner) && ReferenceEquals(_child, other._child) &&
        ReferenceEquals(_parent, other._parent) && _version == other._version;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is VisualParentChange other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(IdentityHash(_owner), IdentityHash(_child), IdentityHash(_parent), _version);

    /// <summary>Delivers the existing revision-fenced parent and owner notification phases.</summary>
    internal void Invoke() => _owner.NotifyChildChange(_child, _parent, _version);

    /// <summary>Delivers a physical transition whose logical context has a separate publisher.</summary>
    internal void InvokeJoint() => _owner.NotifyChildChange(_child, _parent, _version, true);

    /// <summary>Hashes actual reference identity, including a default value's null fields, without user overrides.</summary>
    /// <param name="visual">The captured visual reference.</param>
    /// <returns>The runtime identity hash, or zero for null.</returns>
    private static int IdentityHash(Visual? visual) => visual is null ? 0 : Runtime.CompilerServices.RuntimeHelpers.GetHashCode(visual);
}
