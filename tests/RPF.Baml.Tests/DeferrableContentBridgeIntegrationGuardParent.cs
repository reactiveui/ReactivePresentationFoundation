// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>A writable interface property for the direct-assignment BAML guard.</summary>
public sealed class DeferrableContentBridgeIntegrationGuardParent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationGuardParent"/> class.</summary>
    public DeferrableContentBridgeIntegrationGuardParent() => Constructions++;

    /// <summary>Gets or sets the parent construction count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the getter count.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets or sets the setter count.</summary>
    public static int SetterCalls { get; set; }

    /// <summary>Gets or sets the tested writable collection property.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The SDK fixture requires a writable collection property to exercise WPF direct-assignment framing.")]
    public IList<object> Children
    {
        get
        {
            GetterCalls++;
            return field;
        }

        set
        {
            SetterCalls++;
            field = value;
        }
    } = [];
}
