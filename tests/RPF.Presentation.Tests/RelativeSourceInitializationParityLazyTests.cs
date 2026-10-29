// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Loader;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's independently initialized shared relative sources.</summary>
public sealed class RelativeSourceInitializationParityLazyTests
{
    /// <summary>Constructing an ordinary source does not allocate the shared sources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedSourcesAreCreatedIndependentlyOnFirstAccess()
    {
        // A separate load context gives this test fresh static state without changing
        // the shared instances used by other tests or application code.
        var context = new AssemblyLoadContext("RelativeSourceLazyParity", isCollectible: true);
        try
        {
            var assembly = context.LoadFromAssemblyPath(typeof(RelativeSource).Assembly.Location);
            var type = assembly.GetType(typeof(RelativeSource).FullName!, throwOnError: true)!;
            var previous = type.GetField("_previousData", BindingFlags.Static | BindingFlags.NonPublic)!;
            var self = type.GetField("_self", BindingFlags.Static | BindingFlags.NonPublic)!;
            var templatedParent = type.GetField("_templatedParent", BindingFlags.Static | BindingFlags.NonPublic)!;
            _ = Activator.CreateInstance(type);

            await Assert.That(previous.GetValue(null)).IsNull();
            await Assert.That(self.GetValue(null)).IsNull();
            await Assert.That(templatedParent.GetValue(null)).IsNull();

            var selfProperty = type.GetProperty(nameof(RelativeSource.Self))!;
            var sharedSelf = selfProperty.GetValue(null);
            await Assert.That(sharedSelf).IsNotNull();
            await Assert.That(selfProperty.GetValue(null)).IsSameReferenceAs(sharedSelf);
            await Assert.That(self.GetValue(null)).IsSameReferenceAs(sharedSelf);
            await Assert.That(previous.GetValue(null)).IsNull();
            await Assert.That(templatedParent.GetValue(null)).IsNull();

            var previousProperty = type.GetProperty(nameof(RelativeSource.PreviousData))!;
            var sharedPrevious = previousProperty.GetValue(null);
            await Assert.That(sharedPrevious).IsNotNull();
            await Assert.That(previousProperty.GetValue(null)).IsSameReferenceAs(sharedPrevious);
            await Assert.That(previous.GetValue(null)).IsSameReferenceAs(sharedPrevious);
            await Assert.That(templatedParent.GetValue(null)).IsNull();

            var parentProperty = type.GetProperty(nameof(RelativeSource.TemplatedParent))!;
            var sharedParent = parentProperty.GetValue(null);
            await Assert.That(sharedParent).IsNotNull();
            await Assert.That(parentProperty.GetValue(null)).IsSameReferenceAs(sharedParent);
            await Assert.That(templatedParent.GetValue(null)).IsSameReferenceAs(sharedParent);

            var mode = type.GetProperty(nameof(RelativeSource.Mode))!;
            await Assert.That(mode.GetValue(sharedSelf)!.ToString()).IsEqualTo(nameof(RelativeSourceMode.Self));
            await Assert.That(mode.GetValue(sharedPrevious)!.ToString()).IsEqualTo(nameof(RelativeSourceMode.PreviousData));
            await Assert.That(mode.GetValue(sharedParent)!.ToString()).IsEqualTo(nameof(RelativeSourceMode.TemplatedParent));
        }
        finally
        {
            context.Unload();
        }
    }
}
