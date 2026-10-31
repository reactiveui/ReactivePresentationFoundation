// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the System.Security.RightsManagement public surface against the WPF WindowsBase contract.</summary>
public sealed class RightsManagementParityApiTests
{
    /// <summary>The number of SecureEnvironment.Create overloads that WPF declares.</summary>
    private const int CreateOverloadCount = 2;

    /// <summary>The number of failure codes that WPF declares.</summary>
    private const int FailureCodeCount = 94;

    /// <summary>The number of public constructors on RightsManagementException.</summary>
    private const int ExceptionPublicConstructorCount = 7;

    /// <summary>The public member names that WPF declares on each type, sorted by name. Overloads appear once per overload.</summary>
    private static readonly Dictionary<Type, string[]> ExpectedPublicMembers = new()
    {
        [typeof(ContentGrant)] = ["Right", "User", "ValidFrom", "ValidUntil"],
        [typeof(ContentUser)] = ["AnyoneUser", "AuthenticationType", "Equals", "GetHashCode", "IsAuthenticated", "Name", "OwnerUser"],
        [typeof(CryptoProvider)] = ["BlockSize", "BoundGrants", "CanDecrypt", "CanEncrypt", "CanMergeBlocks", "Decrypt", "Dispose", "Encrypt"],
        [typeof(LocalizedNameDescriptionPair)] = ["Description", "Equals", "GetHashCode", "Name"],
        [typeof(PublishLicense)] =
        [
            "AcquireUseLicense", "AcquireUseLicenseNoUI", "ContentId", "DecryptUnsignedPublishLicense",
            "ReferralInfoName", "ReferralInfoUri", "ToString", "UseLicenseAcquisitionUrl",
        ],
        [typeof(RightsManagementException)] = ["FailureCode", "GetObjectData"],
        [typeof(SecureEnvironment)] = ["ApplicationManifest", "Create", "Create", "Dispose", "GetActivatedUsers", "IsUserActivated", "RemoveActivatedUser", "User"],
        [typeof(UnsignedPublishLicense)] = ["ContentId", "Grants", "LocalizedNameDescriptionDictionary", "Owner", "ReferralInfoName", "ReferralInfoUri", "Sign", "ToString"],
        [typeof(UseLicense)] = ["ApplicationData", "Bind", "ContentId", "Equals", "GetHashCode", "Owner", "ToString"],
    };

    /// <summary>The protected member names that WPF declares on each type, sorted by name.</summary>
    private static readonly Dictionary<Type, string[]> ExpectedProtectedMembers = new()
    {
        [typeof(CryptoProvider)] = ["Dispose", "Finalize"],
        [typeof(SecureEnvironment)] = ["Dispose"],
    };

    /// <summary>The number of public and protected constructors that WPF declares on each type.</summary>
    private static readonly Dictionary<Type, (int Public, int Protected)> ExpectedConstructors = new()
    {
        [typeof(ContentGrant)] = (2, 0),
        [typeof(ContentUser)] = (1, 0),
        [typeof(CryptoProvider)] = (0, 0),
        [typeof(LocalizedNameDescriptionPair)] = (1, 0),
        [typeof(PublishLicense)] = (1, 0),
        [typeof(RightsManagementException)] = (ExceptionPublicConstructorCount, 1),
        [typeof(SecureEnvironment)] = (0, 0),
        [typeof(UnsignedPublishLicense)] = (2, 0),
        [typeof(UseLicense)] = (1, 0),
    };

