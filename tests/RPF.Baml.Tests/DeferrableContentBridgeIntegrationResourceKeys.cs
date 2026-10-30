// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Supplies the static key referenced by the named-member SDK fixture.</summary>
public static class DeferrableContentBridgeIntegrationResourceKeys
{
    /// <summary>Gets the active test's stable key and records its evaluation.</summary>
    public static object Important => DeferrableContentBridgeIntegrationComplexKeyState.Current!.ReadA();

    /// <summary>Gets the distinct key selected by a synthetic repeated member.</summary>
    public static object Alternate => DeferrableContentBridgeIntegrationComplexKeyState.Current!.ReadB();
}
