// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>Exercises GTK recent-item activation with a private bookmark database.</summary>
[NotInParallel]
public sealed partial class GtkRecentLaunchTests
{
    /// <summary>Enables tests requiring an isolated native display.</summary>
    private const string NativeTestVariable = "RPF_GTK_RECENT_LAUNCH_TESTS";

    /// <summary>Explains why the native-only tests are skipped.</summary>
    private const string NativeTestSkip = "Run on an isolated Linux display with RPF_GTK_RECENT_LAUNCH_TESTS=1.";

    /// <summary>Checks isolated GTK launch, quoting and deferred URI substitution on one native thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecentItemLaunchPreservesArguments()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(NativeTestVariable) != "1")
        {
            Skip.Test(NativeTestSkip);
            return;
        }

        if (NativeMethods.Init(0, 0) == 0)
        {
            throw new InvalidOperationException("GTK could not initialize the isolated display.");
        }

        const string Uri = "file:///tmp/rpf-launch-item";
        const string EscapedUri = "file:///tmp/rpf%20space%25u";
        const int ExpectedCount = 4;
        const int ExpectedBuiltCount = 3;
        (string? CommandLine, string[] Arguments) basic;
        (string? CommandLine, string[] Arguments) quoted;
        (string? CommandLine, string[] Arguments) deferred;
        (string[] Literal, string[] Deferred, string[] Canonical, string[] Fallback) built;
        using (var harness = new RecentLaunchHarness())
        {
            basic = harness.Launch($"{harness.ScriptPath} --probe", Uri);
        }

        using (var harness = new RecentLaunchHarness(specialPath: true))
        {
            var executable = harness.ScriptPath.Replace("%", "%%%%", StringComparison.Ordinal);
            quoted = harness.Launch($"\"{executable}\" \"arg space\" \"quote'arg\" %%%%u %u", Uri);
            deferred = harness.Launch($"\"{executable}\" \"arg space\" \"quote'arg\" %%%%u %%u", EscapedUri, passFile: true);
            built = ProbeRecentCommand(harness);
        }

        await Assert.That(basic.Arguments.Length).IsEqualTo(1);
        await Assert.That(basic.Arguments[0]).IsEqualTo("--probe");
        await Assert.That(quoted.Arguments.Length).IsEqualTo(ExpectedCount);
        await Assert.That(quoted.Arguments[0]).IsEqualTo("arg space");
        await Assert.That(quoted.Arguments[1]).IsEqualTo("quote'arg");
        await Assert.That(quoted.Arguments[2]).IsEqualTo("%u");
        await Assert.That(quoted.Arguments[3]).IsEqualTo(Uri);
        await Assert.That(deferred.CommandLine).IsNotNull();
        await Assert.That(deferred.Arguments.Length).IsEqualTo(ExpectedCount);
        await Assert.That(deferred.Arguments[0]).IsEqualTo("arg space");
        await Assert.That(deferred.Arguments[1]).IsEqualTo("quote'arg");
        await Assert.That(deferred.Arguments[2]).IsEqualTo("%u");
        await Assert.That(deferred.Arguments[3]).IsEqualTo("/tmp/rpf space%u");
        const string SpecialArgument = "space ' \" \\ $ ` %u é😀";
        await Assert.That(built.Literal.Length).IsEqualTo(ExpectedBuiltCount);
        await Assert.That(built.Literal[0]).IsEqualTo(SpecialArgument);
        await Assert.That(built.Literal[1]).IsEqualTo(string.Empty);
        await Assert.That(built.Literal[2]).IsEqualTo(EscapedUri);
        await Assert.That(built.Deferred.Length).IsEqualTo(ExpectedBuiltCount);
        await Assert.That(built.Deferred[0]).IsEqualTo(SpecialArgument);
        await Assert.That(built.Deferred[1]).IsEqualTo(string.Empty);
        await Assert.That(built.Deferred[2]).IsEqualTo("/tmp/rpf space%u");
        await Assert.That(built.Canonical.Length).IsEqualTo(ExpectedBuiltCount);
        await Assert.That(built.Canonical[0]).IsEqualTo(SpecialArgument);
        await Assert.That(built.Canonical[1]).IsEqualTo(string.Empty);