    /// <summary>The public and protected member signatures of each type, from the WindowsBase reference metadata. Out parameters omit the by-reference marker.</summary>
    private static readonly Dictionary<Type, string[]> ExpectedSignatures = new()
    {
        [typeof(ContentGrant)] =
        [
            "CTOR public (System.Security.RightsManagement.ContentUser user, System.Security.RightsManagement.ContentRight right)",
            "CTOR public (System.Security.RightsManagement.ContentUser user, System.Security.RightsManagement.ContentRight right, System.DateTime validFrom, System.DateTime validUntil)",
            "PROP System.DateTime ValidFrom get=public set=none",
            "PROP System.DateTime ValidUntil get=public set=none",
            "PROP System.Security.RightsManagement.ContentRight Right get=public set=none",
            "PROP System.Security.RightsManagement.ContentUser User get=public set=none",
        ],
        [typeof(ContentUser)] =
        [
            "CTOR public (System.String name, System.Security.RightsManagement.AuthenticationType authenticationType)",
            "PROP System.Security.RightsManagement.AuthenticationType AuthenticationType get=public set=none",
            "PROP System.Security.RightsManagement.ContentUser AnyoneUser get=public set=none static",
            "PROP System.Security.RightsManagement.ContentUser OwnerUser get=public set=none static",
            "PROP System.String Name get=public set=none",
            "METHOD public System.Boolean IsAuthenticated()",
            "METHOD public override System.Boolean Equals(System.Object obj)",
            "METHOD public override System.Int32 GetHashCode()",
        ],
        [typeof(CryptoProvider)] =
        [
            "PROP System.Boolean CanDecrypt get=public set=none",
            "PROP System.Boolean CanEncrypt get=public set=none",
            "PROP System.Boolean CanMergeBlocks get=public set=none",
            "PROP System.Collections.ObjectModel.ReadOnlyCollection<System.Security.RightsManagement.ContentGrant> BoundGrants get=public set=none",
            "PROP System.Int32 BlockSize get=public set=none",
            "METHOD protected override System.Void Finalize()",
            "METHOD protected virtual System.Void Dispose(System.Boolean disposing)",
            "METHOD public System.Byte[] Decrypt(System.Byte[] cryptoText)",
            "METHOD public System.Byte[] Encrypt(System.Byte[] clearText)",
            "METHOD public System.Void Dispose()",
        ],
        [typeof(LocalizedNameDescriptionPair)] =
        [
            "CTOR public (System.String name, System.String description)",
            "PROP System.String Description get=public set=none",
            "PROP System.String Name get=public set=none",
            "METHOD public override System.Boolean Equals(System.Object obj)",
            "METHOD public override System.Int32 GetHashCode()",
        ],
        [typeof(PublishLicense)] =
        [
            "CTOR public (System.String signedPublishLicense)",
            "PROP System.Guid ContentId get=public set=none",
            "PROP System.String ReferralInfoName get=public set=none",
            "PROP System.Uri ReferralInfoUri get=public set=none",
            "PROP System.Uri UseLicenseAcquisitionUrl get=public set=none",
            "METHOD public System.Security.RightsManagement.UnsignedPublishLicense DecryptUnsignedPublishLicense(System.Security.RightsManagement.CryptoProvider cryptoProvider)",
            "METHOD public System.Security.RightsManagement.UseLicense AcquireUseLicense(System.Security.RightsManagement.SecureEnvironment secureEnvironment)",
            "METHOD public System.Security.RightsManagement.UseLicense AcquireUseLicenseNoUI(System.Security.RightsManagement.SecureEnvironment secureEnvironment)",
            "METHOD public override System.String ToString()",
        ],
        [typeof(RightsManagementException)] =
        [
            "CTOR protected (System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)",
            "CTOR public ()",
            "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode)",
            "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode, System.Exception innerException)",
            "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode, System.String message)",
            "CTOR public (System.Security.RightsManagement.RightsManagementFailureCode failureCode, System.String message, System.Exception innerException)",
            "CTOR public (System.String message)",
            "CTOR public (System.String message, System.Exception innerException)",
            "PROP System.Security.RightsManagement.RightsManagementFailureCode FailureCode get=public set=none",
            "METHOD public override System.Void GetObjectData(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)",
        ],
        [typeof(SecureEnvironment)] =
        [
            "PROP System.Security.RightsManagement.ContentUser User get=public set=none",
            "PROP System.String ApplicationManifest get=public set=none",
            "METHOD protected virtual System.Void Dispose(System.Boolean disposing)",
            "METHOD public System.Void Dispose()",
            "METHOD public static System.Boolean IsUserActivated(System.Security.RightsManagement.ContentUser user)",
            "METHOD public static System.Collections.ObjectModel.ReadOnlyCollection<System.Security.RightsManagement.ContentUser> GetActivatedUsers()",
            "METHOD public static System.Security.RightsManagement.SecureEnvironment Create(System.String applicationManifest, "
                + "System.Security.RightsManagement.AuthenticationType authentication, System.Security.RightsManagement.UserActivationMode userActivationMode)",
            "METHOD public static System.Security.RightsManagement.SecureEnvironment Create(System.String applicationManifest, System.Security.RightsManagement.ContentUser user)",
            "METHOD public static System.Void RemoveActivatedUser(System.Security.RightsManagement.ContentUser user)",
        ],
        [typeof(UnsignedPublishLicense)] =
        [
            "CTOR public ()",
            "CTOR public (System.String publishLicenseTemplate)",
            "PROP System.Collections.Generic.ICollection<System.Security.RightsManagement.ContentGrant> Grants get=public set=none",
            "PROP System.Collections.Generic.IDictionary<System.Int32,System.Security.RightsManagement.LocalizedNameDescriptionPair> LocalizedNameDescriptionDictionary get=public set=none",
            "PROP System.Guid ContentId get=public set=public",
            "PROP System.Security.RightsManagement.ContentUser Owner get=public set=public",
            "PROP System.String ReferralInfoName get=public set=public",
            "PROP System.Uri ReferralInfoUri get=public set=public",
            "METHOD public System.Security.RightsManagement.PublishLicense Sign(System.Security.RightsManagement.SecureEnvironment secureEnvironment, "
                + "out System.Security.RightsManagement.UseLicense authorUseLicense)",
            "METHOD public override System.String ToString()",
        ],
        [typeof(UseLicense)] =
        [
            "CTOR public (System.String useLicense)",
            "PROP System.Collections.Generic.IDictionary<System.String,System.String> ApplicationData get=public set=none",
            "PROP System.Guid ContentId get=public set=none",
            "PROP System.Security.RightsManagement.ContentUser Owner get=public set=none",
            "METHOD public System.Security.RightsManagement.CryptoProvider Bind(System.Security.RightsManagement.SecureEnvironment secureEnvironment)",
            "METHOD public override System.Boolean Equals(System.Object x)",
            "METHOD public override System.Int32 GetHashCode()",
            "METHOD public override System.String ToString()",
        ],
    };

