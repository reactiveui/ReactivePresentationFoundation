using System.Windows;

// Compiles only against pinned genuine Microsoft WindowsDesktop reference assemblies.
// These are public consumer types, not copies of the candidate implementation.
public static class DpCallbackContractCalls
{
    public static int Observe()
    {
        var checks = new Checks();
        OrdinaryOwners(checks);
        ActualClrBase(checks);
        AttachedOwners(checks);
        OmittedMetadataSlots(checks);
        for (var family = 0; family < 4; family++) FamilyDefaults(checks, family);
        return checks.Count;
    }

    private static void OrdinaryOwners(Checks c)
    {
        var calls = new List<string>();
        CoerceValueCallback coerce = static (_, value) => value;
        var metadata = new ObservingMetadata { DefaultValue = 7, PropertyChangedCallback = (_, _) => calls.Add("original"), CoerceValueCallback = coerce };
        var property = DependencyProperty.Register("V2109OrdinaryOwners", typeof(int), typeof(OriginalOwner), metadata);
        c.Require(!ReferenceEquals(property.DefaultMetadata, metadata), "ordinary distinct default");
        c.Require(ReferenceEquals(property.GetMetadata(typeof(OriginalOwner)), metadata), "ordinary supplied owner metadata");
        c.Require(Equals(property.DefaultMetadata.DefaultValue, 7), "ordinary global explicit default");
        c.Require(property.DefaultMetadata.PropertyChangedCallback is null, "ordinary global callback-free");
        c.Require(property.DefaultMetadata.CoerceValueCallback is null, "ordinary global coercer-free");
        c.Require(metadata.MergeCount == 1, "ordinary virtual merge once");
        c.Require(ReferenceEquals(metadata.MergeBase, property.DefaultMetadata), "ordinary merge global base");
        c.Require(metadata.ApplyCount == 1 && metadata.Target == typeof(OriginalOwner), "ordinary owner apply target");

        var original = new OriginalOwner();
        c.Require(Equals(original.GetValue(property), 7), "original effective default");
        original.SetValue(property, 8);
        c.Require(string.Join(',', calls) == "original", "original callback before add-owner");
        c.Require(Equals(original.GetValue(property), 8), "original stored effective value");
        calls.Clear();

        c.Require(ReferenceEquals(property.GetMetadata(typeof(NullAdditionalOwner)), property.DefaultMetadata), "prime unrelated default cache");
        c.Require(ReferenceEquals(property.AddOwner(typeof(NullAdditionalOwner)), property), "null unrelated alias identity");
        c.Require(ReferenceEquals(property.GetMetadata(typeof(NullAdditionalOwner)), property.DefaultMetadata), "null unrelated global metadata");
        var unrelated = new NullAdditionalOwner();
        c.Require(Equals(unrelated.GetValue(property), 7), "null unrelated effective default");
        unrelated.SetValue(property, 9);
        c.Require(calls.Count == 0, "null unrelated no callback");
        c.Require(Equals(unrelated.GetValue(property), 9), "null unrelated stored effective value");
        c.Require(ReferenceEquals(property.AddOwner(typeof(SecondNullAdditionalOwner), null!), property), "explicit null alias identity");
        new SecondNullAdditionalOwner().SetValue(property, 9);
        c.Require(calls.Count == 0, "second unrelated no callback");
        original.SetValue(property, 10);
        c.Require(string.Join(',', calls) == "original", "original callback after null owners once");
        calls.Clear();

        _ = property.GetMetadata(typeof(ExplicitAdditionalOwner));
        var additional = new ObservingMetadata { PropertyChangedCallback = (_, _) => calls.Add("additional") };
        c.Require(ReferenceEquals(property.AddOwner(typeof(ExplicitAdditionalOwner), additional), property), "explicit unrelated alias identity");
        c.Require(additional.MergeCount == 1 && ReferenceEquals(additional.MergeBase, property.DefaultMetadata), "unrelated virtual merge actual global base");
        c.Require(ReferenceEquals(property.GetMetadata(typeof(ExplicitAdditionalOwner)), additional), "explicit unrelated cache invalidated");
        c.Require(Equals(additional.DefaultValue, 7), "unrelated unspecified default inherited");
        c.Require(additional.CoerceValueCallback is null, "unrelated no original coercer");
        c.Require(additional.ApplyCount == 1 && additional.Target == typeof(ExplicitAdditionalOwner), "unrelated apply target");
        var explicitOwner = new ExplicitAdditionalOwner();
        c.Require(Equals(explicitOwner.GetValue(property), 7), "explicit unrelated effective default");
        explicitOwner.SetValue(property, 11);
        c.Require(string.Join(',', calls) == "additional", "explicit unrelated only additional callback");
        c.Require(Equals(explicitOwner.GetValue(property), 11), "explicit unrelated stored effective value");
        calls.Clear();

        var derivedMetadata = new ObservingMetadata { PropertyChangedCallback = (_, _) => calls.Add("derived") };
        property.AddOwner(typeof(DerivedOwner), derivedMetadata);
        c.Require(derivedMetadata.MergeCount == 1 && ReferenceEquals(derivedMetadata.MergeBase, metadata), "derived actual original base");
        c.Require(Equals(derivedMetadata.DefaultValue, 7), "derived inherited default");
        c.Require(ReferenceEquals(derivedMetadata.CoerceValueCallback, coerce), "derived inherited original coercer");
        var derived = new DerivedOwner();
        c.Require(Equals(derived.GetValue(property), 7), "derived effective default");
        derived.SetValue(property, 8);
        c.Require(string.Join(',', calls) == "original,derived", "derived callbacks base-first exactly once");
        c.Require(Equals(derived.GetValue(property), 8), "derived effective assigned value");
        calls.Clear();
        original.SetValue(property, 12);
        c.Require(string.Join(',', calls) == "original", "derived merge leaves original callback single");
        calls.Clear();
        property.AddOwner(typeof(NullDerivedOwner));
        c.Require(ReferenceEquals(property.GetMetadata(typeof(NullDerivedOwner)), metadata), "null derived nearest metadata");
        new NullDerivedOwner().SetValue(property, 13);
        c.Require(string.Join(',', calls) == "original", "null derived retains original callback");
    }

