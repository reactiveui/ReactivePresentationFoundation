// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks that a Native AOT publish turns off every opt-in reflection fallback of RPF.</summary>
public sealed class NativeAotFallbackSwitchTests
{
    /// <summary>The attribute that names a runtime feature switch in the sources.</summary>
    private const string SwitchAttribute = "FeatureSwitchDefinition(\"";

    /// <summary>The suffix of a reflection fallback switch.</summary>
    private const string FallbackSuffix = "ReflectionFallbackEnabled";

    /// <summary>The general switch, which the trimmed and the Native AOT group of the build assets turns off.</summary>
    private const string GeneralSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The condition of the item group that holds the Native AOT defaults.</summary>
    private const string AotCondition = "'$(PublishAot)' == 'true'";

    /// <summary>The fewest reflection fallback switches that the sources define.</summary>
    private const int MinimumSwitches = 10;

    /// <summary>The build assets that carry the defaults for a project in the repository and for a package consumer.</summary>
    private static readonly string[] AssetFiles = ["Directory.Build.targets", "build/RPF.RuntimeRegistration.targets"];

    /// <summary>The build assets of the repository and of the WindowsBase package turn each fallback switch off for a Native AOT publish.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryFallbackSwitchIsOffForNativeAot()
    {
        var root = FindRoot();
        var switches = FindFallbackSwitches(root);
        await Assert.That(switches.Count).IsGreaterThan(MinimumSwitches);
        foreach (var asset in AssetFiles)
        {
            var defaults = ReadNativeAotDefaults(Path.Combine(root, asset));
            foreach (var name in switches)
            {
                var actual = defaults.TryGetValue(name, out var value) ? value : "missing";
                await Assert.That(actual).IsEqualTo("false").Because($"{asset} must switch {name} off for a Native AOT publish");
            }
        }
    }

    /// <summary>The Native AOT defaults come before the trimmed defaults, which fill only a switch that is still missing.</summary>
    /// <remarks>The value serializer switch stays on for a trimmed publish that is not Native AOT.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeAotDefaultsComeBeforeTheTrimmedDefaults()
    {
        var root = FindRoot();
        foreach (var asset in AssetFiles)
        {
            var document = XDocument.Load(Path.Combine(root, asset));
            var aot = IndexOfGroup(document, AotCondition, exact: true);
            var trimmed = IndexOfGroup(document, "PublishTrimmed", exact: false);
            await Assert.That(aot).IsGreaterThanOrEqualTo(0);
            await Assert.That(aot).IsLessThan(trimmed).Because($"{asset} must apply the Native AOT defaults before the trimmed defaults, which only fill what is missing");
        }
    }

    /// <summary>Reads the switches that the Native AOT item group turns off.</summary>
    /// <param name="path">The build assets file.</param>
    /// <returns>The value of each switch the group sets.</returns>
    private static Dictionary<string, string> ReadNativeAotDefaults(string path)
    {
        var defaults = new Dictionary<string, string>(StringComparer.Ordinal);
        var group = FindGroup(XDocument.Load(path), AotCondition);
        if (group is null)
        {
            return defaults;
        }

        foreach (var option in group.Elements())
        {
            if (option.Name.LocalName == "RuntimeHostConfigurationOption" && option.Attribute("Include")?.Value is { } name)
            {
                defaults[name] = option.Attribute("Value")?.Value ?? string.Empty;
            }
        }

        return defaults;
    }

    /// <summary>Finds the position of an item group among the item groups of the build assets.</summary>
    /// <param name="document">The build assets.</param>
    /// <param name="condition">The condition, or a part of it.</param>
    /// <param name="exact">Whether the condition must match completely.</param>
    /// <returns>The position, or -1.</returns>
    private static int IndexOfGroup(XDocument document, string condition, bool exact)
    {
        var index = 0;
        foreach (var element in document.Root!.Elements())
        {
            if (element.Name.LocalName != "ItemGroup")
            {
                continue;
            }

            var actual = element.Attribute("Condition")?.Value;
            if (actual is not null && (exact ? actual == condition : actual.Contains(condition, StringComparison.Ordinal)))
            {
                return index;
            }

            index++;
        }

        return -1;
    }

    /// <summary>Finds the item group with a condition.</summary>
    /// <param name="document">The build assets.</param>
    /// <param name="condition">The exact condition.</param>
    /// <returns>The group, or null.</returns>
    private static XElement? FindGroup(XDocument document, string condition)
    {
        foreach (var element in document.Root!.Elements())
        {
            if (element.Name.LocalName == "ItemGroup" && element.Attribute("Condition")?.Value == condition)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Collects the names of the reflection fallback switches that the sources define, except the general one.</summary>
    /// <param name="root">The repository root.</param>
    /// <returns>The sorted switch names.</returns>
    private static SortedSet<string> FindFallbackSwitches(string root)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var separator = Path.DirectorySeparatorChar;
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{separator}obj{separator}", StringComparison.Ordinal) || file.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            var offset = 0;
            while (true)
            {
                var found = text.IndexOf(SwitchAttribute, offset, StringComparison.Ordinal);
                if (found < 0)
                {
                    break;
                }

                var start = found + SwitchAttribute.Length;
                var end = text.IndexOf('"', start);
                var name = text[start..end];
                if (name.EndsWith(FallbackSuffix, StringComparison.Ordinal) && name != GeneralSwitch)
                {
                    _ = names.Add(name);
                }

                offset = end;
            }
        }

        return names;
    }

    /// <summary>Finds the repository root from the test assembly.</summary>
    /// <returns>The directory that holds the build assets.</returns>
    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.targets")) && Directory.Exists(Path.Combine(directory.FullName, "build")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("The repository root was not found.");
    }
}
