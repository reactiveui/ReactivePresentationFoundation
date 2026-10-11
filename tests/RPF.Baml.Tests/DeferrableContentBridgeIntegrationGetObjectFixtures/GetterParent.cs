// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace DeferredFixture;

/// <summary>Provides an existing getter-only object for protocol-level GetObject tests.</summary>
public sealed class GetterParent : DependencyObject
{
    /// <summary>Identifies the read-only child dependency property.</summary>
    public static readonly DependencyProperty ChildProperty;

    /// <summary>The key for the read-only child dependency property.</summary>
    private static readonly DependencyPropertyKey ChildPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Child), typeof(GetterNode), typeof(GetterParent), new(null));

    /// <summary>Initializes static members of the <see cref="GetterParent"/> class.</summary>
    static GetterParent() => ChildProperty = ChildPropertyKey.DependencyProperty;

    /// <summary>Initializes a new instance of the <see cref="GetterParent"/> class.</summary>
    public GetterParent()
    {
        Constructions++;
        SetValue(ChildPropertyKey, OriginalChild);
    }

    /// <summary>Gets or sets the parent construction count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the getter count.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets or sets the setter count for the writable mirror.</summary>
    public static int SetterCalls { get; set; }

    /// <summary>Gets or sets a value indicating whether the getter returns null.</summary>
    public static bool ReturnNull { get; set; }

    /// <summary>Gets or sets an optional lookup reentry callback.</summary>
    public static Action? GetterAction { get; set; }

    /// <summary>Gets the independently retained constructor-created child.</summary>
    public GetterNode OriginalChild { get; } = new();

    /// <summary>Gets the child object retrieved during replay.</summary>
    public GetterNode Child => (GetterNode)GetValue(ChildProperty);

    /// <summary>Gets or sets the property written after the child scope closes.</summary>
    public string? Label { get; set; }

    /// <summary>Resets isolated test instrumentation.</summary>
    public static void Reset()
    {
        Constructions = 0;
        GetterCalls = 0;
        SetterCalls = 0;
        GetterNode.Constructions = 0;
        ReturnNull = false;
        GetterAction = null;
    }
}