    private static void ActualClrBase(Checks c)
    {
        var calls = new List<string>();
        var property = DependencyProperty.Register("V2109ActualClrBase", typeof(int), typeof(OriginalOwner), new PropertyMetadata(0, (_, _) => calls.Add("original")));
        var baseMetadata = new PropertyMetadata(21, (_, _) => calls.Add("nonowner-base"));
        // NonOwnerBase receives metadata, but never AddOwner: the CLR chain must still win.
        property.OverrideMetadata(typeof(NonOwnerBase), baseMetadata);
        c.Require(ReferenceEquals(property.GetMetadata(typeof(NonOwnerBase)), baseMetadata), "metadata-only CLR base resolves");
        c.Require(ReferenceEquals(property.GetMetadata(typeof(NonOwnerDescendant)), baseMetadata), "prime descendant inherited metadata cache");
        var metadata = new ObservingMetadata { PropertyChangedCallback = (_, _) => calls.Add("descendant") };
        c.Require(ReferenceEquals(property.AddOwner(typeof(NonOwnerDescendant), metadata), property), "non-owner CLR descendant alias identity");
        c.Require(metadata.MergeCount == 1 && ReferenceEquals(metadata.MergeBase, baseMetadata), "AddOwner virtual Merge uses actual CLR base metadata");
        c.Require(ReferenceEquals(property.GetMetadata(typeof(NonOwnerDescendant)), metadata), "descendant explicit cache invalidated");
        c.Require(Equals(metadata.DefaultValue, 21), "descendant inherits non-owner CLR default");
        c.Require(metadata.ApplyCount == 1 && metadata.Target == typeof(NonOwnerDescendant), "descendant apply target");
        var descendant = new NonOwnerDescendant();
        c.Require(Equals(descendant.GetValue(property), 21), "non-owner descendant effective default");
        descendant.SetValue(property, 22);
        c.Require(string.Join(',', calls) == "nonowner-base,descendant", "non-owner CLR callbacks base-first no original leak");
        c.Require(Equals(descendant.GetValue(property), 22), "non-owner descendant effective value");
        calls.Clear();
        new NonOwnerBase().SetValue(property, 23);
        c.Require(string.Join(',', calls) == "nonowner-base", "descendant merge leaves CLR base callback single");
        calls.Clear();
        new OriginalOwner().SetValue(property, 1);
        c.Require(string.Join(',', calls) == "original", "non-owner branch leaves original unchanged");
    }

