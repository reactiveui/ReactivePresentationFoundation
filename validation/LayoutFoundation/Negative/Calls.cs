using System.Windows;
namespace LayoutAdmissionNegative;
public class PublicMeasureOverride : UIElement
{
 public override void Measure(Size availableSize) => base.Measure(availableSize);
}
public class PublicArrangeOverride : UIElement
{
 public override void Arrange(Rect finalRect) => base.Arrange(finalRect);
}
