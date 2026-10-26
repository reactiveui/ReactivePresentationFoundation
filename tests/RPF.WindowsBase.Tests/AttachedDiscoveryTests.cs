// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks attached enumeration against the native descriptor314 matrix.</summary>
[NotInParallel]
public sealed class AttachedDiscoveryTests
{
    /// <summary>Default discovery combines attachment validity with explicit local ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultDiscoveryIncludesDefaultValuedLocalAssignments()
    {
        _ = DiscoveryOwner.OpenProperty;
        var owner = new DiscoveryTarget();
        await Assert.That(Names(owner, null)).IsEqualTo("DiscoveryOwner.Allowed");
        owner.SetValue(DiscoveryOwner.OpenProperty, 0);
        owner.SetValue(DiscoveryOwner.NullProperty, null);
        owner.SetValue(DiscoveryOwner.HiddenProperty, 1);
        await Assert.That(Names(owner, null)).IsEqualTo("DiscoveryOwner.Allowed,DiscoveryOwner.Null,DiscoveryOwner.Open");
        await Assert.That(Names(owner, PropertyFilterOptions.SetValues)).IsEqualTo("DiscoveryOwner.Null,DiscoveryOwner.Open");
        owner.ClearValue(DiscoveryOwner.OpenProperty);
        owner.ClearValue(DiscoveryOwner.NullProperty);
        await Assert.That(Names(owner, null)).IsEqualTo("DiscoveryOwner.Allowed");
    }

    /// <summary>Extended filters use category unions without CLR serialization callbacks.</summary>
    /// <param name="filter">The selected native categories.</param>
    /// <param name="expected">The native property names before local assignments.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PropertyFilterOptions.None, "")]
    [Arguments(PropertyFilterOptions.Invalid, "DiscoveryOwner.Null,DiscoveryOwner.Open")]
    [Arguments(PropertyFilterOptions.Valid, "DiscoveryOwner.Allowed")]
    [Arguments(PropertyFilterOptions.SetValues, "")]
    [Arguments(PropertyFilterOptions.UnsetValues, "DiscoveryOwner.Allowed,DiscoveryOwner.Null,DiscoveryOwner.Open")]
    [Arguments(PropertyFilterOptions.All, "DiscoveryOwner.Allowed,DiscoveryOwner.Null,DiscoveryOwner.Open")]
    [Arguments(PropertyFilterOptions.SetValues | PropertyFilterOptions.UnsetValues, "DiscoveryOwner.Allowed,DiscoveryOwner.Null,DiscoveryOwner.Open")]
    public async Task ExtendedFilterCategoriesMatchNative(PropertyFilterOptions filter, string expected)
    {
        _ = DiscoveryOwner.OpenProperty;
        await Assert.That(Names(new DiscoveryTarget(), filter)).IsEqualTo(expected);
    }

    /// <summary>Ordinary queries retain native null-component failure for an uncombined unset filter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryUnsetFilterRetainsNativeFailure()
    {
        _ = DiscoveryTarget.ValueProperty;
        await Assert.That(static () => TypeDescriptor.GetProperties(new DiscoveryTarget(), [new PropertyFilterAttribute(PropertyFilterOptions.UnsetValues)]))
            .Throws<ArgumentNullException>();
        await Assert.That(TypeDescriptor.GetProperties(typeof(DiscoveryTarget), [new PropertyFilterAttribute(PropertyFilterOptions.SetValues)]).Count).IsEqualTo(0);
    }

    /// <summary>Attachment groups union explicit types while attribute conditions retain the implicit getter constraint.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrowsabilityGroupsMatchNative()
    {
        _ = PolicyOwner.TaggedProperty;
        var target = new DiscoveryTarget();
        var properties = TypeDescriptor.GetProvider(target).GetExtendedTypeDescriptor(target)!.GetProperties();
        await Assert.That(properties["PolicyOwner.Tagged"]).IsNotNull();
        await Assert.That(properties["PolicyOwner.Union"]).IsNotNull();
        var other = new DependencyObject();
        var foreign = TypeDescriptor.GetProvider(other).GetExtendedTypeDescriptor(other)!.GetProperties();
        await Assert.That(foreign["PolicyOwner.Tagged"]).IsNull();
        await Assert.That(foreign["PolicyOwner.Union"]).IsNotNull();
    }

    /// <summary>A successful registration invalidates the inventory without requiring component refresh.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LateRegistrationAppearsWithoutRefresh()
    {
        var owner = new DiscoveryTarget();
        var extended = TypeDescriptor.GetProvider(owner).GetExtendedTypeDescriptor(owner)!;
        await Assert.That(extended.GetProperties()["PolicyOwner.Later"]).IsNull();
        var property = DependencyProperty.RegisterAttached("Later", typeof(int), typeof(PolicyOwner));
        owner.SetValue(property, 1);
        var descriptor = extended.GetProperties()["PolicyOwner.Later"]!;
        await Assert.That(descriptor).IsNotNull();
        await Assert.That(descriptor.GetValue(owner)).IsEqualTo(1);
    }

