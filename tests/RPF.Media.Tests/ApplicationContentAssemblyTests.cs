// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Runtime.Loader;
using System.Windows.Media;
using System.Windows.Resources;
using ReflectionAssembly = System.Reflection.Assembly;

[assembly: AssemblyAssociatedContentFile("rpf-entry-component.fixture")]

namespace RPF.Media.Tests;

/// <summary>Checks entry-assembly content lookup across assembly load contexts.</summary>
[NotInParallel]
public sealed class ApplicationContentAssemblyTests
{
    /// <summary>A component URI for a second load of the entry file resolves entry content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComponentFromSecondLoadFindsEntryContent()
    {
        const string ContentName = "rpf-entry-component.fixture";
        const string Content = "component content";
        var entry = ReflectionAssembly.GetEntryAssembly() ?? throw new InvalidOperationException("No entry assembly is available.");
        var context = new AssemblyLoadContext("RPF duplicate entry test", isCollectible: true);
        string file = Path.Combine(AppContext.BaseDirectory, ContentName);
        bool createdFile = false;
        try
        {
            await using (var created = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
            {
                createdFile = true;
                await using var writer = new StreamWriter(created);
                await writer.WriteAsync(Content);
            }

            var duplicate = context.LoadFromAssemblyPath(entry.Location);
            await Assert.That(ReferenceEquals(entry, duplicate)).IsFalse();
            var part = new Uri($"/{entry.GetName().Name};component/{ContentName}", UriKind.Relative);
            var uri = PackUriHelper.Create(new("application:///"), part);
            await using var stream = OpenTypeApplicationFontResource.OpenImageOrProfile(uri);
            using var reader = new StreamReader(stream);
            await Assert.That(await reader.ReadToEndAsync()).IsEqualTo(Content);
        }
        finally
        {
            context.Unload();
            if (createdFile)
            {
                File.Delete(file);
            }
        }
    }
}
