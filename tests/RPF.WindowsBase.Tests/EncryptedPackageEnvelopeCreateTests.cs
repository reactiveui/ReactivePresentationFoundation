// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the envelope creation entry points that need Rights Management.</summary>
public sealed class EncryptedPackageEnvelopeCreateTests
{
    /// <summary>Creation validates the license arguments before the path, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateValidatesArguments()
    {
        await using var envelope = new MemoryStream();
        await using var package = new MemoryStream();

        await Assert.That(static () => EncryptedPackageEnvelope.Create((string)null!, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => EncryptedPackageEnvelope.Create(string.Empty, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => EncryptedPackageEnvelope.Create((Stream)null!, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => EncryptedPackageEnvelope.Create(envelope, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => EncryptedPackageEnvelope.CreateFromPackage(envelope, null!, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => EncryptedPackageEnvelope.CreateFromPackage(envelope, package, null!, null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => EncryptedPackageEnvelope.CreateFromPackage("envelope.bin", null!, null!, null!)).ThrowsExactly<ArgumentNullException>();
    }
}
