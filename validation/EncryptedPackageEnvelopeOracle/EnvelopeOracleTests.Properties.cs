// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Runtime.InteropServices;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes native OLE package property persistence and lifetime.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>Every public package property starts absent and round-trips through native storage.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task PackagePropertiesDefaultsAndAllFieldsRoundTrip()
    {
        await using var stream = new MemoryStream();
        stream.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        using (var envelope = EncryptedPackageEnvelope.Open(stream))
        {
            var properties = envelope.PackageProperties;
            await Assert.That(ReferenceEquals(properties, envelope.PackageProperties)).IsTrue();
            foreach (var property in typeof(PackageProperties).GetProperties())
            {
                await Assert.That(property.GetValue(properties)).IsNull();
                var text = property.Name == nameof(PackageProperties.ContentType) ? "application/octet-stream" : $"native {property.Name} Ω";
                object value = property.PropertyType == typeof(string)
                    ? text
                    : new DateTime(2026, 11, 8, 12, 30, 15, DateTimeKind.Utc);
                property.SetValue(properties, value);
                await Assert.That(property.GetValue(properties)).IsEqualTo(value);
            }

            envelope.Flush();
        }

        await Assert.That(stream.CanWrite).IsTrue();
        using var reopened = EncryptedPackageEnvelope.Open(stream);
        foreach (var property in typeof(PackageProperties).GetProperties())
        {
            var text = property.Name == nameof(PackageProperties.ContentType) ? "application/octet-stream" : $"native {property.Name} Ω";
            object expected = property.PropertyType == typeof(string)
                ? text
                : new DateTime(2026, 11, 8, 12, 30, 15, DateTimeKind.Utc);
            await Assert.That(property.GetValue(reopened.PackageProperties)).IsEqualTo(expected);
            property.SetValue(reopened.PackageProperties, null);
            await Assert.That(property.GetValue(reopened.PackageProperties)).IsNull();
        }

        reopened.Flush();
        reopened.Close();
        using var cleared = EncryptedPackageEnvelope.Open(stream);
        foreach (var property in typeof(PackageProperties).GetProperties())
        {
            await Assert.That(property.GetValue(cleared.PackageProperties)).IsNull();
        }
    }

    /// <summary>Read-only property mutation and cached wrapper access after close fail natively.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task PackagePropertiesReadOnlyAndClosedAccess()
    {
        await using var stream = new MemoryStream(CreateOpenFixture(RootStream, [FirstTransform]), writable: false);
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var properties = envelope.PackageProperties;
        await Assert.That(() => properties.Title = "title").ThrowsExactly<COMException>();
        await Assert.That(() => properties.Created = new DateTime(2026, 11, 8, 0, 0, 0, DateTimeKind.Utc)).ThrowsExactly<COMException>();
        envelope.Close();
        await Assert.That(() => properties.Title).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => properties.Title = "title").ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => properties.Created).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => properties.Created = null).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Date properties preserve instants and expose local values independently of input kind.</summary>
    /// <param name="kind">The input date kind.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(DateTimeKind.Utc)]
    [Arguments(DateTimeKind.Local)]
    [Arguments(DateTimeKind.Unspecified)]
    public async Task PackagePropertiesDatesNormalizeToLocal(DateTimeKind kind)
    {
        await using var stream = new MemoryStream();
        stream.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        const long fractionalTicks = 1_234_567;
        var input = new DateTime(2026, 11, 8, 12, 30, 15, kind).AddTicks(fractionalTicks);
        using (var envelope = EncryptedPackageEnvelope.Open(stream))
        {
            envelope.PackageProperties.Created = input;
            await Assert.That(envelope.PackageProperties.Created).IsEqualTo(input.ToLocalTime());
            await Assert.That(envelope.PackageProperties.Created!.Value.Kind).IsEqualTo(DateTimeKind.Local);
        }

        using var reopened = EncryptedPackageEnvelope.Open(stream);
        await Assert.That(reopened.PackageProperties.Created).IsEqualTo(input.ToLocalTime());
        await Assert.That(reopened.PackageProperties.Created!.Value.Kind).IsEqualTo(DateTimeKind.Local);
    }

    /// <summary>Content type validation rejects invalid values before storage mutation.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task PackagePropertiesContentTypeValidation()
    {
        const string contentType = "application/example; charset=utf-8";
        await using var stream = new MemoryStream();
        stream.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var properties = envelope.PackageProperties;
        properties.ContentType = contentType;
        await Assert.That(properties.ContentType).IsEqualTo("application/example ; charset=utf-8");
        await Assert.That(() => properties.ContentType = "invalid").ThrowsExactly<ArgumentException>();
        await Assert.That(properties.ContentType).IsEqualTo("application/example ; charset=utf-8");
        properties.ContentType = null;
        await Assert.That(properties.ContentType).IsNull();
    }

    /// <summary>Flushed metadata is visible after close and property disposal preserves caller ownership.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task PackagePropertiesDisposeClosesWrapperOnly()
    {
        await using var stream = new MemoryStream();
        stream.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var properties = envelope.PackageProperties;
        properties.Title = "before dispose";
        envelope.Flush();
        properties.Dispose();
        properties.Dispose();
        await Assert.That(() => properties.Title).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(ReferenceEquals(properties, envelope.PackageProperties)).IsTrue();
        await Assert.That(envelope.StorageInfo.StreamExists(VisibleStream)).IsTrue();
        envelope.Close();
        using var reopened = EncryptedPackageEnvelope.Open(stream);
        await Assert.That(reopened.PackageProperties.Title).IsEqualTo("before dispose");
    }

    /// <summary>Malformed OLE property sets fail when the property wrapper opens them.</summary>
    /// <param name="name">The OLE property-set stream name.</param>
    /// <param name="length">The malformed stream length.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments("\u0005SummaryInformation", 0)]
    [Arguments("\u0005SummaryInformation", 16)]
    [Arguments("\u0005SummaryInformation", 96)]
    [Arguments("\u0005SummaryInformation", 97)]
    [Arguments("\u0005SummaryInformation", 98)]
    [Arguments("\u0005DocumentSummaryInformation", 0)]
    [Arguments("\u0005DocumentSummaryInformation", 16)]
    public async Task PackagePropertiesMalformedSets(string name, int length)
    {
        await using var stream = new MemoryStream();
        stream.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        using (var envelope = EncryptedPackageEnvelope.Open(stream))
        {
            await using var malformed = envelope.StorageInfo.CreateStream(name).GetStream();
            var bytes = CreateOlePropertyFixture(length);
            malformed.Write(bytes);
        }

        using var reopened = EncryptedPackageEnvelope.Open(stream);
        const int wideStringSetLength = 96;
        if (length == wideStringSetLength)
        {
            await Assert.That(() => reopened.PackageProperties.Title).ThrowsExactly<FileFormatException>();
        }
        else if (length == wideStringSetLength + 1)
        {
            await Assert.That(reopened.PackageProperties.Title).IsNull();
        }
        else
        {
            var failure = await Assert.That(() => reopened.PackageProperties).ThrowsExactly<COMException>();
            await Assert.That(failure!.HResult).IsEqualTo(unchecked((int)0x800300FB));
        }
    }

    /// <summary>Absent null writes and invalid content types have native validation precedence.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task PackagePropertiesNullReadOnlyAndDisposedValidation()
    {
        await using var stream = new MemoryStream(CreateOpenFixture(RootStream, [FirstTransform]), writable: false);
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var properties = envelope.PackageProperties;
        properties.Title = null;
        properties.ContentType = null;
        properties.Created = null;
        properties.Dispose();
        await Assert.That(() => properties.ContentType = "invalid").ThrowsExactly<ArgumentException>();
        await Assert.That(() => properties.ContentType = null).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => properties.ContentType = "text/plain").ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Native string encoding behavior is observable before and after reopen.</summary>
    /// <param name="value">The non-ASCII string.</param>
    /// <param name="expected">The observed value on Windows ACP 1252.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments("é", "�")]
    [Arguments("é\0suffix", "é")]
    [Arguments("ñ", "�")]
    [Arguments("Ω", "Ω")]
    [Arguments("日本語", "日本語")]
    public async Task PackagePropertiesNativeStringEncoding(string value, string expected)
    {
        await using var stream = new MemoryStream();
        stream.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        using (var envelope = EncryptedPackageEnvelope.Open(stream))
        {
            envelope.PackageProperties.Title = value;
            await Assert.That(envelope.PackageProperties.Title).IsEqualTo(expected);
        }

        using var reopened = EncryptedPackageEnvelope.Open(stream);
        await Assert.That(reopened.PackageProperties.Title).IsEqualTo(expected);
    }

    /// <summary>Deleting an existing property through read-only storage fails.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task PackagePropertiesExistingReadOnlyNullWrite()
    {
        const string existingTitle = "existing";
        await using var writable = new MemoryStream();
        writable.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        using (var envelope = EncryptedPackageEnvelope.Open(writable))
        {
            envelope.PackageProperties.Title = existingTitle;
        }

        await using var readOnly = new MemoryStream(writable.ToArray(), writable: false);
        using var reopened = EncryptedPackageEnvelope.Open(readOnly);
        await Assert.That(reopened.PackageProperties.Title).IsEqualTo(existingTitle);
        var failure = await Assert.That(() => reopened.PackageProperties.Title = null).ThrowsExactly<COMException>();
        await Assert.That(failure!.HResult).IsEqualTo(unchecked((int)0x80030005));
        await Assert.That(reopened.PackageProperties.Title).IsEqualTo(existingTitle);
    }

    /// <summary>Native FILETIME validation follows property-set creation but precedes existing-set mutation.</summary>
    /// <param name="existing">Whether the property set already exists.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PackagePropertiesReadOnlyInvalidDateOrdering(bool existing)
    {
        await using var writable = new MemoryStream();
        writable.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        using (var envelope = EncryptedPackageEnvelope.Open(writable))
        {
            if (existing)
            {
                envelope.PackageProperties.Created = new DateTime(2026, 11, 8, 0, 0, 0, DateTimeKind.Utc);
            }
        }

        await using var readOnly = new MemoryStream(writable.ToArray(), writable: false);
        using var reopened = EncryptedPackageEnvelope.Open(readOnly);
        if (existing)
        {
            await Assert.That(() => reopened.PackageProperties.Created = DateTime.MinValue).ThrowsExactly<ArgumentOutOfRangeException>();
        }
        else
        {
            var failure = await Assert.That(() => reopened.PackageProperties.Created = DateTime.MinValue).ThrowsExactly<COMException>();
            await Assert.That(failure!.HResult).IsEqualTo(unchecked((int)0x800300FF));
        }
    }

    /// <summary>Builds deliberately malformed native property-set payloads.</summary>
    /// <param name="length">The fixture variant encoded as its length.</param>
    /// <returns>The native property bytes.</returns>
    private static byte[] CreateOlePropertyFixture(int length)
    {
            const int validSetLength = 96;
            const int wrongFormatLength = 97;
            const int invalidOffsetLength = 98;
            const int formatIdOffset = 28;
            const byte sectionOffset = 48;
            const byte titlePropertyId = 2;
            const byte valueOffset = 16;
            const byte wideStringType = 31;
            const byte stringLength = 2;
            const byte letterA = 65;
            var bytes = new byte[length];
            if (length >= validSetLength)
            {
                bytes[0] = 0xFE;
                bytes[1] = 0xFF;
                bytes[24] = 1;
                new Guid("f29f85e0-4ff9-1068-ab91-08002b27b3d9").ToByteArray().CopyTo(bytes, formatIdOffset);
                bytes[44] = sectionOffset;
                bytes[48] = sectionOffset;
                bytes[52] = 1;
                bytes[56] = titlePropertyId;
                bytes[60] = valueOffset;
                bytes[64] = wideStringType;
                bytes[68] = stringLength;
                bytes[72] = letterA;
                if (length == wrongFormatLength)
                {
                    Array.Clear(bytes, formatIdOffset, valueOffset);
                }

                if (length == invalidOffsetLength)
                {
                    bytes[60] = byte.MaxValue;
                }
            }

            return bytes;
    }
}
