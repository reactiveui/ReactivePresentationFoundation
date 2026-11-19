// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Markup;

/// <summary>Connects portable compiled XAML construction to template initialization.</summary>
/// <remarks>This is an additive RPF compiler service and is not part of the WPF API.</remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class CompiledTemplate
{
    /// <summary>Registers generated data-template construction with its initialization callback.</summary>
    /// <param name="template">The generated template definition.</param>
    /// <param name="factory">The constructor, which calls its callback after each node begins initialization.</param>
    public static void SetFactory(DataTemplate template, Func<object?, Action<DependencyObject>, FrameworkElement> factory)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(factory);
        template.SetCompiledFactory(factory);
    }

    /// <summary>Registers generated control-template construction with its initialization callback.</summary>
    /// <param name="template">The generated template definition.</param>
    /// <param name="factory">The constructor, which calls its callback after each node begins initialization.</param>
    public static void SetFactory(ControlTemplate template, Func<Control?, Action<DependencyObject>, FrameworkElement> factory)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(factory);
        template.SetCompiledFactory(factory);
    }

    /// <summary>Limits generated ownership publication to fresh nodes during their construction call.</summary>
    /// <typeparam name="TOwner">The generated factory's owner parameter type.</typeparam>
    /// <param name="factory">The generated constructor.</param>
    /// <param name="owner">The current template owner, or null for standalone content.</param>
    /// <param name="initialize">The active owner publication callback.</param>
    /// <returns>The newly constructed root.</returns>
    internal static FrameworkElement Construct<TOwner>(
        Func<TOwner, Action<DependencyObject>, FrameworkElement> factory,
        TOwner owner,
        Action<DependencyObject> initialize)
    {
        var constructing = true;
        try
        {
            return factory(owner, node =>
            {
                if (!constructing || node is Visual { ParentVisual: not null } ||
                    node is FrameworkElement { RawTemplatedParent: not null } or FrameworkElement { Parent: not null })
                {
                    return;
                }

                initialize(node);
            });
        }
        finally
        {
            constructing = false;
        }
    }

    /// <summary>Loads generated standalone content with the canonical XAML exception boundary.</summary>
    /// <typeparam name="TOwner">The generated factory's owner parameter type.</typeparam>
    /// <param name="factory">The generated constructor.</param>
    /// <param name="owner">The absent owner supplied to standalone construction.</param>
    /// <returns>The independent generated visual tree.</returns>
    internal static FrameworkElement LoadStandalone<TOwner>(
        Func<TOwner, Action<DependencyObject>, FrameworkElement> factory,
        TOwner owner)
    {
        try
        {
            return Construct(factory, owner, IgnoreNode);
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, null))
        {
            throw PresentationXamlErrors.Wrap(exception, null, null);
        }
    }

    /// <summary>Leaves standalone generated content without an owning template instance.</summary>
    /// <param name="node">The newly constructed node.</param>
    internal static void IgnoreNode(DependencyObject node)
    {
        // Standalone construction intentionally leaves every node without a template owner.
    }
}
