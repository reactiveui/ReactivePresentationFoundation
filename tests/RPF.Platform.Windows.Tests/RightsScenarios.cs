// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.Versioning;
using System.Security.RightsManagement;

namespace RPF.Platform.Windows.Tests;

/// <summary>Runs what rights management does without a licensing server and describes it as text.</summary>
/// <remarks>The same source runs against genuine WPF and against RPF on Windows.</remarks>
[SupportedOSPlatform("windows")]
internal static class RightsScenarios
{
    /// <summary>A text that is no license.</summary>
    private const string Garbage = "garbage";

    /// <summary>A description of a name pair.</summary>
    private const string Description = "description";

    /// <summary>The address of the user of the scenarios.</summary>
    private const string Someone = "someone@example.com";

    /// <summary>The same address in capitals.</summary>
    private const string SomeoneUpper = "SOMEONE@example.com";

    /// <summary>An authentication type that does not exist.</summary>
    private const int UnknownAuthentication = 9;

    /// <summary>A right that does not exist.</summary>
    private const int UnknownRight = 99;

    /// <summary>An activation mode that does not exist.</summary>
    private const int UnknownMode = 7;

    /// <summary>The time that one observation may take.</summary>
    private const int TimeoutMilliseconds = 5_000;

    /// <summary>Runs the scenarios.</summary>
    /// <returns>One line for each observation.</returns>
    internal static List<string> Run()
    {
        List<string> lines = [];
        Users(lines);
        Grants(lines);
        License(lines);
        Environment(lines);
        Parsing(lines);
        return lines;
    }

    /// <summary>Gives a null reference that the analysis cannot see through.</summary>
    /// <returns>Null.</returns>
    private static object? Nothing() => null;

    /// <summary>Describes the users.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void Users(List<string> lines)
    {
        ContentUser user = new(Someone, AuthenticationType.Windows);
        lines.Add($"user: {user.Name} {user.AuthenticationType} auth={user.IsAuthenticated()}");
        lines.Add($"user anyone: {ContentUser.AnyoneUser.Name} {ContentUser.AnyoneUser.AuthenticationType} auth={ContentUser.AnyoneUser.IsAuthenticated()}");
        lines.Add($"user owner: {ContentUser.OwnerUser.Name} {ContentUser.OwnerUser.AuthenticationType} auth={ContentUser.OwnerUser.IsAuthenticated()}");
        ContentUser upper = new(SomeoneUpper, AuthenticationType.Windows);
        var same = user.GetHashCode() == upper.GetHashCode();
        var passport = new ContentUser(Someone, AuthenticationType.Passport);
        object? nothing = Nothing();
        lines.Add($"user equal: {user.Equals(upper)} {user.Equals(passport)} {user.Equals(nothing)}");
        lines.Add($"user hash: {same}");
        Check("user null", static () => _ = new ContentUser(null!, AuthenticationType.Windows), lines);
        Check("user empty", static () => _ = new ContentUser(string.Empty, AuthenticationType.Windows), lines);
        Check("user bad type", static () => _ = new ContentUser("a@b.c", (AuthenticationType)UnknownAuthentication), lines);
        Check("user internal", static () => _ = new ContentUser("a@b.c", AuthenticationType.WindowsPassport), lines);
        Check("user anyone type", static () => _ = new ContentUser("Anyone", AuthenticationType.Internal), lines);
    }