    /// <summary>The numeric value of each ContentRight member, copied from the WindowsBase 10.0.13 reference enumeration.</summary>
    private static readonly Dictionary<ContentRight, int> WpfContentRightValues = new()
    {
        [ContentRight.View] = 0,
        [ContentRight.Edit] = 1,
        [ContentRight.Print] = 2,
        [ContentRight.Extract] = 3,
        [ContentRight.ObjectModel] = 4,
        [ContentRight.Owner] = 5,
        [ContentRight.ViewRightsData] = 6,
        [ContentRight.Forward] = 7,
        [ContentRight.Reply] = 8,
        [ContentRight.ReplyAll] = 9,
        [ContentRight.Sign] = 10,
        [ContentRight.DocumentEdit] = 11,
        [ContentRight.Export] = 12,
    };

    /// <summary>The numeric value of each AuthenticationType member, copied from the WindowsBase 10.0.13 reference enumeration.</summary>
    private static readonly Dictionary<AuthenticationType, int> WpfAuthenticationTypeValues = new()
    {
        [AuthenticationType.Windows] = 0,
        [AuthenticationType.Passport] = 1,
        [AuthenticationType.WindowsPassport] = 2,
        [AuthenticationType.Internal] = 3,
    };

    /// <summary>The numeric value of each UserActivationMode member, copied from the WindowsBase 10.0.13 reference enumeration.</summary>
    private static readonly Dictionary<UserActivationMode, int> WpfUserActivationModeValues = new()
    {
        [UserActivationMode.Permanent] = 0,
        [UserActivationMode.Temporary] = 1,
    };

    /// <summary>Every type is a public, unsealed, non-abstract class.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryTypeIsAPublicUnsealedClass()
    {
        foreach (var type in ExpectedPublicMembers.Keys)
        {
            await Assert.That(type.IsPublic).IsTrue();
            await Assert.That(type.IsClass).IsTrue();
            await Assert.That(type.IsSealed).IsFalse();
            await Assert.That(type.IsAbstract).IsFalse();
        }
    }

    /// <summary>Base types match WPF: exceptions derive from Exception and every other type from object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseTypesMatchWpf()
    {
        await Assert.That(typeof(RightsManagementException).BaseType).IsEqualTo(typeof(Exception));
        foreach (var type in ExpectedPublicMembers.Keys)
        {
            if (type != typeof(RightsManagementException))
            {
                await Assert.That(type.BaseType).IsEqualTo(typeof(object));
            }
        }
    }

