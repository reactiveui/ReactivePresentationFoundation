// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Defines the portable calendar theme below application styles.</summary>
public partial class Calendar
{
    /// <summary>Registers the calendar's deferred first-party presentation.</summary>
    static Calendar()
    {
        LanguageProperty.OverrideMetadata(typeof(Calendar), new FrameworkPropertyMetadata(OnLanguageChanged));
        DefaultControlStyle.Register(typeof(Calendar), Brushes.Black, Brushes.White, template: CreateDefaultTemplate());
    }

    /// <summary>Occurs after an available day button is activated by the user.</summary>
    internal event EventHandler? DayButtonActivated;

    /// <summary>Occurs when a generated day or period button receives a preview key.</summary>
    internal event EventHandler<KeyEventArgs>? DayOrMonthPreviewKeyDown;

    /// <summary>Notifies hosting date pickers independently of programmatic date selection.</summary>
    internal void NotifyDayButtonActivated() => DayButtonActivated?.Invoke(this, EventArgs.Empty);

    /// <summary>Forwards generated cell input to a hosting date picker.</summary>
    /// <param name="e">The original preview key event.</param>
    internal void NotifyDayOrMonthPreviewKeyDown(KeyEventArgs e) => DayOrMonthPreviewKeyDown?.Invoke(this, e);

    /// <summary>Builds a fresh named item for each calendar instance.</summary>
    /// <returns>The shared immutable template definition.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var root = new FrameworkElementFactory(typeof(StackPanel), "PART_Root");
        root.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var item = new FrameworkElementFactory(typeof(CalendarItem), "PART_CalendarItem");
        item.SetValue(StyleProperty, new TemplateBindingExtension(CalendarItemStyleProperty));
        item.SetValue(BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        item.SetValue(BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
        item.SetValue(BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
        root.AppendChild(item);
        return new(typeof(Calendar)) { VisualTree = root };
    }
}
