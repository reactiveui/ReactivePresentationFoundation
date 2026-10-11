// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how the dependency property helper reports value sources.</summary>
public sealed class DependencyPropertyHelperTests
{
    /// <summary>A property that was never set reports the default source.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UnsetPropertyReportsTheDefaultSource()
    {
        var source = DependencyPropertyHelper.GetValueSource(new TextBlock(), TextBlock.TextProperty);

        await Assert.That(source.BaseValueSource).IsEqualTo(BaseValueSource.Default);
        await Assert.That(source.IsExpression).IsFalse();
    }

    /// <summary>A property set on the element reports the local source.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LocallySetPropertyReportsTheLocalSource()
    {
        var block = new TextBlock { Text = "value" };

        var source = DependencyPropertyHelper.GetValueSource(block, TextBlock.TextProperty);

        await Assert.That(source.BaseValueSource).IsEqualTo(BaseValueSource.Local);
        await Assert.That(source.IsExpression).IsFalse();
    }

    /// <summary>A locally set value is not reported as dynamic.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LocallySetValueIsNotDynamic()
    {
        var block = new TextBlock { Text = "value" };

        await Assert.That(DependencyPropertyHelper.IsTemplatedValueDynamic(block, TextBlock.TextProperty)).IsFalse();
    }

    /// <summary>The helper rejects null arguments.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HelperRejectsNullArguments()
    {
        await Assert.That(static () => DependencyPropertyHelper.GetValueSource(null!, TextBlock.TextProperty)).Throws<ArgumentNullException>();
        await Assert.That(static () => DependencyPropertyHelper.GetValueSource(new TextBlock(), null!)).Throws<ArgumentNullException>();
    }
}