    /// <summary>Only CryptoProvider and SecureEnvironment implement IDisposable, and the exception implements ISerializable through Exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplementedInterfacesMatchWpf()
    {
        Type[] disposable = [typeof(IDisposable)];
        Type[] serializable = [typeof(ISerializable)];
        await Assert.That(typeof(CryptoProvider).GetInterfaces()).IsEquivalentTo(disposable);
        await Assert.That(typeof(SecureEnvironment).GetInterfaces()).IsEquivalentTo(disposable);
        await Assert.That(typeof(RightsManagementException).GetInterfaces()).IsEquivalentTo(serializable);
        await Assert.That(typeof(ContentGrant).GetInterfaces()).IsEmpty();
        await Assert.That(typeof(ContentUser).GetInterfaces()).IsEmpty();
        await Assert.That(typeof(LocalizedNameDescriptionPair).GetInterfaces()).IsEmpty();
        await Assert.That(typeof(PublishLicense).GetInterfaces()).IsEmpty();
        await Assert.That(typeof(UnsignedPublishLicense).GetInterfaces()).IsEmpty();
        await Assert.That(typeof(UseLicense).GetInterfaces()).IsEmpty();
    }

    /// <summary>The public declared members of each type are exactly the members that WPF declares.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMemberNamesMatchWpf()
    {
        foreach (var (type, expected) in ExpectedPublicMembers)
        {
            var names = new List<string>();
            foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (member is not ConstructorInfo && member is not MethodInfo { IsSpecialName: true })
                {
                    names.Add(member.Name);
                }
            }

            await Assert.That(names).IsEquivalentTo(expected);
        }
    }

    /// <summary>The protected declared members of each type are exactly the members that WPF declares.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedMemberNamesMatchWpf()
    {
        foreach (var type in ExpectedPublicMembers.Keys)
        {
            string[] expected = ExpectedProtectedMembers.TryGetValue(type, out var names) ? names : [];
            var actual = new List<string>();
            foreach (var member in type.GetMembers(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (member is MethodInfo { IsFamily: true })
                {
                    actual.Add(member.Name);
                }
            }

            await Assert.That(actual).IsEquivalentTo(expected);
        }
    }

    /// <summary>Public and protected constructor counts match WPF; internal constructors are not part of the contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorVisibilityMatchesWpf()
    {
        foreach (var (type, counts) in ExpectedConstructors)
        {
            var publicCount = 0;
            var protectedCount = 0;
            foreach (var constructor in type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (constructor.IsPublic)
                {
                    publicCount++;
                }
                else if (constructor.IsFamily)
                {
                    protectedCount++;
                }
            }

            await Assert.That(publicCount).IsEqualTo(counts.Public);
            await Assert.That(protectedCount).IsEqualTo(counts.Protected);
        }
    }

    /// <summary>The property accessors match WPF: read-only except where WPF exposes a setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyAccessorsMatchWpf()
    {
        await Assert.That(typeof(ContentUser).GetProperty(nameof(ContentUser.Name))!.CanWrite).IsFalse();
        await Assert.That(typeof(ContentGrant).GetProperty(nameof(ContentGrant.ValidFrom))!.CanWrite).IsFalse();
        await Assert.That(typeof(SecureEnvironment).GetProperty(nameof(SecureEnvironment.User))!.CanWrite).IsFalse();
        await Assert.That(typeof(UnsignedPublishLicense).GetProperty(nameof(UnsignedPublishLicense.Owner))!.CanWrite).IsTrue();
        await Assert.That(typeof(UnsignedPublishLicense).GetProperty(nameof(UnsignedPublishLicense.ContentId))!.CanWrite).IsTrue();
        await Assert.That(typeof(UnsignedPublishLicense).GetProperty(nameof(UnsignedPublishLicense.ReferralInfoName))!.CanWrite).IsTrue();
        await Assert.That(typeof(UnsignedPublishLicense).GetProperty(nameof(UnsignedPublishLicense.ReferralInfoUri))!.CanWrite).IsTrue();
        await Assert.That(typeof(UnsignedPublishLicense).GetProperty(nameof(UnsignedPublishLicense.Grants))!.CanWrite).IsFalse();
        await Assert.That(typeof(UnsignedPublishLicense).GetProperty(nameof(UnsignedPublishLicense.LocalizedNameDescriptionDictionary))!.CanWrite).IsFalse();
        await Assert.That(typeof(PublishLicense).GetProperty(nameof(PublishLicense.UseLicenseAcquisitionUrl))!.CanWrite).IsFalse();
    }

    /// <summary>The members that WPF exposes as static are static, and the instance members are not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticMembersMatchWpf()
    {
        await Assert.That(typeof(ContentUser).GetProperty(nameof(ContentUser.AnyoneUser))!.GetMethod!.IsStatic).IsTrue();
        await Assert.That(typeof(ContentUser).GetProperty(nameof(ContentUser.OwnerUser))!.GetMethod!.IsStatic).IsTrue();
        await Assert.That(typeof(ContentUser).GetProperty(nameof(ContentUser.Name))!.GetMethod!.IsStatic).IsFalse();
        await Assert.That(typeof(SecureEnvironment).GetMethod(nameof(SecureEnvironment.IsUserActivated))!.IsStatic).IsTrue();
        await Assert.That(typeof(SecureEnvironment).GetMethod(nameof(SecureEnvironment.GetActivatedUsers))!.IsStatic).IsTrue();
        await Assert.That(typeof(SecureEnvironment).GetMethod(nameof(SecureEnvironment.RemoveActivatedUser))!.IsStatic).IsTrue();

        var createOverloads = 0;
        foreach (var method in typeof(SecureEnvironment).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            if (method.Name == nameof(SecureEnvironment.Create))
            {
                createOverloads++;
            }
        }

        await Assert.That(createOverloads).IsEqualTo(CreateOverloadCount);
    }

    /// <summary>The signatures that carry WPF return types, by-reference parameters and virtual or override modifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MethodSignaturesMatchWpf()
    {
        var sign = typeof(UnsignedPublishLicense).GetMethod(nameof(UnsignedPublishLicense.Sign))!;
        await Assert.That(sign.ReturnType).IsEqualTo(typeof(PublishLicense));
        await Assert.That(sign.GetParameters()[1].ParameterType.IsByRef).IsTrue();
        await Assert.That(sign.GetParameters()[1].IsOut).IsTrue();
        await Assert.That(typeof(UseLicense).GetMethod(nameof(UseLicense.Bind))!.ReturnType).IsEqualTo(typeof(CryptoProvider));
        await Assert.That(typeof(CryptoProvider).GetMethod(nameof(CryptoProvider.Encrypt))!.ReturnType).IsEqualTo(typeof(byte[]));
        await Assert.That(typeof(CryptoProvider).GetMethod(nameof(CryptoProvider.Decrypt))!.ReturnType).IsEqualTo(typeof(byte[]));
        await Assert.That(typeof(RightsManagementException).GetMethod(nameof(RightsManagementException.GetObjectData))!.IsVirtual).IsTrue();
        await Assert.That(typeof(ContentUser).GetMethod(nameof(ContentUser.Equals), [typeof(object)])!.IsVirtual).IsTrue();
        await Assert.That(typeof(ContentUser).GetMethod(nameof(ContentUser.GetHashCode), Type.EmptyTypes)!.IsVirtual).IsTrue();
        await Assert.That(typeof(UseLicense).GetMethod(nameof(UseLicense.Equals), [typeof(object)])!.DeclaringType).IsEqualTo(typeof(UseLicense));
        await Assert.That(typeof(SecureEnvironment).GetMethod("Dispose", Type.EmptyTypes)!.IsFinal).IsTrue();
        await Assert.That(typeof(SecureEnvironment).GetMethod("Dispose", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, null, [typeof(bool)], null)!.IsVirtual).IsTrue();
    }

    /// <summary>The exception type carries the Serializable attribute that WPF applies, and the failure code enumeration has the WPF member count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExceptionIsSerializableAndFailureCodeCountMatchesWpf()
    {
        var serializable = typeof(RightsManagementException).GetCustomAttribute<SerializableAttribute>();
        await Assert.That(serializable is not null).IsTrue();
        await Assert.That(Enum.GetValues<RightsManagementFailureCode>().Length).IsEqualTo(FailureCodeCount);
    }

    /// <summary>The ContentRight enumeration has exactly the members and numeric values that WPF declares.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ContentRightMembersMatchWpf() => AssertEnumMembersMatchWpf(WpfContentRightValues);

    /// <summary>The AuthenticationType enumeration has exactly the members and numeric values that WPF declares.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task AuthenticationTypeMembersMatchWpf() => AssertEnumMembersMatchWpf(WpfAuthenticationTypeValues);

    /// <summary>The UserActivationMode enumeration has exactly the members and numeric values that WPF declares.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task UserActivationModeMembersMatchWpf() => AssertEnumMembersMatchWpf(WpfUserActivationModeValues);

    /// <summary>Every public and protected member has the parameter types, parameter names, accessors and modifiers of the WindowsBase reference metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MemberSignaturesMatchWpfReferenceMetadata()
    {
        foreach (var (type, expected) in ExpectedSignatures)
        {
            await Assert.That(DescribeMembers(type)).IsEquivalentTo(expected);
        }
    }

    /// <summary>Every public and protected member of each class has the names, parameter types and parameter names stored in the reference snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MemberSignaturesMatchStoredReferenceSnapshot()
    {
        var sections = ParseSnapshot(RightsManagementParityReferenceSnapshot.Members);
        await Assert.That(sections.Count).IsEqualTo(ExpectedPublicMembers.Count);
        foreach (var (name, expected) in sections)
        {
            var type = typeof(ContentGrant).Assembly.GetType(name, throwOnError: true)
                ?? throw new InvalidOperationException($"The snapshot names {name}, which the assembly does not contain.");
            await Assert.That(DescribeMembers(type)).IsEquivalentTo(expected);
        }
    }

    /// <summary>Checks an enumeration's underlying type, and that its members are exactly the WPF members with the WPF numeric values.</summary>
    /// <typeparam name="TEnum">The enumeration type.</typeparam>
    /// <param name="expected">The WPF members and their numeric values.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertEnumMembersMatchWpf<TEnum>(IReadOnlyDictionary<TEnum, int> expected)
        where TEnum : struct, Enum
    {
        await Assert.That(Enum.GetUnderlyingType(typeof(TEnum))).IsEqualTo(typeof(int));
        await Assert.That(Enum.GetValues<TEnum>()).IsEquivalentTo(expected.Keys);
        foreach (var (member, value) in expected)
        {
            await Assert.That(Convert.ToInt32(member, CultureInfo.InvariantCulture)).IsEqualTo(value);
        }
    }

    /// <summary>Splits the reference snapshot into the member lines of each bracketed type name.</summary>
    /// <param name="lines">The snapshot lines, including the bracketed type names.</param>
    /// <returns>The member lines keyed by full type name.</returns>
    private static Dictionary<string, List<string>> ParseSnapshot(IEnumerable<string> lines)
    {
        var sections = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var current = new List<string>();
        foreach (var line in lines)
        {
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                current = [];
                sections.Add(line[1..^1], current);
            }
            else
            {
                current.Add(line);
            }
        }

        return sections;
    }

    /// <summary>Describes each public and protected member that a type declares, in the layout of the reference metadata.</summary>
    /// <param name="type">The type to describe.</param>
    /// <returns>One description per member.</returns>
    private static List<string> DescribeMembers(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var lines = new List<string>();
        AddConstructors(type, flags, lines);
        AddProperties(type, flags, lines);
        AddMethods(type, flags, lines);
        return lines;
    }

    /// <summary>Adds a description for each exposed constructor that a type declares.</summary>
    /// <param name="type">The type to describe.</param>
    /// <param name="flags">The binding flags that select the declared members.</param>
    /// <param name="lines">The list that receives the descriptions.</param>
    private static void AddConstructors(Type type, BindingFlags flags, List<string> lines)
    {
        foreach (var constructor in type.GetConstructors(flags))
        {
            if (IsExposed(constructor))
            {
                lines.Add($"CTOR {Visibility(constructor)} ({FormatParameters(constructor.GetParameters())})");
            }
        }
    }

    /// <summary>Adds a description for each exposed property that a type declares.</summary>
    /// <param name="type">The type to describe.</param>
    /// <param name="flags">The binding flags that select the declared members.</param>
    /// <param name="lines">The list that receives the descriptions.</param>
    private static void AddProperties(Type type, BindingFlags flags, List<string> lines)
    {
        foreach (var property in type.GetProperties(flags))
        {
            if (!IsExposed(property.GetMethod) && !IsExposed(property.SetMethod))
            {
                continue;
            }

            var isStatic = property.GetMethod is { IsStatic: true } || property.SetMethod is { IsStatic: true };
            var staticSuffix = isStatic ? " static" : string.Empty;
            lines.Add($"PROP {FormatType(property.PropertyType)} {property.Name} get={Access(property.GetMethod)} set={Access(property.SetMethod)}{staticSuffix}");
        }
    }

    /// <summary>Adds a description for each exposed method that a type declares, except property accessors.</summary>
    /// <param name="type">The type to describe.</param>
    /// <param name="flags">The binding flags that select the declared members.</param>
    /// <param name="lines">The list that receives the descriptions.</param>
    private static void AddMethods(Type type, BindingFlags flags, List<string> lines)
    {
        foreach (var method in type.GetMethods(flags))
        {
            if (!method.IsSpecialName && IsExposed(method))
            {
                lines.Add($"METHOD {Visibility(method)} {Modifiers(method)}{FormatType(method.ReturnType)} {method.Name}({FormatParameters(method.GetParameters())})");
            }
        }
    }

    /// <summary>Reports whether a member is public or visible to derived types.</summary>
    /// <param name="member">The member to check, or <see langword="null"/> when the accessor is absent.</param>
    /// <returns><see langword="true"/> when the member is public, protected or protected internal; otherwise <see langword="false"/>.</returns>
    private static bool IsExposed(MethodBase? member) => member is not null && (member.IsPublic || member.IsFamily || member.IsFamilyOrAssembly);

    /// <summary>Gets the access level of an accessor, or <c>none</c> when the accessor is absent.</summary>
    /// <param name="accessor">The accessor to describe, or <see langword="null"/>.</param>
    /// <returns>The access level.</returns>
    private static string Access(MethodInfo? accessor) => accessor is null ? "none" : Visibility(accessor);

    /// <summary>Gets the access level of a member in the reference metadata wording.</summary>
    /// <param name="member">The member to describe.</param>
    /// <returns>The access level.</returns>
    private static string Visibility(MethodBase member)
    {
        if (member.IsPublic)
        {
            return "public";
        }

        if (member.IsFamily)
        {
            return "protected";
        }

        return member.IsFamilyOrAssembly ? "protected internal" : "internal";
    }

    /// <summary>Gets the modifiers of a method in the reference metadata wording, including the trailing space.</summary>
    /// <param name="method">The method to describe.</param>
    /// <returns>The modifiers, or an empty string.</returns>
    private static string Modifiers(MethodInfo method)
    {
        if (method.IsStatic)
        {
            return "static ";
        }

        if (method.IsAbstract)
        {
            return "abstract ";
        }

        if (method.IsVirtual && !method.IsFinal)
        {
            return (method.Attributes & MethodAttributes.NewSlot) != 0 ? "virtual " : "override ";
        }

        return string.Empty;
    }

    /// <summary>Formats a parameter list with each parameter's direction, type and name.</summary>
    /// <param name="parameters">The parameters to format.</param>
    /// <returns>The comma separated parameter list.</returns>
    private static string FormatParameters(ParameterInfo[] parameters)
    {
        var parts = new List<string>(parameters.Length);
        foreach (var parameter in parameters)
        {
            var direction = parameter.IsOut ? "out " : string.Empty;
            parts.Add($"{direction}{FormatType(parameter.ParameterType)} {parameter.Name}");
        }

        return string.Join(", ", parts);
    }

    /// <summary>Formats a type with its full name, generic arguments and array rank, without the by-reference marker.</summary>
    /// <param name="type">The type to format.</param>
    /// <returns>The formatted type.</returns>
    private static string FormatType(Type type)
    {
        if (type.IsByRef)
        {
            return FormatType(type.GetElementType()!);
        }

        if (type.IsArray)
        {
            return $"{FormatType(type.GetElementType()!)}[]";
        }

        if (!type.IsGenericType)
        {
            return type.FullName!;
        }

        var definition = type.GetGenericTypeDefinition().FullName!;
        var arguments = new List<string>();
        foreach (var argument in type.GetGenericArguments())
        {
            arguments.Add(FormatType(argument));
        }

        return $"{definition[..definition.IndexOf('`')]}<{string.Join(",", arguments)}>";
    }
}
