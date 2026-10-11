// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides actual registration owners and public metadata observations.</summary>
public sealed partial class FrameworkPropertyMetadataMergeTests
{
    /// <summary>Registers one independent attached identity before any derived owner is constructed.</summary>
    /// <param name="name">The diagnostic property name.</param>
    /// <param name="metadata">The real base metadata.</param>
    /// <returns>The newly registered identity.</returns>
    private static DependencyProperty Register(string name, FrameworkPropertyMetadata metadata) =>
        DependencyProperty.RegisterAttached(name, typeof(object), typeof(BaseOwner), metadata);

    /// <summary>Reads a canonical public Boolean property without inspecting private representation.</summary>
    /// <param name="metadata">The real applied metadata.</param>
    /// <param name="name">The public property name supplied by the case.</param>
    /// <returns>The actual public value.</returns>
    private static bool ReadFlag(FrameworkPropertyMetadata metadata, string name) =>
        (bool)typeof(FrameworkPropertyMetadata).GetProperty(name)!.GetValue(metadata)!;

    /// <summary>Assigns a canonical public Boolean property before metadata application.</summary>
    /// <param name="metadata">The real mutable metadata.</param>
    /// <param name="name">The public property name supplied by the case.</param>
    /// <param name="value">The explicit value, including false.</param>
    private static void WriteFlag(FrameworkPropertyMetadata metadata, string name, bool value) =>
        typeof(FrameworkPropertyMetadata).GetProperty(name)!.SetValue(metadata, value);

    /// <summary>Captures a real public-operation failure without changing its identity.</summary>
    /// <param name="operation">The real operation.</param>
    /// <returns>The actual exception, or null on success.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Owns a fresh attached property in each independent case.</summary>
    private class BaseOwner : FrameworkElement;

    /// <summary>Supplies the first metadata override.</summary>
    private class DerivedOwner : BaseOwner;

    /// <summary>Supplies another override that must retain already merged values.</summary>
    private sealed class LeafOwner : DerivedOwner;

    /// <summary>Retains callback counts through actual application calls rather than compiler assumptions about local captures.</summary>
    private sealed class Counter
    {
        /// <summary>Gets or sets the real callback count.</summary>
        internal int Value { get; set; }
    }
}
