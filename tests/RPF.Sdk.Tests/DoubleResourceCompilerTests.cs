// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks CLR double resources in compiled dictionaries.</summary>
public sealed class DoubleResourceCompilerTests
{
    /// <summary>The source page used in the fixtures.</summary>
    private const string Page = "Numbers.xaml";

    /// <summary>Compiles double literals with invariant numeric parsing.</summary>
    /// <param name="number">The double literal.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("0.35")]
    [Arguments(" -2.5 ")]
    [Arguments("1e-3")]
    [Arguments("NaN")]
    [Arguments("Infinity")]
    [Arguments("-Infinity")]
    public async Task DoubleResourceCompiles(string number)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  xmlns:sys="clr-namespace:System;assembly=mscorlib">
                <Grid.Resources><sys:Double x:Key="Number">{{number}}</sys:Double></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains("global::System.Double.Parse(");
        await Assert.That(source).Contains("global::System.Globalization.CultureInfo.InvariantCulture");
        await Assert.That(source).Contains("[\"Number\"]");
    }

    /// <summary>Rejects invalid or structured numeric resources.</summary>
    /// <param name="content">The invalid double content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("not-a-number")]
    [Arguments("")]
    [Arguments("<sys:Double>1</sys:Double>")]
    public async Task InvalidDoubleResourceIsRejected(string content)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  xmlns:sys="clr-namespace:System;assembly=mscorlib">
                <Grid.Resources><sys:Double x:Key="Number">{{content}}</sys:Double></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(Page), Page);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }
}
