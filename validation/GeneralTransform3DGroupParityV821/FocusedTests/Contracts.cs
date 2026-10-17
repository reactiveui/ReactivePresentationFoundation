using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;
using System.Windows.Media.Media3D;

public class Contracts
{
    private static void Check(bool condition, string message = "Contract mismatch") { if (!condition) throw new InvalidOperationException(message); }
    private static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException(typeof(T).Name + " expected"); }
    private static readonly Point3D Point = new(1, 2, 3);
    private static readonly Rect3D Bounds = new(1, 2, 3, 4, 5, 6);
    private static readonly DependencyProperty Other = DependencyProperty.RegisterAttached("GroupProbeV821", typeof(int), typeof(Contracts), new PropertyMetadata(7));

    [Test]
    public void EmptyNullAndMetadata()
    {
        var group = new GeneralTransform3DGroup();
        Check(group.Children.Count == 0 && !group.Children.IsFrozen);
        Check(!ReferenceEquals(group.Children, new GeneralTransform3DGroup().Children));
        Check(ReferenceEquals(group.ReadLocalValue(GeneralTransform3DGroup.ChildrenProperty), DependencyProperty.UnsetValue));
        Check(((GeneralTransform3DCollection)GeneralTransform3DGroup.ChildrenProperty.GetMetadata(typeof(GeneralTransform3DGroup)).DefaultValue!).IsFrozen);
        Check((int)group.GetValue(Other)! == 7);
        group.SetValue(Other, 8);
        foreach (var children in new GeneralTransform3DCollection?[] { group.Children, null })
        {
            group.Children = children!;
            Check(!group.TryTransform(Point, out var result) && result == Point);
            Throws<InvalidOperationException>(() => group.Transform(Point));
            Check(group.Inverse is null && group.TransformBounds(Bounds) == Bounds);
        }
        group.ClearValue(GeneralTransform3DGroup.ChildrenProperty);
        Check(group.Children.Count == 0);
    }

    [Test]
    public void OrderedCompositionFailureAndInverse()
    {
        var group = new GeneralTransform3DGroup();
        var translate = new TranslateTransform3D(2, 3, 4);
        var scale = new ScaleTransform3D(2, 3, 4);
        group.Children.Add(translate);
        group.Children.Add(scale);
        Check(group.TryTransform(Point, out var result) && result == new Point3D(6,15,28));
        Check(group.TransformBounds(Bounds) == scale.TransformBounds(translate.TransformBounds(Bounds)));
        Check(group.TransformBounds(Rect3D.Empty).IsEmpty);
        Check(group.Inverse!.Transform(result) == Point);
        Check(group.Inverse is GeneralTransform3DGroup inverse && inverse.Children.Count == 2 && !inverse.IsFrozen);
        group.Children.Add(new ScaleTransform3D(0,1,1));
        Check(group.Inverse is null);
        var failure = new Probe();
        var tail = new Probe();
        group.Children = new GeneralTransform3DCollection { translate, failure, tail };
        Check(!group.TryTransform(Point, out result) && result == new Point3D(90,91,92));
        Check(failure.Seen == translate.Transform(Point) && failure.Calls == 1 && tail.Calls == 0);
        group.Children = new GeneralTransform3DCollection { new GeneralTransform3DGroup() };
        Check(!group.TryTransform(Point, out result) && result == Point && group.Inverse is null);
    }

    [Test]
    public void OwnershipPromotionAndReplacement()
    {
        var group = new GeneralTransform3DGroup();
        var children = group.Children;
        var changes = 0;
        group.Changed += (_,_) => changes++;
        var child = new TranslateTransform3D();
        children.Add(child);
        Check(changes > 0 && ReferenceEquals(group.ReadLocalValue(GeneralTransform3DGroup.ChildrenProperty), children));
        changes = 0;
        child.OffsetX = 5;
        Check(changes == 1);
        group.Children = new GeneralTransform3DCollection();
        changes = 0;
        child.OffsetX = 6;
        children.Add(new TranslateTransform3D());
        Check(changes == 0);
        var fresh = new GeneralTransform3DGroup();
        var abandoned = fresh.Children;
        fresh.Children = new GeneralTransform3DCollection();
        abandoned.Add(child);
        Check(fresh.Children.Count == 0);
    }

    [Test]
    public void CloneModesAndFreeze()
    {
        foreach (var populated in new[] { false, true })
        {
            var source = new GeneralTransform3DGroup();
            if (populated) source.Children.Add(new TranslateTransform3D(2,3,4));
            var copies = new[] { source.Clone(), source.CloneCurrentValue(), (GeneralTransform3DGroup)source.GetAsFrozen(), (GeneralTransform3DGroup)source.GetCurrentValueAsFrozen() };
            for (var i = 0; i < copies.Length; i++)
            {
                var copy = copies[i];
                Check(!ReferenceEquals(source, copy) && !ReferenceEquals(source.Children, copy.Children));
                Check(copy.Children.Count == source.Children.Count && copy.IsFrozen == (i >= 2));
                if (populated) Check(!ReferenceEquals(source.Children[0], copy.Children[0]));
                if (i < 2) { copy.Children.Add(new TranslateTransform3D()); Check(ReferenceEquals(copy.ReadLocalValue(GeneralTransform3DGroup.ChildrenProperty), copy.Children)); }
                else Throws<InvalidOperationException>(() => copy.Children.Add(new TranslateTransform3D()));
            }
            source.Freeze();
            Check(source.IsFrozen && source.Children.IsFrozen);
            Check(source.Clone().Children.Count == (populated ? 1 : 0));
            Throws<InvalidOperationException>(() => source.Children = null!);
        }
        var nullable = new GeneralTransform3DGroup { Children = null! };
        Check(nullable.Clone().Children is null && nullable.CloneCurrentValue().Children is null);
        Check(((GeneralTransform3DGroup)nullable.GetAsFrozen()).Children is null);
        Check(((GeneralTransform3DGroup)nullable.GetCurrentValueAsFrozen()).Children is null);
    }

    [Test]
    public void ThreadAffinity()
    {
        var group = new GeneralTransform3DGroup();
        var frozen = new GeneralTransform3DGroup();
        frozen.Children.Add(new TranslateTransform3D(2,3,4));
        frozen.Freeze();
        var ownerThread = Environment.CurrentManagedThreadId;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var worker = new System.Threading.Thread(() =>
        {
            try
            {
                Check(Environment.CurrentManagedThreadId != ownerThread);
                Throws<InvalidOperationException>(() => { _ = group.Children; });
                Throws<InvalidOperationException>(() => group.TryTransform(Point, out _));
                Check(frozen.Children.Count == 1 && frozen.Children.IsFrozen);
                Check(frozen.Transform(Point) == new Point3D(3,5,7));
                var clone = frozen.Clone();
                Check(!clone.IsFrozen && clone.Children.Count == 1);
                Check(clone.Transform(Point) == new Point3D(3,5,7));
                clone.Children.Add(new TranslateTransform3D());
                Check(clone.Children.Count == 2);
            }
            catch (Exception exception)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        Check(worker.Join(TimeSpan.FromSeconds(30)), "Thread affinity worker timed out");
        failure?.Throw();
    }

    private sealed class Probe : GeneralTransform3D
    {
        internal int Calls;
        internal Point3D Seen;
        public override GeneralTransform3D? Inverse => null;
        public override bool TryTransform(Point3D inPoint, out Point3D result) { Calls++; Seen = inPoint; result = new Point3D(90,91,92); return false; }
        public override Rect3D TransformBounds(Rect3D rect) => rect;
        protected override Freezable CreateInstanceCore() => new Probe();
    }
}
