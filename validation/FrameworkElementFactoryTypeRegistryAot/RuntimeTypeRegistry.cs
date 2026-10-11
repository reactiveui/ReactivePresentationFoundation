// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF;

/// <summary>Replicates the production feature guard for the source-linked fixture.</summary>
public static class RuntimeTypeRegistry
{
    /// <summary>Gets whether reflection fallback is enabled.</summary>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    public static bool ReflectionFallbackEnabled => false;
}
