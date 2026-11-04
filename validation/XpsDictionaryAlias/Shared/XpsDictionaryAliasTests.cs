// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-loaded dictionary aliasing in an isolated application process.</summary>
public sealed class XpsDictionaryAliasTests
{
    /// <summary>The source key for the application resource.</summary>
    private const string ResourceKey = "shared";

    /// <summary>The initial dictionary entry key.</summary>
    private const string InitialKey = "initial";

    /// <summary>The shared package part name.</summary>
    private const string PartName = "dictionary.xaml";

    /// <summary>Source adopts the returned dictionary's entries and existing merged collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceSharesEntriesAndExistingMergedCollection()
    {
        var application = new Application();
#if !WPF_REFERENCE
        RPF.Presentation.PresentationRuntime.ActivateApplication(application);
#endif
        using var fixture = new Fixture();
        var shared = new ResourceDictionary { [InitialKey] = "initial value" };
        var existingMerged = shared.MergedDictionaries;
        existingMerged.Add(new ResourceDictionary { ["merged-before"] = "before" });
        application.Resources[ResourceKey] = shared;

        var destination = fixture.CreateDictionary();
        var originalMerged = destination.MergedDictionaries;
        destination.Source = new(PartName, UriKind.Relative);
        await Assert.That(destination[InitialKey]).IsEqualTo("initial value");
        await Assert.That(destination.MergedDictionaries).IsSameReferenceAs(existingMerged);
        await Assert.That(destination.MergedDictionaries).IsNotSameReferenceAs(originalMerged);
        await Assert.That(originalMerged.Count).IsEqualTo(0);
        await Assert.That(((ICollection)destination).SyncRoot).IsSameReferenceAs(((ICollection)shared).SyncRoot);
        shared["from-shared"] = "shared value";
        destination["from-destination"] = "destination value";
        existingMerged.Add(new ResourceDictionary { ["merged-after"] = "after" });
        await Assert.That(destination["from-shared"]).IsEqualTo("shared value");
        await Assert.That(shared["from-destination"]).IsEqualTo("destination value");
        await Assert.That(destination["merged-after"]).IsEqualTo("after");
        await AssertIndependentState(shared, destination);
#if !WPF_REFERENCE
        await AssertConcurrentStorage(shared, destination);
#endif
        await AssertOwnerNotifications(shared, destination);

        var missing = new Uri("missing.xaml", UriKind.Relative);
        await Assert.That(() => destination.Source = missing).Throws<InvalidOperationException>();
        await Assert.That(destination.Source).IsSameReferenceAs(missing);
        await Assert.That(destination.Count).IsEqualTo(0);
        await Assert.That(shared.Count).IsEqualTo(0);
        await Assert.That(shared.MergedDictionaries).IsSameReferenceAs(existingMerged);
        await Assert.That(destination["merged-before"]).IsEqualTo("before");

        var withoutMerged = new ResourceDictionary { [InitialKey] = "other" };
        application.Resources[ResourceKey] = withoutMerged;
        var otherDestination = fixture.CreateDictionary();
        otherDestination.Source = new(PartName, UriKind.Relative);
        withoutMerged.MergedDictionaries.Add(new ResourceDictionary { ["created-later"] = "later" });
        await Assert.That(otherDestination.Contains("created-later")).IsFalse();
        await Assert.That(otherDestination.MergedDictionaries).IsNotSameReferenceAs(withoutMerged.MergedDictionaries);
    }

    /// <summary>Checks that initialization and read-only state remain per dictionary.</summary>
    /// <param name="shared">The source dictionary.</param>
    /// <param name="destination">The alias dictionary.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertIndependentState(ResourceDictionary shared, ResourceDictionary destination)
    {
        shared.BeginInit();
        await Assert.That(() => destination.EndInit()).Throws<InvalidOperationException>();
        shared.EndInit();
        destination.BeginInit();
        await Assert.That(() => shared.EndInit()).Throws<InvalidOperationException>();
        destination.EndInit();
        var property = typeof(ResourceDictionary).GetProperty(nameof(ResourceDictionary.IsReadOnly))!;
        property.SetValue(shared, true);
        try
        {
            await Assert.That(shared.IsReadOnly).IsTrue();
            await Assert.That(destination.IsReadOnly).IsFalse();
        }
        finally
        {
            property.SetValue(shared, false);
        }
    }

#if !WPF_REFERENCE
    /// <summary>Checks RPF's additional synchronization across aliases and external SyncRoot locks.</summary>
    /// <param name="shared">The source dictionary.</param>
    /// <param name="destination">The alias dictionary.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertConcurrentStorage(ResourceDictionary shared, ResourceDictionary destination)
    {
        const int workers = 4;
        const int entries = 50;
        const int timeoutSeconds = 10;
        const int parity = 2;
        var tasks = new Task[workers];
        for (var index = 0; index < workers; index++)
        {
            var worker = index;
            tasks[index] = Task.Run(() =>
            {
                var dictionary = worker % parity == 0 ? shared : destination;
                for (var entry = 0; entry < entries; entry++)
                {
                    dictionary[$"parallel-{worker}-{entry}"] = entry;
                }
            });
        }

        await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
        for (var worker = 0; worker < workers; worker++)
        {
            for (var entry = 0; entry < entries; entry++)
            {
                var key = $"parallel-{worker}-{entry}";
                await Assert.That(shared[key]).IsEqualTo(entry);
                await Assert.That(destination[key]).IsEqualTo(entry);
            }
        }

        var reentrant = Task.Run(() =>
        {
            var root = ((ICollection)shared).SyncRoot;
            if (!Monitor.TryEnter(root, TimeSpan.FromSeconds(timeoutSeconds)))
            {
                throw new TimeoutException("Could not acquire the dictionary synchronization root.");
            }

            try
            {
                destination["locked"] = "value";
                return shared["locked"];
            }
            finally
            {
                Monitor.Exit(root);
            }
        });
        var result = await reentrant.WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
        await Assert.That(result).IsEqualTo("value");
    }
#endif

