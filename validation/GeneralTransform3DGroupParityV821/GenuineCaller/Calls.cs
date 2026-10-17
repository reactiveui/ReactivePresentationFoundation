using System.Windows;
using System.Windows.Media.Media3D;
using System.Text.Json;

public static class GeneralTransform3DGroupReferenceCalls
{
    public static string Availability()
    {
        var rows = new List<object>();
        Capture(rows, "constructor", () => new GeneralTransform3DGroup().Children.Count);
        return JsonSerializer.Serialize(rows);
    }

    public static string Run()
    {
        var rows = new List<object>();
        Capture(rows, "empty", () => {
            var group = new GeneralTransform3DGroup();
            var succeeded = group.TryTransform(new Point3D(1,2,3), out var point);
            return new { succeeded, point = point.ToString(), inverseNull = group.Inverse is null, bounds = group.TransformBounds(new Rect3D(1,2,3,4,5,6)).ToString() };
        });
        Capture(rows, "ordered", () => {
            var group = new GeneralTransform3DGroup();
            group.Children.Add(new TranslateTransform3D(2,3,4));
            group.Children.Add(new ScaleTransform3D(2,3,4));
            var point = group.Transform(new Point3D(1,2,3));
            return new { point = point.ToString(), inverse = group.Inverse.Transform(point).ToString(), cloneCount = group.Clone().Children.Count, currentCount = group.CloneCurrentValue().Children.Count };
        });
        Capture(rows, "null", () => {
            var group = new GeneralTransform3DGroup { Children = null! };
            return new { success = group.TryTransform(new Point3D(), out _), inverseNull = group.Inverse is null };
        });
        Capture(rows, "default-promotion", () => {
            var group = new GeneralTransform3DGroup();
            var before = ReferenceEquals(group.ReadLocalValue(GeneralTransform3DGroup.ChildrenProperty), DependencyProperty.UnsetValue);
            group.Children.Add(new TranslateTransform3D());
            return new { before, after = ReferenceEquals(group.ReadLocalValue(GeneralTransform3DGroup.ChildrenProperty), group.Children) };
        });
        return JsonSerializer.Serialize(rows);
    }

    private static void Capture(List<object> rows, string name, Func<object> action)
    {
        try { rows.Add(new { name, value = action(), error = (string?)null }); }
        catch (Exception e) { rows.Add(new { name, value = (object?)null, error = e.GetType().FullName, message = e.Message }); }
    }
}
