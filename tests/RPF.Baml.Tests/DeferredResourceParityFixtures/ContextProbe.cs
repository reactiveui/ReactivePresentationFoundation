// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;
using System.Windows;

namespace DeferredFixture;

/// <summary>Observes resource lookup from an inheritance-context callback.</summary>
public sealed class ContextProbe : Freezable, ISupportInitialize
{
    /// <summary>The dictionary used by the callback.</summary>
    private static ResourceDictionary? _dictionary;

    /// <summary>Initializes a new instance of the <see cref="ContextProbe"/> class.</summary>
    public ContextProbe() => Attempts++;

    /// <summary>Gets or sets the number of constructed resources.</summary>
    public static int Attempts { get; set; }

    /// <summary>Gets or sets the number of context notifications.</summary>
    public static int Events { get; set; }

    /// <summary>Gets or sets whether the key was visible inside the first callback.</summary>
    public static bool? ContainsAtCallback { get; set; }

    /// <summary>Gets or sets the nested lookup result.</summary>
    public static object? Nested { get; set; }

    /// <summary>Gets or sets the first object receiving a context callback.</summary>
    public static ContextProbe? FirstCallback { get; set; }

    /// <summary>Gets or sets whether the first callback performs a nested lookup.</summary>
    public static bool Reenter { get; set; }

    /// <summary>Gets or sets whether the first callback fails.</summary>
    public static bool Throw { get; set; }

    /// <summary>Selects the dictionary used by context callbacks.</summary>
    /// <param name="dictionary">The dictionary, or null to clear it.</param>
    public static void SetDictionary(ResourceDictionary? dictionary) => _dictionary = dictionary;

    /// <inheritdoc/>
    public void BeginInit()
    {
        var notification = typeof(DependencyObject).GetEvent("InheritanceContextChanged", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("The inheritance-context notification was not found.");
        var add = notification.GetAddMethod(true) ?? throw new InvalidOperationException("The inheritance-context subscription was not found.");
        _ = add.Invoke(this, [new EventHandler(OnContext)]);
    }

    /// <inheritdoc/>
    public void EndInit()
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ContextProbe();

    /// <summary>Records the first context callback and executes its selected action.</summary>
    /// <param name="sender">The callback source.</param>
    /// <param name="args">The callback arguments.</param>
    private void OnContext(object? sender, EventArgs args)
    {
        Events++;
        if (Events != 1)
        {
            return;
        }

        FirstCallback = this;
        ContainsAtCallback = _dictionary!.Contains("payload");
        if (Reenter)
        {
            Nested = _dictionary["payload"];
        }

        if (!Throw)
        {
            return;
        }

        throw new InvalidOperationException("Context preparation failed.");
    }
}
