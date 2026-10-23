#nullable enable
using System;
using System.Collections;
using System.Windows.Media;
public static class TransformCollectionCaller
{
    public static void CompileNullableCalls()
    {
        TransformCollection collection = new(null);
        collection.Add(null);
        collection.Insert(0, null);
        collection[0] = null;
        _ = collection.Contains(null);
        _ = collection.IndexOf(null);
        _ = collection.Remove(null);
        collection.CopyTo(null, 0);
        _ = collection.Clone();
        _ = collection.CloneCurrentValue();
        IEnumerator enumerator = collection.GetEnumerator();
        enumerator.Reset();
    }
}