    /// <summary>Checks owner-specific invalidation when two dictionaries share entries.</summary>
    /// <param name="shared">The source dictionary.</param>
    /// <param name="destination">The alias dictionary.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertOwnerNotifications(ResourceDictionary shared, ResourceDictionary destination)
    {
        const string color = "color";
        const string mergedKey = "merged-color";
        shared[color] = Brushes.Red;
        var sourceTarget = new Border();
        var sourceOwner = new Border { Resources = shared, Child = sourceTarget };
        var destinationTarget = new Border();
        var destinationOwner = new Border { Resources = destination, Child = destinationTarget };
        sourceTarget.SetResourceReference(Border.BackgroundProperty, color);
        destinationTarget.SetResourceReference(Border.BackgroundProperty, color);
        await Assert.That(sourceTarget.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(destinationTarget.Background).IsSameReferenceAs(Brushes.Red);

        shared[color] = Brushes.Blue;
        await Assert.That(sourceTarget.Background).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(destinationTarget.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(destination[color]).IsSameReferenceAs(Brushes.Blue);
        destination[color] = Brushes.Green;
        await Assert.That(sourceTarget.Background).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(destinationTarget.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(shared[color]).IsSameReferenceAs(Brushes.Green);

        var merged = shared.MergedDictionaries[0];
        merged[mergedKey] = Brushes.Red;
        sourceTarget.SetResourceReference(Border.BackgroundProperty, mergedKey);
        destinationTarget.SetResourceReference(Border.BackgroundProperty, mergedKey);
        merged[mergedKey] = Brushes.Blue;
        await Assert.That(sourceTarget.Background).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(destinationTarget.Background).IsSameReferenceAs(Brushes.Blue);
        destination.MergedDictionaries.Add(new ResourceDictionary { [mergedKey] = Brushes.Green });
        await Assert.That(sourceTarget.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(destinationTarget.Background).IsSameReferenceAs(Brushes.Blue);
        GC.KeepAlive(sourceOwner);
        GC.KeepAlive(destinationOwner);
    }

    /// <summary>Owns a package containing a root StaticResource expression.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The dictionary resource MIME type.</summary>
        private const string DictionaryMime = "application/vnd.ms-package.xps-resourcedictionary+xml";

        /// <summary>The package's in-memory backing store.</summary>
        private readonly MemoryStream _stream = new();

        /// <summary>The registered package URI.</summary>
        private readonly Uri _packageUri = new($"file:///dictionary-alias-{Guid.NewGuid():N}.xps");

        /// <summary>The package.</summary>
        private readonly Package _package;

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        public Fixture()
        {
            _package = Package.Open(_stream, FileMode.Create, FileAccess.ReadWrite);
            var part = _package.CreatePart(new($"/Pages/{PartName}", UriKind.Relative), DictionaryMime);
            using var output = part.GetStream(FileMode.Create, FileAccess.Write);
            output.Write("<StaticResource xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' ResourceKey='shared'/>"u8);
            PackageStore.AddPackage(_packageUri, _package);
        }

        /// <summary>Creates an unsafe dictionary rooted at a page in the package.</summary>
        /// <returns>The configured dictionary.</returns>
        public ResourceDictionary CreateDictionary()
        {
            var dictionary = new ResourceDictionary();
            ((IUriContext)dictionary).BaseUri = PackUriHelper.Create(_packageUri, new("/Pages/page.fpage", UriKind.Relative));
            typeof(ResourceDictionary).GetProperty("IsUnsafe", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(dictionary, true);
            return dictionary;
        }

        /// <summary>Removes the registration and closes the package.</summary>
        public void Dispose()
        {
            PackageStore.RemovePackage(_packageUri);
            _package.Close();
            _stream.Dispose();
        }
    }
}
