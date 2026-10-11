// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks XAML friend assembly visibility and its metadata cache.</summary>
public sealed class XamlFriendAssemblyVisibilityTests
{
    /// <summary>The synthetic reader assembly name.</summary>
    private const string ReaderAssemblyName = "VisibilityFriend.Reader";

    /// <summary>The synthetic assembly declaring friend access.</summary>
    private const string OwnerAssemblyName = "VisibilityFriend.Owner";

    /// <summary>The first synthetic public key token.</summary>
    private const string FirstToken = "0102030405060708";

    /// <summary>The second synthetic public key token.</summary>
    private const string SecondToken = "1112131415161718";

    /// <summary>An invalid version component used to verify metadata parsing.</summary>
    private const string InvalidVersionIdentity = "VisibilityFriend.Reader, Version=not-a-version";

    /// <summary>The metadata read count after checking two schema contexts.</summary>
    private const int MetadataReadsAcrossContexts = 2;

    /// <summary>Allows an assembly to inspect its own internal types without reading its metadata.</summary>
    [Test]
    public void SameAssemblyAllowsWithoutReadingMetadata()
    {
        var assembly = new VisibilityFriendAssembly(OwnerAssemblyName);
        bool visible = IsVisible(new(), assembly, assembly);
        Require(visible && assembly.MetadataReadCount == 0, "Same-assembly visibility read friend metadata.");
    }

    /// <summary>Matches a declared friend name using ordinal case-sensitive comparison.</summary>
    [Test]
    public void FriendNameUsesOrdinalCaseMatching()
    {
        var owner = new VisibilityFriendAssembly(OwnerAssemblyName, VisibilityFriendAttribute.Create(ReaderAssemblyName));
        var exactReader = new VisibilityFriendAssembly(ReaderAssemblyName);
        var differentlyCasedReader = new VisibilityFriendAssembly("visibilityfriend.reader");
        var context = new XamlSchemaContext();

        Require(IsVisible(context, owner, exactReader), "An exact friend assembly name was rejected.");
        Require(!IsVisible(context, owner, differentlyCasedReader), "A case-different friend assembly name was accepted.");
    }

    /// <summary>Denies a reader when the owner declares no friend assemblies.</summary>
    [Test]
    public void MissingFriendDeclarationDeniesAccess()
    {
        var owner = new VisibilityFriendAssembly(OwnerAssemblyName);
        var reader = new VisibilityFriendAssembly(ReaderAssemblyName);
        Require(!IsVisible(new(), owner, reader), "An undeclared reader was accepted.");
    }

    /// <summary>Checks a friend public key token and rejects a different token.</summary>
    [Test]
    public void PublicKeyTokenMustMatchWhenDeclared()
    {
        var owner = new VisibilityFriendAssembly(OwnerAssemblyName, VisibilityFriendAttribute.Create($"{ReaderAssemblyName}, PublicKeyToken={FirstToken}"));
        var matchingReader = new VisibilityFriendAssembly(ReaderAssemblyName, FirstToken);
        var mismatchingReader = new VisibilityFriendAssembly(ReaderAssemblyName, SecondToken);
        var context = new XamlSchemaContext();

        Require(IsVisible(context, owner, matchingReader), "The reader with the declared token was rejected.");
        Require(!IsVisible(context, owner, mismatchingReader), "The reader with a different token was accepted.");
    }

    /// <summary>Stops at the first same-name friend entry when its token does not match.</summary>
    [Test]
    public void FirstSameNameEntryWithWrongTokenPreventsLaterMatch()
    {
        var owner = new VisibilityFriendAssembly(
            OwnerAssemblyName,
            VisibilityFriendAttribute.Create($"{ReaderAssemblyName}, PublicKeyToken={FirstToken}"),
            VisibilityFriendAttribute.Create($"{ReaderAssemblyName}, PublicKeyToken={SecondToken}"));
        var reader = new VisibilityFriendAssembly(ReaderAssemblyName, SecondToken);

        Require(!IsVisible(new(), owner, reader), "A later same-name declaration overrode the first token mismatch.");
    }

    /// <summary>Ignores the reader token when the friend identity omits a token.</summary>
    [Test]
    public void MissingExpectedTokenDoesNotCheckReaderKey()
    {
        var owner = new VisibilityFriendAssembly(OwnerAssemblyName, VisibilityFriendAttribute.Create(ReaderAssemblyName));
        var reader = new VisibilityFriendAssembly(ReaderAssemblyName, FirstToken);
        Require(IsVisible(new(), owner, reader), "A friend without a token requirement was rejected.");
    }

