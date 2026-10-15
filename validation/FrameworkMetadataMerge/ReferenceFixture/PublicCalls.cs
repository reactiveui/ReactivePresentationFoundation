using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace FrameworkMetadataMergeFixture;

/// <summary>Public-only genuine-reference metadata callers, executed on RPF.</summary>
public static class Entry
{
    private const int Success = 31;
    private const FrameworkPropertyMetadataOptions Monotonic = FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.NotDataBindable;
    private const FrameworkPropertyMetadataOptions Overrideable = FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.Journal | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior | FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender;

    /// <summary>Controls the previously available metadata constructors and mutable flag before registration.</summary>
    public static int ProbeExistingSurface()
    {
        var metadata = new FrameworkPropertyMetadata(2, FrameworkPropertyMetadataOptions.AffectsRender) { Inherits = true };
        var property = DependencyProperty.Register("ExistingSurface", typeof(int), typeof(Owner), metadata);
        Require(Equals(new Owner().GetValue(property), 2) && metadata.AffectsRender && metadata.Inherits, "Existing metadata surface regressed.");
        return Success;
    }

    /// <summary>Requires all eleven actual canonical constructor signatures.</summary>
    public static int ProbeCanonicalConstructors()
    {
        PropertyChangedCallback changed = static (_, _) => { };
        CoerceValueCallback coerce = static (_, value) => value;
        FrameworkPropertyMetadata[] values = [new(), new((object?)null), new(null, FrameworkPropertyMetadataOptions.None), new(null, FrameworkPropertyMetadataOptions.None, changed), new(null, FrameworkPropertyMetadataOptions.None, changed, coerce), new(null, FrameworkPropertyMetadataOptions.None, changed, coerce, true), new(null, FrameworkPropertyMetadataOptions.None, changed, coerce, true, UpdateSourceTrigger.LostFocus), new(null, changed), new(null, changed, coerce), new(changed), new(changed, coerce)];
        Require(values.Length == 11 && values[5].IsAnimationProhibited && values[6].DefaultUpdateSourceTrigger == UpdateSourceTrigger.LostFocus, "Canonical constructors did not retain explicit arguments.");
        Require(ReferenceEquals(values[10].PropertyChangedCallback, changed) && ReferenceEquals(values[10].CoerceValueCallback, coerce), "Callback-only constructor lost callbacks.");
        return Success;
    }

