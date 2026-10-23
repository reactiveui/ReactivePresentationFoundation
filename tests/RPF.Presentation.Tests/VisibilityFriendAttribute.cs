// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Provides a synthetic InternalsVisibleTo custom attribute declaration.</summary>
/// <param name="assemblyIdentity">The friend assembly identity.</param>
internal sealed class VisibilityFriendAttribute(string assemblyIdentity) : CustomAttributeData
{
    /// <summary>The constructor represented by synthetic friend metadata.</summary>
    private static readonly ConstructorInfo AttributeConstructor = typeof(InternalsVisibleToAttribute).GetConstructor([typeof(string)])!;

    /// <inheritdoc />
    public override Type AttributeType => typeof(InternalsVisibleToAttribute);

    /// <inheritdoc />
    public override ConstructorInfo Constructor => AttributeConstructor;

    /// <inheritdoc />
    public override IList<CustomAttributeTypedArgument> ConstructorArguments { get; } = Array.AsReadOnly<CustomAttributeTypedArgument>([new(typeof(string), assemblyIdentity)]);

    /// <inheritdoc />
    public override IList<CustomAttributeNamedArgument> NamedArguments => [];

    /// <summary>Creates synthetic friend metadata.</summary>
    /// <param name="assemblyIdentity">The friend assembly identity.</param>
    /// <returns>The synthetic custom attribute data.</returns>
    internal static VisibilityFriendAttribute Create(string assemblyIdentity) => new(assemblyIdentity);
}
