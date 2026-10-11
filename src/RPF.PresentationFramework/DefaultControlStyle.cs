// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes portable theme defaults below application styles and local values.</summary>
internal static class DefaultControlStyle
{
    /// <summary>Stores first-party theme definitions by control type.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, DefaultStyleEntry> Styles = new();

    /// <summary>The entries of the styles found in theme dictionaries, which are sealed once.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<Style, DefaultStyleEntry> ThemeEntries = [];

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

    /// <summary>Collects the theme style values of an element before application setters.</summary>
    /// <param name="element">The styled element.</param>
    /// <param name="visited">The reusable cycle validation path.</param>
    /// <param name="values">The effective setter values.</param>
    /// <param name="themeInitialized">Whether this instance has crossed its theme initialization boundary.</param>
    internal static void CollectValues(FrameworkElement element, HashSet<Style> visited, Dictionary<DependencyProperty, object?> values, bool themeInitialized)
    {
        if (Find(element) is not { } style || (style.DeferValues && !themeInitialized))
        {
            return;
        }

        style.Definition.CollectValues(element.GetType(), visited, values);
        if (themeInitialized)
        {
            return;
        }

        _ = values.Remove(Control.TemplateProperty);
    }

    /// <summary>Collects the values of the theme style of a content element, which it takes when it is initialized.</summary>
    /// <param name="element">The content element.</param>
    /// <param name="visited">The reusable cycle validation path.</param>
    /// <param name="values">The effective setter values.</param>
    /// <returns>Whether the theme style has any value.</returns>
    internal static bool CollectContentValues(FrameworkContentElement element, HashSet<Style> visited, Dictionary<DependencyProperty, object?> values)
    {
        if (Find(element) is not { } style)
        {
            return false;
        }

        style.Definition.CollectValues(element.GetType(), visited, values);
        return values.Count > 0;
    }

    /// <summary>Reports whether the theme style of an element needs a template activation boundary.</summary>
    /// <param name="element">The styled element.</param>
    /// <returns>Whether its theme style contains a deferred template.</returns>
    internal static bool HasTemplate(FrameworkElement element) => Find(element)?.HasTemplate == true;

    /// <summary>Finds a resource of the theme style of an element, which WPF looks up as a resource of the theme style.</summary>
    /// <param name="element">The element the lookup passes.</param>
    /// <param name="resourceKey">The key of the resource.</param>
    /// <param name="value">The resource.</param>
    /// <param name="canCache">Whether the resource may be cached.</param>
    /// <returns>True when the theme style of the element has the resource.</returns>
    internal static bool TryFindResource(DependencyObject element, object resourceKey, out object? value, out bool canCache)
    {
        value = null;
        canCache = true;
        return Volatile.Read(ref _stylesWithResources) != 0 &&
            Find(element) is { } style &&
            style.Definition.TryFindResource(resourceKey, out value, out canCache);
    }

    /// <summary>Finds the theme style of an element when it has triggers.</summary>
    /// <param name="element">The styled element.</param>
    /// <returns>The theme style; null when there is none, or it has no triggers.</returns>
    internal static Style? FindTriggeredStyle(FrameworkElement element) =>
        Find(element) is { } style && HasTriggers(style.Definition) ? style.Definition : null;

    /// <summary>Finds the theme style of a content element when it has triggers.</summary>
    /// <param name="element">The content element.</param>
    /// <returns>The theme style; null when there is none, or it has no triggers.</returns>
    internal static Style? FindTriggeredStyle(FrameworkContentElement element) =>
        Find(element) is { } style && HasTriggers(style.Definition) ? style.Definition : null;

    /// <summary>Finds the theme style of a content element.</summary>
    /// <param name="element">The content element.</param>
    /// <returns>The theme style, or null when there is none or the element overrides the default style.</returns>
    internal static Style? FindThemeStyle(FrameworkContentElement element) => Find(element)?.Definition;

    /// <summary>Gets the entry of a style found in a theme dictionary, sealing it with its templates the first time.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The entry.</returns>
    internal static DefaultStyleEntry GetThemeEntry(Style style)
    {
        if (ThemeEntries.TryGetValue(style, out var entry))
        {
            return entry;
        }

        var hasTemplate = false;
        for (var current = style; current is not null; current = current.BasedOn)
        {
            hasTemplate |= SealStyleTemplates(current);
            SealResources(current);
        }

        style.Seal();
        entry = new(style, hasTemplate, false);
        ThemeEntries.AddOrUpdate(style, entry);
        if (HasResources(style))
        {
            _ = Interlocked.Increment(ref _stylesWithResources);
        }

        return entry;
    }

    /// <summary>
    /// Finds the theme style of an element. As in WPF there is none while the element overrides the default style, and the style found
    /// for its default style key in the theme dictionaries comes next. The styles RPF registers in code for control types stand in for
    /// theme dictionary entries: one registered for a type below the default style key, whose control did not choose a key of its own,
    /// comes first, and the others are found by the type of the element when the dictionaries have no style.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The theme style, or null.</returns>
    private static DefaultStyleEntry? Find(DependencyObject element)
    {
        if (!TryReadDefaultStyleKey(element, out var key))
        {
            return null;
        }

        var keyType = key as Type;
        var current = element.GetType();
        for (; current is not null && current != keyType; current = current.BaseType)
        {
            if (Styles.TryGetValue(current, out var registered))
            {
                return registered;
            }
        }

        if (key is not null && SystemResources.FindThemeStyle(key) is { } themed)
        {
            return themed;
        }

        for (; current is not null; current = current.BaseType)
        {
            if (Styles.TryGetValue(current, out var registered))
            {
                return registered;
            }
        }

        return null;
    }

    /// <summary>Reads the default style key of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The default style key, or null.</param>
    /// <returns>False while the element overrides the default style, which leaves it without a theme style.</returns>
    private static bool TryReadDefaultStyleKey(DependencyObject element, out object? key)
    {
        key = null;
        if (element is not FrameworkElement framework)
        {
            if (element is FrameworkContentElement content)
            {
                key = content.DefaultStyleKey;
                return !content.OverridesDefaultStyle;
            }

            return true;
        }

        if (!framework.CheckAccess())
        {
            // Another thread may only ask which theme style the type of the element has.
            key = FrameworkElement.DefaultStyleKeyProperty.GetMetadata(element.GetType()).DefaultValue;
            return true;
        }

        if (framework.ReadEffectiveValue(FrameworkElement.OverridesDefaultStyleProperty) is true)
        {
            return false;
        }

        key = framework.ReadEffectiveValue(FrameworkElement.DefaultStyleKeyProperty);
        return true;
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
        if (Styles.TryAdd(type, new(style, hasTemplate, deferValues)))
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
            if (setter is not Setter templateSetter || !ReferenceEquals(templateSetter.Property, Control.TemplateProperty))
            {
                continue;
            }

            // A template that the setter takes from a resource, as the menu item style does by its role, is a template just as well.
            if (templateSetter.Value is ControlTemplate template)
            {
                template.Seal();
            }

            hasTemplate |= templateSetter.Value is ControlTemplate or DynamicResourceExtension;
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
