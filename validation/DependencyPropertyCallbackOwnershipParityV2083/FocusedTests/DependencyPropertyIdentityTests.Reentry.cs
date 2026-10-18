// Extracted from tests/RPF.WindowsBase.Tests/DependencyPropertyIdentityTests.cs.
// Only the coverageScope.txt reentry test and its original observer are included.
using System.Windows;

namespace RPF.WindowsBase.Tests;

[NotInParallel]
public sealed class DependencyPropertyIdentityTests
{
    [Test]
    public async Task MetadataApplicationObservesStableIdentityDuringReentry()
    {
        var metadata = new IdentityObservingMetadata();
        var property = DependencyProperty.Register(FixtureNames.Unique("Outer"), typeof(int), typeof(DependencyObject), metadata);
        await Assert.That(metadata.ObservedIndex).IsEqualTo(property.GlobalIndex);
        await Assert.That(metadata.CapturedProperties.ContainsKey(property)).IsTrue();
        await Assert.That(metadata.NestedProperty.GlobalIndex == property.GlobalIndex).IsFalse();
    }

    private sealed class IdentityObservingMetadata : System.Windows.PropertyMetadata
    {
        internal int ObservedIndex { get; private set; }
        internal Dictionary<DependencyProperty, object?> CapturedProperties { get; } = [];
        internal DependencyProperty NestedProperty { get; private set; } = null!;

        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            base.OnApply(dp, targetType);
            ObservedIndex = dp.GlobalIndex;
            CapturedProperties.Add(dp, null);
            NestedProperty = DependencyProperty.Register(FixtureNames.Unique("Nested"), typeof(int), typeof(DependencyObject));
        }
    }
}
