// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes portable theme defaults below application styles and local values.</summary>
internal static class DefaultControlStyle
{
    /// <summary>Stores first-party theme definitions by control type.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (Style Definition, bool HasTemplate, bool DeferValues)> Styles = new();

    /// <summary>The number of registered default styles that have resources; while it is zero no resource lookup asks them.</summary>
    private static int _stylesWithResources;

    /// <summary>Registers default text and optional background brushes.</summary>
    /// <param name="type">The control type.</param>
    /// <param name="foreground">The default text or indicator brush.</param>
    /// <param name="background">The optional default background brush.</param>
    /// <param name="horizontalContentAlignment">The optional horizontal theme content position.</param>
    /// <param name="verticalContentAlignment">The optional vertical theme content position.</param>
    /// <param name="template">The optional template activated at the element's theme initialization boundary.</param>
    /// <param name="options">Optional additional theme setters and their activation policy.</param>
    internal static void Register(
        Type type,
        Brush? foreground,
        Brush? background = null,
        HorizontalAlignment? horizontalContentAlignment = null,
        VerticalAlignment? verticalContentAlignment = null,
        ControlTemplate? template = null,
        DefaultControlStyleOptions options = default)
    {
        foreground = foreground?.IsFrozen == true ? foreground : (Brush?)foreground?.GetAsFrozen();
        background = background?.IsFrozen == true ? background : (Brush?)background?.GetAsFrozen();
        var style = new Style(type);
        if (foreground is not null)
        {
            style.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        }

        if (background is not null)
        {
            style.Setters.Add(new Setter(Control.BackgroundProperty, background));
        }

        AddContentAlignmentSetters(style, horizontalContentAlignment, verticalContentAlignment);
        AddThemeSetters(style, options.Setters);
        var hasTemplate = AddTemplateSetter(style, template);
        Add(type, style, hasTemplate, options.DeferValuesUntilInitialized);
    }

    /// <summary>Registers a complete default style, as a control library builds one for a control of its own.</summary>
    /// <param name="type">The control type.</param>
    /// <param name="style">The style, which is sealed here together with its template.</param>
    internal static void RegisterStyle(Type type, Style style)
    {
        ArgumentNullException.ThrowIfNull(style);
        var hasTemplate = SealStyleTemplates(style);
        SealResources(style);
        Add(type, style, hasTemplate);
    }

