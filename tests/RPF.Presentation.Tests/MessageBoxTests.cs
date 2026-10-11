// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the argument validation of the message box before any native dialog is shown.</summary>
public sealed class MessageBoxTests
{
    /// <summary>An undefined value used for every enumeration.</summary>
    private const int Undefined = 99;

    /// <summary>The text shown by every call.</summary>
    private const string Text = "text";

    /// <summary>The caption shown by every call.</summary>
    private const string Caption = "caption";

    /// <summary>Undefined enumeration values are rejected with the parameter WPF names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UndefinedEnumerationsAreRejected()
    {
        var button = await Assert.That(static () => MessageBox.Show(Text, Caption, (MessageBoxButton)Undefined)).Throws<InvalidEnumArgumentException>();
        await Assert.That(button!.ParamName).IsEqualTo("button");

        var icon = await Assert.That(static () => MessageBox.Show(Text, Caption, MessageBoxButton.OK, (MessageBoxImage)1)).Throws<InvalidEnumArgumentException>();
        await Assert.That(icon!.ParamName).IsEqualTo("icon");

        var result = await Assert
            .That(static () => MessageBox.Show(Text, Caption, MessageBoxButton.OK, MessageBoxImage.None, (MessageBoxResult)Undefined))
            .Throws<InvalidEnumArgumentException>();
        await Assert.That(result!.ParamName).IsEqualTo("defaultResult");

        var options = await Assert
            .That(static () => MessageBox.Show(Text, Caption, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, (MessageBoxOptions)1))
            .Throws<InvalidEnumArgumentException>();
        await Assert.That(options!.ParamName).IsEqualTo("options");
    }

    /// <summary>The owner overloads require an owner, and service options cannot have one.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerOverloadsValidateTheOwner()
    {
        await Assert.That(static () => MessageBox.Show((Window)null!, Text)).Throws<ArgumentNullException>();

        var owner = new Window();
        await Assert
            .That(() => MessageBox.Show(owner, Text, Caption, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.ServiceNotification))
            .Throws<ArgumentException>();
        await Assert
            .That(() => MessageBox.Show(owner, Text, Caption, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.DefaultDesktopOnly))
            .Throws<ArgumentException>();
    }
}
