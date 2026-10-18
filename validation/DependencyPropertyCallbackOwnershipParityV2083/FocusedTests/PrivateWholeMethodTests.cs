using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

internal static class FixtureNames
{
    internal static string Unique(string scenario) => $"DPFocusedV2083_{scenario}_{Guid.NewGuid():N}";
}

/// <summary>Private argument and omitted-metadata regressions for full changed-method coverage.</summary>
public sealed class PrivateWholeMethodTests
{
    [Test]
    public void OmittedMetadataCreatesOnlyReadOnlyOriginalOwnerSlot()
    {
        var writable = DependencyProperty.Register(FixtureNames.Unique("WritableOmitted"), typeof(int), typeof(Owner), null!);
        Require(ReferenceEquals(writable.GetMetadata(typeof(Owner)), writable.DefaultMetadata), "Writable registration with omitted metadata must share the global default.");
        var firstOverride = new PropertyMetadata(7);
        writable.OverrideMetadata(typeof(Owner), firstOverride);
        Require(ReferenceEquals(writable.GetMetadata(typeof(Owner)), firstOverride), "The first writable original-owner override must be allowed.");
        Require(Equals(new Owner().GetValue(writable), 7), "The override must affect the actual owner default.");

        var key = DependencyProperty.RegisterReadOnly(FixtureNames.Unique("ReadOnlyOmitted"), typeof(int), typeof(Owner), null!);
        var readOnly = key.DependencyProperty;
        var ownerMetadata = readOnly.GetMetadata(typeof(Owner));
        Require(!ReferenceEquals(ownerMetadata, readOnly.DefaultMetadata), "Omitted read-only registration must create a distinct original-owner metadata slot.");
        Require(Equals(ownerMetadata.DefaultValue, 0) && Equals(readOnly.DefaultMetadata.DefaultValue, 0), "Both defaults must retain the generated numeric value.");
        var unused = new PropertyMetadata(9);
        ThrowsExactly<ArgumentException>(() => key.OverrideMetadata(typeof(Owner), unused));
        Require(ReferenceEquals(readOnly.GetMetadata(typeof(Owner)), ownerMetadata), "A duplicate authorized override must retain the first owner slot.");
        unused.DefaultValue = 10;
        var owner = new Owner();
        owner.Assign(key, 3);
        Require(Equals(owner.GetValue(readOnly), 3), "The original returned key must still authorize an actual write.");
    }

    [Test]
    public void OverrideMetadataRejectsNullArgumentsWithoutPublishing()
    {
        var property = DependencyProperty.Register(FixtureNames.Unique("NullOverride"), typeof(int), typeof(Owner));
        var inherited = property.GetMetadata(typeof(DerivedOwner));
        var unused = new PropertyMetadata(1);
        ThrowsExactly<ArgumentNullException>(() => property.OverrideMetadata(null!, unused));
        ThrowsExactly<ArgumentNullException>(() => property.OverrideMetadata(typeof(DerivedOwner), null!));
        Require(ReferenceEquals(property.GetMetadata(typeof(DerivedOwner)), inherited), "Rejected arguments must preserve cached inherited metadata.");
        property.OverrideMetadata(typeof(DerivedOwner), unused);
        Require(ReferenceEquals(property.GetMetadata(typeof(DerivedOwner)), unused), "The rejected null target must not consume metadata or its target slot.");
    }

    [Test]
    public void RegisterCoreRejectsBadArgumentsAndDuplicateOwnerName()
    {
        ThrowsExactly<ArgumentNullException>(() => DependencyProperty.Register(null!, typeof(int), typeof(Owner)));
        ThrowsExactly<ArgumentException>(() => DependencyProperty.Register(string.Empty, typeof(int), typeof(Owner)));
        ThrowsExactly<ArgumentException>(() => DependencyProperty.Register(" \t", typeof(int), typeof(Owner)));
        var name = FixtureNames.Unique("BadArguments");
        ThrowsExactly<ArgumentNullException>(() => DependencyProperty.Register(name, null!, typeof(Owner)));
        ThrowsExactly<ArgumentNullException>(() => DependencyProperty.Register(name, typeof(int), null!));
        var original = DependencyProperty.Register(name, typeof(int), typeof(Owner));
        var unused = new PropertyMetadata(1);
        ThrowsExactly<ArgumentException>(() => DependencyProperty.Register(name, typeof(int), typeof(Owner), unused));
        unused.DefaultValue = 2;
        Require(Equals(new Owner().GetValue(original), 0), "Duplicate registration must retain the original default.");
    }

    [Test]
    public void AddOwnerRejectsExistingMetadataSlotBeforePublishingName()
    {
        var property = DependencyProperty.Register(FixtureNames.Unique("ExistingMetadataSlot"), typeof(int), typeof(Owner));
        var existing = new PropertyMetadata(4);
        property.OverrideMetadata(typeof(AdditionalOwner), existing);
        var unused = new PropertyMetadata(5);
        ThrowsExactly<ArgumentException>(() => property.AddOwner(typeof(AdditionalOwner), unused));
        unused.DefaultValue = 6;
        Require(ReferenceEquals(property.GetMetadata(typeof(AdditionalOwner)), existing), "A duplicate slot must retain its existing metadata.");
        Require(ReferenceEquals(property.AddOwner(typeof(AdditionalOwner), null!), property), "Failed explicit metadata must leave the owner name available for a null metadata alias.");
        Require(Equals(new AdditionalOwner().GetValue(property), 4), "The null alias must preserve the preexisting metadata default.");
    }

    private static void ThrowsExactly<TException>(Action action) where TException : Exception
    {
        try { action(); }
        catch (Exception error)
        {
            if (error.GetType() == typeof(TException)) return;
            throw new InvalidOperationException($"Expected {typeof(TException).Name}; observed {error.GetType().Name}.", error);
        }
        throw new InvalidOperationException($"Expected {typeof(TException).Name}; no exception was thrown.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private class Owner : DependencyObject
    {
        public void Assign(DependencyPropertyKey key, object value) => SetValue(key, value);
    }
    private sealed class DerivedOwner : Owner;
    private sealed class AdditionalOwner : DependencyObject;
}
