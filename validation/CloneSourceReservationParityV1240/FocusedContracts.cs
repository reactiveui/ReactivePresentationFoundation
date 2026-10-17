using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;
using TUnit.Assertions;
using TUnit.Core;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace CloneSourceReservationParityV1240;

[NotInParallel]
public sealed class FocusedContracts
{
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task DirectProtectedCoreRegistersTargetForSelfReference(int kind)
    {
        var source = new Probe();
        source.SetValue(Probe.FirstProperty, 17);
        source.SetValue(Probe.LinkProperty, source);
        var target = new Probe();
        target.CopyFrom(source, kind);
        var value = target.GetValue(Probe.FirstProperty);
        var self = ReferenceEquals(target.GetValue(Probe.LinkProperty), target);
        var sourceSelf = ReferenceEquals(source.GetValue(Probe.LinkProperty), source);
        var mutable = !target.IsFrozen;
        await Assert.That(value).IsEqualTo(17);
        await Assert.That(self).IsTrue();
        await Assert.That(sourceSelf).IsTrue();
        await Assert.That(mutable).IsTrue();
    }

    [Test]
    public async Task DifferentProtectedCoreKindRestoresOuterCloneSession()
    {
        var nestedSource = new Probe();
        nestedSource.Style(Probe.FirstProperty, 23);
        var nestedTarget = new Probe();
        var source = new Probe();
        source.SetValue(Probe.FirstProperty, 7);
        source.SetValue(Probe.LinkProperty, source);
        source.BeforeBase = () => nestedTarget.CopyFrom(nestedSource, 1);
        var clone = (Probe)source.Clone();
        var nestedValue = nestedTarget.GetValue(Probe.FirstProperty);
        var outerValue = clone.GetValue(Probe.FirstProperty);
        var outerSelf = ReferenceEquals(clone.GetValue(Probe.LinkProperty), clone);
        await Assert.That(nestedValue).IsEqualTo(23);
        await Assert.That(outerValue).IsEqualTo(7);
        await Assert.That(outerSelf).IsTrue();
    }

