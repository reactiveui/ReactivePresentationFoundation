// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.CompilerServices;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Exercises Unix folder-link resolution in a Native AOT executable.</summary>
public sealed class FolderLinkTests
{
    /// <summary>Relative targets under a linked ancestor resolve to the physical target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeTargetUsesPhysicalParent()
    {
        const string TargetName = "target";
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-folder-link-aot-");
        try
        {
            var actual = Directory.CreateDirectory(Path.Combine(root.FullName, "actual")).FullName;
            var parent = Directory.CreateDirectory(Path.Combine(actual, "parent")).FullName;
            var target = Directory.CreateDirectory(Path.Combine(actual, TargetName)).FullName;
            await File.WriteAllTextAsync(Path.Combine(target, "marker"), string.Empty);
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, TargetName));
            var alias = Path.Combine(root.FullName, "alias");
            _ = Directory.CreateSymbolicLink(alias, parent);
            _ = Directory.CreateSymbolicLink(Path.Combine(parent, "leaf"), Path.Combine("..", TargetName));
            var selected = Path.Combine(alias, "leaf") + Path.DirectorySeparatorChar;
            var names = new[] { selected };
            FolderDialogSelection.ResolveLinks(names, false);
            await Assert.That(names[0]).IsEqualTo(selected);
            FolderDialogSelection.ResolveLinks(names, true);
            await Assert.That(File.Exists(Path.Combine(names[0], "marker"))).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
