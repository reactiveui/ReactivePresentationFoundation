// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the pure managed behaviour of the System.Security.RightsManagement types against WPF.</summary>
public sealed class RightsManagementParityManagedTests
{
    /// <summary>The name of the publish license referral used by the fixtures.</summary>
    private const string ReferralName = "Author";

    /// <summary>The SMTP address used by the referral fixtures.</summary>
    private const string ReferralAddress = "mailto:author@example.com";

    /// <summary>The locale identifier used by the dictionary fixtures.</summary>
    private const int LocaleId = 1033;

    /// <summary>The number of grants that the fixtures add.</summary>
    private const int FixtureGrantCount = 2;

    /// <summary>The name of the localized pair fixture.</summary>
    private const string PairName = "Name";

    /// <summary>The description of the localized pair fixture.</summary>
    private const string PairDescription = "Description";

    /// <summary>A right value that WPF does not define.</summary>
    private const ContentRight UndefinedRight = (ContentRight)999;

    /// <summary>An authentication type value that WPF does not define.</summary>
    private const AuthenticationType UndefinedAuthentication = (AuthenticationType)42;

    /// <summary>The start of a validity period used by the grant fixtures.</summary>
    private static readonly DateTime PeriodStart = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>The end of a validity period used by the grant fixtures.</summary>
    private static readonly DateTime PeriodEnd = new(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>A cipher buffer used to check that disposed providers reject encryption calls.</summary>
    private static readonly byte[] CipherSample = [1];

    /// <summary>The thirteen rights that WPF Grant.cs accepts.</summary>
    private static readonly ContentRight[] WpfGrantableRights =
    [
        ContentRight.View, ContentRight.Edit, ContentRight.Print, ContentRight.Extract, ContentRight.ObjectModel,
        ContentRight.Owner, ContentRight.ViewRightsData, ContentRight.Forward, ContentRight.Reply, ContentRight.ReplyAll,
        ContentRight.Sign, ContentRight.DocumentEdit, ContentRight.Export,
    ];

    /// <summary>A grant without dates is unbounded, and a grant keeps the user, right and validity period it was given.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentGrantStoresUserRightAndValidityPeriod()
    {
        var user = RightsManagementParityHelpers.WindowsUser();

        var unbounded = new ContentGrant(user, ContentRight.View);
        await Assert.That(unbounded.User).IsSameReferenceAs(user);
        await Assert.That(unbounded.Right).IsEqualTo(ContentRight.View);
        await Assert.That(unbounded.ValidFrom).IsEqualTo(DateTime.MinValue);
        await Assert.That(unbounded.ValidUntil).IsEqualTo(DateTime.MaxValue);

        var bounded = new ContentGrant(user, ContentRight.Edit, PeriodStart, PeriodEnd);
        await Assert.That(bounded.Right).IsEqualTo(ContentRight.Edit);
        await Assert.That(bounded.ValidFrom).IsEqualTo(PeriodStart);
        await Assert.That(bounded.ValidUntil).IsEqualTo(PeriodEnd);
    }

    /// <summary>A grant accepts a zero-length validity period, because WPF rejects only a start later than the end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentGrantAcceptsEqualStartAndEnd()
    {
        var grant = new ContentGrant(RightsManagementParityHelpers.WindowsUser(), ContentRight.Print, PeriodStart, PeriodStart);
        await Assert.That(grant.ValidFrom).IsEqualTo(PeriodStart);
        await Assert.That(grant.ValidUntil).IsEqualTo(PeriodStart);
    }

    /// <summary>A grant accepts exactly the thirteen rights that WPF lists, and the enumeration declares no other right.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentGrantAcceptsExactlyTheWpfRights()
    {
        // Fails when ContentRight gains a value that the WPF list does not contain, so the check is updated with the enum.
        await Assert.That(Enum.GetValues<ContentRight>()).IsEquivalentTo(WpfGrantableRights);

        var user = RightsManagementParityHelpers.WindowsUser();
        foreach (var right in WpfGrantableRights)
        {
            var grant = new ContentGrant(user, right);
            await Assert.That(grant.Right).IsEqualTo(right);
        }
    }

    /// <summary>A grant rejects a null user, an undefined right, and a start that is later than the end, in WPF's order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentGrantValidatesArgumentsInWpfOrder()
    {
        var user = RightsManagementParityHelpers.WindowsUser();
        await Assert.That(static () => _ = new ContentGrant(null, ContentRight.View)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => _ = new ContentGrant(user, UndefinedRight)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => _ = new ContentGrant(user, ContentRight.View, PeriodEnd, PeriodStart)).ThrowsExactly<ArgumentOutOfRangeException>();

        // A null user is reported before an undefined right, which is reported before the date range.
        await Assert.That(static () => _ = new ContentGrant(null, UndefinedRight, PeriodEnd, PeriodStart)).ThrowsExactly<ArgumentNullException>();
        var rightError = RightsManagementParityHelpers.CaptureException<ArgumentOutOfRangeException>(() => _ = new ContentGrant(user, UndefinedRight, PeriodEnd, PeriodStart));
        await Assert.That(rightError.ParamName).IsEqualTo("right");
    }

    /// <summary>A user keeps its name and authentication type, and rejects blank names and unsupported authentication types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentUserStoresNameAndAuthenticationType()
    {
        var windows = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.Windows);
        await Assert.That(windows.Name).IsEqualTo(RightsManagementParityHelpers.UserAddress);
        await Assert.That(windows.AuthenticationType).IsEqualTo(AuthenticationType.Windows);

        var passport = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.Passport);
        await Assert.That(passport.AuthenticationType).IsEqualTo(AuthenticationType.Passport);