    /// <summary>Describes the grants and name pairs.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void Grants(List<string> lines)
    {
        ContentUser user = new(Someone, AuthenticationType.Windows);
        ContentGrant grant = new(user, ContentRight.View);
        lines.Add($"grant: {grant.User.Name} {grant.Right} from={grant.ValidFrom:o} until={grant.ValidUntil:o}");
        DateTime from = new(2030, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        DateTime until = new(2031, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        ContentGrant timed = new(user, ContentRight.Edit, from, until);
        lines.Add($"grant timed: {timed.Right} from={timed.ValidFrom.ToString("o", CultureInfo.InvariantCulture)} until={timed.ValidUntil.ToString("o", CultureInfo.InvariantCulture)}");
        Check("grant null user", static () => _ = new ContentGrant(null!, ContentRight.View), lines);
        Check("grant bad right", static () => _ = new ContentGrant(ContentUser.AnyoneUser, (ContentRight)UnknownRight), lines);
        Check("grant reversed", () => _ = new ContentGrant(user, ContentRight.View, until, from), lines);
        LocalizedNameDescriptionPair pair = new("name", Description);
        LocalizedNameDescriptionPair same = new("name", Description);
        LocalizedNameDescriptionPair other = new("name", "other");
        lines.Add($"pair: {pair.Name}|{pair.Description} equal={pair.Equals(same)} {pair.Equals(other)}");
        Check("pair null name", static () => _ = new LocalizedNameDescriptionPair(null!, "d"), lines);
        Check("pair null description", static () => _ = new LocalizedNameDescriptionPair("n", null!), lines);
    }

    /// <summary>Describes an unsigned publish license.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void License(List<string> lines)
    {
        UnsignedPublishLicense license = new();
        lines.Add($"license new: owner={license.Owner is null} referral={license.ReferralInfoName is null}/{license.ReferralInfoUri is null} grants={license.Grants.Count}");
        lines.Add($"license new names: {license.LocalizedNameDescriptionDictionary.Count} content={license.ContentId != Guid.Empty}");
        license.Owner = new("owner@example.com", AuthenticationType.Windows);
        license.ReferralInfoName = "referral";
        license.ReferralInfoUri = new("http://example.com/referral");
        license.Grants.Add(new(new("reader@example.com", AuthenticationType.Windows), ContentRight.View));
        license.LocalizedNameDescriptionDictionary[1033] = new("name", Description);
        lines.Add($"license set: {license.Owner.Name} {license.ReferralInfoName} {license.ReferralInfoUri} grants={license.Grants.Count} names={license.LocalizedNameDescriptionDictionary.Count}");
        string template = license.ToString();
        lines.Add($"license template: {template.Length > 0} xml={template.TrimStart().StartsWith('<')}");
        Check("license from template", () => _ = new UnsignedPublishLicense(template), lines);
        Check("license from garbage", static () => _ = new UnsignedPublishLicense(Garbage), lines);
        Check("license from null", static () => _ = new UnsignedPublishLicense(null!), lines);
        Check("license sign null", () => license.Sign(null!, out _), lines);
    }

    /// <summary>Describes the secure environment without a server.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void Environment(List<string> lines)
    {
        ContentUser user = new(Someone, AuthenticationType.Windows);
        lines.Add(Value("environment activated", () => SecureEnvironment.IsUserActivated(user).ToString()));
        lines.Add(Value("environment users", static () => SecureEnvironment.GetActivatedUsers().Count.ToString(CultureInfo.InvariantCulture)));
        Check("environment remove", () => SecureEnvironment.RemoveActivatedUser(user), lines);
        Check("environment null user", static () => SecureEnvironment.IsUserActivated(null!), lines);
        Check("environment create null manifest", static () => SecureEnvironment.Create(null!, AuthenticationType.Windows, UserActivationMode.Permanent), lines);
        Check("environment create user", () => SecureEnvironment.Create("manifest", user), lines);
        Check("environment bad mode", static () => SecureEnvironment.Create("manifest", AuthenticationType.Windows, (UserActivationMode)UnknownMode), lines);
    }

    /// <summary>Describes the parsing of licenses.</summary>
    /// <param name="lines">Receives the observations.</param>
    private static void Parsing(List<string> lines)
    {
        Check("publish license garbage", static () => _ = new PublishLicense(Garbage), lines);
        Check("publish license null", static () => _ = new PublishLicense(null!), lines);
        Check("publish license empty", static () => _ = new PublishLicense(string.Empty), lines);
        Check("use license garbage", static () => _ = new UseLicense(Garbage), lines);
        Check("use license null", static () => _ = new UseLicense(null!), lines);
        Check("use license empty", static () => _ = new UseLicense(string.Empty), lines);
    }

    /// <summary>Runs an action and records whether and how it throws.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="action">The action.</param>
    /// <param name="lines">Receives the observation.</param>
    private static void Check(string name, Action action, List<string> lines)
    {
        var line = $"{name}: timeout";
        Thread thread = new(() => line = Describe(name, action)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        _ = thread.Join(TimeoutMilliseconds);
        lines.Add(line);
    }

    /// <summary>Reads a value on a thread of its own and describes it, or how reading it ends.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="read">The function that reads the value.</param>
    /// <returns>The line.</returns>
    private static string Value(string name, Func<string> read)
    {
        var line = $"{name}: timeout";
        var text = string.Empty;
        Thread thread = new(() =>
        {
            var outcome = Describe(name, () => text = read());
            line = outcome.EndsWith("no exception", StringComparison.Ordinal) ? $"{name}: {text}" : outcome;
        })
        {
            IsBackground = true,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        _ = thread.Join(TimeoutMilliseconds);
        return line;
    }

    /// <summary>Runs an action and describes how it ends.</summary>
    /// <param name="name">The name of the observation.</param>
    /// <param name="action">The action.</param>
    /// <returns>The line.</returns>
    private static string Describe(string name, Action action)
    {
        try
        {
            action();
            return $"{name}: no exception";
        }
        catch (RightsManagementException exception)
        {
            return $"{name}: RightsManagementException {exception.FailureCode}";
        }
        catch (Exception exception)
        {
            return $"{name}: {exception.GetType().Name}";
        }
    }
}
