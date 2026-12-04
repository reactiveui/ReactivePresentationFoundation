// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Security.RightsManagement;
using System.Text;
using MS.Internal.WindowsBase;

namespace System.IO.Packaging;

/// <summary>Provides access to the rights-management metadata embedded in an encrypted envelope.</summary>
/// <remarks>Parsing signed licenses and saving licenses require rights-management support that RPF does not implement.</remarks>
[SuppressMessage("Design", "RCS1225:Make class sealed", Justification = "WPF exposes this type as a nonsealed class.")]
public class RightsManagementInformation
{
    /// <summary>The maximum number of encoded license bytes.</summary>
    private const int MaximumLicenseLength = 1_000_000;

    /// <summary>The maximum number of encoded user-name bytes.</summary>
    private const int MaximumUserNameLength = 1000;

    /// <summary>The owning container, used to preserve storage lifetime checks.</summary>
    private readonly CompoundFileContainer _container;

    /// <summary>The selected transform's storage, rather than another transform of the same class.</summary>
    private readonly StorageInfo _storage;

    /// <summary>The offset of the versioned instance data within the primary stream.</summary>
    private readonly long _instanceDataOffset;

    /// <summary>Whether the publish stream was empty when its transform was instantiated.</summary>
    private bool _emptyPublishStream;

    /// <summary>Initializes a new instance of the <see cref="RightsManagementInformation"/> class.</summary>
    /// <param name="container">The envelope container.</param>
    /// <param name="transform">The mapped transform instance.</param>
    internal RightsManagementInformation(CompoundFileContainer container, EncryptedPackageDataSpaceReader.TransformDefinition transform)
    {
        _container = container;
        _storage = new(new StorageInfo(new StorageInfo(container.Root, "\u0006DataSpaces"), "TransformInfo"), transform.Label);
        _instanceDataOffset = transform.InstanceDataOffset;
        _emptyPublishStream = _storage.FindNode().Children!["\u0006Primary"].Content!.Length == _instanceDataOffset;
    }

    /// <summary>Gets or sets the provider that determines the operations allowed on encrypted content.</summary>
    public CryptoProvider CryptoProvider
    {
        get => field!;
        set
        {
            if (FixedSettings)
            {
                throw new InvalidOperationException(SR.CannotChangeCryptoProvider);
            }

            ArgumentNullException.ThrowIfNull(value);
            if (!value.CanEncrypt && !value.CanDecrypt)
            {
                throw new ArgumentException(SR.CryptoProviderIsNotReady, nameof(value));
            }

            field = value;
        }
    }

    /// <summary>Gets or sets a value that indicates whether the package stream was opened, after which the publish license and the crypto provider cannot change.</summary>
    internal bool FixedSettings { get; set; }

    /// <summary>Loads the embedded publish license, or returns null when none exists.</summary>
    /// <returns>The embedded publish license.</returns>
    public PublishLicense LoadPublishLicense()
    {
        if (_container.RootDisposed && _emptyPublishStream)
        {
            return null!;
        }

        using var stream = new StreamInfo(_storage, "\u0006Primary").GetStream(FileMode.Open, FileAccess.Read);
        stream.Position = _instanceDataOffset;
        if (stream.Position == stream.Length)
        {
            return null!;
        }

        ReadPublishVersion(stream);

        if (stream.Position == stream.Length)
        {
            return null!;
        }

        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        var header = reader.ReadInt32();
        const int maximumHeader = 4096;
        if (header < sizeof(int))
        {
            throw new FileFormatException(SR.PublishLicenseStreamCorrupt);
        }

        if (header > maximumHeader)
        {
            throw new FileFormatException(SR.Format(SR.PublishLicenseStreamHeaderTooLong, header, maximumHeader));
        }

        if (reader.ReadBytes(header - sizeof(int)).Length != header - sizeof(int))
        {
            throw new FileFormatException(SR.PublishLicenseStreamCorrupt);
        }

        return new(ReadLicenseString(reader, MaximumLicenseLength));
    }

