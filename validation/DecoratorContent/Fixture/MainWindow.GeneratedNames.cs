using System.Windows.Controls;
using System.Windows.Media;

namespace DecoratorContent;

public partial class MainWindow
{
    public bool NamesPreparedBeforeMeasure { get; }

    public bool VerifyGeneratedNamesBeforeMeasure()
    {
        var owner = FindName("TemplateView") as CustomView;
        var frame = FindName("TemplateViewFrame") as Border;
        var text = FindName("TemplateViewContext") as TextBlock;
        if (!ReferenceEquals(FindName("ContentWindow"), this) || owner is null || frame is null || text is null ||
            !ReferenceEquals(owner.Content, frame) || !ReferenceEquals(frame.Child, text) || VisualTreeHelper.GetParent(frame) is not null)
        {
            return false;
        }

        var rootName = Name;
        var frameName = frame.Name;
        var textName = text.Name;
        try
        {
            Name = "RenamedContentWindow";
            frame.Name = "RenamedTemplateFrame";
            text.Name = "RenamedTemplateContext";
            return ReferenceEquals(FindName("ContentWindow"), this) &&
                ReferenceEquals(FindName("TemplateViewFrame"), frame) && ReferenceEquals(FindName("TemplateViewContext"), text);
        }
        finally
        {
            Name = rootName;
            frame.Name = frameName;
            text.Name = textName;
        }
    }
}