    /// <summary>Collects the nearest control theme before application setters.</summary>
    /// <param name="type">The styled element type.</param>
    /// <param name="visited">The reusable cycle validation path.</param>
    /// <param name="values">The effective setter values.</param>
    /// <param name="themeInitialized">Whether this instance has crossed its theme initialization boundary.</param>
    internal static void CollectValues(Type type, HashSet<Style> visited, Dictionary<DependencyProperty, object?> values, bool themeInitialized)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (Styles.TryGetValue(current, out var style))
            {
                if (style.DeferValues && !themeInitialized)
                {
                    return;
                }

                style.Definition.CollectValues(type, visited, values);
                if (!themeInitialized)
                {
                    _ = values.Remove(Control.TemplateProperty);
                }

                return;
            }
        }
    }

    /// <summary>Reports whether the nearest registered theme needs a template activation boundary.</summary>
    /// <param name="type">The styled element type.</param>
    /// <returns>Whether its selected theme contains a deferred template.</returns>
    internal static bool HasTemplate(Type type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (Styles.TryGetValue(current, out var style))
            {
                return style.HasTemplate;
            }
        }

        return false;
    }

    /// <summary>Finds a resource of the default style of a control type, which WPF looks up as a resource of the theme style.</summary>
    /// <param name="type">The type of the element the lookup passes.</param>
    /// <param name="resourceKey">The key of the resource.</param>
    /// <param name="value">The resource.</param>
    /// <param name="canCache">Whether the resource may be cached.</param>
    /// <returns>True when the nearest default style for the type has the resource.</returns>
    internal static bool TryFindResource(Type type, object resourceKey, out object? value, out bool canCache)
    {
        value = null;
        canCache = true;
        if (Volatile.Read(ref _stylesWithResources) == 0)
        {
            return false;
        }

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (Styles.TryGetValue(current, out var style))
            {
                return style.Definition.TryFindResource(resourceKey, out value, out canCache);
            }
        }

        return false;
    }

    /// <summary>Finds the default style of a control type when it has triggers.</summary>
    /// <param name="type">The control type.</param>
    /// <returns>The style of the nearest type that has a default style; null when there is none, or it has no triggers.</returns>
    internal static Style? FindTriggeredStyle(Type type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (Styles.TryGetValue(current, out var style))
            {
                return HasTriggers(style.Definition) ? style.Definition : null;
            }
        }

        return null;
    }

    /// <summary>Gets whether a style or a style it is based on has resources.</summary>
    /// <param name="style">The style.</param>
    /// <returns>True when a resource dictionary with entries is found.</returns>
    private static bool HasResources(Style style)
    {
        for (var current = style; current is not null; current = current.BasedOn)
        {
            if (current.HasResourceEntries)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a style or a style it is based on has triggers.</summary>
    /// <param name="style">The style.</param>
    /// <returns>True when a trigger is found.</returns>
    private static bool HasTriggers(Style style)
    {
        for (var current = style; current is not null; current = current.BasedOn)
        {
            if (current.Triggers.Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Seals a default style and publishes it for its control type.</summary>
    /// <param name="type">The control type.</param>
    /// <param name="style">The style.</param>
    /// <param name="hasTemplate">Whether the style sets a template, which is activated at the theme initialization boundary of each control.</param>
    /// <param name="deferValues">Whether all values wait for the theme initialization boundary.</param>
    /// <exception cref="InvalidOperationException">The control type already has a default style.</exception>
    private static void Add(Type type, Style style, bool hasTemplate, bool deferValues = false)
    {
        style.Seal();
        if (Styles.TryAdd(type, (style, hasTemplate, deferValues)))
        {
            if (HasResources(style))
            {
                _ = Interlocked.Increment(ref _stylesWithResources);
            }

            return;
        }

        throw new InvalidOperationException("Default control styles must be registered only once.");
    }

    /// <summary>Seals the templates the setters and the triggers of a style give a control.</summary>
    /// <param name="style">The style.</param>
    /// <returns>True when a setter supplies a template.</returns>
    private static bool SealStyleTemplates(Style style)
    {
        var hasTemplate = SealTemplates(style.Setters);
        foreach (var trigger in style.Triggers)
        {
            hasTemplate |= trigger switch
            {
                Trigger simple => SealTemplates(simple.Setters),
                MultiTrigger multiple => SealTemplates(multiple.Setters),
                DataTrigger data => SealTemplates(data.Setters),
                MultiDataTrigger multipleData => SealTemplates(multipleData.Setters),
                _ => false,
            };
        }

        return hasTemplate;
    }

    /// <summary>
    /// Seals the styles and the templates among the resources of a default style, as WPF seals the values of the dictionary of a sealed
    /// style. A default style is shared by every thread, so the elements below a control can only use sealed ones.
    /// </summary>
    /// <param name="style">The default style.</param>
    private static void SealResources(Style style)
    {
        if (!style.HasResourceEntries)
        {
            return;
        }

        foreach (var value in style.Resources.Values)
        {
            if (value is Style nested)
            {
                _ = SealStyleTemplates(nested);
                SealResources(nested);
                nested.Seal();
            }
            else if (value is FrameworkTemplate template)
            {
                template.Seal();
            }
        }
    }

    /// <summary>Seals the templates a collection of setters gives a control.</summary>
    /// <param name="setters">The setters.</param>
    /// <returns>True when a setter supplies a template.</returns>
    private static bool SealTemplates(SetterBaseCollection setters)
    {
        var hasTemplate = false;
        foreach (var setter in setters)
        {
            if (setter is Setter { Value: ControlTemplate template } templateSetter && ReferenceEquals(templateSetter.Property, Control.TemplateProperty))
            {
                template.Seal();
                hasTemplate = true;
            }
        }

        return hasTemplate;
    }

    /// <summary>Adds the optional theme template to the sealed first-party definition.</summary>
    /// <param name="style">The theme definition.</param>
    /// <param name="template">The optional template.</param>
    /// <returns>Whether the theme contains a deferred template.</returns>
    private static bool AddTemplateSetter(Style style, ControlTemplate? template)
    {
        if (template is null)
        {
            return false;
        }

        template.Seal();
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return true;
    }

    /// <summary>Adds optional theme values without replacing application style or local setters.</summary>
    /// <param name="style">The first-party theme being constructed.</param>
    /// <param name="setters">The optional additional setters.</param>
    private static void AddThemeSetters(Style style, IReadOnlyList<Setter>? setters)
    {
        if (setters is null)
        {
            return;
        }

        foreach (var setter in setters)
        {
            style.Setters.Add(setter);
        }
    }

    /// <summary>Adds optional theme slot positions beneath application setters.</summary>
    /// <param name="style">The first-party theme being constructed.</param>
    /// <param name="horizontal">The optional content column alignment.</param>
    /// <param name="vertical">The optional content row alignment.</param>
    private static void AddContentAlignmentSetters(Style style, HorizontalAlignment? horizontal, VerticalAlignment? vertical)
    {
        if (horizontal is not null)
        {
            style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, horizontal.Value));
        }

        if (vertical is null)
        {
            return;
        }

        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, vertical.Value));
    }
}