    /// <summary>Saves a publish license.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    public void SavePublishLicense(PublishLicense publishLicense)
    {
        ArgumentNullException.ThrowIfNull(publishLicense);
        if (FixedSettings)
        {
            throw new InvalidOperationException(SR.CannotChangePublishLicense);
        }

        using var stream = new StreamInfo(_storage, RightsManagementEnvelopeFormat.PrimaryStreamName).GetStream(FileMode.Open, FileAccess.ReadWrite);
        byte[]? extraHeaderBytes = null;
        if (stream.Length == _instanceDataOffset)
        {
            stream.Position = _instanceDataOffset;
            using var writer = new BinaryWriter(stream, Encoding.Unicode, leaveOpen: true);
            RightsManagementEnvelopeFormat.WriteVersionHeader(writer, RightsManagementEnvelopeFormat.PublishLicenseFeature);
        }
        else
        {
            stream.Position = _instanceDataOffset;
            ReadPublishVersion(stream);
            var recordOffset = stream.Position;
            extraHeaderBytes = ReadExtraHeaderBytes(stream);
            stream.Position = recordOffset;
        }

        RightsManagementEnvelopeFormat.WritePublishLicenseRecord(stream, extraHeaderBytes, publishLicense.ToString());
        stream.SetLength(stream.Position);
        stream.Flush();
        _emptyPublishStream = false;
    }

    /// <summary>Loads an embedded use license for the specified user.</summary>
    /// <param name="userKey">The user whose license is requested.</param>
    /// <returns>The embedded license, or null if absent.</returns>
    public UseLicense LoadUseLicense(ContentUser userKey)
    {
        ArgumentNullException.ThrowIfNull(userKey, "user");
        foreach (var stream in GetLicenseStreams())
        {
            using var input = stream.GetStream(FileMode.Open, FileAccess.Read);
            using var reader = new BinaryReader(input, Encoding.UTF8);
            if (MatchesUser(ReadUser(reader), userKey))
            {
                return new(ReadLicenseString(reader, MaximumLicenseLength));
            }
        }

        return null!;
    }

    /// <summary>Saves a use license for a user.</summary>
    /// <param name="userKey">The user to whom the license was issued.</param>
    /// <param name="useLicense">The signed use license.</param>
    public void SaveUseLicense(ContentUser userKey, UseLicense useLicense)
    {
        ArgumentNullException.ThrowIfNull(userKey, "user");
        ArgumentNullException.ThrowIfNull(useLicense);
        if (userKey.AuthenticationType is not (AuthenticationType.Windows or AuthenticationType.Passport))
        {
            throw new ArgumentException(RightsManagementMessages.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed, "user");
        }

        DeleteUseLicense(userKey);
        using var stream = new StreamInfo(_storage, RightsManagementEnvelopeFormat.CreateUseLicenseStreamName()).GetStream(FileMode.Create, FileAccess.ReadWrite);
        RightsManagementEnvelopeFormat.WriteUseLicense(stream, userKey, useLicense.ToString());
    }

    /// <summary>Deletes the embedded use license for a user, if present.</summary>
    /// <param name="userKey">The user whose embedded license is removed.</param>
    public void DeleteUseLicense(ContentUser userKey)
    {
        ArgumentNullException.ThrowIfNull(userKey, "user");
        foreach (var stream in GetLicenseStreams())
        {
            bool matches;
            using (var input = stream.GetStream(FileMode.Open, FileAccess.Read))
            using (var reader = new BinaryReader(input, Encoding.UTF8))
            {
                matches = MatchesUser(ReadUser(reader), userKey);
            }

            if (matches)
            {
                _storage.DeleteStream(stream.Name);
            }
        }
    }

    /// <summary>Returns a read-only snapshot of the embedded use licenses.</summary>
    /// <returns>A separate snapshot for each call.</returns>
    public IDictionary<ContentUser, UseLicense> GetEmbeddedUseLicenses()
    {
        var licenses = new Dictionary<ContentUser, UseLicense>();
        foreach (var stream in GetLicenseStreams())
        {
            using var input = stream.GetStream(FileMode.Open, FileAccess.Read);
            using var reader = new BinaryReader(input, Encoding.UTF8);
            var user = ReadUser(reader);
            licenses.Add(user, new(ReadLicenseString(reader, MaximumLicenseLength)));
        }

        return new ReadOnlyDictionary<ContentUser, UseLicense>(licenses);
    }

    /// <summary>Compares metadata identities independently of derived user types.</summary>
    /// <param name="first">The embedded identity.</param>
    /// <param name="second">The requested identity.</param>
    /// <returns>Whether the names and authentication types identify the same user.</returns>
    private static bool MatchesUser(ContentUser first, ContentUser second) =>
        first.AuthenticationType == second.AuthenticationType && string.Equals(first.Name, second.Name, StringComparison.OrdinalIgnoreCase);

