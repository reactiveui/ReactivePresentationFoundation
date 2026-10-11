// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml.Linq;

namespace RPF.BuildTools;

/// <summary>Checks that first-party package dependencies belong to the release cohort.</summary>
public static class PackageDependencyClosure
{
    /// <summary>Validates dependencies in all target-framework groups.</summary>
    /// <param name="metadata">The package metadata element.</param>
    /// <param name="owner">The owning package identity.</param>
    /// <param name="version">The common release version.</param>
    /// <param name="packageIds">The complete admitted package set.</param>
    public static void Validate(XElement metadata, string owner, string version, IReadOnlySet<string> packageIds)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(packageIds);
        var ns = metadata.Name.Namespace;
        var dependencies = metadata.Element(ns + "dependencies");
        if (dependencies is null)
        {
            return;
        }

        foreach (var dependency in dependencies.Descendants(ns + "dependency"))
        {
            var id = dependency.Attribute("id")?.Value;
            if (id?.StartsWith("RPF.", StringComparison.OrdinalIgnoreCase) != true)
            {
                continue;
            }

            if (!packageIds.Contains(id) || dependency.Attribute(nameof(version))?.Value != version)
            {
                throw new InvalidDataException($"{owner} has an unavailable or mismatched first-party dependency: {id}.");
            }
        }
    }
}
