// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Themes.Tests;

/// <summary>A templated control whose style and template come from the application resources through its default style key.</summary>
internal sealed class FluentSwitchProbe : Control
{
    /// <summary>The key of the background brush the probe style reads.</summary>
    internal const string BackgroundKey = "ButtonBackground";

    /// <summary>The key of the border brush the template of the probe reads.</summary>
    internal const string BorderKey = "ButtonBorderBrush";

    /// <summary>The key of the foreground the disabled trigger of the probe reads.</summary>
    internal const string DisabledForegroundKey = "ButtonForegroundDisabled";

    /// <summary>Initializes static members of the <see cref="FluentSwitchProbe"/> class.</summary>
    static FluentSwitchProbe() => DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentSwitchProbe), new FrameworkPropertyMetadata(typeof(FluentSwitchProbe)));

    /// <summary>Creates the implicit style of the probe: dynamic setters, a dynamic trigger setter and a template with bound and referenced values.</summary>
    /// <returns>The style.</returns>
    internal static Style CreateStyle()
    {
        var border = new FrameworkElementFactory(typeof(Border), "Chrome");
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        border.SetResourceReference(Border.BorderBrushProperty, BorderKey);
        var template = new ControlTemplate(typeof(FluentSwitchProbe)) { VisualTree = border };
        var style = new Style(typeof(FluentSwitchProbe));
        style.Setters.Add(new Setter(BackgroundProperty, new DynamicResourceExtension(BackgroundKey)));
        style.Setters.Add(new Setter(TemplateProperty, template));
        var disabled = new Trigger { Property = IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(ForegroundProperty, new DynamicResourceExtension(DisabledForegroundKey)));
        style.Triggers.Add(disabled);
        return style;
    }
}
