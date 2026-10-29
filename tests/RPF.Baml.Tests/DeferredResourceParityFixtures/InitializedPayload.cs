// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace DeferredFixture;

/// <summary>Records initialization order for a deferred value.</summary>
public sealed class InitializedPayload : ISupportInitialize
{
    /// <summary>Gets or sets the initialization event log.</summary>
    public static string Log { get; set; } = string.Empty;

    /// <summary>Gets or sets the compiled fixture text.</summary>
    public string Text
    {
        get;
        set
        {
            field = value;
            Log += "set;";
        }
    } = string.Empty;

    /// <inheritdoc/>
    public void BeginInit() => Log += "begin;";

    /// <inheritdoc/>
    public void EndInit() => Log += "end;";
}
