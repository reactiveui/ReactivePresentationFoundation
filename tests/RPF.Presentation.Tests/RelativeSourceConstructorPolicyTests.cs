// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF source-derived constructor qualifier policies.</summary>
public sealed class RelativeSourceConstructorPolicyTests
{
    /// <summary>Checks nonancestor constructors accept only the no-op qualifiers.</summary>
    /// <param name="mode">The selected nonancestor mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RelativeSourceMode.PreviousData)]
    [Arguments(RelativeSourceMode.TemplatedParent)]
    [Arguments(RelativeSourceMode.Self)]
    public async Task NonancestorConstructorRejectsNonDefaultQualifiers(RelativeSourceMode mode)
    {
        var normal = new RelativeSource(mode);
        var source = new RelativeSource(mode, null, 0);
        source.AncestorType = null;
        source.AncestorLevel = 0;
        await Assert.That(source.Mode).IsEqualTo(mode);
        await Assert.That(source.AncestorType).IsEqualTo(normal.AncestorType);
        await Assert.That(source.AncestorLevel).IsEqualTo(normal.AncestorLevel);
        await Assert.That(source.ShouldSerializeAncestorType()).IsFalse();
        await Assert.That(source.ShouldSerializeAncestorLevel()).IsFalse();
        await Assert.That(() => new RelativeSource(mode, typeof(Border), 0)).Throws<InvalidOperationException>();
        await Assert.That(() => new RelativeSource(mode, null, -1)).Throws<InvalidOperationException>();
        await Assert.That(() => source.AncestorType = typeof(Border)).Throws<InvalidOperationException>();
        await Assert.That(() => source.AncestorLevel = 1).Throws<InvalidOperationException>();
    }

    /// <summary>Separates nullable constructor admission from completed ancestor initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAncestorRequiresTypeBeforeFinalization()
    {
        var source = new RelativeSource(RelativeSourceMode.FindAncestor, null, 1);
        await Assert.That(source.AncestorType).IsNull();
        await Assert.That(source.ShouldSerializeAncestorType()).IsTrue();
        await Assert.That(source.ShouldSerializeAncestorLevel()).IsTrue();
        await Assert.That(() => ((ISupportInitialize)source).EndInit()).Throws<InvalidOperationException>();
        source.AncestorType = typeof(Border);
        ((ISupportInitialize)source).BeginInit();
        ((ISupportInitialize)source).EndInit();
        ((ISupportInitialize)source).EndInit();
        await Assert.That(source.ProvideValue(null)).IsSameReferenceAs(source);
    }
}