    private static void AttachedOwners(Checks c)
    {
        var calls = new List<string>();
        CoerceValueCallback coerce = static (_, value) => value;
        var metadata = new ObservingMetadata { DefaultValue = 3, PropertyChangedCallback = (_, _) => calls.Add("global"), CoerceValueCallback = coerce };
        var property = DependencyProperty.RegisterAttached("V2109AttachedOwners", typeof(int), typeof(AttachedOriginalOwner), metadata);
        c.Require(ReferenceEquals(property.DefaultMetadata, metadata), "attached supplied global metadata");
        c.Require(ReferenceEquals(property.GetMetadata(typeof(AttachedOriginalOwner)), metadata), "attached original gets global metadata");
        c.Require(metadata.MergeCount == 0, "attached global has no override merge");
        c.Require(metadata.ApplyCount == 1 && metadata.Target is null, "attached global apply target");
        c.Require(ReferenceEquals(property.DefaultMetadata.CoerceValueCallback, coerce), "attached global coercer retained");
        c.Require(property.DefaultMetadata.PropertyChangedCallback is not null, "attached global callback retained");
        property.AddOwner(typeof(AttachedNullOwner));
        c.Require(ReferenceEquals(property.GetMetadata(typeof(AttachedNullOwner)), metadata), "attached null owner global metadata");
        var nullOwner = new AttachedNullOwner();
        c.Require(Equals(nullOwner.GetValue(property), 3), "attached null owner effective default");
        nullOwner.SetValue(property, 4);
        c.Require(string.Join(',', calls) == "global", "attached null owner inherits global callback");
        c.Require(Equals(nullOwner.GetValue(property), 4), "attached null owner stored effective value");
        calls.Clear();
        _ = property.GetMetadata(typeof(AttachedExplicitOwner));
        var additional = new ObservingMetadata { PropertyChangedCallback = (_, _) => calls.Add("additional") };
        property.AddOwner(typeof(AttachedExplicitOwner), additional);
        c.Require(additional.MergeCount == 1 && ReferenceEquals(additional.MergeBase, metadata), "attached unrelated virtual merge global base");
        c.Require(ReferenceEquals(property.GetMetadata(typeof(AttachedExplicitOwner)), additional), "attached explicit cache invalidated");
        c.Require(Equals(additional.DefaultValue, 3), "attached explicit inherited default");
        c.Require(ReferenceEquals(additional.CoerceValueCallback, coerce), "attached explicit inherits global coercer");
        c.Require(additional.ApplyCount == 1 && additional.Target == typeof(AttachedExplicitOwner), "attached explicit apply target");
        new AttachedExplicitOwner().SetValue(property, 5);
        c.Require(string.Join(',', calls) == "global,additional", "attached unrelated callback global-first");
        calls.Clear();
        var derived = new ObservingMetadata { PropertyChangedCallback = (_, _) => calls.Add("derived") };
        property.AddOwner(typeof(AttachedDerivedOwner), derived);
        c.Require(derived.MergeCount == 1 && ReferenceEquals(derived.MergeBase, metadata), "attached derived actual base");
        new AttachedDerivedOwner().SetValue(property, 6);
        c.Require(string.Join(',', calls) == "global,derived", "attached derived callbacks base-first");
        calls.Clear();
        new AttachedOriginalOwner().SetValue(property, 7);
        c.Require(string.Join(',', calls) == "global", "attached global callback stays single");
    }

