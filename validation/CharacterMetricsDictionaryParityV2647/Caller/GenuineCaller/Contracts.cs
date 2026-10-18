using System.Collections;
using System.Globalization;
using System.Windows.Media;

// Source-derived expectations from pinned WPF 10.0.13, not a Windows execution oracle.
// Construction belongs to the host. This frozen SDK consumer uses only public APIs.
public static class CharacterMetricsDictionaryOfficialCallerV2609
{
    public static int Observe(CharacterMetricsDictionary dictionary)
    {
        int checks = 0;
        void Check(int number, bool condition, string label)
        {
            if (number != checks + 1 || !condition)
                throw new InvalidOperationException($"Check {number}: {label}; completed {checks}");
            checks++;
        }
        var oldCulture = CultureInfo.CurrentCulture;
        var oldUI = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            var d = dictionary;
            var n = (IDictionary)d;
            var c = (ICollection)d;
            var g = (IDictionary<int, CharacterMetrics>)d;
            var pairs = (ICollection<KeyValuePair<int, CharacterMetrics>>)d;
            var a = new CharacterMetrics("1,2,3");
            var b = new CharacterMetrics("3,4");
            var equal = new CharacterMetrics("1,2,4");
            Check(1, IsPresent(d), "real host-supplied dictionary");
            Check(2, d.Count == 0, "constructor empty count");
            Check(3, !d.IsReadOnly, "public mutable flag");
            Check(4, !n.IsReadOnly, "nongeneric mutable flag");
            Check(5, !n.IsFixedSize, "nongeneric variable size");
            Check(6, !c.IsSynchronized, "unsynchronized");
            Check(7, ReferenceEquals(c.SyncRoot, d), "sync root identity");
            Check(8, d.Keys.Count == 0 && d.Values.Count == 0, "empty generic snapshots");
            Check(9, n.Keys.Count == 0 && n.Values.Count == 0, "empty nongeneric snapshots");
            Check(10, d[0x41] is null && !d.ContainsKey(0x41), "empty lookup");
            Check(11, !d.TryGetValue(0x41, out var missing) && missing is null, "empty TryGetValue");
            Check(12, !d.Remove(0x41), "empty removal");
            Check(13, d[0x10000] is null && d[0x10ffff] is null, "unallocated supplementary lookup");
            Check(14, !d.ContainsKey(0x10000) && !d.Remove(0x10ffff), "unallocated supplementary membership removal");
            Check(15, d[-1] is null && d[0x110000] is null, "out-of-Unicode lookup");
            Check(16, !d.TryGetValue(-1, out missing) && missing is null, "negative TryGetValue");
            Check(17, Error<ArgumentOutOfRangeException>(() => d.Add(-1, a)), "negative write");
            Check(18, Error<ArgumentOutOfRangeException>(() => d.Add(0x10000, a)), "supplementary write");
            Check(19, Error<ArgumentOutOfRangeException>(() => d[0x10ffff] = a), "last scalar write");
            Check(20, Error<ArgumentOutOfRangeException>(() => d[int.MaxValue] = null!), "range precedes null");
            Check(21, Error<ArgumentNullException>(() => d.Add(0, null!), "value"), "generic Add null");
            Check(22, Error<ArgumentNullException>(() => d[0] = null!, "value"), "generic setter null");
            Check(23, d.Count == 0, "failed writes leave empty");
            d.Add(0xffff, b); d.Add(0x41, a); d.Add(new(0xf305, a)); g.Add(0x100, b); d[0] = a;
            Check(24, d.Count == 5, "five sparse entries");
            Check(25, d.Count == 5, "cached count repeated");
            Check(26, d.Select(p => p.Key).SequenceEqual(new[] { 0, 0x41, 0x100, 0xf305, 0xffff }), "ascending sparse order");
            Check(27, ReferenceEquals(d[0xffff], b), "last BMP identity");
            Check(28, ReferenceEquals(g[0x100], b), "generic interface shares storage");
            Check(29, d.TryGetValue(0x41, out var found) && ReferenceEquals(found, a), "found TryGetValue identity");
            Check(30, !d.TryGetValue(0x42, out missing) && missing is null, "allocated page missing slot");
            Check(31, !d.ContainsKey(0x200), "missing sparse page");
            Check(32, Error<IndexOutOfRangeException>(() => _ = d[0x10000]), "allocated supplementary lookup overrun");
            Check(33, Error<IndexOutOfRangeException>(() => d.ContainsKey(0x10ffff)), "allocated scalar membership overrun");
            Check(34, Error<IndexOutOfRangeException>(() => d.Remove(0x10000)), "allocated supplementary removal overrun");
            Check(35, Error<IndexOutOfRangeException>(() => d.TryGetValue(0x10ffff, out _)), "allocated scalar TryGetValue overrun");
            Check(36, d[-1] is null && !d.Remove(0x110000), "outside range still misses after allocation");
            Check(37, Error<ArgumentException>(() => d.Add(0x41, b), null), "generic Add duplicate");
            Check(38, Error<ArgumentException>(() => d.Add(new(0x41, b)), null), "pair Add duplicate");
            Check(39, ReferenceEquals(d[0x41], a) && d.Count == 5, "duplicates preserve entry");
            d[0x41] = b;
            Check(40, ReferenceEquals(d[0x41], b) && d.Count == 5, "setter overwrite preserves count");
            d[0x42] = a;
            Check(41, d.Count == 6, "setter inserts");
            var keys = d.Keys; var values = d.Values; var nk = n.Keys; var nv = n.Values;
            Check(42, keys is int[] && values is CharacterMetrics[], "generic snapshots arrays");
            Check(43, nk is int[] && nv is CharacterMetrics[], "nongeneric snapshots arrays");
            Check(44, keys.SequenceEqual(new[] { 0, 0x41, 0x42, 0x100, 0xf305, 0xffff }), "key snapshot ordering");
            Check(45, ReferenceEquals(values.ElementAt(1), b), "value snapshot ordering");
            ((int[])keys)[0] = -9; ((CharacterMetrics[])values)[0] = b;
            Check(46, d.ContainsKey(0) && ReferenceEquals(d[0], a), "snapshot edits detached");
            d.Remove(0x42); d[0x43] = b;
            Check(47, nk.Cast<int>().Contains(0x42) && !nk.Cast<int>().Contains(0x43), "nongeneric keys stay detached");
            Check(48, values.Count == 6 && nv.Count == 6, "old values length stable");
            Check(49, !ReferenceEquals(d.Keys, d.Keys) && !ReferenceEquals(d.Values, d.Values), "fresh arrays each access");
            d.Clear();
            Check(50, d.Count == 0 && d[0x10000] is null, "clear releases table");
            d[0xd800] = a; d[0xdfff] = b;
            Check(51, ReferenceEquals(d[0xd800], a) && ReferenceEquals(d[0xdfff], b), "surrogate code units accepted");
            Check(52, d.Count == 2, "surrogate count");
            d.Clear(); d.Add(0x41, a);
            Check(53, d.Contains(new(0x41, equal)), "pair equality ignores metric baseline");
            Check(54, !d.Contains(new(0x41, b)), "different pair value");
            Check(55, !d.Contains(new(0x41, null!)), "null pair membership");
            Check(56, !d.Remove(new KeyValuePair<int, CharacterMetrics>(0x41, null!)), "null pair removal");
            Check(57, !d.Remove(new KeyValuePair<int, CharacterMetrics>(0x42, a)), "missing pair removal");
            Check(58, !d.Remove(new KeyValuePair<int, CharacterMetrics>(0x41, b)), "unequal pair removal");
            Check(59, pairs.Remove(new(0x41, equal)) && d.Count == 0, "pair removal by canonical value equality");
            Check(60, !d.Remove(0x41), "already removed");
            n.Add(" 0041 ", a);
            Check(61, ReferenceEquals(d[0x41], a), "nongeneric hex conversion");
            n.Add(0x41, b);
            Check(62, ReferenceEquals(d[0x41], b) && d.Count == 1, "nongeneric Add duplicate overwrites");
            n["0041"] = a;
            Check(63, ReferenceEquals(n[0x41], a), "nongeneric string setter overwrites");
            Check(64, n["0041"] is null && !n.Contains("0041"), "nongeneric reads do not convert");
            n.Remove("0041");
            Check(65, d.ContainsKey(0x41), "nongeneric remove does not convert");
            Check(66, n[null!] is null && !n.Contains(null!), "nongeneric null reads miss");
            n.Remove(null!); n.Remove(new object());
            Check(67, d.Count == 1, "nongeneric null and wrong-type removals no-op");
            Check(68, n[65L] is null && !n.Contains(65L), "nongeneric long reads miss");
            n["aB"] = b;
            Check(69, ReferenceEquals(d[0xab], b), "mixed-case hex");
            n["100000041"] = b;
            Check(70, ReferenceEquals(d[0x41], b), "unchecked hex wraps to BMP");
            n["0000000000000000000000000042"] = a;
            Check(71, ReferenceEquals(d[0x42], a), "leading zeros unbounded length");
            Check(72, Error<ArgumentNullException>(() => n.Add(null!, a), "key"), "nongeneric null key");
            Check(73, Error<ArgumentException>(() => n.Add(65L, a), "key"), "nongeneric long key rejected");
            Check(74, Error<ArgumentException>(() => n.Add("", a), "key"), "empty hex rejected");
            Check(75, Error<ArgumentException>(() => n.Add(" ", a), "key"), "spaces-only hex rejected");
            Check(76, Error<ArgumentException>(() => n.Add("0x41", a), "key"), "hex prefix rejected");
            Check(77, Error<ArgumentException>(() => n.Add("+41", a), "key"), "hex plus rejected");
            Check(78, Error<ArgumentException>(() => n.Add("-1", a), "key"), "hex minus rejected");
            Check(79, Error<ArgumentException>(() => n.Add("4 1", a), "key"), "hex embedded spaces rejected");
            Check(80, Error<ArgumentException>(() => n.Add("\t41", a), "key"), "hex tab rejected");
            Check(81, Error<ArgumentException>(() => n.Add("41\n", a), "key"), "hex newline rejected");
            Check(82, Error<ArgumentException>(() => n.Add("\u00a041", a), "key"), "hex nonbreaking space rejected");
            Check(83, Error<ArgumentException>(() => n.Add("g", a), "key"), "hex invalid digit rejected");
            Check(84, Error<ArgumentException>(() => n.Add("FFFFFFFF", a), "key"), "wrapped negative hex rejected");
            Check(85, Error<ArgumentException>(() => n.Add(0x110000, a), "key"), "nongeneric beyond Unicode");
            Check(86, Error<ArgumentOutOfRangeException>(() => n.Add("10000", a)), "converted supplementary storage rejected");
            Check(87, Error<ArgumentNullException>(() => n.Add(0x41, null), "value"), "nongeneric null value");
            Check(88, Error<ArgumentException>(() => n[0x41] = "1,2", null), "nongeneric wrong value type");
            Check(89, Error<ArgumentException>(() => n.Add("10000", new object()), null), "value validation precedes BMP storage validation");
            Check(90, Error<ArgumentNullException>(() => n.Add("10000", null), "value"), "null validation precedes BMP storage validation");
            Check(91, Error<ArgumentException>(() => n.Add("g", null), "key"), "key conversion precedes value conversion");
            n.Remove(0xab);
            Check(92, !d.ContainsKey(0xab) && d.Count == 2, "nongeneric integer remove");
            d.Clear();
            Check(93, Error<ArgumentNullException>(() => d.CopyTo(null!, -1), "array"), "generic copy null first");
            Check(94, Error<ArgumentOutOfRangeException>(() => d.CopyTo([], -1), "index"), "generic copy negative index");
            Check(95, Error<ArgumentException>(() => d.CopyTo([], 0), null), "empty generic copy zero array rejected");
            Check(96, Error<ArgumentException>(() => d.CopyTo(new KeyValuePair<int, CharacterMetrics>[1], 1), null), "generic copy index equals length");
            Check(97, Capture(() => d.CopyTo(new KeyValuePair<int, CharacterMetrics>[1], 0)) is null, "empty generic copy nonempty destination");
            d.Add(0xffff, b); d.Add(0x41, a);
            var partial = new KeyValuePair<int, CharacterMetrics>[1];
            Check(98, Error<ArgumentException>(() => d.CopyTo(partial, 0), null), "generic copy exhaustion");
            Check(99, partial[0].Key == 0x41 && ReferenceEquals(partial[0].Value, a), "generic copy leaves partial write");
            var full = new KeyValuePair<int, CharacterMetrics>[4]; d.CopyTo(full, 1);
            Check(100, full[0].Value is null && full[3].Value is null, "generic copy preserves surrounding slots");
            Check(101, full[1].Key == 0x41 && full[2].Key == 0xffff, "generic copy sorted");
            Check(102, ReferenceEquals(full[1].Value, a) && ReferenceEquals(full[2].Value, b), "generic copy identity");
            Check(103, Error<ArgumentNullException>(() => c.CopyTo(null!, -1), "array"), "nongeneric copy null first");
            Check(104, Error<ArgumentOutOfRangeException>(() => c.CopyTo(Array.Empty<object>(), -1), "index"), "nongeneric copy negative index");
            Check(105, Error<ArgumentException>(() => c.CopyTo(Array.Empty<object>(), 0), null), "nongeneric copy zero array rejected");
            var insufficient = new DictionaryEntry[1];
            Check(106, Error<ArgumentException>(() => c.CopyTo(insufficient, 0), null), "nongeneric capacity failure");
            Check(107, insufficient[0].Value is null, "nongeneric capacity failure atomic");
            var entries = new DictionaryEntry[4]; c.CopyTo(entries, 1);
            Check(108, (int)entries[1].Key == 0x41 && (int)entries[2].Key == 0xffff, "DictionaryEntry copy sorted");
            Check(109, ReferenceEquals(entries[1].Value, a) && ReferenceEquals(entries[2].Value, b), "DictionaryEntry identity");
            var objects = new object[4]; c.CopyTo(objects, 1);
            Check(110, objects[0] is null && objects[1] is DictionaryEntry e && (int)e.Key == 0x41, "object copy boxes DictionaryEntry");
            Check(111, Error<ArgumentException>(() => c.CopyTo(new object[2, 2], 0), null), "multidimensional array rejected");
            Check(112, Error<ArgumentException>(() => c.CopyTo(new string[4], 0), null), "wrong element type rejected");
            Check(113, Error<ArgumentException>(() => c.CopyTo(new KeyValuePair<int, CharacterMetrics>[4], 0), null), "nongeneric rejects generic pair array");
            var shifted = Array.CreateInstance(typeof(object), [5], [2]);
            Check(114, Error<IndexOutOfRangeException>(() => c.CopyTo(shifted, 0)), "nonzero lower bound writes use raw index");
            c.CopyTo(shifted, 2);
            Check(115, shifted.GetValue(2) is DictionaryEntry se && (int)se.Key == 0x41, "nonzero lower bound valid raw index");
            d.Clear();
            Check(116, Error<ArgumentException>(() => c.CopyTo(new object[1, 1], 0), null), "empty nongeneric rank still checked");
            Check(117, Error<ArgumentException>(() => c.CopyTo(new string[1], 0), null), "empty nongeneric type still checked");
            d.Add(0x41, a);
            using var iterator = d.GetEnumerator();
            var untyped = (IDictionaryEnumerator)iterator;
            Check(118, iterator.Current.Key == -1 && iterator.Current.Value is null, "generic pre-start sentinel");
            Check(119, Error<InvalidOperationException>(() => _ = untyped.Current), "nongeneric pre-start Current invalid");
            Check(120, Error<InvalidOperationException>(() => _ = untyped.Entry), "nongeneric pre-start Entry invalid");
            Check(121, Error<InvalidOperationException>(() => _ = untyped.Key), "nongeneric pre-start Key invalid");
            Check(122, Error<InvalidOperationException>(() => _ = untyped.Value), "nongeneric pre-start Value invalid");
            Check(123, iterator.MoveNext() && iterator.Current.Key == 0x41, "first generic move");
            Check(124, ReferenceEquals(iterator.Current.Value, a), "generic current identity");
            Check(125, (int)untyped.Key == 0x41 && ReferenceEquals(untyped.Value, a), "nongeneric key value current");
            Check(126, (int)untyped.Entry.Key == 0x41 && ReferenceEquals(untyped.Entry.Value, a), "nongeneric entry current");
            Check(127, untyped.Current is DictionaryEntry ce && (int)ce.Key == 0x41, "nongeneric Current boxes entry");
            iterator.Dispose();
            Check(128, iterator.Current.Key == 0x41, "dispose retains current");
            untyped.Reset();
            Check(129, iterator.Current.Key == -1 && ReferenceEquals(iterator.Current.Value, a), "Reset keeps cached value");
            Check(130, (int)untyped.Key == -1 && ReferenceEquals(untyped.Value, a), "Reset nongeneric cached value valid");
            Check(131, untyped.MoveNext(), "Reset restarts traversal");
            Check(132, !iterator.MoveNext() && !iterator.MoveNext(), "end and repeated end");
            Check(133, iterator.Current.Key == int.MaxValue && iterator.Current.Value is null, "generic end sentinel");
            Check(134, Error<InvalidOperationException>(() => _ = untyped.Current), "nongeneric end Current invalid");
            Check(135, Error<InvalidOperationException>(() => _ = untyped.Entry), "nongeneric end Entry invalid");
            Check(136, Error<InvalidOperationException>(() => _ = untyped.Key), "nongeneric end Key invalid");
            Check(137, Error<InvalidOperationException>(() => _ = untyped.Value), "nongeneric end Value invalid");
            untyped.Reset();
            Check(138, Error<InvalidOperationException>(() => _ = untyped.Current), "Reset after end retains null cache");
            Check(139, untyped.MoveNext(), "Reset after end can restart");
            var nongeneric = n.GetEnumerator();
            Check(140, nongeneric.MoveNext() && (int)nongeneric.Key == 0x41, "IDictionary enumerator");
            var enumerable = ((IEnumerable)d).GetEnumerator();
            Check(141, enumerable.MoveNext() && enumerable.Current is DictionaryEntry, "IEnumerable enumerator");
            ((IDisposable)nongeneric).Dispose(); ((IDisposable)enumerable).Dispose();
            d.Clear(); d.Add(0x41, a); d.Add(0x100, a);
            using var live = d.GetEnumerator();
            Check(142, live.MoveNext() && live.Current.Key == 0x41, "live traversal starts");
            d[0x41] = b; d[0x100] = b; d[0x42] = b;
            Check(143, ReferenceEquals(live.Current.Value, a), "live current caches old value");
            Check(144, live.MoveNext() && live.Current.Key == 0x42, "live observes later insertion");
            Check(145, live.MoveNext() && live.Current.Key == 0x100 && ReferenceEquals(live.Current.Value, b), "live observes later replacement");
            d.Remove(0x100);
            Check(146, ReferenceEquals(live.Current.Value, b), "removal leaves cached current");
            Check(147, !live.MoveNext(), "live reaches end after removal");
            d.Add(0xffff, a);
            Check(148, !live.MoveNext(), "ended iterator ignores later insertion");
            d.Clear(); d.Add(4, a);
            using var sparse = d.GetEnumerator();
            Check(149, sparse.MoveNext() && sparse.Current.Key == 4, "sparse mutation starts at offset four");
            d.Clear(); d.Add(0x100, a); d.Add(0x105, b);
            Check(150, sparse.MoveNext() && sparse.Current.Key == 0x105, "canonical offset carries across missing page after clear");
            Check(151, ReferenceEquals(sparse.Current.Value, b) && !sparse.MoveNext(), "sparse carried-offset completion");
            using var cleared = d.GetEnumerator();
            Check(152, cleared.MoveNext() && cleared.Current.Key == 0x100, "fresh iterator sees skipped entry");
            d.Clear();
            Check(153, !cleared.MoveNext(), "clear live iterator ends");
            Check(154, d.Count == 0 && g.Count == 0, "final interface empty count");
            Check(155, !pairs.Contains(new(0x41, a)), "empty pair interface membership");
            Check(156, Capture(() => pairs.CopyTo(new KeyValuePair<int, CharacterMetrics>[1], 0)) is null, "pair interface empty copy");
            Check(157, !g.Remove(0x41), "generic dictionary empty removal");
            Check(158, d.Keys.Count == 0 && n.Values.Count == 0, "final snapshots empty");
            d.Clear();
            Check(159, d.Count == 0, "repeated clear");
            using var emptyIterator = g.GetEnumerator();
            Check(160, !emptyIterator.MoveNext(), "final generic interface enumeration empty");
            return checks;
        }
        finally { CultureInfo.CurrentCulture = oldCulture; CultureInfo.CurrentUICulture = oldUI; }
    }

    private static bool IsPresent(object? value) => value is not null;

    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception error) { return error; }
    }

    private static bool Error<T>(Action action) where T : Exception => Capture(action)?.GetType() == typeof(T);

    private static bool Error<T>(Action action, string? parameter) where T : ArgumentException =>
        Capture(action) is T error && error.GetType() == typeof(T) && error.ParamName == parameter;
}
