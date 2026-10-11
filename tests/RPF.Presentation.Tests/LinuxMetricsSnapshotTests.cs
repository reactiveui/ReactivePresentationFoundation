// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the metrics of a Linux desktop are read once per change of its settings and not once per question.</summary>
public sealed class LinuxMetricsSnapshotTests
{
    /// <summary>The number of questions each pass asks.</summary>
    private const int Passes = 5;

    /// <summary>Verifies that asking for every metric and font again and again reads the settings only the first time.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnchangedSettingsAreReadOnce()
    {
        var settings = new CountingSettings();
        var source = new LinuxMetricsSource(settings);
        AskEverything(source);
        var readsOfOnePass = settings.Reads;

        for (var pass = 0; pass < Passes; pass++)
        {
            AskEverything(source);
        }

        await Assert.That(readsOfOnePass).IsGreaterThan(0);
        await Assert.That(settings.Reads).IsEqualTo(readsOfOnePass);
    }

    /// <summary>Verifies that a new change stamp reads the settings again and answers with the new values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewStampReadsTheSettingsAgain()
    {
        var settings = new CountingSettings { Animations = "true" };
        var source = new LinuxMetricsSource(settings);
        _ = source.TryGetMetric(SystemMetric.MenuAnimation, out var before);
        settings.Animations = "false";
        _ = source.TryGetMetric(SystemMetric.MenuAnimation, out var unchanged);
        settings.ChangeStamp++;
        _ = source.TryGetMetric(SystemMetric.MenuAnimation, out var after);

        await Assert.That(before).IsEqualTo(1);
        await Assert.That(unchanged).IsEqualTo(1);
        await Assert.That(after).IsEqualTo(0);
    }

    /// <summary>Verifies that a snapshot reads the animation switch once for all of the switches, and the font of the interface once for its fonts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASnapshotReadsEachSharedSettingOnce()
    {
        var settings = new CountingSettings { Animations = "true" };
        var source = new LinuxMetricsSource(settings);
        AskEverything(source);

        await Assert.That(settings.ReadsOf("enable-animations")).IsEqualTo(1);
        await Assert.That(settings.ReadsOf("font-name")).IsEqualTo(1);
    }

    /// <summary>Asks for every metric and every font.</summary>
    /// <param name="source">The source.</param>
    private static void AskEverything(LinuxMetricsSource source)
    {
        for (var metric = SystemMetric.PrimaryScreenWidth; metric <= SystemMetric.UIEffects; metric++)
        {
            _ = source.TryGetMetric(metric, out _);
        }

        for (var role = SystemFontRole.Caption; role <= SystemFontRole.Icon; role++)
        {
            _ = source.TryGetFont(role, out _);
        }
    }

    /// <summary>Settings that count the reads and have a change stamp the test moves.</summary>
    private sealed class CountingSettings : ILinuxSettings, ILinuxChangeStamp
    {
        /// <summary>The schema of the interface settings of GNOME.</summary>
        private const string Interface = "org.gnome.desktop.interface";

        /// <summary>The reads per key.</summary>
        private readonly Dictionary<string, int> _reads = [];

        /// <summary>Gets or sets the value of the animation switch of GNOME.</summary>
        public string? Animations { get; set; } = "true";

        /// <inheritdoc/>
        public bool IsKde => false;

        /// <summary>Gets or sets the change stamp.</summary>
        public long ChangeStamp { get; set; }

        /// <summary>Gets the number of reads so far.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets the number of reads of a key.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The number of reads.</returns>
        public int ReadsOf(string key) => _reads.GetValueOrDefault(key);

        /// <inheritdoc/>
        public string? ReadGSetting(string schema, string key)
        {
            Count(key);
            return schema == Interface ? ReadInterface(key) : null;
        }

        /// <inheritdoc/>
        public string? ReadKdeSetting(string file, string group, string key)
        {
            Count(key);
            return null;
        }

        /// <inheritdoc/>
        public string? ReadGtkSetting(string key)
        {
            Count(key);
            return null;
        }

        /// <summary>Answers a key of the interface schema.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The value; null for a key the settings do not have.</returns>
        private string? ReadInterface(string key) => key switch
        {
            "enable-animations" => Animations,
            "font-name" => "Cantarell 11",
            _ => null,
        };

        /// <summary>Counts a read.</summary>
        /// <param name="key">The key.</param>
        private void Count(string key)
        {
            Reads++;
            _reads[key] = _reads.GetValueOrDefault(key) + 1;
        }
    }
}
#endif
