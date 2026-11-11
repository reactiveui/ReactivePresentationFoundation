// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Tests XamlWriter and MarkupWriter.</summary>
public sealed class XamlWriterParityTests
{
    /// <summary>Verifies Save writes the element name and a property value.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SaveWritesElementAndContent()
    {
        var xaml = XamlWriter.Save(new Button { Content = "Hello" });

        await Assert.That(xaml.Contains("Button", StringComparison.Ordinal)).IsTrue();
        await Assert.That(xaml.Contains("Hello", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Verifies Save rejects a null instance.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SaveRejectsNull()
    {
        await Assert.That(static () => XamlWriter.Save(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the markup object reports the instance type.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MarkupObjectReportsType()
    {
        var button = new Button();
        var markup = MarkupWriter.GetMarkupObjectFor(button);

        await Assert.That(markup.ObjectType).IsEqualTo(typeof(Button));
        await Assert.That(markup.Instance).IsSameReferenceAs(button);
    }
}
