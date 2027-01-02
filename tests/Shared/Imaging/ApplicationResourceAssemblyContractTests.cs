// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Imaging;
using ReflectionAssembly = System.Reflection.Assembly;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the application's process-wide resource assembly contract.</summary>
[NotInParallel]
public sealed class ApplicationResourceAssemblyContractTests
{
    /// <summary>An entry-assembly process rejects an assignment to another assembly and retains its entry assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceAssemblyCannotBeReplacedWhenEntryAssemblyExists()
    {
        var entry = ReflectionAssembly.GetEntryAssembly();
        await Assert.That(entry).IsNotNull();
        var other = typeof(BitmapSource).Assembly;
        await Assert.That(other).IsNotSameReferenceAs(entry);
        await Assert.That(() => Application.ResourceAssembly = other).Throws<InvalidOperationException>();
        await Assert.That(Application.ResourceAssembly).IsSameReferenceAs(entry);
        Application.ResourceAssembly = entry!;
        await Assert.That(static () => Application.ResourceAssembly = null!).Throws<InvalidOperationException>();
        await Assert.That(Application.ResourceAssembly).IsSameReferenceAs(entry);
    }
}
