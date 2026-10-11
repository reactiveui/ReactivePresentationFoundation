namespace RPF.Wpf.Skia;

public static class VisualHitTester
{
    public static Visual? HitTest(Visual root, Point point)
    {
        ArgumentNullException.ThrowIfNull(root);
        var local = new Point(point.X - root.Bounds.X, point.Y - root.Bounds.Y);
        if (local.X < 0 || local.Y < 0 || local.X >= root.Bounds.Width || local.Y >= root.Bounds.Height)
        {
            return null;
        }

        for (var index = root.VisualChildren.Count - 1; index >= 0; index--)
        {
            var child = HitTest(root.VisualChildren[index], local);
            if (child is not null)
            {
                return child;
            }
        }

        return root;
    }
}
