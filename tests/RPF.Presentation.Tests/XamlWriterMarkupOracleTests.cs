// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF loader's treatment of markup extensions that set their own target.</summary>
[NotInParallel]
public sealed class XamlWriterMarkupOracleTests
{
    /// <summary>The test extension assigned through the WPF XAML reader.</summary>
    private const string Markup = "<local:MarkupOracleTarget xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests' Value='{local:MarkupOracleInstall}'/>";

    /// <summary>WPF assigns a returned raw value a second time, and rejects a returned installed expression.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CustomExtensionAssignmentMatchesWpf()
    {
        const int ExpectedCoercions = 2;
        MarkupOracleInstallExtension.ReturnExpression = false;
        MarkupOracleTarget.Coercions = 0;
        var target = (MarkupOracleTarget)XamlReader.Parse(Markup);
        await Assert.That(target.ReadLocalValue(MarkupOracleTarget.ValueProperty)).IsSameReferenceAs(MarkupOracleInstallExtension.Token);
        await Assert.That(MarkupOracleTarget.Coercions).IsEqualTo(ExpectedCoercions);

        MarkupOracleInstallExtension.ReturnExpression = true;
        try
        {
            var error = await Assert.That(static () => XamlReader.Parse(Markup)).Throws<XamlParseException>();
            await Assert.That(error!.InnerException).IsTypeOf<ArgumentException>();
        }
        finally
        {
            MarkupOracleInstallExtension.ReturnExpression = false;
        }
    }

    /// <summary>Returning a binding's current value replaces the binding, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReturnedEffectiveValueReplacesBinding()
    {
        MarkupOracleInstallExtension.ReturnBindingValue = true;
        try
        {
            var target = (MarkupOracleTarget)XamlReader.Parse(Markup);
            await Assert.That(target.Value).IsSameReferenceAs(MarkupOracleInstallExtension.Token);
            await Assert.That(BindingOperations.IsDataBound(target, MarkupOracleTarget.ValueProperty)).IsFalse();
        }
        finally
        {
            MarkupOracleInstallExtension.ReturnBindingValue = false;
        }
    }

    /// <summary>The WPF schema uses dependency-property assignment rather than the CLR wrapper.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WpfSchemaBypassesTheClrWrapper()
    {
        MarkupOracleTarget.ThrowInSetter = true;
        try
        {
            var target = (MarkupOracleTarget)XamlReader.Parse(Markup);
            await Assert.That(target.Value).IsSameReferenceAs(MarkupOracleInstallExtension.Token);
        }
        finally
        {
            MarkupOracleTarget.ThrowInSetter = false;
        }
    }

    /// <summary>Errors from the markup extension retain their original cause.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExtensionFailureIsWrapped()
    {
        MarkupOracleInstallExtension.ThrowAfterSet = true;
        try
        {
            var error = await Assert.That(static () => XamlReader.Parse(Markup)).Throws<XamlParseException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(error.InnerException!.Message).IsEqualTo("extension failure");
        }
        finally
        {
            MarkupOracleInstallExtension.ThrowAfterSet = false;
        }
    }

    /// <summary>A direct binding markup extension remains attached and follows source changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DirectBindingRemainsLive()
    {
        const string DirectMarkup = "<local:MarkupOracleTarget xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests' " +
            "Value='{Binding Value, Source={x:Static local:MarkupOracleInstallExtension.BindingSource}}'/>";
        var source = new XamlWriterLocalMarkupValueTests.Source { Value = "initial" };
        MarkupOracleInstallExtension.BindingSource = source;
        try
        {
            var target = (MarkupOracleTarget)XamlReader.Parse(DirectMarkup);
            await Assert.That(BindingOperations.IsDataBound(target, MarkupOracleTarget.ValueProperty)).IsTrue();
            await Assert.That(target.Value).IsEqualTo("initial");
            source.Value = "updated";
            await Assert.That(target.Value).IsEqualTo("updated");
        }
        finally
        {
            MarkupOracleInstallExtension.BindingSource = null;
        }
    }
}
