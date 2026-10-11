// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks argument validation shared by all four registration families.</summary>
public sealed partial class DependencyPropertyMetadataTests
{
    /// <summary>Nonempty whitespace names are accepted verbatim.</summary>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <param name="name">The whitespace-only name unique to this registration family.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, " ")]
    [Arguments(true, false, "\t")]
    [Arguments(false, true, "\r\n")]
    [Arguments(true, true, " \t ")]
    public async Task RegistrationPreservesWhitespaceName(bool attached, bool readOnly, string name)
    {
        var property = RegisterFamily(name, typeof(int), attached, readOnly, null);

        var owner = new OriginalOwner();
        var initial = owner.GetValue(property);
        object? updated = null;
        if (!readOnly)
        {
            owner.SetValue(property, 1);
            updated = owner.GetValue(property);
        }

        await Assert.That(property.Name).IsEqualTo(name);
        await Assert.That(initial).IsEqualTo(0);
        await Assert.That(updated).IsEqualTo(readOnly ? null : 1);
    }

    /// <summary>Null and empty names take precedence over both null types.</summary>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RegistrationChecksNameBeforeTypes(bool attached, bool readOnly)
    {
        var nullName = await Assert.That(() => RegisterFamily(null!, null!, null!, attached, readOnly, null))
            .ThrowsExactly<ArgumentNullException>();
        var emptyName = await Assert.That(() => RegisterFamily(string.Empty, null!, null!, attached, readOnly, null))
            .ThrowsExactly<ArgumentException>();

        await Assert.That(nullName?.ParamName).IsEqualTo("name");
        await Assert.That(emptyName?.ParamName).IsEqualTo("name");
        await Assert.That(emptyName?.Message).IsEqualTo(new ArgumentException("Parameter cannot be a zero-length string.", "name").Message);
    }

    /// <summary>Owner type validation precedes property type validation for any nonempty name.</summary>
    /// <param name="attached">Whether to register attached metadata.</param>
    /// <param name="readOnly">Whether to register with a key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RegistrationChecksOwnerTypeBeforePropertyType(bool attached, bool readOnly)
    {
        const string Name = nameof(RegistrationChecksOwnerTypeBeforePropertyType);
        var missingTypes = await Assert.That(() => RegisterFamily(Name, null!, null!, attached, readOnly, null))
            .ThrowsExactly<ArgumentNullException>();
        var whitespaceMissingTypes = await Assert.That(() => RegisterFamily(" \t\r\n", null!, null!, attached, readOnly, null))
            .ThrowsExactly<ArgumentNullException>();
        var missingPropertyType = await Assert.That(() => RegisterFamily(Name, null!, attached, readOnly, null))
            .ThrowsExactly<ArgumentNullException>();

        await Assert.That(missingTypes?.ParamName).IsEqualTo("ownerType");
        await Assert.That(whitespaceMissingTypes?.ParamName).IsEqualTo("ownerType");
        await Assert.That(missingPropertyType?.ParamName).IsEqualTo("propertyType");
    }
}
