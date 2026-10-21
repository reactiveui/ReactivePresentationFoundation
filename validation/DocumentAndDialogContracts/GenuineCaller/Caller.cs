// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using Microsoft.Win32;

namespace DocumentAndDialogCompatibility;

/// <summary>Calls document and dialog contracts compiled only against official WPF references.</summary>
public static class Caller
{
    /// <summary>Creates and mutates document destinations and consumes both shortcut constructors.</summary>
    /// <returns>The resulting names, path and known-folder identifier.</returns>
    public static string Run()
    {
        var collection = new LinkTargetCollection();
        var first = new LinkTarget { Name = "chapterOne" };
        var second = new LinkTarget { Name = "chapterTwo" };
        _ = collection.Add(first);
        collection.Insert(0, second);
        collection[1] = first;
        var copy = new LinkTarget[2];
        collection.CopyTo(copy, 0);
        var contains = collection.Contains(first);
        var index = collection.IndexOf(first);
        collection.Remove(second);
        var place = new FileDialogCustomPlace(path: "/tmp/documents");
        var known = new FileDialogCustomPlace(knownFolder: FileDialogCustomPlaces.Documents.KnownFolder);
        return $"{copy[0].Name}:{collection[0].Name}:{contains}:{index}:{place.Path}:{known.KnownFolder:D}";
    }
}
