// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the System.Security.RightsManagement public surface against the WPF WindowsBase contract.</summary>
public sealed class RightsManagementParityApiTests
{
    /// <summary>The ordinal of the Export right, which is the last ContentRight value.</summary>
    private const int ExportRightOrdinal = 12;

    /// <summary>The ordinal of the Internal authentication type, which follows Windows, Passport and WindowsPassport.</summary>
    private const int InternalAuthenticationOrdinal = 3;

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

    /// <summary>The exception type carries the Serializable attribute that WPF applies, and the failure code enumeration keeps WPF values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExceptionIsSerializableAndFailureCodesKeepWpfValues()
    {
        var serializable = typeof(RightsManagementException).GetCustomAttribute<SerializableAttribute>();
        await Assert.That(serializable is not null).IsTrue();

        var success = RightsManagementFailureCode.Success;
        var invalidLicense = RightsManagementFailureCode.InvalidLicense;
        var ownerLicenseNotFound = RightsManagementFailureCode.OwnerLicenseNotFound;
        await Assert.That((int)success).IsEqualTo(0);
        await Assert.That((int)invalidLicense).IsEqualTo(unchecked((int)0x8004CF00));
        await Assert.That((int)ownerLicenseNotFound).IsEqualTo(unchecked((int)0x8004CF75));
        await Assert.That(Enum.GetValues<RightsManagementFailureCode>().Length).IsEqualTo(FailureCodeCount);
    }

    /// <summary>The enumeration values for ContentRight, AuthenticationType and UserActivationMode keep WPF ordinals.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationOrdinalsMatchWpf()
    {
        var view = ContentRight.View;
        var export = ContentRight.Export;
        var internalType = AuthenticationType.Internal;
        var permanent = UserActivationMode.Permanent;
        var temporary = UserActivationMode.Temporary;
        await Assert.That((int)view).IsEqualTo(0);
        await Assert.That((int)export).IsEqualTo(ExportRightOrdinal);
        await Assert.That((int)internalType).IsEqualTo(InternalAuthenticationOrdinal);
        await Assert.That((int)permanent).IsEqualTo(0);
        await Assert.That((int)temporary).IsEqualTo(1);
    }
}
