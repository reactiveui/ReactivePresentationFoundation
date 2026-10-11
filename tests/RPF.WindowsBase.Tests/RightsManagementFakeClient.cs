// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;
using MS.Internal.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>A rights management client that keeps everything in memory and records the calls it receives.</summary>
internal sealed class RightsManagementFakeClient : IRightsManagementClient
{
    /// <summary>The block size of the fake cipher.</summary>
    internal const int FakeBlockSize = 16;

    /// <summary>The key byte that the fake cipher adds to every byte.</summary>
    internal const byte FakeKey = 0x5A;

    /// <summary>Gets a value that indicates whether the client is available, which it is.</summary>
    public bool IsAvailable => true;

    /// <summary>Gets the content identifier text that parsing returns.</summary>
    internal static string ContentIdText => "11111111-2222-3333-4444-555555555555";

    /// <summary>Gets the calls that sessions and the client received, in order.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the last license content that a session was asked to sign.</summary>
    internal IssuanceLicenseData? SignedData { get; private set; }

    /// <summary>Gets or sets a value that indicates whether the machine and user are activated.</summary>
    internal bool Activated { get; set; } = true;

    /// <summary>Gets the rights that a bound use license grants.</summary>
    internal List<ContentGrant> BoundGrants { get; } = [new(ContentUser.OwnerUser, ContentRight.Owner)];

    /// <summary>Gets the sessions that were created.</summary>
    internal List<FakeSession> Sessions { get; } = [];

    /// <summary>Gets the crypto providers that were created.</summary>
    internal List<FakeCrypto> Providers { get; } = [];

    /// <summary>Gets or sets the template content that <see cref="ReadTemplate"/> returns.</summary>
    internal IssuanceLicenseData TemplateData { get; set; } = new();

    /// <inheritdoc/>
    public IRightsManagementSession CreateSession(ContentUser user, UserActivationMode activationMode)
    {
        Calls.Add("CreateSession");
        return Track(new(this, user));
    }

    /// <inheritdoc/>
    public IRightsManagementSession CreateDefaultSession(AuthenticationType authentication)
    {
        Calls.Add("CreateDefaultSession");
        return Track(new(this, new("default@example.com", authentication)));
    }

    /// <inheritdoc/>
    public void GetContentIdFromLicense(string licenseChain, out string? contentId, out string? contentIdType)
    {
        contentId = licenseChain.Length == 0 ? null : ContentIdText;
        contentIdType = "MS-GUID";
    }

    /// <inheritdoc/>
    public ContentUser ExtractUserFromCertificateChain(string certificateChain) => new("owner@example.com", AuthenticationType.Windows);

    /// <inheritdoc/>
    public Dictionary<string, string> ExtractApplicationSpecificData(string useLicenseChain) => new() { ["key"] = "value" };

    /// <inheritdoc/>
    public string? GetContentIdFromPublishLicense(string publishLicense) => publishLicense.Length == 0 ? null : ContentIdText;

    /// <inheritdoc/>
    public Uri? GetUseLicenseAcquisitionUri(string publishLicense) => publishLicense.Length == 0 ? null : new Uri("https://licensing.example.com/acquire");

    /// <inheritdoc/>
    public void GetReferralInfo(string publishLicense, out string? name, out Uri? uri)
    {
        name = "Author";
        uri = new("mailto:author@example.com");
    }

    /// <inheritdoc/>
    public IssuanceLicenseData ReadTemplate(string template)
    {
        Calls.Add($"ReadTemplate:{template}");
        return TemplateData;
    }

    /// <inheritdoc/>
    public string WriteTemplate(IssuanceLicenseData data)
    {
        Calls.Add("WriteTemplate");
        return $"template:{data.ReferralInfoName}";
    }

    /// <summary>Applies the fake cipher.</summary>
    /// <param name="input">The input.</param>
    /// <param name="sign">1 to encrypt or -1 to decrypt.</param>
    /// <returns>The output.</returns>
    internal static byte[] Cipher(byte[] input, int sign)
    {
        var output = new byte[input.Length];
        for (var i = 0; i < input.Length; i++)
        {
            output[i] = (byte)(input[i] + (sign * FakeKey));
        }

        return output;
    }

    /// <summary>Records a session.</summary>
    /// <param name="session">The session.</param>
    /// <returns>The same session.</returns>
    private FakeSession Track(FakeSession session)
    {
        Sessions.Add(session);
        return session;
    }

    /// <summary>A session of the fake client.</summary>
    internal sealed class FakeSession : IRightsManagementSession
    {
        /// <summary>The client that created the session.</summary>
        private readonly RightsManagementFakeClient _client;

        /// <summary>The user of the session.</summary>
        private readonly ContentUser _user;

