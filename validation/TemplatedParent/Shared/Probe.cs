using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace TemplatedParentAdmission;

public static class Probe
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Run()
    {
        var element = new FrameworkElement();
        var control = new Control();
        DependencyObject? first = element.TemplatedParent;
        DependencyObject? second = control.TemplatedParent;
        return first is null && second is null && element.CheckAccess() && control.CheckAccess() ? 31 : 0;
    }
}
