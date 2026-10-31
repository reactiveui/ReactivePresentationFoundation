// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using MS.Internal;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that invalid content type strings raise the exception types and WPF messages of the internal content type.</summary>
public sealed class ContentTypeInternalParityValidationTests
{
    /// <summary>A null string raises ArgumentNullException for the contentType parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullStringRaisesArgumentNullExceptionForContentTypeParameter()
    {
        var exception = await Assert.That(static () => new ContentType(null!)).ThrowsExactly<ArgumentNullException>();

        await Assert.That(exception?.ParamName).IsEqualTo("contentType");
    }

    /// <summary>Leading or trailing linear white space raises ArgumentException with the WPF message.</summary>
    /// <param name="value">The content type string to parse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(" text/xml")]
    [Arguments("\ttext/xml")]
    [Arguments("text/xml ")]
    [Arguments("text/xml\n")]
    [Arguments("text/xml\r\n")]
    public async Task LeadingOrTrailingLinearWhiteSpaceIsRejected(string value)
    {
        var exception = await Assert.That(() => new ContentType(value)).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.LeadingTrailingLwsMessage);
    }

    /// <summary>A carriage return without an adjacent line feed raises ArgumentException with the WPF message.</summary>
    /// <param name="value">The content type string to parse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("text\r/xml")]
    [Arguments("text/xml; a=b\rc=d")]
    public async Task BareCarriageReturnIsRejected(string value)
    {
        var exception = await Assert.That(() => new ContentType(value)).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidLinearWhiteSpaceCharacterMessage);
    }

    /// <summary>A string without exactly one slash raises ArgumentException with the WPF type/subtype message.</summary>
    /// <param name="value">The content type string to parse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("textxml")]
    [Arguments("text/xml/extra")]
    [Arguments("text/xml/")]
    public async Task MissingOrExtraSlashIsRejected(string value)
    {
        var exception = await Assert.That(() => new ContentType(value)).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidTypeSubTypeMessage);
    }

    /// <summary>
    /// A type, subtype, or parameter name that is empty or has a character outside the token grammar raises ArgumentException
    /// with the WPF token message. An unquoted value with such a character is rejected the same way.
    /// </summary>
    /// <param name="value">The content type string to parse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("/xml")]
    [Arguments("text/")]
    [Arguments("te@xt/xml")]
    [Arguments("text/x ml")]
    [Arguments("text/x(ml)")]
    [Arguments("text/x\"ml\"")]
    [Arguments("text/xml; a b=c")]
    [Arguments("text/xml; a(b)=c")]
    [Arguments("text/xml; a=b c")]
    [Arguments("text/xml; a=b=c")]
    public async Task InvalidTokenIsRejected(string value)
    {
        var exception = await Assert.That(() => new ContentType(value)).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidTokenMessage);
    }

    /// <summary>A semicolon with no parameter after it raises ArgumentException with the WPF message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SemicolonWithoutParameterIsRejected()
    {
        var exception = await Assert.That(static () => new ContentType("text/xml;")).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.ExpectingParameterValuePairsMessage);
    }

    /// <summary>A parameter without an equals sign, or with an empty name or value, raises the WPF pair message.</summary>
    /// <param name="value">The content type string to parse.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("text/xml; a")]
    [Arguments("text/xml; =b")]
    [Arguments("text/xml; a=")]
    public async Task ParameterWithoutNameOrValueIsRejected(string value)
    {
        var exception = await Assert.That(() => new ContentType(value)).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidParameterValuePairMessage);
    }

    /// <summary>An empty parameter value raises ArgumentException with the WPF value message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyParameterValueIsRejected()
    {
        var exception = await Assert.That(static () => new ContentType("text/xml; a=;b=c")).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidParameterValueMessage);
    }

    /// <summary>An unterminated quoted value raises ArgumentException with the WPF value message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnterminatedQuotedValueIsRejected()
    {
        var exception = await Assert.That(static () => new ContentType("text/xml; a=\"b")).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidParameterValueMessage);
    }

    /// <summary>A control character inside a quoted value raises ArgumentException with the WPF value message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlCharacterInsideQuotedValueIsRejected()
    {
        var exception = await Assert.That(static () => new ContentType("text/xml; a=\"b\u0001c\"")).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidParameterValueMessage);
    }

    /// <summary>A character of 0xFF or above inside a quoted value is rejected, and 0xFE is accepted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharacterAtOrAbove0xFFInsideQuotedValueIsRejected()
    {
        var exception = await Assert.That(static () => new ContentType("text/xml; a=\"bÿc\"")).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.InvalidParameterValueMessage);

        var accepted = new ContentType("text/xml; a=\"bþc\"");
        await Assert.That(accepted.ToString()).IsEqualTo("text/xml ; a=\"bþc\"");
    }

    /// <summary>Text after a quoted value that is not separated by a semicolon raises the WPF semicolon message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParametersWithoutSemicolonBetweenThemAreRejected()
    {
        var exception = await Assert.That(static () => new ContentType("text/xml; a=\"b\" c=d")).ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(ContentTypeInternalParityHelpers.ExpectingSemicolonMessage);
    }

    /// <summary>A parameter name that appears twice is rejected by the parameter dictionary with ArgumentException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateParameterNameIsRejected()
    {
        await Assert.That(static () => new ContentType("text/xml; a=b; a=c")).ThrowsExactly<ArgumentException>();
    }
}
