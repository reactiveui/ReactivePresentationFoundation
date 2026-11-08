// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Provides the remaining partial declaration for the source-linked fixture.</summary>
public static partial class RuntimeTypeRegistry
{
    /// <summary>Gets whether reflection fallback is enabled.</summary>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
#if RPF_REGISTERED_TYPES_ONLY
    public static bool ReflectionFallbackEnabled => false;
#else
    public static bool ReflectionFallbackEnabled =>
        AppContext.TryGetSwitch("RPF.ReflectionFallbackEnabled", out var enabled)
            ? enabled
            : RuntimeFeature.IsDynamicCodeSupported;
#endif
}
