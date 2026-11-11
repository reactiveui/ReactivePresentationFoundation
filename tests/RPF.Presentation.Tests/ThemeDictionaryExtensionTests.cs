// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="ThemeDictionaryExtension"/>.</summary>
public sealed class ThemeDictionaryExtensionTests
{
    /// <summary>The constructor rejects a null assembly name and the extension needs one.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AssemblyNameIsRequired()
    {
        await Assert.That(static () => new ThemeDictionaryExtension(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new ThemeDictionaryExtension().ProvideValue(new Provider(new ResourceDictionary()))).Throws<InvalidOperationException>();
        await Assert.That(new ThemeDictionaryExtension("Lib").AssemblyName).IsEqualTo("Lib");
    }

    /// <summary>The value is a themed component URI and only a dictionary may be the target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProvidesThemedUriForDictionaryTargets()
    {
        var uri = (Uri)new ThemeDictionaryExtension("Lib").ProvideValue(new Provider(new ResourceDictionary()));
        await Assert.That(uri.OriginalString).IsEqualTo("/Lib;component/themes/Aero2.NormalColor.xaml");

        var framework = (Uri)new ThemeDictionaryExtension("PresentationFramework").ProvideValue(new Provider(new ResourceDictionary()));
        await Assert.That(framework.OriginalString).IsEqualTo("/PresentationFramework.Aero2;component/themes/Aero2.NormalColor.xaml");

        await Assert.That(static () => new ThemeDictionaryExtension("Lib").ProvideValue(new Provider(new object()))).Throws<InvalidOperationException>();
        await Assert.That(static () => new ThemeDictionaryExtension("Lib").ProvideValue(new Provider(null))).Throws<InvalidOperationException>();
    }

    /// <summary>A minimal service provider that exposes only the provide-value target.</summary>
    /// <param name="target">The target object, or null to expose no target service.</param>
    private sealed class Provider(object? target) : IServiceProvider, IProvideValueTarget
    {
        /// <inheritdoc/>
        public object TargetObject => target!;

        /// <inheritdoc/>
        public object? TargetProperty => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) && target is not null ? this : null;
    }
}
