// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using DeferredFixture;

namespace KeyA;

/// <summary>The first SDK x:Static key provider.</summary>
public static class ScopedKeys
{
    /// <summary>Gets the current test's first key.</summary>
    public static object Token => DeferrableContentBridgeIntegrationComplexKeyState.Current?.ReadA()
        ?? throw new InvalidOperationException("The complex key test state is unavailable.");
}
