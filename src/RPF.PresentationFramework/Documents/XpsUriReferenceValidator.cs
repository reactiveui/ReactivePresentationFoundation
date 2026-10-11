// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, XPSS0ValidatingLoader.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Runtime.InteropServices;

namespace System.Windows.Documents;

/// <summary>Checks XPS reference uniqueness and a supplied required-resource snapshot.</summary>
/// <remarks>The caller supplies the resource snapshot inherited from the correct loading scope.</remarks>
internal sealed class XpsUriReferenceValidator
{
    /// <summary>The first XML node associated with each URI, when uniqueness is required.</summary>
    private readonly Dictionary<Uri, int>? _uniqueReferences;

    /// <summary>The scoped resource declarations, or null when no required-resource scope applies.</summary>
    private readonly XpsRequiredResourceSet? _resources;

    /// <summary>Initializes a new instance of the <see cref="XpsUriReferenceValidator"/> class.</summary>
    /// <param name="policy">The trusted source part policy.</param>
    /// <param name="resources">The required resources inherited or declared for this scope.</param>
    private XpsUriReferenceValidator(XpsPartPolicy policy, XpsRequiredResourceSet? resources)
    {
        _resources = resources;
        _uniqueReferences = policy.AllowsMultipleReferences ? null : [];
    }

    /// <summary>Creates a reference validator for a single part read.</summary>
    /// <param name="policy">The trusted source part policy.</param>
    /// <param name="resources">The applicable required-resource declarations, or null.</param>
    /// <returns>The scoped validator.</returns>
    internal static XpsUriReferenceValidator Create(XpsPartPolicy policy, XpsRequiredResourceSet? resources) => new(policy, resources);

    /// <summary>Checks duplicate-node rules before required-resource membership and MIME checks.</summary>
    /// <param name="node">The source reader's current Read-call identity.</param>
    /// <param name="uri">The resolved absolute pack resource URI.</param>
    internal void Validate(int node, Uri uri)
    {
        if (_uniqueReferences is not null)
        {
            ref int previousNode = ref CollectionsMarshal.GetValueRefOrAddDefault(_uniqueReferences, uri, out bool exists);
            if (exists && previousNode != node)
            {
                throw new FileFormatException(XpsValidationMessages.DuplicateReference);
            }

            if (!exists)
            {
                previousNode = node;
            }
        }

        _resources?.ValidateReference(uri);
    }
}
