// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the helpers that locate splash screen images in the generated resources of an assembly.</summary>
public sealed class SplashScreenParityResourceTests
{
    /// <summary>A simple assembly name that carries no attributes, so its simple name is the whole name.</summary>
    private const string PlainName = "Plain";

    /// <summary>A missing or empty display name has no simple name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingOrEmptyDisplayNameHasNoSimpleName()
    {
        await Assert.That(SplashScreenResources.GetSimpleName(null)).IsEqualTo(string.Empty);
        await Assert.That(SplashScreenResources.GetSimpleName(string.Empty)).IsEqualTo(string.Empty);
    }

    /// <summary>A display name without attributes is its own simple name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimpleNameWithoutAttributesIsTheWholeName()
    {
        await Assert.That(SplashScreenResources.GetSimpleName(PlainName)).IsEqualTo(PlainName);
    }

    /// <summary>The version, culture and key attributes of a display name are dropped after the simple name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayNameAttributesAreDroppedAfterTheSimpleName()
    {
        await Assert.That(SplashScreenResources.GetSimpleName($"{PlainName}, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null")).IsEqualTo(PlainName);
    }

    /// <summary>An escaped comma in a display name is unescaped through the display-name parser.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapedCommaInDisplayNameIsUnescapedThroughAssemblyNameInfo()
    {
        await Assert.That(SplashScreenResources.GetSimpleName(@"Escaped\,Name, Version=1.0.0.0")).IsEqualTo("Escaped,Name");
    }

    /// <summary>A display name whose escapes cannot be parsed has no simple name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedEscapedDisplayNameHasNoSimpleName()
    {
        await Assert.That(SplashScreenResources.GetSimpleName(@"Broken\")).IsEqualTo(string.Empty);
    }

    /// <summary>An empty relative path names the base itself, so it has no resource identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyRelativePathHasNoResourceIdentifier()
    {
        await Assert.That(SplashScreenResources.ResourceIdFromRelativePath(string.Empty)).IsEqualTo(string.Empty);
    }

    /// <summary>An absolute URI with another scheme or host lies outside the base, so it has no resource identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsoluteUriOutsideTheBaseHasNoResourceIdentifier()
    {
        await Assert.That(SplashScreenResources.ResourceIdFromRelativePath("https://other.example/Splash.PNG")).IsEqualTo(string.Empty);
    }

    /// <summary>A relative path below the base is lower-cased into its resource identifier.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativePathBelowTheBaseIsLowerCasedIntoItsResourceIdentifier()
    {
        await Assert.That(SplashScreenResources.ResourceIdFromRelativePath("Images/Splash.PNG")).IsEqualTo("images/splash.png");
    }
}
