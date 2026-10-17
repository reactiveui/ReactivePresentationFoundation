using System.Collections;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

public sealed class Tests
{
    [Test]
    public void ActualBinaryObservationsMatchGenuine()
    {
        var actual = Scenarios.Run();
        var records = Environment.GetEnvironmentVariable("VECTOR_COLLECTION_RECORDS") ?? AppContext.BaseDirectory;
        Directory.CreateDirectory(records);
        File.WriteAllText(Path.Combine(records, "actor-observations.json"), JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        var expectedPath = Environment.GetEnvironmentVariable("VECTOR_COLLECTION_GENUINE");
        if (expectedPath is not null)
        {
            var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(expectedPath))!;
            if (!actual.SequenceEqual(expected)) throw new InvalidOperationException(string.Join("\n", actual.Zip(expected).Where(x => x.First != x.Second).Select(x => "actual " + x.First + " expected " + x.Second)));
        }
        else
        {
            foreach (var required in new[] { "nulladd=!ArgumentNullException", "sync=True", "parse:=", "before=!InvalidOperationException", "changedmove=!InvalidOperationException", "defaultmove=!NullReferenceException", "negativecapacity=0" })
                if (!actual.Contains(required)) throw new InvalidOperationException("Missing expected actor row: " + required);
        }
    }

    [Test]
    public void MutationsNotifyAndClonesOwnIndependentStorage()
    {
        var c = new VectorCollection();
        var notifications = 0;
        c.Changed += (_, _) => Interlocked.Increment(ref notifications);
        c.Add(new Vector(1, 2)); c.Insert(0, new Vector(3, 4)); c[0] = c[0];
        if (Volatile.Read(ref notifications) != 3 || c.Remove(default)) throw new InvalidOperationException("Unexpected mutation notifications.");
        if (Volatile.Read(ref notifications) != 3) throw new InvalidOperationException("Absent removal raised Changed.");
        c.RemoveAt(0); c.Remove(new Vector(1, 2)); c.Clear();
        if (Volatile.Read(ref notifications) != 6) throw new InvalidOperationException("Missing mutation notification.");
        c.Add(new Vector(1, 2));
        var clone = c.Clone(); var currentClone = c.CloneCurrentValue();
        var frozen = (VectorCollection)c.GetAsFrozen();
        var frozenCurrent = (VectorCollection)c.GetCurrentValueAsFrozen();
        c[0] = new Vector(9, 10); clone.Add(default); currentClone.Clear();
        if (frozen[0] != new Vector(1, 2) || frozenCurrent[0] != new Vector(1, 2) || clone.Count != 2 || c.Count != 1 || currentClone.Count != 0)
            throw new InvalidOperationException("Clone storage is shared.");
        if (!frozen.IsFrozen || !frozenCurrent.IsFrozen || clone.IsFrozen || currentClone.IsFrozen) throw new InvalidOperationException("Clone frozen state differs.");
    }

    [Test]
    public void ThreadAccessAndFrozenReads()
    {
        var c = new VectorCollection(new[] { new Vector(1, 2) });
        var e = c.GetEnumerator(); e.MoveNext();
        var actions = new Action[]
        {
            () => _ = c.Count, () => _ = c[0], () => _ = c.Contains(default), () => _ = c.IndexOf(default),
            () => c.CopyTo(new Vector[1], 0), () => _ = c.GetEnumerator(), () => _ = c.ToString(),
            () => _ = ((IList)c).IsReadOnly, () => _ = ((IList)c).IsFixedSize,
            () => _ = ((ICollection)c).IsSynchronized, () => _ = ((ICollection)c).SyncRoot,
            () => _ = ((ICollection<Vector>)c).IsReadOnly,
            () => ((ICollection)c).CopyTo(new Vector[1], 0), () => _ = e.MoveNext(), () => e.Reset(),
            () => c.Add(default), () => c.Clear(), () => c.Insert(0, default), () => c.Remove(default), () => c.RemoveAt(0), () => c[0] = default,
        };
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                foreach (var action in actions)
                {
                    var rejected = false;
                    try { action(); }
                    catch (InvalidOperationException) { rejected = true; }
                    if (!rejected) throw new InvalidOperationException("Cross-thread access unexpectedly succeeded.");
                }
                if (e.Current != new Vector(1, 2)) throw new InvalidOperationException("Current did not preserve its cached value.");
                ((IList)c).Remove("wrong type");
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.Start(); thread.Join(); if (failure is not null) throw failure;
        c.Freeze();
        thread = new Thread(() =>
        {
            try
            {
                if (c.Count != 1 || c.ToString() != "1,2" || !((ICollection)c).IsSynchronized) throw new InvalidOperationException("Frozen read failed.");
                foreach (var _ in c) { }
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.Start(); thread.Join(); if (failure is not null) throw failure;
    }
}
