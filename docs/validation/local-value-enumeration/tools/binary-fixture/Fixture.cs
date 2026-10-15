extern alias wpf;
using System;
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class SnapshotBinaryFixture
{
    public static int Verify()
    {
        var owner = new wpf::System.Windows.DependencyObject();
        var property = wpf::System.Windows.DependencyProperty.RegisterAttached("SnapshotBinaryFixtureValue", typeof(object), typeof(wpf::System.Windows.DependencyObject));
        owner.SetValue(property, "captured");
        wpf::System.Windows.LocalValueEnumerator snapshot = owner.GetLocalValueEnumerator();
        owner.ClearValue(property);
        if (snapshot.Count != 1 || !snapshot.MoveNext()) throw new InvalidOperationException("Missing captured assignment.");
        wpf::System.Windows.LocalValueEntry entry = snapshot.Current;
        if (!ReferenceEquals(entry.Property, property) || !Equals(entry.Value, "captured") || snapshot.MoveNext()) throw new InvalidOperationException("Invalid captured assignment.");
        return 1;
    }
}