    /// <summary>Uses every declared flag and rejects mutation after application.</summary>
    public static int ProbeFlagsAndSealing()
    {
        var metadata = new FrameworkPropertyMetadata(0, Monotonic | Overrideable) { DefaultUpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        Require(metadata.AffectsMeasure && metadata.AffectsArrange && metadata.AffectsParentMeasure && metadata.AffectsParentArrange && metadata.AffectsRender && metadata.Inherits && metadata.BindsTwoWayByDefault && metadata.IsNotDataBindable && metadata.Journal && metadata.OverridesInheritanceBehavior && metadata.SubPropertiesDoNotAffectRender && !metadata.IsDataBindingAllowed, "Flags were not exposed as requested.");
        _ = DependencyProperty.Register("SealedFlags", typeof(int), typeof(Owner), metadata);
        Action[] changes = [() => metadata.AffectsMeasure = false, () => metadata.AffectsArrange = false, () => metadata.AffectsParentMeasure = false, () => metadata.AffectsParentArrange = false, () => metadata.AffectsRender = false, () => metadata.Inherits = false, () => metadata.BindsTwoWayByDefault = false, () => metadata.IsNotDataBindable = false, () => metadata.Journal = false, () => metadata.OverridesInheritanceBehavior = false, () => metadata.SubPropertiesDoNotAffectRender = false, () => metadata.DefaultUpdateSourceTrigger = UpdateSourceTrigger.LostFocus];
        foreach (var change in changes)
        {
            Reject<InvalidOperationException>(change);
        }

        return Success;
    }

    /// <summary>Requires documented monotonic flags to survive an attempted false override.</summary>
    public static int ProbeMonotonicFlags()
    {
        var property = DependencyProperty.Register("MonotonicFlags", typeof(int), typeof(Owner), new FrameworkPropertyMetadata(0, Monotonic));
        var metadata = new FrameworkPropertyMetadata { AffectsMeasure = false, AffectsArrange = false, AffectsParentMeasure = false, AffectsParentArrange = false, AffectsRender = false, BindsTwoWayByDefault = false, IsNotDataBindable = false };
        property.OverrideMetadata(typeof(DerivedOwner), metadata);
        Require(metadata.AffectsMeasure && metadata.AffectsArrange && metadata.AffectsParentMeasure && metadata.AffectsParentArrange && metadata.AffectsRender && metadata.BindsTwoWayByDefault && metadata.IsNotDataBindable, "A monotonic inherited flag was cleared.");
        return Success;
    }

    /// <summary>Requires the four documented true-to-false exceptions to remain explicitly overrideable.</summary>
    public static int ProbeExplicitFalseFlags()
    {
        var property = DependencyProperty.Register("ExplicitFalseFlags", typeof(int), typeof(Owner), new FrameworkPropertyMetadata(0, Overrideable));
        var metadata = new FrameworkPropertyMetadata { Inherits = false, Journal = false, OverridesInheritanceBehavior = false, SubPropertiesDoNotAffectRender = false };
        property.OverrideMetadata(typeof(DerivedOwner), metadata);
        Require(!metadata.Inherits && !metadata.Journal && !metadata.OverridesInheritanceBehavior && !metadata.SubPropertiesDoNotAffectRender, "An explicitly false overrideable flag was restored true.");
        return Success;
    }

    /// <summary>Exercises actual inherited context with a coercion-only metadata override.</summary>
    public static int ProbeImplicitFceInheritance()
    {
        var metadata = new FrameworkPropertyMetadata { CoerceValueCallback = static (_, value) => value };
        FrameworkContentElement.DataContextProperty.OverrideMetadata(typeof(InheritedElement), metadata);
        var child = new InheritedElement();
        var context = new object();
        var owner = new ContentControl { DataContext = context };
        var events = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) =>
        {
            if (ReferenceEquals(args.NewValue, context))
            {
                events.Add(args);
            }
        };
        owner.Content = child;
        Require(metadata.Inherits && ReferenceEquals(child.DataContext, context) && events.Count == 1, "A coercion-only override lost inherited context or its first event.");
        owner.Content = null;
        return Success;
    }

    /// <summary>Checks a real explicit false override stops context inheritance.</summary>
    public static int ProbeExplicitFalseFceInheritance()
    {
        var metadata = new FrameworkPropertyMetadata { Inherits = false };
        FrameworkContentElement.DataContextProperty.OverrideMetadata(typeof(NonInheritedElement), metadata);
        var child = new NonInheritedElement();
        var owner = new ContentControl { DataContext = new object(), Content = child };
        Require(!metadata.Inherits && child.DataContext is null && ReferenceEquals(child.Parent, owner), "Explicit false metadata did not stop context inheritance.");
        owner.Content = null;
        return Success;
    }

    /// <summary>Exercises the actual protected merge/apply extension points and inherited sealing getter.</summary>
    public static int ProbeFrameworkSubclass()
    {
        var callbacks = new List<string>();
        var original = new ObservedMetadata { DefaultValue = 3, PropertyChangedCallback = (_, _) => callbacks.Add("base") };
        var property = DependencyProperty.Register("SubclassExtension", typeof(int), typeof(Owner), original);
        Require(original.Sealed && original.ApplyCount == 1, "Metadata was not applied and sealed.");
        var metadata = new ObservedMetadata { PropertyChangedCallback = (_, _) => callbacks.Add("derived") };
        property.OverrideMetadata(typeof(DerivedOwner), metadata);
        new DerivedOwner().SetValue(property, 4);
        Require(metadata.Merged && metadata.Sealed && metadata.ApplyCount == 1 && Equals(metadata.DefaultValue, 3) && callbacks.SequenceEqual(["base", "derived"]), "Protected metadata hooks did not compose base merging and callbacks.");
        return Success;
    }

