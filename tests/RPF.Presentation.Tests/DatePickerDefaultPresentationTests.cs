// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using CultureInfo = System.Globalization.CultureInfo;

namespace RPF.Presentation.Tests;

/// <summary>Checks the default picker parts and theme precedence against genuine WPF.</summary>
[NotInParallel]
public sealed class DatePickerDefaultPresentationTests
{
    /// <summary>The bounded available layout size.</summary>
    private const double LayoutExtent = 400;

    /// <summary>The default compact dropdown button width.</summary>
    private const double ButtonWidth = 20;

    /// <summary>The first-party content inset.</summary>
    private const double ThemePadding = 2;

    /// <summary>The observation thread deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The nonadjacent second pointer selection offset.</summary>
    private const int SecondSelectionOffset = 2;

#if !NATIVE_WPF
    /// <summary>The relative button coordinate used for a complete portable pointer gesture.</summary>
    private const double PointerCenterRatio = 0.5;
#endif

    /// <summary>The canonical date editor part name.</summary>
    private const string EditorPartName = "PART_TextBox";

    /// <summary>The canonical dropdown button part name.</summary>
    private const string ButtonPartName = "PART_Button";

    /// <summary>The canonical popup part name.</summary>
    private const string PopupPartName = "PART_Popup";

    /// <summary>The canonical calendar item part name.</summary>
    private const string CalendarItemPartName = "PART_CalendarItem";

    /// <summary>The canonical month grid part name.</summary>
    private const string MonthViewPartName = "PART_MonthView";

    /// <summary>The canonical watermark part name.</summary>
    private const string WatermarkPartName = "PART_Watermark";

    /// <summary>The culture-independent selection date used by the observations.</summary>
    private const string SelectionDateText = "2026-06-14";

    /// <summary>The explicit style value producer.</summary>
    private const string StyleSource = "Style";

    /// <summary>The local value producer.</summary>
    private const string LocalSource = "Local";

    /// <summary>The implicit style value producer.</summary>
    private const string ImplicitSource = "Implicit";

    /// <summary>The untouched parent direction producer.</summary>
    private const string UnsetParentState = "Unset";

    /// <summary>The locally assigned default parent direction producer.</summary>
    private const string DefaultDirectionParentState = "LocalDefault";

    /// <summary>The locally assigned right-to-left parent direction producer.</summary>
    private const string RightDirectionParentState = "LocalRtl";

    /// <summary>The inherited parent direction producer.</summary>
    private const string InheritedParentState = "Inherited";

#if NATIVE_WPF
    /// <summary>The native observation window's offscreen horizontal position.</summary>
    private const double OffscreenPosition = -32000;
#endif

    /// <summary>The border thickness of the theme style of the picker.</summary>
    private static readonly Thickness ThemeBorderThickness = new(1);

    /// <summary>The padding of the theme style of the picker.</summary>
    private static readonly Thickness ThemePaddingThickness = new(ThemePadding);

#if !NATIVE_WPF
    /// <summary>The text service restored after the portable layout observations.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the deterministic portable text layout service.</summary>
    [Before(Test)]
    public void InstallTextMeasurer()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the process-wide text service after each portable observation.</summary>
    [After(Test)]
    public void RestoreTextMeasurer() => TextServices.Measurer = _previousMeasurer;
#endif

    /// <summary>A detached picker has the values of its theme style but no template, and measuring it does not construct the parts.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DetachedPickerDefersThemeChromeAndParts()
    {
        var result = Observe(static () =>
        {
            var picker = new DatePicker();
            var initial = (picker.Template is null, picker.BorderThickness, picker.Padding, picker.SelectedDateFormat, picker.IsTodayHighlighted);
            var applied = picker.ApplyTemplate();
            picker.Measure(new(LayoutExtent, LayoutExtent));
            var after = (picker.Template is null, picker.BorderThickness, picker.Padding, picker.SelectedDateFormat, picker.IsTodayHighlighted);
            return (Initial: initial, Applied: applied, After: after, picker.IsInitialized);
        });
        await Assert.That(result.Initial).IsEqualTo((true, ThemeBorderThickness, ThemePaddingThickness, DatePickerFormat.Short, true));
        await Assert.That(result.After).IsEqualTo(result.Initial);
        await Assert.That(result.Applied).IsFalse();
        await Assert.That(result.IsInitialized).IsFalse();
    }

    /// <summary>Initialization activates a default-style template containing the canonical three parts.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultTemplateProvidesEditorButtonAndPopup()
    {
        var result = Observe(static () =>
        {
            var picker = CreatePicker();
            var editor = Part<DatePickerTextBox>(picker, EditorPartName);
            var button = Part<Button>(picker, ButtonPartName);
            var popup = Part<Popup>(picker, PopupPartName);
            return (
                Source: DependencyPropertyHelper.GetValueSource(picker, Control.TemplateProperty).BaseValueSource,
                LocalUnset: ReferenceEquals(picker.ReadLocalValue(Control.TemplateProperty), DependencyProperty.UnsetValue),
                Calendar: popup.Child is Calendar,
                Target: ReferenceEquals(popup.PlacementTarget, editor),
                popup.Placement,
                popup.StaysOpen,
                popup.AllowsTransparency,
                popup.IsOpen,
                button.Width,
                button.Focusable,
                Content: button.Content as string,
                editor.BorderThickness,
                editor.Padding);
        });
        await Assert.That(result.Source).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(result.LocalUnset).IsTrue();
        await Assert.That(result.Calendar).IsTrue();
        await Assert.That(result.Target).IsTrue();
        await Assert.That(result.Placement).IsEqualTo(PlacementMode.Bottom);
        await Assert.That(result.StaysOpen).IsFalse();
        await Assert.That(result.AllowsTransparency).IsTrue();
        await Assert.That(result.IsOpen).IsFalse();
        await Assert.That(result.Width).IsEqualTo(ButtonWidth);
        await Assert.That(result.Focusable).IsFalse();
        await Assert.That(result.Content).IsEqualTo("Show Calendar");
        await Assert.That(result.BorderThickness).IsEqualTo(default(Thickness));
        await Assert.That(result.Padding).IsEqualTo(default(Thickness));
    }

