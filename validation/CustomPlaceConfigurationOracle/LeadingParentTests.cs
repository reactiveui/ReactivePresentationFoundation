// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace CustomPlaceConfigurationOracle;

/// <summary>Records leading parent custom-place configuration.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Observes parent syntax with distinct Desktop and process-parent fixtures.</summary>
    /// <param name="suffix">Suffix after the initial parent component.</param>
    /// <param name="exists">Whether the Desktop-parent target exists.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("", false)]
    [Arguments("\\", false)]
    [Arguments("/", false)]
    [Arguments("\\{0}", false)]
    [Arguments("\\{0}", true)]
    [Arguments("/{0}", false)]
    [Arguments("/{0}", true)]
    [Arguments("\\{0}\\child", false)]
    [Arguments("\\{0}\\child", true)]
    [Arguments("/{0}/child", false)]
    [Arguments("/{0}/child", true)]
    [Arguments("\\{0}\\", false)]
    [Arguments("\\{0}\\", true)]
    [Arguments("\\{0}/", false)]
    [Arguments("\\{0}/", true)]
    [Arguments("\\{0}\\child\\", false)]
    [Arguments("\\{0}\\child\\", true)]
    [Arguments("\\{0}/child/", false)]
    [Arguments("\\{0}/child/", true)]
    [Arguments("\\{0}/child\\", false)]
    [Arguments("\\{0}/child\\", true)]
    [Arguments("/{0}\\child/", false)]
    [Arguments("/{0}\\child/", true)]
    [Arguments("\\{0}\\child\\grandchild", false)]
    [Arguments("\\{0}\\child\\grandchild", true)]
    public Task LeadingParentObservation(string suffix, bool exists) => ObserveLeadingParent(suffix, exists);

    /// <summary>Creates and checks one leading parent fixture.</summary>
    /// <param name="suffix">The path suffix.</param>
    /// <param name="exists">Whether the Desktop target exists.</param>
    /// <returns>The assertions.</returns>
    private static async Task ObserveLeadingParent(string suffix, bool exists)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/LeadingParentObservation";
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!CanRunTrailingOracle(filter, desktop))
        {
            Skip.Test(DesktopIsolationMessage);
            return;
        }

        var desktopParent = Path.GetDirectoryName(desktop)!;
        var name = $"rpf-parent-place-{Guid.NewGuid():N}";
        var folder = Path.Combine(desktopParent, name);
        var relative = $"..{suffix.Replace("{0}", name, StringComparison.Ordinal)}";
        var target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(relative, desktop));
        EnsureUniqueFixture(folder);
        if (exists)
        {
            _ = Directory.CreateDirectory(target);
        }

        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveParent(relative, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        try
        {
            thread.Start();
            var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await TestContext.Current!.OutputWriter.WriteLineAsync(
                $"relative={relative}; exists={exists}; desktopParent={desktopParent}; shell={_firstPlacePath}; calls={observed.Calls}; error={observed.Error}");
            await AssertLeadingParentObservation(observed);
        }
        finally
        {
            if ((completion.Task.IsCompleted || !thread.IsAlive) && exists)
            {
                DeleteFixtureChain(target, desktopParent);
            }
        }
    }

    /// <summary>Checks that Shell rejected the leading parent path.</summary>
    /// <param name="observed">The calls and error.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertLeadingParentObservation((string Calls, Exception? Error) observed)
    {
        await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
        await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
        await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        await Assert.That(_firstPlacePath).IsNull();
    }

    /// <summary>Runs the leading parent observation on an isolated apartment.</summary>
    /// <param name="relative">The exact relative path.</param>
    /// <param name="completion">The observation completion.</param>
    private static void ObserveParent(string relative, TaskCompletionSource<(string Calls, Exception? Error)> completion)
    {
        try
        {
            var root = Directory.CreateTempSubdirectory("rpf-parent-cwd-");
            var previousDirectory = Environment.CurrentDirectory;
            (string Calls, Exception? Error) observed;
            try
            {
                using var fixture = new ParentFixture(root.FullName, relative);
                try
                {
                    Environment.CurrentDirectory = fixture.CurrentDirectory;
                    Exception? error = null;
                    var calls = Observe(RelativeParentMode, observeFailure: exception => error = exception, desktopName: relative);
                    observed = (calls, error);
                }
                finally
                {
                    Environment.CurrentDirectory = previousDirectory;
                }
            }
            finally
            {
                root.Delete();
            }

            completion.SetResult(observed);
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }

    /// <summary>Owns a process-directory fixture strictly within a temporary root.</summary>
    private sealed class ParentFixture : IDisposable
    {
        /// <summary>The owned root, which is not deleted by this fixture.</summary>
        private readonly string _root;

        /// <summary>The normalized relative target.</summary>
        private readonly string _target;

        /// <summary>Initializes a new instance of the <see cref="ParentFixture"/> class.</summary>
        /// <param name="root">The owned temporary root.</param>
        /// <param name="relative">The test path.</param>
        public ParentFixture(string root, string relative)
        {
            _root = root;
            CurrentDirectory = Directory.CreateDirectory(Path.Combine(root, "cwd")).FullName;
            _target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(relative, CurrentDirectory));
            if (!_target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(_target, root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Parent fixture escapes owned root.");
            }

            _ = Directory.CreateDirectory(_target);
        }

        /// <summary>Gets the isolated current directory.</summary>
        public string CurrentDirectory { get; }

        /// <summary>Removes only empty owned directories.</summary>
        public void Dispose()
        {
            if (!string.Equals(_target, _root, StringComparison.OrdinalIgnoreCase))
            {
                DeleteFixtureChain(_target, _root);
            }

            Directory.Delete(CurrentDirectory);
        }
    }
}