        var both = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.WindowsPassport);
        await Assert.That(both.AuthenticationType).IsEqualTo(AuthenticationType.WindowsPassport);

        await Assert.That(static () => _ = new ContentUser(null, AuthenticationType.Windows)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => _ = new ContentUser("   ", AuthenticationType.Windows)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => _ = new ContentUser(RightsManagementParityHelpers.UserAddress, UndefinedAuthentication)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Internal users are limited to the Anyone and Owner personas, matched without regard to case.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalUsersAreLimitedToAnyoneAndOwner()
    {
        var anyone = new ContentUser("ANYONE", AuthenticationType.Internal);
        await Assert.That(anyone.Name).IsEqualTo("ANYONE");

        var owner = new ContentUser("owner", AuthenticationType.Internal);
        await Assert.That(owner.Name).IsEqualTo("owner");

        await Assert.That(static () => _ = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.Internal)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>The built-in personas have the names and internal authentication that WPF documents, and are reused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInPersonasHaveWpfNamesAndSingletonIdentity()
    {
        await Assert.That(ContentUser.AnyoneUser.Name).IsEqualTo("Anyone");
        await Assert.That(ContentUser.AnyoneUser.AuthenticationType).IsEqualTo(AuthenticationType.Internal);
        await Assert.That(ContentUser.OwnerUser.Name).IsEqualTo("Owner");
        await Assert.That(ContentUser.OwnerUser.AuthenticationType).IsEqualTo(AuthenticationType.Internal);
        await Assert.That(ContentUser.AnyoneUser).IsSameReferenceAs(ContentUser.AnyoneUser);
        await Assert.That(ContentUser.OwnerUser).IsSameReferenceAs(ContentUser.OwnerUser);
    }

    /// <summary>Users compare equal when their names match without regard to case and their authentication types match.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentUserEqualityIgnoresNameCase()
    {
        var first = new ContentUser("Author@Example.com", AuthenticationType.Windows);
        var second = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.Windows);
        var passport = new ContentUser(RightsManagementParityHelpers.UserAddress, AuthenticationType.Passport);

        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(first.Equals(passport)).IsFalse();
        await Assert.That(first.Equals(RightsManagementParityHelpers.UserAddress)).IsFalse();
        await Assert.That(ContentUser.AnyoneUser.Equals(ContentUser.OwnerUser)).IsFalse();
    }

    /// <summary>An internal user reports that it is not authenticated without contacting the Rights Management service.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalUserIsNeverAuthenticated()
    {
        await Assert.That(ContentUser.AnyoneUser.IsAuthenticated()).IsFalse();
        await Assert.That(ContentUser.OwnerUser.IsAuthenticated()).IsFalse();
    }

    /// <summary>A localized pair keeps its name and description, and compares them ordinally.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalizedNameDescriptionPairStoresAndComparesOrdinally()
    {
        var pair = new LocalizedNameDescriptionPair(PairName, PairDescription);
        await Assert.That(pair.Name).IsEqualTo(PairName);
        await Assert.That(pair.Description).IsEqualTo(PairDescription);

        var same = new LocalizedNameDescriptionPair(PairName, PairDescription);
        var differentCase = new LocalizedNameDescriptionPair("name", PairDescription);
        await Assert.That(pair.Equals(same)).IsTrue();
        await Assert.That(pair.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(pair.Equals(differentCase)).IsFalse();
        await Assert.That(pair.Equals(PairName)).IsFalse();

        await Assert.That(static () => _ = new LocalizedNameDescriptionPair(null, PairDescription)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => _ = new LocalizedNameDescriptionPair(PairName, null)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>A new unsigned publish license is empty, owns a fresh content identifier, and has no owner or referral.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewUnsignedPublishLicenseIsEmpty()
    {
        var first = new UnsignedPublishLicense();
        var second = new UnsignedPublishLicense();

        await Assert.That(first.Grants.Count).IsEqualTo(0);
        await Assert.That(first.Owner).IsNull();
        await Assert.That(first.ReferralInfoName).IsNull();
        await Assert.That(first.ReferralInfoUri).IsNull();
        await Assert.That(first.ContentId).IsNotEqualTo(Guid.Empty);
        await Assert.That(first.ContentId).IsNotEqualTo(second.ContentId);
    }

    /// <summary>The unsigned publish license stores its owner, referral and content identifier, and exposes the grants collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsignedPublishLicenseStoresItsProperties()
    {
        var license = new UnsignedPublishLicense();
        var owner = RightsManagementParityHelpers.WindowsUser();
        var contentId = Guid.NewGuid();
        Uri referral = new(ReferralAddress);

        license.Owner = owner;
        license.ReferralInfoName = ReferralName;
        license.ReferralInfoUri = referral;
        license.ContentId = contentId;

        await Assert.That(license.Owner).IsSameReferenceAs(owner);
        await Assert.That(license.ReferralInfoName).IsEqualTo(ReferralName);
        await Assert.That(license.ReferralInfoUri).IsSameReferenceAs(referral);
        await Assert.That(license.ContentId).IsEqualTo(contentId);

        var view = new ContentGrant(owner, ContentRight.View);
        var print = new ContentGrant(owner, ContentRight.Print);
        license.Grants.Add(view);
        license.Grants.Add(print);
        await Assert.That(license.Grants.Count).IsEqualTo(FixtureGrantCount);
        await Assert.That(license.Grants.Contains(view)).IsTrue();
        await Assert.That(license.Grants.Contains(print)).IsTrue();
    }

    /// <summary>The localized name and description dictionary is created once, lazily, and is shared by later reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalizedNameDescriptionDictionaryIsCreatedOnce()
    {
        var license = new UnsignedPublishLicense();
        var dictionary = license.LocalizedNameDescriptionDictionary;
        await Assert.That(dictionary.Count).IsEqualTo(0);

        dictionary[LocaleId] = new(PairName, PairDescription);
        await Assert.That(license.LocalizedNameDescriptionDictionary).IsSameReferenceAs(dictionary);
        await Assert.That(license.LocalizedNameDescriptionDictionary[LocaleId].Name).IsEqualTo(PairName);
    }

    /// <summary>A publish license returns its parsed fields and its serialized form.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublishLicenseReturnsItsParsedFields()
    {
        var contentId = Guid.NewGuid();
        var license = RightsManagementParityHelpers.CreatePublishLicense(contentId);

        await Assert.That(license.ContentId).IsEqualTo(contentId);
        await Assert.That(license.ReferralInfoName).IsEqualTo(ReferralName);
        await Assert.That(license.ReferralInfoUri.AbsoluteUri).IsEqualTo(ReferralAddress);
        await Assert.That(license.UseLicenseAcquisitionUrl.AbsoluteUri).IsEqualTo(RightsManagementParityHelpers.AcquisitionUri);
        await Assert.That(license.ToString()).IsEqualTo(RightsManagementParityHelpers.PublishLicenseXml);
    }

    /// <summary>A use license returns its parsed fields, an unmodifiable application data view, and its serialized form.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UseLicenseReturnsItsParsedFields()
    {
        var contentId = Guid.NewGuid();
        var owner = RightsManagementParityHelpers.WindowsUser();
        var license = RightsManagementParityHelpers.CreateUseLicense(contentId, owner);

        await Assert.That(license.ContentId).IsEqualTo(contentId);
        await Assert.That(license.Owner).IsSameReferenceAs(owner);
        await Assert.That(license.ApplicationData["NOLICCACHE"]).IsEqualTo("1");
        await Assert.That(license.ToString()).IsEqualTo(RightsManagementParityHelpers.UseLicenseXml);
        await Assert.That(() => license.ApplicationData.Add("Other", "value")).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Use licenses compare equal by serialized form and hash consistently with that comparison.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UseLicenseEqualityUsesSerializedForm()
    {
        var owner = RightsManagementParityHelpers.WindowsUser();
        var first = RightsManagementParityHelpers.CreateUseLicense(Guid.NewGuid(), owner);
        var second = RightsManagementParityHelpers.CreateUseLicense(Guid.NewGuid(), owner);

        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(first.Equals(RightsManagementParityHelpers.UseLicenseXml)).IsFalse();
    }

    /// <summary>A secure environment for an existing user exposes that user and manifest until it is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SecureEnvironmentExposesUserAndManifestUntilDisposed()
    {
        var user = RightsManagementParityHelpers.WindowsUser();
        var environment = RightsManagementParityHelpers.CreateEnvironment(user);

        await Assert.That(environment.User).IsSameReferenceAs(user);
        await Assert.That(environment.ApplicationManifest).IsEqualTo(RightsManagementParityHelpers.ApplicationManifest);

        environment.Dispose();
        await Assert.That(() => environment.User).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => environment.ApplicationManifest).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Disposing a secure environment twice is allowed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SecureEnvironmentDisposeIsIdempotent()
    {
        var environment = RightsManagementParityHelpers.CreateEnvironment(RightsManagementParityHelpers.PassportUser());
        environment.Dispose();
        environment.Dispose();
        await Assert.That(() => environment.User).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>An unsigned publish license without an owner uses the environment user, which fails once that environment is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignFailsWithDisposedEnvironmentWhenOwnerIsUnset()
    {
        var license = new UnsignedPublishLicense();
        var environment = RightsManagementParityHelpers.CreateEnvironment(RightsManagementParityHelpers.WindowsUser());
        environment.Dispose();

        await Assert.That(() => license.Sign(environment, out _)).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>An unsigned publish license rejects a disposed environment even when it has an owner, which deviates from WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignRejectsDisposedEnvironmentWhenOwnerIsSet()
    {
        var license = new UnsignedPublishLicense { Owner = RightsManagementParityHelpers.WindowsUser() };
        var environment = RightsManagementParityHelpers.CreateEnvironment(RightsManagementParityHelpers.WindowsUser());
        environment.Dispose();

        await Assert.That(() => license.Sign(environment, out _)).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>A crypto provider exposes the grants it was bound with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CryptoProviderExposesBoundGrants()
    {
        using var provider = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.Edit, ContentRight.Owner);

        await Assert.That(provider.BoundGrants.Count).IsEqualTo(FixtureGrantCount);
        await Assert.That(provider.BoundGrants[0].Right).IsEqualTo(ContentRight.Edit);
        await Assert.That(provider.BoundGrants[1].Right).IsEqualTo(ContentRight.Owner);
        await Assert.That(provider.BoundGrants[1].User).IsEqualTo(ContentUser.OwnerUser);
    }

    /// <summary>A disposed crypto provider rejects every member with the WPF disposed message.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposedCryptoProviderRejectsUse()
    {
        var provider = RightsManagementParityHelpers.CreateCryptoProvider(ContentRight.View);
        provider.Dispose();
        provider.Dispose();

        var bound = RightsManagementParityHelpers.CaptureException<ObjectDisposedException>(() => _ = provider.BoundGrants);
        await Assert.That(bound.Message).Contains("CryptoProvider object was disposed.");
        await Assert.That(() => provider.BlockSize).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => provider.CanMergeBlocks).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => provider.CanEncrypt).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => provider.CanDecrypt).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => provider.Encrypt(CipherSample)).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => provider.Decrypt(CipherSample)).ThrowsExactly<ObjectDisposedException>();
    }
}
