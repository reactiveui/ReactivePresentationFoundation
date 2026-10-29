// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF-source-grounded exclusion of unmodified factory defaults from CloneCoreCommon; native runtime execution is unverified.</summary>
public sealed class FreezableFrozenCurrentBindingParityLazyDefaultTests
{
    /// <summary>The copy variant that first returns a frozen result.</summary>
    private const int GetAsFrozenKind = 2;

    /// <summary>The copy variant that freezes current values.</summary>
    private const int GetCurrentValueAsFrozenKind = 3;

    /// <summary>The callback marker for creating the copied owner.</summary>
    private const string OwnerCreateEvent = "owner-create";

    /// <summary>The scalar used to promote a cached child through its Changed event.</summary>
    private const int SourceValue = 17;

    /// <summary>The independent scalar written to a mutable target child.</summary>
    private const int TargetValue = 29;

    /// <summary>Every copy omits cached unmodified defaults, including a cache populated by the source creation callback.</summary>
    /// <param name="kind">Zero for Clone, one for CloneCurrentValue, two for GetAsFrozen, three for GetCurrentValueAsFrozen.</param>
    /// <param name="readDuringCreate">Whether source instance creation first materializes the cached child.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(GetAsFrozenKind, false)]
    [Arguments(GetCurrentValueAsFrozenKind, false)]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(GetAsFrozenKind, true)]
    [Arguments(GetCurrentValueAsFrozenKind, true)]
    public async Task UnmodifiedCachedDefaultIsOmittedUntilTargetRead(int kind, bool readDuringCreate)
    {
        var scenario = new Scenario();
        if (!readDuringCreate)
        {
            scenario.ReadSourceDefault();
        }

        scenario.Events.Clear();
        scenario.Source.OnCreate = () =>
        {
            scenario.Events.Add(OwnerCreateEvent);
            if (!readDuringCreate)
            {
                return;
            }

            scenario.ReadSourceDefault();
        };

        var copy = Copy(scenario.Source, kind);
        var expectedCreation = readDuringCreate ? $"{OwnerCreateEvent},prototype-create" : OwnerCreateEvent;

        // Inspect before reading the target default: a lazy metadata-prototype clone
        // must not conceal an eager clone of the source's already cached instance.
        await Assert.That(string.Join(",", scenario.Events)).IsEqualTo(expectedCreation);
        await Assert.That(scenario.CachedSourceCreates).IsEqualTo(0);
        await AssertDefaultSource(scenario.Source, scenario.Property);
        await AssertDefaultSource(copy, scenario.Property);
        await Assert.That(copy.IsFrozen).IsEqualTo(kind >= GetAsFrozenKind);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();
        await Assert.That(scenario.CachedSource!.IsFrozen).IsFalse();
        await Assert.That(scenario.Source.GetValue(scenario.Property)).IsSameReferenceAs(scenario.CachedSource);

        var targetChild = (Probe)copy.GetValue(scenario.Property);
        var expectedAfterRead = kind >= GetAsFrozenKind ? expectedCreation : $"{expectedCreation},prototype-create";

        await Assert.That(string.Join(",", scenario.Events)).IsEqualTo(expectedAfterRead);
        await Assert.That(scenario.CachedSourceCreates).IsEqualTo(0);
        await Assert.That(ReferenceEquals(targetChild, scenario.CachedSource)).IsFalse();
        await Assert.That(targetChild.Value).IsEqualTo(0);
        await Assert.That(targetChild.IsFrozen).IsEqualTo(kind >= GetAsFrozenKind);
        await Assert.That(ReferenceEquals(targetChild, scenario.Prototype)).IsEqualTo(kind >= GetAsFrozenKind);
        await Assert.That(copy.GetValue(scenario.Property)).IsSameReferenceAs(targetChild);
        await Assert.That(string.Join(",", scenario.Events)).IsEqualTo(expectedAfterRead);
        await AssertDefaultSource(copy, scenario.Property);

        scenario.CachedSource.Value = SourceValue;

        await Assert.That(targetChild.Value).IsEqualTo(0);
        await Assert.That(scenario.Source.ReadLocalValue(scenario.Property)).IsSameReferenceAs(scenario.CachedSource);
        await Assert.That(scenario.Source.GetValue(scenario.Property)).IsSameReferenceAs(scenario.CachedSource);
        if (kind >= GetAsFrozenKind)
        {
            return;
        }

        targetChild.Value = TargetValue;
        await Assert.That(scenario.CachedSource.Value).IsEqualTo(SourceValue);
        await Assert.That(copy.ReadLocalValue(scenario.Property)).IsSameReferenceAs(targetChild);
    }

    /// <summary>Mutation or explicit same-reference assignment makes a cached default local and therefore copyable.</summary>
    /// <param name="kind">The selected public copy variant.</param>
    /// <param name="explicitAssignment">Whether to promote by explicit assignment instead of child mutation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(GetAsFrozenKind, false)]
    [Arguments(GetCurrentValueAsFrozenKind, false)]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(GetAsFrozenKind, true)]
    [Arguments(GetCurrentValueAsFrozenKind, true)]
    public async Task PromotedCachedDefaultIsCopiedAsLocal(int kind, bool explicitAssignment)
    {
        var scenario = new Scenario();
        scenario.ReadSourceDefault();
        var sourceChild = scenario.CachedSource!;
        if (explicitAssignment)
        {
            scenario.Source.SetValue(scenario.Property, sourceChild);
        }
        else
        {
            sourceChild.Value = SourceValue;
        }

        scenario.Events.Clear();
        scenario.Source.OnCreate = () => scenario.Events.Add(OwnerCreateEvent);

        var copy = Copy(scenario.Source, kind);
        var targetChild = (Probe)copy.GetValue(scenario.Property);

        await Assert.That(string.Join(",", scenario.Events)).IsEqualTo($"{OwnerCreateEvent},cached-source-create");
        await Assert.That(scenario.CachedSourceCreates).IsEqualTo(1);
        await Assert.That(ReferenceEquals(sourceChild, targetChild)).IsFalse();
        await Assert.That(ReferenceEquals(scenario.Prototype, targetChild)).IsFalse();
        await Assert.That(copy.ReadLocalValue(scenario.Property)).IsSameReferenceAs(targetChild);
        await Assert.That(copy.ReadValueSource(scenario.Property, out var flags)).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(targetChild.Value).IsEqualTo(explicitAssignment ? 0 : SourceValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(kind >= GetAsFrozenKind);
        await Assert.That(targetChild.IsFrozen).IsEqualTo(kind >= GetAsFrozenKind);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();
        await Assert.That(sourceChild.IsFrozen).IsFalse();
        await Assert.That(scenario.Source.ReadLocalValue(scenario.Property)).IsSameReferenceAs(sourceChild);
        sourceChild.Value = TargetValue;
        await Assert.That(targetChild.Value).IsEqualTo(explicitAssignment ? 0 : SourceValue);
    }

    /// <summary>Checks provenance without invoking the factory getter.</summary>
    /// <param name="owner">The source or copied owner.</param>
    /// <param name="property">The factory property.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDefaultSource(Probe owner, DependencyProperty property)
    {
        await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(owner.ReadValueSource(property, out var flags)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
    }

    /// <summary>Runs one of the four public copy operations.</summary>
    /// <param name="source">The mutable source owner.</param>
    /// <param name="kind">The selected operation.</param>
    /// <returns>The fresh copied owner.</returns>
    private static Probe Copy(Probe source, int kind) => (Probe)(kind switch
    {
        0 => source.Clone(),
        1 => source.CloneCurrentValue(),
        GetAsFrozenKind => source.GetAsFrozen(),
        GetCurrentValueAsFrozenKind => source.GetCurrentValueAsFrozen(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    });

    /// <summary>Separates prototype cloning from copying the cached per-source child.</summary>
    private sealed class Scenario
    {
        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        internal Scenario()
        {
            Prototype.OnCreate = () => Events.Add("prototype-create");
            Prototype.Freeze();
            Property = DependencyProperty.RegisterAttached(
                $"LazyFactory{Guid.NewGuid():N}",
                typeof(Probe),
                typeof(Scenario),
                System.Windows.PropertyMetadata.CreateFreezableDefault(Prototype));
        }

        /// <summary>Gets the sequence of distinguishable instance creation callbacks.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets the immutable metadata default.</summary>
        internal Probe Prototype { get; } = new();

        /// <summary>Gets the source owner.</summary>
        internal Probe Source { get; } = new();

        /// <summary>Gets the unique factory property.</summary>
        internal DependencyProperty Property { get; }

        /// <summary>Gets the source owner's materialized mutable default.</summary>
        internal Probe? CachedSource { get; private set; }

        /// <summary>Gets the number of attempts to copy the cached source instance.</summary>
        internal int CachedSourceCreates { get; private set; }

        /// <summary>Materializes the source default and instruments that exact child independently of its prototype.</summary>
        internal void ReadSourceDefault()
        {
            CachedSource = (Probe)Source.GetValue(Property);
            CachedSource.OnCreate = () =>
            {
                CachedSourceCreates++;
                Events.Add("cached-source-create");
            };
        }
    }

    /// <summary>Provides observable instance creation and a real child mutation that promotes factory defaults.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>The scalar dependency property whose writes raise Changed.</summary>
        private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(Probe), new(0));

        /// <summary>Gets or sets the child scalar.</summary>
        internal int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets or sets the callback associated only with this source instance.</summary>
        internal Action? OnCreate { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            OnCreate?.Invoke();
            return new Probe();
        }
    }
}
