using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using RPF.Presentation.Tests;
using TUnit.Core.Executors;

namespace DatePickerTemplatePartsOracle;

/// <summary>Checks pending popup requests against a genuine WPF presentation source.</summary>
[STAThreadExecutor]
public sealed class DatePickerLoadedTests
{
    /// <summary>Checks loading presents only the current popup and matches WPF's retained-close request.</summary>
    /// <param name="close">Whether to close the picker before it is loaded.</param>
    /// <param name="replace">Whether to replace the template before loading.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task LoadedReevaluatesPendingPopup(bool close, bool replace)
    {
        var picker = new DatePicker { Template = DatePickerTemplatePartsTests.CreateTemplate() };
        picker.ApplyTemplate();
        var previous = (Popup)picker.Template.FindName("PART_Popup", picker);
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
            picker.ApplyTemplate();
        }

        var popup = (Popup)picker.Template.FindName("PART_Popup", picker);
        var loaded = false;
        var openedAfterLoaded = false;
        popup.Loaded += (_, _) => loaded = true;
        picker.CalendarOpened += (_, _) => openedAfterLoaded = loaded;
        var window = new Window { Content = picker, Width = 100, Height = 100, Left = -32000, ShowInTaskbar = false };
        bool presented;
        bool requested;
        bool retired;
        try
        {
            window.Show();
            window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
            presented = popup.IsOpen;
            requested = picker.IsDropDownOpen;
            retired = replace && previous.IsOpen;
        }
        finally
        {
            window.Close();
            window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        }

        await Assert.That(presented).IsTrue();
        await Assert.That(requested).IsTrue();
        await Assert.That(retired).IsFalse();
        await Assert.That(opened).IsEqualTo(1);
        await Assert.That(openedAfterLoaded).IsTrue();
    }
}