    /// <summary>Reads just this fixture's extended properties, independently of other registrations.</summary>
    /// <param name="owner">The associated target.</param>
    /// <param name="filter">The requested filter, or the native default.</param>
    /// <returns>Ordinally sorted fixture property names.</returns>
    private static string Names(DependencyObject owner, PropertyFilterOptions? filter)
    {
        var attributes = filter.HasValue ? new Attribute[] { new PropertyFilterAttribute(filter.Value) } : null;
        var properties = TypeDescriptor.GetProvider(owner).GetExtendedTypeDescriptor(owner)!.GetProperties(attributes);
        List<string> names = [];
        foreach (PropertyDescriptor property in properties)
        {
            if (property.Name.StartsWith("DiscoveryOwner.", StringComparison.Ordinal))
            {
                names.Add(property.Name);
            }
        }

        names.Sort(StringComparer.Ordinal);
        return string.Join(",", names);
    }

    /// <summary>Public accessor shapes determining attached visibility.</summary>
    public static class DiscoveryOwner
    {
        /// <summary>The registration with no attachment predicate.</summary>
        public static readonly DependencyProperty OpenProperty = DependencyProperty.RegisterAttached("Open", typeof(int), typeof(DiscoveryOwner));

        /// <summary>The registration valid on this target type.</summary>
        public static readonly DependencyProperty AllowedProperty = DependencyProperty.RegisterAttached("Allowed", typeof(int), typeof(DiscoveryOwner));

        /// <summary>The explicit-null registration.</summary>
        public static readonly DependencyProperty NullProperty = DependencyProperty.RegisterAttached("Null", typeof(string), typeof(DiscoveryOwner));

        /// <summary>The registration without an exposable accessor.</summary>
        public static readonly DependencyProperty HiddenProperty = DependencyProperty.RegisterAttached("Hidden", typeof(int), typeof(DiscoveryOwner));

        /// <summary>Gets the unconditionally invalid attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The stored value.</returns>
        public static int GetOpen(DependencyObject owner) => (int)owner.GetValue(OpenProperty);

        /// <summary>Gets the valid attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The stored value.</returns>
        [AttachedPropertyBrowsableForType(typeof(DiscoveryTarget))]
        public static int GetAllowed(DependencyObject owner) => (int)owner.GetValue(AllowedProperty);

        /// <summary>Gets the nullable attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The stored value.</returns>
        public static string? GetNull(DependencyObject owner) => (string?)owner.GetValue(NullProperty);
    }

    /// <summary>Independent attachment policy groups.</summary>
    public static class PolicyOwner
    {
        /// <summary>The registration with an implicit parameter constraint.</summary>
        public static readonly DependencyProperty TaggedProperty = DependencyProperty.RegisterAttached("Tagged", typeof(int), typeof(PolicyOwner));

        /// <summary>The registration with an explicit type union.</summary>
        public static readonly DependencyProperty UnionProperty = DependencyProperty.RegisterAttached("Union", typeof(int), typeof(PolicyOwner));

        /// <summary>Exposes a getter before its registration exists; descriptor storage bypasses this projection.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The deliberately different CLR projection.</returns>
        [AttachedPropertyBrowsableForType(typeof(DiscoveryTarget))]
        public static int GetLater(DependencyObject owner) => 0;

        /// <summary>Gets the attribute-constrained attached value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The stored value.</returns>
        [AttachedPropertyBrowsableWhenAttributePresent(typeof(DescriptionAttribute))]
        public static int GetTagged(DiscoveryTarget owner) => (int)owner.GetValue(TaggedProperty);

        /// <summary>Gets the union-constrained attached value.</summary>
        /// <param name="owner">The nominal target ignored by native descriptor storage.</param>
        /// <returns>The stored value.</returns>
        [AttachedPropertyBrowsableForType(typeof(DiscoveryTarget))]
        [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
        public static int GetUnion(DiscoveryTarget owner) => (int)owner.GetValue(UnionProperty);
    }

    /// <summary>The ordinary component exposing a direct dependency property.</summary>
    [Description("Tagged target")]
    public sealed class DiscoveryTarget : DependencyObject
    {
        /// <summary>The direct identity used by ordinary state filters.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(DiscoveryTarget));

        /// <summary>Gets or sets the direct value.</summary>
        public int Value
        {
            get => (int)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }
    }
}