        /// <summary>Initializes a new instance of the <see cref="FakeSession"/> class.</summary>
        /// <param name="client">The owning client.</param>
        /// <param name="user">The user.</param>
        internal FakeSession(RightsManagementFakeClient client, ContentUser user)
        {
            _client = client;
            _user = user;
        }

        /// <summary>Gets a value that indicates whether the session was disposed.</summary>
        internal bool Disposed { get; private set; }

        /// <inheritdoc/>
        public bool IsMachineActivated() => _client.Activated;

        /// <inheritdoc/>
        public void ActivateMachine()
        {
            _client.Calls.Add("ActivateMachine");
            _client.Activated = true;
        }

        /// <inheritdoc/>
        public bool IsUserActivated() => _client.Activated;

        /// <inheritdoc/>
        public ContentUser ActivateUser(AuthenticationType authentication, UserActivationMode activationMode)
        {
            _client.Calls.Add("ActivateUser");
            return new("activated@example.com", authentication);
        }

        /// <inheritdoc/>
        public void AcquireClientLicensorCertificate() => _client.Calls.Add("AcquireClientLicensorCertificate");

        /// <inheritdoc/>
        public void BuildSecureEnvironment(string applicationManifest) => _client.Calls.Add($"BuildSecureEnvironment:{applicationManifest}");

        /// <inheritdoc/>
        public List<string> EnumerateUsersCertificateIds(ContentUser user, EnumerateLicenseFlags certificateKind) => [$"{certificateKind}-1", $"{certificateKind}-2"];

        /// <inheritdoc/>
        public List<ContentUser> EnumerateGroupIdentityUsers() => [new("first@example.com", AuthenticationType.Windows), new("second@example.com", AuthenticationType.Windows)];

        /// <inheritdoc/>
        public void DeleteLicense(string licenseId) => _client.Calls.Add($"DeleteLicense:{licenseId}");

        /// <inheritdoc/>
        public PublishLicense SignIssuanceLicense(IssuanceLicenseData data, out UseLicense authorUseLicense)
        {
            _client.SignedData = data;
            authorUseLicense = new("use", data.ContentId, _user, new Dictionary<string, string>());
            return new("publish", data.ContentId, data.ReferralInfoName!, data.ReferralInfoUri!, new Uri("https://licensing.example.com/acquire"));
        }

        /// <inheritdoc/>
        public UseLicense AcquireUseLicense(string publishLicense, bool noUI)
        {
            _client.Calls.Add(noUI ? "AcquireNoUI" : "Acquire");
            return new($"use:{publishLicense}", Guid.Empty, _user, new Dictionary<string, string>());
        }

        /// <inheritdoc/>
        public IRightsManagementCryptoProvider BindUseLicense(string useLicense)
        {
            var provider = new FakeCrypto(_client);
            _client.Providers.Add(provider);
            return provider;
        }

        /// <inheritdoc/>
        public void Dispose() => Disposed = true;
    }

    /// <summary>A crypto provider of the fake client that adds a key to every byte.</summary>
    internal sealed class FakeCrypto : IRightsManagementCryptoProvider
    {
        /// <summary>The client that created the provider.</summary>
        private readonly RightsManagementFakeClient _client;

        /// <summary>Initializes a new instance of the <see cref="FakeCrypto"/> class.</summary>
        /// <param name="client">The owning client.</param>
        internal FakeCrypto(RightsManagementFakeClient client) => _client = client;

        /// <inheritdoc/>
        public bool CanEncrypt => _client.BoundGrants.Exists(static g => g.Right is ContentRight.Owner or ContentRight.Edit);

        /// <inheritdoc/>
        public bool CanDecrypt => _client.BoundGrants.Count > 0;

        /// <inheritdoc/>
        public int BlockSize => FakeBlockSize;

        /// <inheritdoc/>
        public bool HasOwnerOrViewRightsData => _client.BoundGrants.Exists(static g => g.Right is ContentRight.Owner or ContentRight.ViewRightsData);

        /// <inheritdoc/>
        public IReadOnlyList<ContentGrant> BoundGrants => _client.BoundGrants;

        /// <summary>Gets a value that indicates whether the provider was disposed.</summary>
        internal bool Disposed { get; private set; }

        /// <inheritdoc/>
        public byte[] Encrypt(byte[] clearText) => Cipher(clearText, 1);

        /// <inheritdoc/>
        public byte[] Decrypt(byte[] cryptoText) => Cipher(cryptoText, -1);

        /// <inheritdoc/>
        public IssuanceLicenseData DecryptPublishLicense(string serializedPublishLicense) => new() { ReferralInfoName = serializedPublishLicense };

        /// <inheritdoc/>
        public void Dispose() => Disposed = true;
    }
}