        // GTK expands %u before GIO parses field codes, so the URI escapes are lost.
        // Keep this native characterization until the desktop activation contract is resolved.
        await Assert.That(built.Canonical[2]).IsEqualTo("file:///tmp/rpf0space5u");
        await Assert.That(built.Fallback.Length).IsEqualTo(1);
        await Assert.That(built.Fallback[0]).IsEqualTo(Uri);
    }

    /// <summary>Private recent-item database and executable for launch round trips.</summary>
    [SupportedOSPlatform("linux")]
    internal sealed class RecentLaunchHarness : IDisposable
    {
        /// <summary>Application name stored in the bookmark.</summary>
        private const string ApplicationName = "RPF launch test";

        /// <summary>Private database and script directory.</summary>
        private readonly string _root = Path.Combine(Path.GetTempPath(), $"rpf-recent-launch-{Guid.NewGuid():N}");

        /// <summary>Private captured argument file.</summary>
        private readonly string _output;

        /// <summary>Initializes a new instance of the <see cref="RecentLaunchHarness"/> class.</summary>
        /// <param name="specialPath">Whether the executable path contains spaces, apostrophes and a literal percent-u.</param>
        internal RecentLaunchHarness(bool specialPath = false)
        {
            _ = Directory.CreateDirectory(_root);
            var directory = specialPath ? Directory.CreateDirectory(Path.Combine(_root, "app space ' %u")).FullName : _root;
            ScriptPath = Path.Combine(directory, specialPath ? "capture space ' %u" : "capture");
            _output = Path.Combine(_root, "arguments");
            var output = ShellQuote(_output);
            var temporaryOutput = ShellQuote($"{_output}.tmp");
            var script = $"#!/bin/sh\n: > {temporaryOutput}\n" +
                $"for argument do printf '%s\\0' \"$argument\" >> {temporaryOutput}; done\n" +
                $"mv {temporaryOutput} {output}\n";
            File.WriteAllText(ScriptPath, script, new UTF8Encoding(false));
            File.SetUnixFileMode(ScriptPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        /// <summary>Gets the test-owned executable path.</summary>
        internal string ScriptPath { get; }

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(_root, recursive: true);

        /// <summary>Captures an argument vector directly, without GTK or GIO expansion.</summary>
        /// <param name="arguments">The arguments to pass to the capture script.</param>
        /// <returns>The arguments observed by the script.</returns>
        internal string[] CaptureDirectly(params string[] arguments)
        {
            File.Delete(_output);
            var start = new ProcessStartInfo(ScriptPath) { UseShellExecute = false };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the capture script.");
#if NET11_0_OR_GREATER
            var status = process.WaitForExitStatus();
            if (status.Canceled || status.Signal is not null || status.ExitCode != 0)
#else
            process.WaitForExit();
            if (process.ExitCode != 0)
#endif
            {
                throw new InvalidOperationException("The capture script failed.");
            }

            return ReadArguments();
        }

        /// <summary>Registers and launches the supplied command through GTK and GIO.</summary>
        /// <param name="command">The exact application command to store in the bookmark.</param>
        /// <param name="uri">The item URI.</param>
        /// <param name="passFile">Whether to pass the item to GIO as a GFile.</param>
        /// <param name="direct">Whether to execute GTK's expanded command directly through GLib.</param>
        /// <param name="suppliedUri">An optional different item supplied to GIO.</param>
        /// <returns>The application command observed by GIO and the exact argument vector.</returns>
        internal (string? CommandLine, string[] Arguments) Launch(string command, string uri, bool passFile = false, bool direct = false, string? suppliedUri = null)
        {
            var filename = Path.Combine(_root, $"{Guid.NewGuid():N}.xbel");
            var bookmark = NativeMethods.NewBookmark();
            try
            {
                NativeMethods.SetMime(bookmark, uri, "inode/directory");
                NativeMethods.AddApplication(bookmark, uri, ApplicationName, command);
                ThrowIfFailed(NativeMethods.SaveBookmark(bookmark, filename, out var error), error, "save bookmark");
            }
            finally
            {
                NativeMethods.FreeBookmark(bookmark);
            }

            var manager = NativeMethods.CreateManager(NativeMethods.ManagerType(), "filename", filename, 0);
            try
            {
                var info = NativeMethods.Lookup(manager, uri, out var error);
                ThrowIfNull(info, error, "look up recent item");
                try
                {
                    if (direct)
                    {
                        return LaunchBookmarkCommand(info);
                    }

                    var app = NativeMethods.CreateAppInfo(info, ApplicationName, out error);
                    ThrowIfNull(app, error, "create app info");
                    try
                    {
                        return LaunchApplication(app, suppliedUri ?? uri, passFile);
                    }
                    finally
                    {
                        NativeMethods.Unref(app);
                    }
                }
                finally
                {
                    NativeMethods.UnrefInfo(info);
                }
            }
            finally
            {
                const int MatchData = 16;
                var settings = NativeMethods.Settings();
                if (settings != 0)
                {
                    _ = NativeMethods.DisconnectByData(settings, MatchData, 0, 0, 0, 0, manager);
                }

                NativeMethods.Unref(manager);
            }
        }

        /// <summary>Quotes a string as one POSIX shell argument.</summary>
        /// <param name="value">The argument to quote.</param>
        /// <returns>The quoted argument.</returns>
        private static string ShellQuote(string value) => $"'{value.Replace("'", "'\\''", StringComparison.Ordinal)}'";

        /// <summary>Throws on a failed native boolean result.</summary>
        /// <param name="success">The native success value.</param>
        /// <param name="error">The owned native error, if any.</param>
        /// <param name="action">The operation description.</param>
        private static void ThrowIfFailed(int success, nint error, string action)
        {
            if (success != 0)
            {
                return;
            }

            ThrowNativeError(error, action);
        }

        /// <summary>Throws on a null native result.</summary>
        /// <param name="value">The native result.</param>
        /// <param name="error">The owned native error, if any.</param>
        /// <param name="action">The operation description.</param>
        private static void ThrowIfNull(nint value, nint error, string action)
        {
            if (value != 0)
            {
                return;
            }

            ThrowNativeError(error, action);
        }

        /// <summary>Throws and releases a native error.</summary>
        /// <param name="error">The owned native error, if any.</param>
        /// <param name="action">The operation description.</param>
        private static void ThrowNativeError(nint error, string action)
        {
            const int ErrorMessageOffset = 8;
            var message = error == 0 ? "unknown native error" : Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(error, ErrorMessageOffset));
            if (error != 0)
            {
                NativeMethods.FreeError(error);
            }

            throw new InvalidOperationException($"Could not {action}: {message}");
        }

        /// <summary>Executes GTK's expanded application command using GLib's command-line parser.</summary>
        /// <param name="info">The recent item.</param>
        /// <returns>The expanded command and captured arguments.</returns>
        private (string? CommandLine, string[] Arguments) LaunchBookmarkCommand(nint info)
        {
            if (NativeMethods.GetApplicationInfo(info, ApplicationName, out var command, 0, 0) == 0 || command == 0)
            {
                throw new InvalidOperationException("Could not retrieve the recent-item command.");
            }

            var text = Marshal.PtrToStringUTF8(command) ?? throw new InvalidOperationException("The recent-item command was null.");
            File.Delete(_output);
            ThrowIfFailed(NativeMethods.SpawnCommandLine(text, 0, 0, out var status, out var error), error, "spawn bookmark command");
            if (status != 0)
            {
                throw new InvalidOperationException("The bookmark command failed.");
            }

            return (text, ReadArguments());
        }

        /// <summary>Launches and captures the application.</summary>
        /// <param name="app">The native application descriptor.</param>
        /// <param name="uri">The recent item URI.</param>
        /// <param name="passFile">Whether to provide a file to the launcher.</param>
        /// <returns>The command and captured arguments.</returns>
        private (string? CommandLine, string[] Arguments) LaunchApplication(nint app, string uri, bool passFile)
        {
            var commandLine = Marshal.PtrToStringUTF8(NativeMethods.GetCommandLine(app));
            File.Delete(_output);
            var file = passFile ? NativeMethods.NewFile(uri) : 0;
            var files = passFile ? NativeMethods.AppendFile(0, file) : 0;
            try
            {
                ThrowIfFailed(NativeMethods.Launch(app, files, 0, out var error), error, "launch app info");
            }
            finally
            {
                if (files != 0)
                {
                    NativeMethods.FreeList(files);
                    NativeMethods.Unref(file);
                }
            }

            return (commandLine, ReadArguments());
        }

        /// <summary>Waits for the script's atomic argument capture.</summary>
        /// <returns>The captured argument vector.</returns>
        private string[] ReadArguments()
        {
            const int TimeoutSeconds = 5;
            const int PollMilliseconds = 10;
            var start = Stopwatch.GetTimestamp();
            while (!File.Exists(_output) && Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(TimeoutSeconds))
            {
                Thread.Sleep(PollMilliseconds);
            }

            if (!File.Exists(_output))
            {
                throw new TimeoutException("The launched test application did not capture its arguments.");
            }

            var text = Encoding.UTF8.GetString(File.ReadAllBytes(_output));
            if (text.Length > 0 && text[^1] != '\0')
            {
                throw new InvalidDataException("The captured argument vector is not NUL-terminated.");
            }

            return text.Length == 0 ? Array.Empty<string>() : text[..^1].Split('\0');
        }
    }

    /// <summary>Native GTK and GIO functions used by the launch harness.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads GTK's expanded command for a recent item.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_info_get_application_info", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int GetApplicationInfo(nint info, string name, out nint command, nint count, nint time);

        /// <summary>Executes a GLib-parsed command and waits for completion.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_spawn_command_line_sync", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SpawnCommandLine(string command, nint standardOutput, nint standardError, out int status, out nint error);

        /// <summary>Calls gtk_init_check.</summary>
        /// <param name="argc">The native argc argument.</param>
        /// <param name="argv">The native argv argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_init_check")]
        internal static partial int Init(nint argc, nint argv);

        /// <summary>Calls g_bookmark_file_new.</summary>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_new")]
        internal static partial nint NewBookmark();

        /// <summary>Calls g_bookmark_file_set_mime_type.</summary>
        /// <param name="bookmark">The native bookmark argument.</param>
        /// <param name="uri">The native uri argument.</param>
        /// <param name="mime">The native mime argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_set_mime_type", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void SetMime(nint bookmark, string uri, string mime);

        /// <summary>Calls g_bookmark_file_add_application.</summary>
        /// <param name="bookmark">The native bookmark argument.</param>
        /// <param name="uri">The native uri argument.</param>
        /// <param name="name">The native name argument.</param>
        /// <param name="command">The native command argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_add_application", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void AddApplication(nint bookmark, string uri, string name, string command);

        /// <summary>Calls g_bookmark_file_to_file.</summary>
        /// <param name="bookmark">The native bookmark argument.</param>
        /// <param name="filename">The native filename argument.</param>
        /// <param name="error">The native error argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_to_file", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SaveBookmark(nint bookmark, string filename, out nint error);

        /// <summary>Calls g_bookmark_file_free.</summary>
        /// <param name="bookmark">The native bookmark argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_bookmark_file_free")]
        internal static partial void FreeBookmark(nint bookmark);

        /// <summary>Calls g_error_free.</summary>
        /// <param name="error">The native error argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_error_free")]
        internal static partial void FreeError(nint error);

        /// <summary>Calls gtk_recent_manager_get_type.</summary>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_manager_get_type")]
        internal static partial nuint ManagerType();

        /// <summary>Calls g_object_new.</summary>
        /// <param name="type">The native type argument.</param>
        /// <param name="property">The native property argument.</param>
        /// <param name="filename">The native filename argument.</param>
        /// <param name="terminator">The native terminator argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_new", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint CreateManager(nuint type, string property, string filename, nint terminator);

        /// <summary>Calls gtk_recent_manager_lookup_item.</summary>
        /// <param name="manager">The native manager argument.</param>
        /// <param name="uri">The native uri argument.</param>
        /// <param name="error">The native error argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_manager_lookup_item", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint Lookup(nint manager, string uri, out nint error);

        /// <summary>Calls gtk_recent_info_create_app_info.</summary>
        /// <param name="info">The native info argument.</param>
        /// <param name="name">The native name argument.</param>
        /// <param name="error">The native error argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_info_create_app_info", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint CreateAppInfo(nint info, string name, out nint error);

        /// <summary>Calls gtk_recent_info_unref.</summary>
        /// <param name="info">The native info argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_recent_info_unref")]
        internal static partial void UnrefInfo(nint info);

        /// <summary>Calls g_app_info_get_commandline.</summary>
        /// <param name="app">The native app argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_app_info_get_commandline")]
        internal static partial nint GetCommandLine(nint app);

        /// <summary>Calls g_app_info_launch.</summary>
        /// <param name="app">The native app argument.</param>
        /// <param name="files">The native files argument.</param>
        /// <param name="context">The native context argument.</param>
        /// <param name="error">The native error argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_app_info_launch")]
        internal static partial int Launch(nint app, nint files, nint context, out nint error);

        /// <summary>Calls g_file_new_for_uri.</summary>
        /// <param name="uri">The native uri argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgio-2.0.so.0", EntryPoint = "g_file_new_for_uri", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nint NewFile(string uri);

        /// <summary>Calls g_list_append.</summary>
        /// <param name="list">The native list argument.</param>
        /// <param name="data">The native data argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_append")]
        internal static partial nint AppendFile(nint list, nint data);

        /// <summary>Calls g_list_free.</summary>
        /// <param name="list">The native list argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        internal static partial void FreeList(nint list);

        /// <summary>Calls gtk_settings_get_default.</summary>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_settings_get_default")]
        internal static partial nint Settings();

        /// <summary>Calls g_signal_handlers_disconnect_matched.</summary>
        /// <param name="instance">The native instance argument.</param>
        /// <param name="mask">The native mask argument.</param>
        /// <param name="signal">The native signal argument.</param>
        /// <param name="detail">The native detail argument.</param>
        /// <param name="closure">The native closure argument.</param>
        /// <param name="function">The native function argument.</param>
        /// <param name="data">The native data argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_handlers_disconnect_matched")]
        internal static partial uint DisconnectByData(nint instance, int mask, uint signal, uint detail, nint closure, nint function, nint data);

        /// <summary>Calls g_object_unref.</summary>
        /// <param name="instance">The native instance argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void Unref(nint instance);
    }
}