    private static void OmittedMetadataSlots(Checks c)
    {
        var ordinary = DependencyProperty.Register("V2109OmittedOrdinary", typeof(int), typeof(OriginalOwner), null!);
        c.Require(Equals(ordinary.DefaultMetadata.DefaultValue, 0), "ordinary omitted generated default");
        c.Require(ReferenceEquals(ordinary.GetMetadata(typeof(OriginalOwner)), ordinary.DefaultMetadata), "ordinary omitted no original override slot");
        var first = new PropertyMetadata(5);
        ordinary.OverrideMetadata(typeof(OriginalOwner), first);
        c.Require(ReferenceEquals(ordinary.GetMetadata(typeof(OriginalOwner)), first), "ordinary omitted permits first original override");
        c.Require(Equals(new OriginalOwner().GetValue(ordinary), 5), "ordinary original override effective default");
        c.Require(Throws<ArgumentException>(() => ordinary.OverrideMetadata(typeof(OriginalOwner), new PropertyMetadata(6))), "ordinary second original override rejected");

        var key = DependencyProperty.RegisterReadOnly("V2109OmittedReadOnly", typeof(int), typeof(OriginalOwner), null!);
        var readOnly = key.DependencyProperty;
        c.Require(readOnly.ReadOnly, "ordinary readonly flag");
        c.Require(Equals(readOnly.DefaultMetadata.DefaultValue, 0), "readonly omitted generated global default");
        c.Require(!ReferenceEquals(readOnly.GetMetadata(typeof(OriginalOwner)), readOnly.DefaultMetadata), "readonly omitted creates original override slot");
        c.Require(Equals(readOnly.GetMetadata(typeof(OriginalOwner)).DefaultValue, 0), "readonly original inherited generated default");
        c.Require(Throws<ArgumentException>(() => key.OverrideMetadata(typeof(OriginalOwner), new PropertyMetadata(6))), "readonly second original override rejected");
        var owner = new OriginalOwner();
        c.Require(Equals(owner.GetValue(readOnly), 0), "readonly original effective default");
        owner.SetValue(key, 6);
        c.Require(Equals(owner.GetValue(readOnly), 6), "readonly original key remains write authority");
        var derived = new PropertyMetadata(8);
        key.OverrideMetadata(typeof(ReadOnlyDerivedOwner), derived);
        c.Require(ReferenceEquals(readOnly.GetMetadata(typeof(ReadOnlyDerivedOwner)), derived), "readonly key derived override identity");
        var derivedOwner = new ReadOnlyDerivedOwner();
        c.Require(Equals(derivedOwner.GetValue(readOnly), 8), "readonly derived effective default");
        derivedOwner.SetValue(key, 9);
        c.Require(Equals(derivedOwner.GetValue(readOnly), 9), "readonly same original key writes derived owner");

        var attached = DependencyProperty.RegisterAttached("V2109OmittedAttached", typeof(int), typeof(AttachedOriginalOwner), null!);
        c.Require(ReferenceEquals(attached.GetMetadata(typeof(AttachedOriginalOwner)), attached.DefaultMetadata), "attached omitted global metadata");
        c.Require(Equals(new AttachedOriginalOwner().GetValue(attached), 0), "attached omitted generated effective default");
        var attachedKey = DependencyProperty.RegisterAttachedReadOnly("V2109OmittedAttachedReadOnly", typeof(int), typeof(AttachedOriginalOwner), null!);
        var attachedReadOnly = attachedKey.DependencyProperty;
        c.Require(attachedReadOnly.ReadOnly, "attached readonly flag");
        c.Require(ReferenceEquals(attachedReadOnly.GetMetadata(typeof(AttachedOriginalOwner)), attachedReadOnly.DefaultMetadata), "attached readonly omitted no original override slot");
        var attachedFirst = new PropertyMetadata(10);
        attachedKey.OverrideMetadata(typeof(AttachedOriginalOwner), attachedFirst);
        c.Require(ReferenceEquals(attachedReadOnly.GetMetadata(typeof(AttachedOriginalOwner)), attachedFirst), "attached readonly permits first original override");
        var attachedOwner = new AttachedOriginalOwner();
        c.Require(Equals(attachedOwner.GetValue(attachedReadOnly), 10), "attached readonly original override effective default");
        attachedOwner.SetValue(attachedKey, 11);
        c.Require(Equals(attachedOwner.GetValue(attachedReadOnly), 11), "attached readonly original key writes effective value");
    }

