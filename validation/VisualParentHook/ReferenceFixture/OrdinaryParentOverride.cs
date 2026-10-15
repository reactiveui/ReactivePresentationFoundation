#nullable enable
namespace VisualParentCompatibility;

public sealed class OrdinaryParentOverride : global::System.Windows.Controls.Decorator
{
    public global::System.Windows.DependencyObject? LastOldParent { get; private set; }

    protected override void OnVisualParentChanged(global::System.Windows.DependencyObject oldParent)
    {
        LastOldParent = oldParent;
        base.OnVisualParentChanged(oldParent);
    }
}
