// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies generated input-scope assignments and diagnostics.</summary>
public sealed class InputScopeCompilerTests
{
    /// <summary>The source path used by generated diagnostics.</summary>
    private const string SourcePath = "InputScope.xaml";

    /// <summary>Literal and attached properties use portable converters and the appropriate value layer.</summary>
    /// <param name="template">Whether values belong to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmitsLiteralAndAttachedScope(bool template)
    {
        var source = XamlDocument.Parse("""
            <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" InputScope="Number">
              <TextBox InputMethod.InputScope="EmailSmtpAddress" />
            </StackPanel>
            """);
        var emitter = new XamlEmitter(new(SourcePath));
        _ = emitter.Emit(source, null, template);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("InputScopeConverter().ConvertFromInvariantString(\"Number\")");
        await Assert.That(generated).Contains("InputScopeConverter().ConvertFromInvariantString(\"EmailSmtpAddress\")");
        await Assert.That(generated).Contains(template ? ".SetTemplateValue(" : ".SetValue(");
        await Assert.That(generated).Contains("global::System.Windows.Input.InputMethod.InputScopeProperty");
    }

    /// <summary>Nested declarations construct typed lists and preserve text-only phrases.</summary>
    /// <param name="template">Whether values belong to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmitsNestedScopeCollections(bool template)
    {
        var source = XamlDocument.Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.InputScope>
                <InputScope RegularExpression="[0-9]+" SrgsMarkup="grammar" xmlns:i="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                  <InputScope.Names><InputScopeName NameValue="Digits" /><InputScopeName /></InputScope.Names>
                  <InputScope.PhraseList>
                    <InputScopePhrase Name="123" />
                    <InputScopePhrase>456</InputScopePhrase>
                    <InputScopePhrase />
                  </InputScope.PhraseList>
                </InputScope>
              </TextBox.InputScope>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new(SourcePath));
        _ = emitter.Emit(source, null, template);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Input.InputScope()");
        await Assert.That(generated).Contains(".RegularExpression = \"[0-9]\\u002B\";");
        await Assert.That(generated).Contains(".SrgsMarkup = \"grammar\";");
        await Assert.That(generated).Contains("InputScopeNameConverter().ConvertFromInvariantString(\"Digits\")");
        await Assert.That(generated).Contains("new global::System.Windows.Input.InputScopeName()");
        await Assert.That(generated).Contains("InputScopePhrase { Name = \"123\" }");
        await Assert.That(generated).Contains("InputScopePhrase { Name = \"456\" }");
        await Assert.That(generated).Contains("InputScopePhrase { Name = null }");
        await Assert.That(generated).Contains(template ? ".SetTemplateValue(" : ".SetValue(");
    }

    /// <summary>Malformed scope declarations produce located compiler diagnostics.</summary>
    /// <param name="declaration">The invalid declaration.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<Border />")]
    [Arguments("<InputScope Unknown='value' />")]
    [Arguments("<InputScope><InputScope.Unknown /></InputScope>")]
    [Arguments("<InputScope><InputScope.Names><InputScopePhrase /></InputScope.Names></InputScope>")]
    [Arguments("<InputScope><InputScope.Names><InputScopeName Unknown='x' /></InputScope.Names></InputScope>")]
    [Arguments("<InputScope><InputScope.PhraseList><InputScopePhrase><Border /></InputScopePhrase></InputScope.PhraseList></InputScope>")]
    public async Task RejectsMalformedScope(string declaration)
    {
        var source = XamlDocument.Parse($"""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.InputScope>{declaration}</TextBox.InputScope>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new(SourcePath));
        await Assert.That(() => emitter.Emit(source, null, false)).Throws<InvalidDataException>();
    }
}