    /// <summary>Requires an empty reader token when the friend identity explicitly declares an empty token.</summary>
    [Test]
    public void ExplicitEmptyExpectedTokenRequiresEmptyReaderToken()
    {
        var owner = new VisibilityFriendAssembly(OwnerAssemblyName, VisibilityFriendAttribute.Create($"{ReaderAssemblyName}, PublicKeyToken=null"));
        var emptyTokenReader = new VisibilityFriendAssembly(ReaderAssemblyName, (byte[])[]);
        var missingTokenReader = new VisibilityFriendAssembly(ReaderAssemblyName);
        var keyedReader = new VisibilityFriendAssembly(ReaderAssemblyName, FirstToken);
        var context = new XamlSchemaContext();

        Require(IsVisible(context, owner, emptyTokenReader), "An explicitly empty token did not match an empty reader token.");
        Require(!IsVisible(context, owner, missingTokenReader), "An explicitly empty token matched a missing reader token.");
        Require(!IsVisible(context, owner, keyedReader), "An explicitly empty token matched a non-empty reader token.");
    }

    /// <summary>Rejects a null friend identity with a schema exception that has no inner exception.</summary>
    [Test]
    public void NullFriendIdentityThrowsSchemaExceptionWithoutInnerException()
    {
        var owner = new VisibilityFriendAssembly(OwnerAssemblyName, VisibilityFriendAttribute.Create(null!));
        XamlSchemaException exception = CaptureSchemaException(() => IsVisible(new(), owner, new VisibilityFriendAssembly(ReaderAssemblyName)));
        Require(exception.InnerException is null, "A null friend identity unexpectedly had an inner exception.");
    }

    /// <summary>Wraps empty and malformed friend identities in schema exceptions.</summary>
    [Test]
    public void EmptyAndMalformedFriendIdentitiesWrapParseExceptions()
    {
        string[] invalidIdentities = [string.Empty, InvalidVersionIdentity];
        for (int i = 0; i < invalidIdentities.Length; i++)
        {
            var owner = new VisibilityFriendAssembly(OwnerAssemblyName, VisibilityFriendAttribute.Create(invalidIdentities[i]));
            XamlSchemaException exception = CaptureSchemaException(() => IsVisible(new(), owner, new VisibilityFriendAssembly(ReaderAssemblyName)));
            Require(exception.InnerException is ArgumentException or FileLoadException, "An invalid friend identity did not preserve its parse exception.");
        }
    }

    /// <summary>Parses all friend metadata before returning an earlier matching declaration.</summary>
    [Test]
    public void LaterInvalidFriendIdentityThrowsAfterEarlierMatch()
    {
        var owner = new VisibilityFriendAssembly(
            OwnerAssemblyName,
            VisibilityFriendAttribute.Create(ReaderAssemblyName),
            VisibilityFriendAttribute.Create(InvalidVersionIdentity));
        XamlSchemaException exception = CaptureSchemaException(() => IsVisible(new(), owner, new VisibilityFriendAssembly(ReaderAssemblyName)));
        Require(exception.InnerException is ArgumentException or FileLoadException, "A later invalid identity was not parsed before matching.");
    }

    /// <summary>Reads friend metadata once per source assembly and schema context.</summary>
    [Test]
    public void FriendMetadataIsReadOncePerSchemaContext()
    {
        var owner = new VisibilityFriendAssembly(OwnerAssemblyName, VisibilityFriendAttribute.Create(ReaderAssemblyName));
        var reader = new VisibilityFriendAssembly(ReaderAssemblyName);
        var firstContext = new XamlSchemaContext();
        var secondContext = new XamlSchemaContext();

        Require(IsVisible(firstContext, owner, reader) && IsVisible(firstContext, owner, reader), "Repeated friend checks failed.");
        Require(owner.MetadataReadCount == 1, "The first context read friend metadata more than once.");
        Require(IsVisible(secondContext, owner, reader), "The second context rejected the declared friend.");
        Require(owner.MetadataReadCount == MetadataReadsAcrossContexts, "Friend metadata was not cached independently per context.");
    }

    /// <summary>Invokes the internal visibility check and rethrows its original exception.</summary>
    /// <param name="context">The schema context.</param>
    /// <param name="owner">The assembly declaring internal types.</param>
    /// <param name="reader">The assembly reading XAML.</param>
    /// <returns>Whether the reader is a friend.</returns>
    private static bool IsVisible(XamlSchemaContext context, Assembly owner, Assembly reader)
    {
        MethodInfo method = typeof(XamlSchemaContext).GetMethod("AreInternalsVisibleTo", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The internal friend visibility method was not found.");
        try
        {
            return (bool)(method.Invoke(context, [owner, reader]) ?? false);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Captures a schema exception from the internal check.</summary>
    /// <param name="action">The visibility check.</param>
    /// <returns>The schema exception.</returns>
    private static XamlSchemaException CaptureSchemaException(Action action)
    {
        try
        {
            action();
        }
        catch (XamlSchemaException exception)
        {
            return exception;
        }

        throw new InvalidOperationException("An invalid friend identity did not throw XamlSchemaException.");
    }

    /// <summary>Requires a condition to hold.</summary>
    /// <param name="condition">The condition.</param>
    /// <param name="message">The failure message.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