    private static void FamilyDefaults(Checks c, int family)
    {
        var attached = (family & 1) != 0;
        var readOnly = (family & 2) != 0;
        var prefix = "V2109Family" + family;
        var metadata = new ObservingMetadata();
        var supplied = RegisterFamily(prefix + "Unspecified", typeof(int), attached, readOnly, metadata);
        c.Require(Equals(supplied.DefaultMetadata.DefaultValue, 0), prefix + " unspecified generated global default");
        c.Require(Equals(metadata.DefaultValue, 0), prefix + " unspecified inherited owner default");
        c.Require(supplied.ReadOnly == readOnly, prefix + " readonly flag");
        c.Require(ReferenceEquals(supplied.GetMetadata(typeof(FamilyOwner)), metadata), prefix + " supplied owner metadata");
        c.Require(ReferenceEquals(supplied.DefaultMetadata, metadata) == attached, prefix + " correct default ownership");
        c.Require(metadata.MergeCount == (attached ? 0 : 1), prefix + " virtual merge count");
        c.Require(metadata.ApplyCount == 1 && metadata.Target == (attached ? null : typeof(FamilyOwner)), prefix + " application target");
        c.Require(Equals(new FamilyOwner().GetValue(supplied), 0), prefix + " unspecified effective default");
        var explicitNull = RegisterFamily(prefix + "ExplicitNull", typeof(string), attached, readOnly, new PropertyMetadata((object)null!));
        c.Require(explicitNull.DefaultMetadata.DefaultValue is null, prefix + " explicit null global default");
        c.Require(explicitNull.GetMetadata(typeof(FamilyOwner)).DefaultValue is null, prefix + " explicit null owner default");
        c.Require(new FamilyOwner().GetValue(explicitNull) is null, prefix + " explicit null effective default");
    }

    private static DependencyProperty RegisterFamily(string name, Type type, bool attached, bool readOnly, PropertyMetadata metadata)
    {
        if (readOnly)
            return attached
                ? DependencyProperty.RegisterAttachedReadOnly(name, type, typeof(FamilyOwner), metadata).DependencyProperty
                : DependencyProperty.RegisterReadOnly(name, type, typeof(FamilyOwner), metadata).DependencyProperty;
        return attached
            ? DependencyProperty.RegisterAttached(name, type, typeof(FamilyOwner), metadata)
            : DependencyProperty.Register(name, type, typeof(FamilyOwner), metadata);
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return true; }
        return false;
    }

    private sealed class Checks
    {
        internal int Count { get; private set; }
        internal void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("DP callback contract failed: " + label);
            Count++;
        }
    }

    private sealed class ObservingMetadata : PropertyMetadata
    {
        internal int MergeCount { get; private set; }
        internal PropertyMetadata? MergeBase { get; private set; }
        internal int ApplyCount { get; private set; }
        internal Type? Target { get; private set; }
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            MergeCount++;
            MergeBase = baseMetadata;
            base.Merge(baseMetadata, dp);
        }
        protected override void OnApply(DependencyProperty dp, Type targetType)
        {
            ApplyCount++;
            Target = targetType;
            base.OnApply(dp, targetType);
        }
    }

    private class OriginalOwner : DependencyObject;
    private sealed class DerivedOwner : OriginalOwner;
    private sealed class NullDerivedOwner : OriginalOwner;
    private sealed class ReadOnlyDerivedOwner : OriginalOwner;
    private sealed class NullAdditionalOwner : DependencyObject;
    private sealed class SecondNullAdditionalOwner : DependencyObject;
    private sealed class ExplicitAdditionalOwner : DependencyObject;
    private class NonOwnerBase : DependencyObject;
    private sealed class NonOwnerDescendant : NonOwnerBase;
    private class AttachedOriginalOwner : DependencyObject;
    private sealed class AttachedNullOwner : DependencyObject;
    private sealed class AttachedExplicitOwner : DependencyObject;
    private sealed class AttachedDerivedOwner : AttachedOriginalOwner;
    private sealed class FamilyOwner : DependencyObject;
}
