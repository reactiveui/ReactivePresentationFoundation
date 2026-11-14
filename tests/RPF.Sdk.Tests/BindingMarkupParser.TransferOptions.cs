// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks parsing and diagnostics for XAML Binding markup.</summary>
public sealed partial class BindingMarkupParserTests
{
    /// <summary>Preserves transfer options in both ordinary Binding syntaxes.</summary>
    /// <param name="delay">The valid delay in milliseconds.</param>
    /// <param name="notify">The notification flag value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, "False")]
    [Arguments(250, "True")]
    [Arguments(int.MaxValue, "true")]
    public async Task ParseTransferOptionsPreservesMarkupAndObjectForms(int delay, string notify)
    {
        var markup = _parser.Parse(Attribute($"{{Binding Value, Delay={delay}, NotifyOnSourceUpdated={notify}, NotifyOnTargetUpdated={notify}}}"), ResourceLookup);
        var element = XamlDocument.Parse($"<Binding Path='Value' Delay='{delay}' NotifyOnSourceUpdated='{notify}' NotifyOnTargetUpdated='{notify}' />");
        var objectExpression = _parser.Parse(element, ResourceLookup, allowKey: false);

        await Assert.That(markup).IsEqualTo(objectExpression);
        await Assert.That(markup).Contains($"Delay = {delay}");
        await Assert.That(markup).Contains($"NotifyOnSourceUpdated = {notify.ToLowerInvariant()}");
        await Assert.That(markup).Contains($"NotifyOnTargetUpdated = {notify.ToLowerInvariant()}");
    }

    /// <summary>Rejects invalid transfer options with the XAML location and option name.</summary>
    /// <param name="option">The invalid option assignment.</param>
    /// <param name="detail">The required diagnostic detail.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Delay=-1", "non-negative integer")]
    [Arguments("Delay=2147483648", "non-negative integer")]
    [Arguments("Delay=1.5", "non-negative integer")]
    [Arguments("Delay={StaticResource Delay}", "non-negative integer")]
    [Arguments("NotifyOnSourceUpdated=Sometimes", "'NotifyOnSourceUpdated' requires True or False")]
    [Arguments("NotifyOnTargetUpdated=1", "'NotifyOnTargetUpdated' requires True or False")]
    [Arguments("IsAsync=1", "'IsAsync' requires True or False")]
    public async Task ParseInvalidTransferOptionsReportsSourceDiagnostic(string option, string detail)
    {
        var failure = await Assert.That(() => _parser.Parse(Attribute($"{{Binding Value, {option}}}"), ResourceLookup)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains(DiagnosticPrefix);
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Preserves the asynchronous binding flag in both syntaxes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParseAsyncOptionPreservesMarkupAndObjectForms()
    {
        var markup = _parser.Parse(Attribute("{Binding Value, IsAsync=True}"), ResourceLookup);
        var element = XamlDocument.Parse("<Binding Path='Value' IsAsync='True' />");
        var objectExpression = _parser.Parse(element, ResourceLookup, allowKey: false);

        await Assert.That(markup).IsEqualTo(objectExpression);
        await Assert.That(markup).Contains("IsAsync = true");
    }
}