    /// <summary>The default editor receives the selected date and formatting changes, including clearing.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultEditorTracksPickerSelectionAndFormatting()
    {
        var result = Observe(static () =>
        {
            var picker = CreatePicker();
            var editor = Part<DatePickerTextBox>(picker, EditorPartName);
            var calendar = (Calendar)Part<Popup>(picker, PopupPartName).Child!;
            var selected = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
            picker.SelectedDateFormat = DatePickerFormat.Long;
            picker.SelectedDate = selected;
            var longText = editor.Text == selected.ToString("D", CultureInfo.CurrentCulture);
            picker.SelectedDateFormat = DatePickerFormat.Short;
            var shortText = editor.Text == selected.ToString("d", CultureInfo.CurrentCulture);
            var calendarSelected = calendar.SelectedDate == selected;
            picker.SelectedDate = null;
            return (Long: longText, Short: shortText, Calendar: calendarSelected, Cleared: editor.Text.Length == 0 && picker.Text.Length == 0);
        });
        await Assert.That(result.Long).IsTrue();
        await Assert.That(result.Short).IsTrue();
        await Assert.That(result.Calendar).IsTrue();
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Theme chrome activates at initialization, and the border follows later local changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultBorderTracksPickerChrome()
    {
        var result = Observe(static () =>
        {
            var picker = CreatePicker();
            var initial = (picker.BorderThickness, picker.Padding, picker.SelectedDateFormat, picker.IsTodayHighlighted);
            var border = (Border)VisualTreeHelper.GetChild(picker, 0);
            picker.BorderBrush = Brushes.Red;
            picker.BorderThickness = new(ThemePadding);
            picker.Background = Brushes.Yellow;
            return (Initial: initial, Brush: ReferenceEquals(border.BorderBrush, Brushes.Red), Thickness: border.BorderThickness,
                Background: ReferenceEquals(border.Background, Brushes.Yellow));
        });
        await Assert.That(result.Initial).IsEqualTo((new Thickness(1), new Thickness(ThemePadding), DatePickerFormat.Short, true));
        await Assert.That(result.Brush).IsTrue();
        await Assert.That(result.Thickness).IsEqualTo(new(ThemePadding));
        await Assert.That(result.Background).IsTrue();
    }

    /// <summary>Application brush, inset and date format values survive default theme initialization.</summary>
    /// <param name="source">The application value producer.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LocalSource)]
    [Arguments(StyleSource)]
    [Arguments(ImplicitSource)]
    public async Task ApplicationChromeAndFormatRetainPrecedence(string source)
    {
        var result = Observe(() =>
        {
            var picker = new DatePicker();
            if (source == LocalSource)
            {
                picker.BorderBrush = Brushes.Red;
                picker.BorderThickness = new(ThemePadding);
                picker.Padding = new(ThemePadding);
                picker.SelectedDateFormat = DatePickerFormat.Long;
            }
            else
            {
                var style = new Style(typeof(DatePicker));
                style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Red));
                style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(ThemePadding)));
                style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(ThemePadding)));
                style.Setters.Add(new Setter(DatePicker.SelectedDateFormatProperty, DatePickerFormat.Long));
                if (source == StyleSource)
                {
                    picker.Style = style;
                }
                else
                {
                    picker.Resources.Add(typeof(DatePicker), style);
                }
            }

            picker.BeginInit();
            picker.EndInit();
            _ = picker.ApplyTemplate();
            return (Brush: ReferenceEquals(picker.BorderBrush, Brushes.Red), picker.BorderThickness, picker.Padding,
                picker.SelectedDateFormat, DefaultParts: Part<Popup>(picker, PopupPartName).Child is Calendar);
        });
        await Assert.That(result.Brush).IsTrue();
        await Assert.That(result.BorderThickness).IsEqualTo(new(ThemePadding));
        await Assert.That(result.Padding).IsEqualTo(new(ThemePadding));
        await Assert.That(result.SelectedDateFormat).IsEqualTo(DatePickerFormat.Long);
        await Assert.That(result.DefaultParts).IsTrue();
    }

    /// <summary>The default button requests a deferred popup and uses the ordinary picker toggle behavior.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultButtonTogglesDetachedPopupRequest()
    {
        var result = Observe(static () =>
        {
            var picker = CreatePicker();
            var button = Part<Button>(picker, ButtonPartName);
            var popup = Part<Popup>(picker, PopupPartName);
            var notifications = 0;
            picker.CalendarOpened += (_, _) => notifications++;
            picker.CalendarClosed += (_, _) => notifications++;
            button.RaiseEvent(new(ButtonBase.ClickEvent));
            var requested = picker.IsDropDownOpen;
            var presented = popup.IsOpen;
            button.RaiseEvent(new(ButtonBase.ClickEvent));
            return (Requested: requested, Presented: presented, Closed: !picker.IsDropDownOpen, Notifications: notifications);
        });
        await Assert.That(result.Requested).IsTrue();
        await Assert.That(result.Presented).IsFalse();
        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.Notifications).IsEqualTo(0);
    }

    /// <summary>Local, explicit-style and implicit-style template values win over the default theme.</summary>
    /// <param name="source">The value producer.</param>
    /// <param name="useNull">Whether the selected template intentionally disables presentation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LocalSource, false)]
    [Arguments(LocalSource, true)]
    [Arguments(StyleSource, false)]
    [Arguments(StyleSource, true)]
    [Arguments(ImplicitSource, false)]
    [Arguments(ImplicitSource, true)]
    public async Task ApplicationTemplatesRetainPrecedence(string source, bool useNull)
    {
        var result = Observe(() =>
        {
            var picker = new DatePicker();
            var template = useNull ? null : new ControlTemplate(typeof(DatePicker)) { VisualTree = new(typeof(Border)) };
            if (source == LocalSource)
            {
                picker.Template = template;
            }
            else
            {
                var style = new Style(typeof(DatePicker));
                style.Setters.Add(new Setter(Control.TemplateProperty, template));
                if (source == StyleSource)
                {
                    picker.Style = style;
                }
                else
                {
                    picker.Resources.Add(typeof(DatePicker), style);
                }
            }

            picker.BeginInit();
            picker.EndInit();
            _ = picker.ApplyTemplate();
            var retained = ReferenceEquals(picker.Template, template);
            var valueSource = DependencyPropertyHelper.GetValueSource(picker, Control.TemplateProperty).BaseValueSource;
            picker.ClearValue(Control.TemplateProperty);
            picker.ClearValue(FrameworkElement.StyleProperty);
            picker.Resources.Clear();
            picker.UpdateDefaultStyle();
            _ = picker.ApplyTemplate();
            return (Retained: retained, Source: valueSource, Restored: Part<Popup>(picker, PopupPartName).Child is Calendar);
        });
        await Assert.That(result.Retained).IsTrue();
        await Assert.That(result.Source).IsEqualTo(source == LocalSource ? BaseValueSource.Local : BaseValueSource.Style);
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>The shared default definition constructs independent parts and calendar state per picker.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultInstancesOwnIndependentParts()
    {
        var result = Observe(static () =>
        {
            var first = CreatePicker();
            var second = CreatePicker();
            return (Editor: !ReferenceEquals(Part<DatePickerTextBox>(first, EditorPartName), Part<DatePickerTextBox>(second, EditorPartName)),
                Popup: !ReferenceEquals(Part<Popup>(first, PopupPartName), Part<Popup>(second, PopupPartName)),
                Calendar: !ReferenceEquals(Part<Popup>(first, PopupPartName).Child, Part<Popup>(second, PopupPartName).Child));
        });
        await Assert.That(result.Editor).IsTrue();
        await Assert.That(result.Popup).IsTrue();
        await Assert.That(result.Calendar).IsTrue();
    }

    /// <summary>Normal measurement gives the default editor and button nonempty, separate layout slots.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultPartsHaveSeparateVisibleLayoutSlots()
    {
        var result = Observe(static () =>
        {
            var picker = CreatePicker();
            picker.SelectedDate = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
            picker.Measure(new(LayoutExtent, LayoutExtent));
            picker.Arrange(new(0, 0, LayoutExtent, picker.DesiredSize.Height));
            var editor = Part<DatePickerTextBox>(picker, EditorPartName);
            var button = Part<Button>(picker, ButtonPartName);
            var editorOrigin = editor.TranslatePoint(default, picker);
            var buttonOrigin = button.TranslatePoint(default, picker);
            return (Visible: editor.ActualWidth > 0 && editor.ActualHeight > 0 && button.ActualWidth > 0 && button.ActualHeight > 0,
                Separate: buttonOrigin.X >= editorOrigin.X + editor.ActualWidth,
                Desired: picker.DesiredSize.Width > ButtonWidth && picker.DesiredSize.Height > 0);
        });
        await Assert.That(result.Visible).IsTrue();
        await Assert.That(result.Separate).IsTrue();
        await Assert.That(result.Desired).IsTrue();
    }

    /// <summary>The canonical watermark gives an empty editor useful width without becoming editable date text.</summary>
    /// <param name="format">The picker date format.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(DatePickerFormat.Short)]
    [Arguments(DatePickerFormat.Long)]
    public async Task EmptyEditorWatermarkContributesLayoutWidth(DatePickerFormat format)
    {
        var result = Observe(() =>
        {
            var picker = CreatePicker();
            picker.SelectedDateFormat = format;
            var editor = Part<DatePickerTextBox>(picker, EditorPartName);
            _ = editor.ApplyTemplate();
            var watermark = (ContentControl)editor.Template!.FindName(WatermarkPartName, editor);
            picker.Measure(new(LayoutExtent, LayoutExtent));
            var emptyWidth = editor.DesiredSize.Width;
            var watermarkWidth = watermark.DesiredSize.Width;
            var emptyText = editor.Text.Length == 0 && picker.Text.Length == 0 && picker.SelectedDate is null;
            picker.SelectedDate = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
            picker.Measure(new(LayoutExtent, LayoutExtent));
            var selectedWidth = editor.DesiredSize.Width;
            picker.SelectedDate = null;
            return (Content: watermark.Content as string, HitTest: watermark.IsHitTestVisible, Empty: emptyText,
                Width: emptyWidth > 0 && emptyWidth >= watermarkWidth && watermarkWidth > 0,
                RetainedWidth: selectedWidth >= watermarkWidth, Cleared: editor.Text.Length == 0 && picker.Text.Length == 0);
        });
        await Assert.That(result.Content).IsEqualTo("Select a date");
        await Assert.That(result.HitTest).IsFalse();
        await Assert.That(result.Empty).IsTrue();
        await Assert.That(result.Width).IsTrue();
        await Assert.That(result.RetainedWidth).IsTrue();
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>A standalone date editor exposes its own deferred watermark template without assigning editable text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StandaloneDateEditorProvidesDefaultWatermark()
    {
        var result = Observe(static () =>
        {
            var editor = new DatePickerTextBox();
            var deferred = editor.Template is null && !editor.ApplyTemplate();
            editor.BeginInit();
            editor.EndInit();
            _ = editor.ApplyTemplate();
            var watermark = (ContentControl)editor.Template!.FindName(WatermarkPartName, editor);
            editor.Measure(new(LayoutExtent, LayoutExtent));
            return (Deferred: deferred, Content: watermark.Content as string, HitTest: watermark.IsHitTestVisible,
                Empty: editor.Text.Length == 0, Width: editor.DesiredSize.Width > 0 && watermark.DesiredSize.Width > 0);
        });
        await Assert.That(result.Deferred).IsTrue();
        await Assert.That(result.Content).IsEqualTo("<Enter text here>");
        await Assert.That(result.HitTest).IsFalse();
        await Assert.That(result.Empty).IsTrue();
        await Assert.That(result.Width).IsTrue();
    }

    /// <summary>The owned calendar receives live presentation bindings before and after applying a template.</summary>
    /// <param name="beforeTemplate">Whether to assign picker values before constructing its default parts.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CalendarPresentationPropertiesStayBound(bool beforeTemplate)
    {
        var result = Observe(() =>
        {
            var picker = new DatePicker();
            var style = new Style(typeof(Calendar));
            style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Yellow));
            if (beforeTemplate)
            {
                SetCalendarPresentation(picker, style);
            }

            picker.BeginInit();
            picker.EndInit();
            _ = picker.ApplyTemplate();
            if (!beforeTemplate)
            {
                SetCalendarPresentation(picker, style);
            }

            var calendar = (Calendar)Part<Popup>(picker, PopupPartName).Child!;
            var forwarded = ReferenceEquals(calendar.Style, style) && ReferenceEquals(calendar.Foreground, Brushes.Red)
                && calendar.FirstDayOfWeek == DayOfWeek.Wednesday && !calendar.IsTodayHighlighted
                && calendar.FlowDirection == FlowDirection.RightToLeft;
            var bound = (BindingOperations.IsDataBound(calendar, FrameworkElement.StyleProperty),
                BindingOperations.IsDataBound(calendar, Control.ForegroundProperty),
                BindingOperations.IsDataBound(calendar, Calendar.FirstDayOfWeekProperty),
                BindingOperations.IsDataBound(calendar, Calendar.IsTodayHighlightedProperty),
                BindingOperations.IsDataBound(calendar, FrameworkElement.FlowDirectionProperty));
            picker.CalendarStyle = null;
            picker.Foreground = Brushes.Blue;
            picker.FirstDayOfWeek = DayOfWeek.Thursday;
            picker.IsTodayHighlighted = true;
            picker.FlowDirection = FlowDirection.LeftToRight;
            var changed = calendar.Style is null && ReferenceEquals(calendar.Foreground, Brushes.Blue)
                && calendar.FirstDayOfWeek == DayOfWeek.Thursday && calendar.IsTodayHighlighted;
            calendar.FirstDayOfWeek = DayOfWeek.Saturday;
            picker.FirstDayOfWeek = DayOfWeek.Monday;
            return (Forwarded: forwarded, Bound: bound, Changed: changed, Direction: calendar.FlowDirection,
                CalendarLocalWins: calendar.FirstDayOfWeek == DayOfWeek.Saturday);
        });
        await Assert.That(result.Forwarded).IsTrue();
        await Assert.That(result.Bound).IsEqualTo((true, true, true, true, !beforeTemplate));
        await Assert.That(result.Changed).IsTrue();
        await Assert.That(result.Direction).IsEqualTo(beforeTemplate ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
        await Assert.That(result.CalendarLocalWins).IsTrue();
    }

    /// <summary>Tree attachment materializes the current direction binding only when its parent supplies a direction value.</summary>
    /// <param name="direction">The direction provided by the binding source.</param>
    /// <param name="parentState">The parent direction value producer.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(FlowDirection.LeftToRight, UnsetParentState)]
    [Arguments(FlowDirection.RightToLeft, UnsetParentState)]
    [Arguments(FlowDirection.LeftToRight, DefaultDirectionParentState)]
    [Arguments(FlowDirection.RightToLeft, DefaultDirectionParentState)]
    [Arguments(FlowDirection.LeftToRight, RightDirectionParentState)]
    [Arguments(FlowDirection.RightToLeft, RightDirectionParentState)]
    [Arguments(FlowDirection.LeftToRight, InheritedParentState)]
    [Arguments(FlowDirection.RightToLeft, InheritedParentState)]
    [Arguments(FlowDirection.LeftToRight, StyleSource)]
    [Arguments(FlowDirection.RightToLeft, StyleSource)]
    public async Task FlowDirectionBindingAttachmentMatchesNative(FlowDirection direction, string parentState)
    {
        var result = Observe(() =>
        {
            var source = new Border { FlowDirection = direction };
            var child = new Border();
            _ = BindingOperations.SetBinding(child, FrameworkElement.FlowDirectionProperty, new Binding
            {
                Source = source,
                Path = new(FrameworkElement.FlowDirectionProperty),
            });
            var parent = new Grid();
            if (parentState is DefaultDirectionParentState or RightDirectionParentState)
            {
                parent.FlowDirection = parentState == DefaultDirectionParentState ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            }
            else if (parentState == InheritedParentState)
            {
                _ = new Border { FlowDirection = FlowDirection.RightToLeft, Child = parent };
            }
            else if (parentState == StyleSource)
            {
                var style = new Style(typeof(Grid));
                style.Setters.Add(new Setter(FrameworkElement.FlowDirectionProperty, FlowDirection.RightToLeft));
                parent.Style = style;
            }

            _ = parent.Children.Add(child);
            var bound = BindingOperations.IsDataBound(child, FrameworkElement.FlowDirectionProperty);
            var materialized = child.ReadLocalValue(FrameworkElement.FlowDirectionProperty) is FlowDirection value && value == direction;
            source.FlowDirection = direction == FlowDirection.LeftToRight ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            return (Bound: bound, Materialized: materialized, Direction: child.FlowDirection);
        });
        var retainsBinding = parentState == UnsetParentState;
        await Assert.That(result.Bound).IsEqualTo(retainsBinding);
        await Assert.That(result.Materialized).IsEqualTo(!retainsBinding);
        var expectedDirection = direction;
        if (retainsBinding)
        {
            expectedDirection = direction == FlowDirection.LeftToRight ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        }

        await Assert.That(result.Direction).IsEqualTo(expectedDirection);
    }

    /// <summary>Later parent updates preserve bindings, while removal uses the previous parent's direction source.</summary>
    /// <param name="explicitParent">Whether the parent initially stores a direction value.</param>
    /// <param name="changeParent">Whether an ordinary parent update supplies a direction after attachment.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FlowDirectionBindingRemovalMatchesNative(bool explicitParent, bool changeParent)
    {
        var result = Observe(() =>
        {
            var source = new Border { FlowDirection = FlowDirection.RightToLeft };
            var child = new Border();
            _ = BindingOperations.SetBinding(child, FrameworkElement.FlowDirectionProperty, new Binding
            {
                Source = source,
                Path = new(FrameworkElement.FlowDirectionProperty),
            });
            var parent = new Grid();
            if (explicitParent)
            {
                parent.FlowDirection = FlowDirection.LeftToRight;
            }

            _ = parent.Children.Add(child);
            var attached = BindingOperations.IsDataBound(child, FrameworkElement.FlowDirectionProperty);
            if (changeParent)
            {
                parent.FlowDirection = FlowDirection.RightToLeft;
            }

            var updated = BindingOperations.IsDataBound(child, FrameworkElement.FlowDirectionProperty);
            parent.Children.Remove(child);
            var detached = BindingOperations.IsDataBound(child, FrameworkElement.FlowDirectionProperty);
            source.FlowDirection = FlowDirection.LeftToRight;
            return (Attached: attached, Updated: updated, Detached: detached, Direction: child.FlowDirection);
        });
        await Assert.That(result.Attached).IsEqualTo(!explicitParent);
        await Assert.That(result.Updated).IsEqualTo(!explicitParent);
        await Assert.That(result.Detached).IsEqualTo(!explicitParent && !changeParent);
        await Assert.That(result.Direction).IsEqualTo(explicitParent || changeParent ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
    }

    /// <summary>Direction's force-coercion during attachment does not retire an ordinary inherited foreground binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DirectionAttachmentPreservesOtherInheritedBindings()
    {
        var result = Observe(static () =>
        {
            var source = new TextBlock { FlowDirection = FlowDirection.RightToLeft, Foreground = Brushes.Red };
            var child = new TextBlock();
            _ = BindingOperations.SetBinding(child, FrameworkElement.FlowDirectionProperty, new Binding
            {
                Source = source,
                Path = new(FrameworkElement.FlowDirectionProperty),
            });
            _ = BindingOperations.SetBinding(child, TextBlock.ForegroundProperty, new Binding
            {
                Source = source,
                Path = new(TextBlock.ForegroundProperty),
            });
            var parent = new Grid { FlowDirection = FlowDirection.LeftToRight };
            _ = parent.Children.Add(child);
            source.Foreground = Brushes.Blue;
            return (DirectionBound: BindingOperations.IsDataBound(child, FrameworkElement.FlowDirectionProperty),
                ForegroundBound: BindingOperations.IsDataBound(child, TextBlock.ForegroundProperty),
                Foreground: ReferenceEquals(child.Foreground, Brushes.Blue));
        });
        await Assert.That(result.DirectionBound).IsFalse();
        await Assert.That(result.ForegroundBound).IsTrue();
        await Assert.That(result.Foreground).IsTrue();
    }

    /// <summary>Programmatic selection and click events keep the request open; an allowed mouse release closes it.</summary>
    /// <param name="blackout">Whether the generated target day is unavailable.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OnlyAllowedDayMouseReleaseClosesCalendar(bool blackout)
    {
        var result = Observe(() =>
        {
            var picker = CreatePicker();
            var selected = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
            var calendar = PrepareCalendar(picker, selected);
            if (blackout)
            {
                picker.BlackoutDates.Add(new(selected));
            }

            var day = FindDay(calendar, selected);
            picker.IsDropDownOpen = true;
            calendar.SelectedDate = selected.AddDays(1);
            var programmaticOpen = picker.IsDropDownOpen;
            day.RaiseEvent(new(ButtonBase.ClickEvent));
            var clickOpen = picker.IsDropDownOpen;
            var release = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            {
                RoutedEvent = UIElement.MouseLeftButtonUpEvent,
            };
            day.RaiseEvent(release);
            return (Programmatic: programmaticOpen, Click: clickOpen, MouseRelease: picker.IsDropDownOpen);
        });
        await Assert.That(result.Programmatic).IsTrue();
        await Assert.That(result.Click).IsTrue();
        await Assert.That(result.MouseRelease).IsEqualTo(blackout);
    }

    /// <summary>Repeated pointer selections keep the calendar, editor and two-way source synchronized across reopen requests.</summary>
    /// <param name="bindSelection">Whether the selected date is supplied through a two-way dependency-property binding.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedDayPointerSelectionKeepsSourceAndPickerSynchronized(bool bindSelection)
    {
        var result = Observe(() =>
        {
            var first = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
            var initial = first.AddDays(-SecondSelectionOffset);
            var source = new FrameworkElement { Tag = initial };
            var picker = CreatePicker();
            if (bindSelection)
            {
                _ = BindingOperations.SetBinding(picker, DatePicker.SelectedDateProperty, new Binding
                {
                    Source = source,
                    Path = new(FrameworkElement.TagProperty),
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                });
            }
            else
            {
                picker.SelectedDate = initial;
            }

            var calendar = PrepareCalendar(picker, first);
            var observed = new List<(DateTime? Calendar, DateTime? Picker, DateTime? Source, bool Open)>();
            var expected = new List<(DateTime? Calendar, DateTime? Picker, DateTime? Source, bool Open)>();
            foreach (var offset in new[] { 0, SecondSelectionOffset, 1 })
            {
                var selected = first.AddDays(offset);
                picker.IsDropDownOpen = true;
                RaiseDayPointer(FindDay(calendar, selected));
                observed.Add((calendar.SelectedDate, picker.SelectedDate, source.Tag is DateTime date ? date : null, picker.IsDropDownOpen));
                expected.Add((selected, selected, bindSelection ? selected : initial, false));
            }

            return (Observed: observed, Expected: expected);
        });
        await Assert.That(result.Observed).IsEquivalentTo(result.Expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Repeated presented popup gestures keep bound or peer-coordinated values and editor text synchronized across real host lifetimes.</summary>
    /// <param name="coordinatePeers">Whether calendar and list handlers synchronously coordinate selection like the planner.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReopenedPresentedPopupKeepsBoundSelectionSynchronized(bool coordinatePeers)
    {
#if NATIVE_WPF
        var result = Observe(() => ObservePresentedPointerSelections(coordinatePeers));
#else
        var result = await PopupTests.OnUiThread(_ => ObservePresentedPointerSelections(coordinatePeers));
#endif
        await Assert.That(result.Observed).IsEquivalentTo(result.Expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Generated day and period buttons accept or cancel keyboard editing according to display mode.</summary>
    /// <param name="key">The preview key.</param>
    /// <param name="mode">The calendar display mode.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(Key.Enter, CalendarMode.Month)]
    [Arguments(Key.Space, CalendarMode.Month)]
    [Arguments(Key.Escape, CalendarMode.Month)]
    [Arguments(Key.Enter, CalendarMode.Year)]
    [Arguments(Key.Space, CalendarMode.Decade)]
    [Arguments(Key.Escape, CalendarMode.Year)]
    [Arguments(Key.Right, CalendarMode.Month)]
    public async Task CalendarKeyboardAcceptsOrCancelsSelection(Key key, CalendarMode mode)
    {
        var result = Observe(() =>
        {
            var picker = CreatePicker();
            var selected = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
            var calendar = PrepareCalendar(picker, selected);
            picker.SelectedDate = selected;
            picker.IsDropDownOpen = true;
            calendar.SelectedDate = selected.AddDays(1);
            calendar.DisplayMode = mode;
            var item = (CalendarItem)calendar.Template!.FindName(CalendarItemPartName, calendar);
            var grid = (Grid)item.Template!.FindName(mode == CalendarMode.Month ? MonthViewPartName : "PART_YearView", item);
            Button button = mode == CalendarMode.Month ? FindDay(calendar, selected) : FindEnabledPeriodButton(grid);
            var args = new KeyEventArgs(Keyboard.PrimaryDevice, new ObservationSource(), Environment.TickCount, key)
            {
                RoutedEvent = UIElement.PreviewKeyDownEvent,
            };
            button.RaiseEvent(args);
            return (Open: picker.IsDropDownOpen, Selection: picker.SelectedDate, Expected: key == Key.Escape ? selected : selected.AddDays(1));
        });
        var closes = key == Key.Escape || (mode == CalendarMode.Month && key is Key.Enter or Key.Space);
        await Assert.That(result.Open).IsEqualTo(!closes);
        await Assert.That(result.Selection).IsEqualTo(result.Expected);
    }

    /// <summary>Observes both runtimes on a fresh control owner thread.</summary>
    /// <typeparam name="T">The captured result.</typeparam>
    /// <param name="action">The scenario to execute.</param>
    /// <returns>The scenario result.</returns>
    internal static T Observe<T>(Func<T> action)
    {
        T? result = default;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("DatePicker observation did not finish.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Assigns a representative picker presentation configuration.</summary>
    /// <param name="picker">The picker.</param>
    /// <param name="style">The calendar style.</param>
    private static void SetCalendarPresentation(DatePicker picker, Style style)
    {
        picker.CalendarStyle = style;
        picker.Foreground = Brushes.Red;
        picker.FirstDayOfWeek = DayOfWeek.Wednesday;
        picker.IsTodayHighlighted = false;
        picker.FlowDirection = FlowDirection.RightToLeft;
    }

    /// <summary>Initializes the owned calendar's ordinary default presentation without opening a native surface.</summary>
    /// <param name="picker">The picker.</param>
    /// <param name="displayed">The month to present.</param>
    /// <returns>The owned calendar.</returns>
    private static Calendar PrepareCalendar(DatePicker picker, DateTime displayed)
    {
        var calendar = (Calendar)Part<Popup>(picker, PopupPartName).Child!;
        calendar.BeginInit();
        calendar.EndInit();
        calendar.DisplayDate = displayed;
        _ = calendar.ApplyTemplate();
        calendar.Measure(new(LayoutExtent, LayoutExtent));
        calendar.Arrange(new(0, 0, LayoutExtent, LayoutExtent));
        return calendar;
    }

    /// <summary>Finds an actual generated day button by its date data context.</summary>
    /// <param name="calendar">The presented calendar.</param>
    /// <param name="date">The represented day.</param>
    /// <returns>The generated button.</returns>
    private static CalendarDayButton FindDay(Calendar calendar, DateTime date)
    {
        var item = (CalendarItem)calendar.Template!.FindName(CalendarItemPartName, calendar);
        var grid = (Grid)item.Template!.FindName(MonthViewPartName, item);
        foreach (var child in grid.Children)
        {
            if (child is CalendarDayButton { DataContext: DateTime day } button && day == date)
            {
                return button;
            }
        }

        throw new InvalidOperationException("No generated calendar day matches the requested date.");
    }

    /// <summary>Finds a generated enabled period button without allocating an enumeration pipeline.</summary>
    /// <param name="grid">The year or decade grid.</param>
    /// <returns>The enabled period button.</returns>
    private static CalendarButton FindEnabledPeriodButton(Grid grid)
    {
        foreach (var child in grid.Children)
        {
            if (child is CalendarButton { IsEnabled: true } button)
            {
                return button;
            }
        }

        throw new InvalidOperationException("No generated calendar period is enabled.");
    }

    /// <summary>Raises both routed phases of a physical left-button press and release, preserving handled state.</summary>
    /// <param name="button">The generated day receiving the pointer gesture.</param>
    private static void RaiseDayPointer(CalendarDayButton button)
    {
#if !NATIVE_WPF
        var position = new Point(button.ActualWidth * PointerCenterRatio, button.ActualHeight * PointerCenterRatio);
        button.DispatchPointerPressed(position);
        button.DispatchPointerReleased(position);
#else
        var press = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
        };
        button.RaiseEvent(press);
        press.RoutedEvent = UIElement.MouseLeftButtonDownEvent;
        button.RaiseEvent(press);
        var release = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent,
        };
        button.RaiseEvent(release);
        release.RoutedEvent = UIElement.MouseLeftButtonUpEvent;
        button.RaiseEvent(release);
#endif
    }

    /// <summary>Observes repeated pointer selections on actual native or deterministic portable popup surfaces.</summary>
    /// <param name="coordinatePeers">Whether synchronous peer control handlers coordinate selection.</param>
    /// <returns>The observed and expected selection receipts.</returns>
    private static (List<PointerObservation> Observed, List<PointerObservation> Expected) ObservePresentedPointerSelections(bool coordinatePeers)
    {
        var first = DateTime.Parse(SelectionDateText, CultureInfo.InvariantCulture);
        var source = new FrameworkElement { Tag = first.AddDays(-SecondSelectionOffset) };
        var picker = CreatePicker();
        (StackPanel Panel, ListBox Days)? peers = coordinatePeers ? CreatePeerDateControls(picker, first) : null;
        if (!coordinatePeers)
        {
            _ = BindingOperations.SetBinding(picker, DatePicker.SelectedDateProperty, new Binding
            {
                Source = source,
                Path = new(FrameworkElement.TagProperty),
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
        }

        picker.DisplayDate = first;
        var owner = new Window { Content = peers?.Panel ?? (UIElement)picker, Width = LayoutExtent, Height = LayoutExtent };
#if NATIVE_WPF
        owner.Left = OffscreenPosition;
        owner.ShowInTaskbar = false;
#endif
        var observed = new List<PointerObservation>();
        var expected = new List<PointerObservation>();
        try
        {
            owner.Show();
            PumpPresentation(owner);
            var calendar = (Calendar)Part<Popup>(picker, PopupPartName).Child!;
            foreach (var offset in new[] { 0, SecondSelectionOffset, 1 })
            {
                var selected = first.AddDays(offset);
                picker.IsDropDownOpen = true;
                PumpPresentation(owner);
                RaiseDayPointer(FindDay(calendar, selected));
                PumpPresentation(owner);
                var selectedSource = peers?.Days.SelectedItem is ListBoxItem item ? item.Tag : source.Tag;
                var sourceDate = selectedSource is DateTime date ? date : (DateTime?)null;
                observed.Add(new(calendar.SelectedDate, picker.SelectedDate, sourceDate, Part<DatePickerTextBox>(picker, EditorPartName).Text, picker.IsDropDownOpen));
                expected.Add(new(selected, selected, selected, selected.ToString("d", CultureInfo.CurrentCulture), false));
            }
        }
        finally
        {
            picker.IsDropDownOpen = false;
            owner.Close();
            PumpPresentation(owner);
        }

        return (observed, expected);
    }

    /// <summary>Builds the planner's synchronous calendar, picker and list coordination pattern.</summary>
    /// <param name="picker">The picker receiving pointer selection.</param>
    /// <param name="first">The first pointer selection date.</param>
    /// <returns>The panel and selected-day list.</returns>
    private static (StackPanel Panel, ListBox Days) CreatePeerDateControls(DatePicker picker, DateTime first)
    {
        var calendar = new Calendar { DisplayDate = first };
        var days = new ListBox();
        var monthStart = first.AddDays(1 - first.Day);
        for (var index = 0; index < DateTime.DaysInMonth(first.Year, first.Month); index++)
        {
            var date = monthStart.AddDays(index);
            _ = days.Items.Add(new ListBoxItem { Tag = date, Content = date.Day.ToString(CultureInfo.InvariantCulture) });
        }

        var syncing = false;
        days.SelectionChanged += (_, _) =>
        {
            if (syncing || days.SelectedItem is not ListBoxItem { Tag: DateTime date })
            {
                return;
            }

            syncing = true;
            try
            {
                calendar.SelectedDate = date;
                picker.SelectedDate = date;
            }
            finally
            {
                syncing = false;
            }
        };
        calendar.SelectedDatesChanged += (_, _) => SelectDay(calendar.SelectedDate);
        picker.SelectedDateChanged += (_, _) => SelectDay(picker.SelectedDate);
        var panel = new StackPanel();
        _ = panel.Children.Add(calendar);
        _ = panel.Children.Add(picker);
        _ = panel.Children.Add(days);
        days.SelectedIndex = first.Day - SecondSelectionOffset - 1;
        return (panel, days);

        void SelectDay(DateTime? value)
        {
            if (syncing || value is not DateTime date)
            {
                return;
            }

            days.SelectedIndex = date.Day - 1;
        }
    }

    /// <summary>Completes queued binding, focus and presentation lifetime work.</summary>
    /// <param name="owner">The observation window.</param>
    private static void PumpPresentation(Window owner)
    {
#if NATIVE_WPF
        owner.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(static () => { }));
#else
        owner.Dispatcher.Pump();
#endif
    }

    /// <summary>Creates a picker after crossing the WPF theme initialization boundary.</summary>
    /// <returns>The initialized picker with its default parts applied.</returns>
    private static DatePicker CreatePicker()
    {
        var picker = new DatePicker();
        picker.BeginInit();
        picker.EndInit();
        _ = picker.ApplyTemplate();
        return picker;
    }

    /// <summary>Finds a required named default template part.</summary>
    /// <typeparam name="T">The canonical part type.</typeparam>
    /// <param name="picker">The templated owner.</param>
    /// <param name="name">The part name.</param>
    /// <returns>The named part.</returns>
    private static T Part<T>(DatePicker picker, string name)
        where T : class => picker.Template!.FindName(name, picker) as T ?? throw new InvalidOperationException($"Missing DatePicker part '{name}'.");

    /// <summary>Captures the state exposed by one completed pointer gesture.</summary>
    /// <param name="Calendar">The calendar selection.</param>
    /// <param name="Picker">The picker selection.</param>
    /// <param name="Source">The bound source selection.</param>
    /// <param name="Text">The visible editor text.</param>
    /// <param name="Open">Whether the dropdown request remains open.</param>
    private readonly record struct PointerObservation(DateTime? Calendar, DateTime? Picker, DateTime? Source, string Text, bool Open);

    /// <summary>Supplies a nonnull source for public keyboard event arguments without creating a desktop window.</summary>
    private sealed class ObservationSource : PresentationSource
    {
        /// <inheritdoc/>
        public override Visual? RootVisual { get; set; }

        /// <inheritdoc/>
        public override bool IsDisposed => false;

        /// <inheritdoc/>
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }
}
