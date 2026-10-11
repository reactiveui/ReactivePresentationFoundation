// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks deferred DatePicker popup presentation using deterministic window hosts.</summary>
[NotInParallel]
public sealed class DatePickerPopupHostingTests
{
    /// <summary>The text service restored after each isolated hosting scenario.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies text layout for the calendar's default presentation without a native font backend.</summary>
    [Before(Test)]
    public void InstallTextMeasurer()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the process text service after the hosting scenario.</summary>
    [After(Test)]
    public void RestoreTextMeasurer() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Checks loaded presentation follows the pending request and the current template.</summary>
    /// <param name="close">Whether to close the picker before it is loaded.</param>
    /// <param name="replace">Whether to replace the template before loading.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task LoadedReevaluatesPendingPopup(bool close, bool replace)
    {
        var result = await PopupTests.OnUiThread(factory =>
        {
            var picker = new DatePicker { Template = DatePickerTemplatePartsTests.CreateTemplate() };
            _ = picker.ApplyTemplate();
            var previous = (Popup)picker.Template.FindName(DatePickerTemplatePartsTests.PopupPartName, picker)!;
            var opened = 0;
            picker.CalendarOpened += (_, _) => opened++;
            picker.IsDropDownOpen = true;
            if (close)
            {
                picker.IsDropDownOpen = false;
            }

            if (replace)
            {
                picker.Template = DatePickerTemplatePartsTests.CreateTemplate();
                _ = picker.ApplyTemplate();
            }

            var popup = (Popup)picker.Template.FindName(DatePickerTemplatePartsTests.PopupPartName, picker)!;
            var loaded = false;
            var openedAfterLoaded = false;
            popup.Loaded += (_, _) => loaded = true;
            picker.CalendarOpened += (_, _) => openedAfterLoaded = loaded;
            var window = new Window { Content = picker };
            try
            {
                window.Show();
                window.Dispatcher.Pump();
                return (Presented: popup.IsOpen, Requested: picker.IsDropDownOpen, Retired: replace && previous.IsOpen, Opened: opened, openedAfterLoaded);
            }
            finally
            {
                window.Close();
                window.Dispatcher.Pump();
            }
        });
        await Assert.That(result.Presented).IsTrue();
        await Assert.That(result.Requested).IsTrue();
        await Assert.That(result.Retired).IsFalse();
        await Assert.That(result.Opened).IsEqualTo(1);
        await Assert.That(result.openedAfterLoaded).IsTrue();
    }
}