    [Test]
    public async Task ThrowingDirectCoreReleasesSessionForNextCopy()
    {
        var source = new Probe();
        source.SetValue(Probe.FirstProperty, 11);
        var target = new Probe { OnFirst = () => throw new ApplicationException("copy callback") };
        Exception? failure = null;
        try
        {
            target.CopyFrom(source, 0);
        }
        catch (ApplicationException error)
        {
            failure = error;
        }

        source.SetValue(Probe.FirstProperty, 29);
        var next = (Probe)source.Clone();
        var nextValue = next.GetValue(Probe.FirstProperty);
        var distinct = !ReferenceEquals(target, next);
        await Assert.That(failure?.Message).IsEqualTo("copy callback");
        await Assert.That(nextValue).IsEqualTo(29);
        await Assert.That(distinct).IsTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrderedCallbacksReadLiveValuesAndKeepInitialPropertyIdentities(bool current)
    {
        var source = new Probe();
        if (current)
        {
            source.Style(Probe.FirstProperty, 1);
            source.Style(Probe.LaterProperty, 2);
            source.Inherit(Probe.InheritedProperty, 3);
        }
        else
        {
            source.SetValue(Probe.FirstProperty, 1);
            source.SetValue(Probe.LaterProperty, 2);
        }

        var callbackCount = 0;
        source.OnFirstForCopy = () =>
        {
            callbackCount++;
            if (current)
            {
                source.ClearStyle(Probe.LaterProperty);
            }
            else
            {
                source.ClearValue(Probe.LaterProperty);
            }

            source.SetValue(Probe.AddedProperty, 41);
        };
        var copy = current ? source.CloneCurrentValue() : source.Clone();
        var first = copy.GetValue(Probe.FirstProperty);
        var laterUnset = ReferenceEquals(copy.ReadLocalValue(Probe.LaterProperty), DependencyProperty.UnsetValue);
        var addedUnset = ReferenceEquals(copy.ReadLocalValue(Probe.AddedProperty), DependencyProperty.UnsetValue);
        var addedSource = source.GetValue(Probe.AddedProperty);
        var inherited = copy.GetValue(Probe.InheritedProperty);
        await Assert.That(first).IsEqualTo(1);
        await Assert.That(laterUnset).IsTrue();
        await Assert.That(addedUnset).IsTrue();
        await Assert.That(addedSource).IsEqualTo(41);
        await Assert.That(inherited).IsEqualTo(current ? 3 : 0);
        await Assert.That(callbackCount).IsEqualTo(1);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task UnmodifiedPublicFactoryDefaultIsCopiedWithoutBecomingLocal(int kind)
    {
        var source = new GeneralTransform3DGroup();
        var originalChildren = source.Children;
        var copy = (GeneralTransform3DGroup)(kind switch
        {
            0 => source.Clone(),
            1 => source.CloneCurrentValue(),
            2 => source.GetAsFrozen(),
            _ => source.GetCurrentValueAsFrozen(),
        });
        var copiedChildren = copy.Children;
        var separate = !ReferenceEquals(originalChildren, copiedChildren);
        var sourceUnset = ReferenceEquals(source.ReadLocalValue(GeneralTransform3DGroup.ChildrenProperty), DependencyProperty.UnsetValue);
        var copyUnset = ReferenceEquals(copy.ReadLocalValue(GeneralTransform3DGroup.ChildrenProperty), DependencyProperty.UnsetValue);
        var frozen = copy.IsFrozen && copiedChildren.IsFrozen;
        var changed = 0;
        if (kind < 2)
        {
            copy.Changed += (_, _) => changed++;
            copiedChildren.Add(new GeneralTransform3DGroup());
        }

        var sourceCount = originalChildren.Count;
        var copyCount = copiedChildren.Count;
        await Assert.That(separate).IsTrue();
        await Assert.That(sourceUnset).IsTrue();
        await Assert.That(copyUnset).IsTrue();
        await Assert.That(frozen).IsEqualTo(kind >= 2);
        await Assert.That(sourceCount).IsEqualTo(0);
        await Assert.That(copyCount).IsEqualTo(kind < 2 ? 1 : 0);
        await Assert.That(changed > 0).IsEqualTo(kind < 2);
    }

    private sealed class Probe : Freezable
    {
        internal static readonly DependencyProperty FirstProperty = DependencyProperty.Register("First", typeof(int), typeof(Probe), new PropertyMetadata(0, (owner, _) => ((Probe)owner).OnFirst?.Invoke()));
        internal static readonly DependencyProperty LaterProperty = DependencyProperty.Register("Later", typeof(int), typeof(Probe), new PropertyMetadata(0));
        internal static readonly DependencyProperty InheritedProperty = DependencyProperty.Register("Inherited", typeof(int), typeof(Probe), new PropertyMetadata(0));
        internal static readonly DependencyProperty AddedProperty = DependencyProperty.Register("Added", typeof(int), typeof(Probe), new PropertyMetadata(0));
        internal static readonly DependencyProperty LinkProperty = DependencyProperty.Register("Link", typeof(Probe), typeof(Probe), new PropertyMetadata(null));

        internal Action? OnFirst { get; set; }

        internal Action? OnFirstForCopy { get; set; }

        internal Action? BeforeBase { get; set; }

        internal void Style(DependencyProperty property, int value) => SetStyleValue(property, value);

        internal void ClearStyle(DependencyProperty property) => ClearStyleValue(property);

        internal void Inherit(DependencyProperty property, int value) => SetInheritedValue(property, value);

        internal void CopyFrom(Probe source, int kind)
        {
            switch (kind)
            {
                case 0: base.CloneCore(source); break;
                case 1: base.CloneCurrentValueCore(source); break;
                case 2: base.GetAsFrozenCore(source); break;
                default: base.GetCurrentValueAsFrozenCore(source); break;
            }
        }

        protected override Freezable CreateInstanceCore() => new Probe { OnFirst = OnFirstForCopy };

        protected override void CloneCore(Freezable sourceFreezable)
        {
            ((Probe)sourceFreezable).BeforeBase?.Invoke();
            base.CloneCore(sourceFreezable);
        }
    }
}