    /// <summary>Requires the documented rejection of Default as the default source trigger.</summary>
    public static int ProbeTriggerValidation()
    {
        var metadata = new FrameworkPropertyMetadata();
        Reject<ArgumentException>(() => metadata.DefaultUpdateSourceTrigger = UpdateSourceTrigger.Default);
        metadata.DefaultUpdateSourceTrigger = UpdateSourceTrigger.LostFocus;
        Require(metadata.DefaultUpdateSourceTrigger == UpdateSourceTrigger.LostFocus, "Valid explicit source trigger was lost.");
        return Success;
    }

    /// <summary>Inspects the public read-only identity during the actual protected application hook.</summary>
    public static int ObserveReadOnlyOnApply()
    {
        var metadata = new ObservedMetadata { DefaultValue = 0 };
        var key = DependencyProperty.RegisterReadOnly("ReadOnlyApplication", typeof(int), typeof(Owner), metadata);
        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Public observations during and after read-only registration; report-only marker.", duringReadOnly = metadata.ReadOnlyDuringApply, duringBindingAllowed = metadata.BindingAllowedDuringApply, afterReadOnly = key.DependencyProperty.ReadOnly, afterBindingAllowed = metadata.IsDataBindingAllowed }));
        return Success;
    }

    /// <summary>Reports constructor/assignment distinctions without claiming unspecified native policies.</summary>
    public static int ObserveOmissionVariants()
    {
        var property = DependencyProperty.Register("OmissionVariants", typeof(string), typeof(Owner), new FrameworkPropertyMetadata("base", FrameworkPropertyMetadataOptions.Inherits) { DefaultUpdateSourceTrigger = UpdateSourceTrigger.LostFocus });
        FrameworkPropertyMetadata[] variants = [new(), new((object?)null), new(null, FrameworkPropertyMetadataOptions.None), new() { Inherits = false }, new(null, FrameworkPropertyMetadataOptions.Inherits), new() { DefaultUpdateSourceTrigger = UpdateSourceTrigger.Explicit }];
        Type[] owners = [typeof(VariantA), typeof(VariantB), typeof(VariantC), typeof(VariantD), typeof(VariantE), typeof(VariantF)];
        string[] labels = ["parameterless-untouched", "object-null", "flags-none", "explicit-false", "flags-inherits", "explicit-trigger"];
        var rows = new List<object>();
        for (var index = 0; index < variants.Length; index++)
        {
            var metadata = variants[index];
            var before = new { metadata.Inherits, metadata.DefaultValue, trigger = metadata.DefaultUpdateSourceTrigger.ToString() };
            property.OverrideMetadata(owners[index], metadata);
            Owner instance = index switch { 0 => new VariantA(), 1 => new VariantB(), 2 => new VariantC(), 3 => new VariantD(), 4 => new VariantE(), _ => new VariantF() };
            rows.Add(new { label = labels[index], before, after = new { metadata.Inherits, metadata.DefaultValue, trigger = metadata.DefaultUpdateSourceTrigger.ToString() }, effectiveValue = instance.GetValue(property) });
        }

        Console.WriteLine(JsonSerializer.Serialize(new { scope = "Public metadata observations; marker only means report completed, not all policies matched.", rows }));
        return Success;
    }

    private static void Reject<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ObservedMetadata : FrameworkPropertyMetadata
    {
        internal bool Sealed => IsSealed;
        internal bool Merged { get; private set; }
        internal int ApplyCount { get; private set; }
        internal bool ReadOnlyDuringApply { get; private set; }
        internal bool BindingAllowedDuringApply { get; private set; }

        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            base.Merge(baseMetadata, dp);
            Merged = true;
        }

        protected override void OnApply(DependencyProperty dp, Type targetType)
        {
            base.OnApply(dp, targetType);
            ReadOnlyDuringApply = dp.ReadOnly;
            BindingAllowedDuringApply = IsDataBindingAllowed;
            ApplyCount++;
        }
    }

    private class Owner : DependencyObject;
    private sealed class DerivedOwner : Owner;
    private sealed class VariantA : Owner;
    private sealed class VariantB : Owner;
    private sealed class VariantC : Owner;
    private sealed class VariantD : Owner;
    private sealed class VariantE : Owner;
    private sealed class VariantF : Owner;
    private sealed class InheritedElement : FrameworkContentElement;
    private sealed class NonInheritedElement : FrameworkContentElement;
}
