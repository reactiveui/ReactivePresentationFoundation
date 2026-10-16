// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Records explicit portable initialization policies pending native edge verification.</summary>
public sealed class RelativeSourceConstructorPolicyTests
{
    /// <summary>Checks irrelevant constructor qualifiers preserve the normal nonancestor state.</summary>
    /// <param name="mode">The selected nonancestor mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RelativeSourceMode.PreviousData)]
    [Arguments(RelativeSourceMode.TemplatedParent)]
    [Arguments(RelativeSourceMode.Self)]
    public async Task PortableConstructorIgnoresIrrelevantQualifiers(RelativeSourceMode mode)
    {
        var normal = new RelativeSource(mode);
        var ignored = new RelativeSource(mode, typeof(Border), -1);
        var ignoredNull = new RelativeSource(mode, null, 0);
        await Assert.That(ignored.Mode).IsEqualTo(mode);
        await Assert.That(ignored.AncestorType).IsEqualTo(normal.AncestorType);
        await Assert.That(ignored.AncestorLevel).IsEqualTo(normal.AncestorLevel);
        await Assert.That(ignoredNull.AncestorType).IsEqualTo(normal.AncestorType);
        await Assert.That(ignoredNull.AncestorLevel).IsEqualTo(normal.AncestorLevel);
        await Assert.That(ignored.ShouldSerializeAncestorType()).IsFalse();
        await Assert.That(ignored.ShouldSerializeAncestorLevel()).IsFalse();
        await Assert.That(() => ignored.AncestorType = typeof(Border)).Throws<InvalidOperationException>();
        await Assert.That(() => ignored.AncestorLevel = 1).Throws<InvalidOperationException>();
    }

    /// <summary>Separates nullable constructor admission from completed ancestor initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableNullAncestorRequiresTypeBeforeFinalization()
    {
        var source = new RelativeSource(RelativeSourceMode.FindAncestor, null, 1);
        await Assert.That(source.AncestorType).IsNull();
        await Assert.That(source.ShouldSerializeAncestorType()).IsFalse();
        await Assert.That(source.ShouldSerializeAncestorLevel()).IsFalse();
        await Assert.That(() => ((ISupportInitialize)source).EndInit()).Throws<InvalidOperationException>();
        source.AncestorType = typeof(Border);
        ((ISupportInitialize)source).BeginInit();
        ((ISupportInitialize)source).EndInit();
        ((ISupportInitialize)source).EndInit();
        await Assert.That(source.ProvideValue(null)).IsSameReferenceAs(source);
    }
}