    /// <summary>Validates the rights-management instance version.</summary>
    /// <param name="stream">The primary stream positioned after its class header.</param>
    private static void ReadPublishVersion(Stream stream)
    {
        using var versionReader = new BinaryReader(stream, Encoding.Unicode, leaveOpen: true);
        var feature = EncryptedPackageDataSpaceReader.ReadString(versionReader);
        var minimum = EncryptedPackageDataSpaceReader.ReadVersionPair(versionReader);
        _ = EncryptedPackageDataSpaceReader.ReadVersionPair(versionReader);
        _ = EncryptedPackageDataSpaceReader.ReadVersionPair(versionReader);
        const string expectedFeature = "Microsoft.Metadata.DRMTransform";
        if (!string.Equals(feature, expectedFeature, StringComparison.OrdinalIgnoreCase))
        {
            throw new FileFormatException(SR.Format(SR.InvalidTransformFeatureName, feature, expectedFeature));
        }

        if (minimum.Major < 1 || (minimum.Major == 1 && minimum.Minor == 0))
        {
            return;
        }

        throw new FileFormatException(SR.Format(SR.ReaderVersionError, $"({minimum.Major},{minimum.Minor})", "(1,0)"));
    }

    /// <summary>Reads the header bytes that follow the header length of the publish license record, which a rewritten record keeps.</summary>
    /// <param name="stream">The stream, positioned at the start of the record.</param>
    /// <returns>The extra header bytes, or <see langword="null"/> when the record is empty.</returns>
    private static byte[]? ReadExtraHeaderBytes(Stream stream)
    {
        if (stream.Position == stream.Length)
        {
            return null;
        }

        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        var header = reader.ReadInt32();
        if (header < sizeof(int))
        {
            throw new FileFormatException(SR.PublishLicenseStreamCorrupt);
        }

        if (header > RightsManagementEnvelopeFormat.MaximumPublishLicenseHeader)
        {
            throw new FileFormatException(SR.Format(SR.PublishLicenseStreamHeaderTooLong, header, RightsManagementEnvelopeFormat.MaximumPublishLicenseHeader));
        }

        var extra = reader.ReadBytes(header - sizeof(int));
        return extra.Length == header - sizeof(int) ? extra : throw new FileFormatException(SR.PublishLicenseStreamCorrupt);
    }

    /// <summary>Reads the user identity from a use-license stream.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <returns>The embedded user identity.</returns>
    private static ContentUser ReadUser(BinaryReader reader)
    {
        const int minimumHeader = 9;
        if (reader.ReadInt32() < minimumHeader)
        {
            throw new FileFormatException(SR.UseLicenseStreamCorrupt);
        }

        var name = Encoding.Unicode.GetString(Convert.FromBase64String(ReadLicenseString(reader, MaximumUserNameLength)));
        var colon = name.IndexOf(':');
        if (colon < 1 || colon == name.Length - 1)
        {
            throw new FileFormatException(SR.InvalidTypePrefixedUserName);
        }

        var prefix = name.AsSpan(0, colon);
        if (prefix.Equals(nameof(AuthenticationType.Windows), StringComparison.OrdinalIgnoreCase))
        {
            return new(name[(colon + 1)..], AuthenticationType.Windows);
        }

        if (prefix.Equals(nameof(AuthenticationType.Passport), StringComparison.OrdinalIgnoreCase))
        {
            return new(name[(colon + 1)..], AuthenticationType.Passport);
        }

        throw new FileFormatException(SR.Format(SR.InvalidAuthenticationTypeString, name));
    }

    /// <summary>Reads a bounded byte-length-prefixed UTF-8 string and its DWORD padding.</summary>
    /// <param name="reader">The metadata reader.</param>
    /// <param name="maximum">The maximum encoded length.</param>
    /// <returns>The decoded string.</returns>
    private static string ReadLicenseString(BinaryReader reader, int maximum)
    {
        var length = reader.ReadInt32();
        if (length > maximum)
        {
            throw new FileFormatException(SR.Format(SR.ExcessiveLengthPrefix, length, maximum));
        }

        var bytes = reader.ReadBytes(length);
        var padding = (sizeof(int) - (length % sizeof(int))) % sizeof(int);
        if (bytes.Length != length || reader.ReadBytes(padding).Length != padding)
        {
            throw new FileFormatException(SR.InvalidStringFormat);
        }

        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>Enumerates only use-license streams within this transform instance.</summary>
    /// <returns>The matching stream handles.</returns>
    private IEnumerable<StreamInfo> GetLicenseStreams()
    {
        foreach (var stream in _storage.GetStreams())
        {
            if (stream.Name.StartsWith("EUL-", StringComparison.OrdinalIgnoreCase))
            {
                yield return stream;
            }
        }
    }
}
