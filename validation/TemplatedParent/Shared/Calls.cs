using System.Windows;
using System.Windows.Controls;
namespace TemplatedParentFixture;
public static class Calls
{
    public static DependencyObject Read(FrameworkElement element) => element.TemplatedParent;
    public static DependencyObject ReadControl(Control element) => element.TemplatedParent;
}
