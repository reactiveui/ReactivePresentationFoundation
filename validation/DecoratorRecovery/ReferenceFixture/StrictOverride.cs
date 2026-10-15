#nullable enable
namespace DecoratorContentFixture;
public sealed class StrictCard : global::System.Windows.Controls.Decorator
{
    public override global::System.Windows.UIElement Child
    {
        get => base.Child!;
        set => base.Child = value;
    }
}