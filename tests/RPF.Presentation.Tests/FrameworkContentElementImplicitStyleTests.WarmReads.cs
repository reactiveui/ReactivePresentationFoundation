// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks implicit content styles through real document ownership and public value APIs.</summary>
public sealed partial class FrameworkContentElementImplicitStyleTests
{
    /// <summary>Repeated reads must not prevent later resource, local-style, or ownership changes from taking effect.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WarmStyleReadsFollowResourceAndOwnershipChanges()
    {
        const int warmReadCount = 4;
        var run = new Run();
        var firstParent = new Paragraph(run);
        firstParent.Resources[typeof(Run)] = CreateStyle(FirstSize);
        for (var index = 0; index < warmReadCount; index++)
        {
            await Assert.That(run.FontSize).IsEqualTo(FirstSize);
        }

        firstParent.Resources[typeof(Run)] = CreateStyle(SecondSize);
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
        run.Style = null;
        await Assert.That(run.Style).IsNull();
        run.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
        _ = firstParent.Inlines.Remove(run);
        var secondParent = new Paragraph(run);
        secondParent.Resources[typeof(Run)] = CreateStyle(FirstSize);
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
    }
}
