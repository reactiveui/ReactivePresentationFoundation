// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the pinned hierarchical virtualization interface and fixture-only caller compatibility.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Maintainability",
    "SST1471",
    Justification = "Literal contract counts and distinct fixture dimensions identify the pinned API shape and property wiring.")]
public sealed class HierarchicalVirtualizationAndScrollInfoTests
{
    /// <summary>Checks the exact type and declared member counts, without adding implementation members.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InterfaceDeclaresOnlySixPropertiesAndTenAbstractAccessors()
    {
        var type = typeof(IHierarchicalVirtualizationAndScrollInfo);
        const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Controls.Primitives.IHierarchicalVirtualizationAndScrollInfo");
        await Assert.That(type.IsInterface).IsTrue();
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsGenericType).IsFalse();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetProperties(declared).Length).IsEqualTo(6);
        await Assert.That(type.GetMethods(declared).Length).IsEqualTo(10);
        await Assert.That(type.GetFields(declared).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(declared).Length).IsEqualTo(0);
        await Assert.That(type.GetConstructors(declared).Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(declared).Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);

        foreach (var accessor in type.GetMethods(declared))
        {
            await Assert.That(accessor.IsPublic).IsTrue();
            await Assert.That(accessor.IsAbstract).IsTrue();
            await Assert.That(accessor.IsVirtual).IsTrue();
            await Assert.That(accessor.IsSpecialName).IsTrue();
            await Assert.That(accessor.IsStatic).IsFalse();
            await Assert.That(accessor.GetMethodBody()).IsNull();
            await Assert.That(accessor.GetCustomAttributesData().Count).IsEqualTo(0);
        }
    }

    /// <summary>Checks every property type, accessor shape, and canonical setter parameter name.</summary>
    /// <param name="name">The canonical property name.</param>
    /// <param name="propertyType">The canonical property type.</param>
    /// <param name="canWrite">Whether the canonical property exposes a setter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Constraints", typeof(HierarchicalVirtualizationConstraints), true)]
    [Arguments("HeaderDesiredSizes", typeof(HierarchicalVirtualizationHeaderDesiredSizes), false)]
    [Arguments("ItemDesiredSizes", typeof(HierarchicalVirtualizationItemDesiredSizes), true)]
    [Arguments("ItemsHost", typeof(Panel), false)]
    [Arguments("MustDisableVirtualization", typeof(bool), true)]
    [Arguments("InBackgroundLayout", typeof(bool), true)]
    public async Task PropertyMetadataMatchesPinnedContract(string name, Type propertyType, bool canWrite)
    {
        var property = typeof(IHierarchicalVirtualizationAndScrollInfo).GetProperty(name)!;
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That(property.CanRead).IsTrue();
        await Assert.That(property.CanWrite).IsEqualTo(canWrite);
        await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(property.GetRequiredCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(property.GetOptionalCustomModifiers().Length).IsEqualTo(0);
        var getter = property.GetMethod!;
        await Assert.That(getter.Name).IsEqualTo($"get_{name}");
        await Assert.That(getter.ReturnType).IsEqualTo(propertyType);
        await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
        if (!canWrite)
        {
            return;
        }

        var setter = property.SetMethod!;
        var parameter = setter.GetParameters()[0];
        await Assert.That(setter.Name).IsEqualTo($"set_{name}");
        await Assert.That(setter.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(setter.GetParameters().Length).IsEqualTo(1);
        await Assert.That(parameter.Name).IsEqualTo("value");
        await Assert.That(parameter.ParameterType).IsEqualTo(propertyType);
        await Assert.That(parameter.IsOptional).IsFalse();
        await Assert.That(parameter.HasDefaultValue).IsFalse();
    }

    /// <summary>Checks the reference-returning property retains the pinned oblivious nullability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemsHostRetainsObliviousNullability()
    {
        var property = typeof(IHierarchicalVirtualizationAndScrollInfo).GetProperty("ItemsHost")!;
        var nullability = new NullabilityInfoContext().Create(property);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(property.GetMethod!.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
    }

    /// <summary>A caller compiles against and uses every accessor through a test-only implementation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859", Justification = "Calling through the public interface is the contract under test.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1415", Justification = "Calling every accessor through the public interface verifies interface compilation and dispatch.")]
    public async Task FixtureCallerReadsAndWritesEveryInterfaceMember()
    {
        var panel = new StackPanel();
        var header = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(2, 3), new Size(41, 53));
        IHierarchicalVirtualizationAndScrollInfo host = new HostFixture(panel, header);
        var constraints = new HierarchicalVirtualizationConstraints(
            new VirtualizationCacheLength(5, 7),
            VirtualizationCacheLengthUnit.Item,
            new Rect(11, 13, 17, 19));
        var items = new HierarchicalVirtualizationItemDesiredSizes(
            new Size(23, 29),
            new Size(31, 37),
            new Size(41, 43),
            new Size(47, 53),
            new Size(59, 61),
            new Size(67, 71),
            new Size(73, 79),
            new Size(83, 89));

        host.Constraints = constraints;
        host.ItemDesiredSizes = items;
        host.MustDisableVirtualization = true;
        host.InBackgroundLayout = true;

        await Assert.That(ReferenceEquals(host.ItemsHost, panel)).IsTrue();
        await Assert.That(host.HeaderDesiredSizes).IsEqualTo(header);
        await Assert.That(host.Constraints.CacheLength).IsEqualTo(constraints.CacheLength);
        await Assert.That(host.Constraints.CacheLengthUnit).IsEqualTo(VirtualizationCacheLengthUnit.Item);
        await Assert.That(host.Constraints.Viewport).IsEqualTo(constraints.Viewport);
        await Assert.That(host.ItemDesiredSizes).IsEqualTo(items);
        await Assert.That(host.MustDisableVirtualization).IsTrue();
        await Assert.That(host.InBackgroundLayout).IsTrue();

        host.Constraints = default;
        host.ItemDesiredSizes = default;
        host.MustDisableVirtualization = false;
        host.InBackgroundLayout = false;
        await Assert.That(host.Constraints.Viewport).IsEqualTo(default(Rect));
        await Assert.That(host.ItemDesiredSizes).IsEqualTo(default(HierarchicalVirtualizationItemDesiredSizes));
        await Assert.That(host.MustDisableVirtualization).IsFalse();
        await Assert.That(host.InBackgroundLayout).IsFalse();
        await Assert.That(ReferenceEquals(host.ItemsHost, panel)).IsTrue();
        await Assert.That(host.HeaderDesiredSizes).IsEqualTo(header);
    }

    /// <summary>Stores values solely to exercise interface compilation and dispatch; it performs no layout.</summary>
    private sealed class HostFixture : IHierarchicalVirtualizationAndScrollInfo
    {
        /// <summary>Initializes a new instance of the <see cref="HostFixture"/> class.</summary>
        /// <param name="itemsHost">The fixture panel.</param>
        /// <param name="headerDesiredSizes">The fixture header sizes.</param>
        public HostFixture(Panel itemsHost, HierarchicalVirtualizationHeaderDesiredSizes headerDesiredSizes)
        {
            ItemsHost = itemsHost;
            HeaderDesiredSizes = headerDesiredSizes;
        }

        /// <inheritdoc/>
        public HierarchicalVirtualizationConstraints Constraints { get; set; }

        /// <inheritdoc/>
        public HierarchicalVirtualizationHeaderDesiredSizes HeaderDesiredSizes { get; }

        /// <inheritdoc/>
        public HierarchicalVirtualizationItemDesiredSizes ItemDesiredSizes { get; set; }

        /// <inheritdoc/>
        public Panel ItemsHost { get; }

        /// <inheritdoc/>
        public bool MustDisableVirtualization { get; set; }

        /// <inheritdoc/>
        public bool InBackgroundLayout { get; set; }
    }
}
