using System.Collections;
using System.Text.Json;
using System.Windows.Media.Media3D;

public static class GeneralTransform3DCollectionReferenceCalls
{
    public static string Run()
    {
        var child = new TranslateTransform3D(1, 2, 3);
        var collection = new GeneralTransform3DCollection(new GeneralTransform3D[] { child, child });
        var changes = 0;
        collection.Changed += (_, _) => changes++;
        collection[0] = child;
        child.OffsetX = 5;
        var enumerator = collection.GetEnumerator();
        var moved = enumerator.MoveNext();
        collection.Clear();
        var cached = ReferenceEquals(child, enumerator.Current);
        var clone = new GeneralTransform3DCollection(new[] { child }).Clone();
        clone.Freeze();
        return JsonSerializer.Serialize(new { moved, cached, changes, independent = !ReferenceEquals(child, clone[0]), frozen = clone[0].IsFrozen, synchronized = ((ICollection)collection).IsSynchronized });
    }
}
