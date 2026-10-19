// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the date picker text box is a sealed text box.</summary>
public sealed class DatePickerTextBoxTests
{
    /// <summary>The date picker text box is a sealed text box.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsSealedTextBox()
    {
        await Assert.That(typeof(DatePickerTextBox).IsSealed).IsTrue();
        await Assert.That(new DatePickerTextBox() is TextBox).IsTrue();
    }
}
