// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.App.Smoke.Tests;

/// <summary>Verifies shared live telemetry across separately hosted dashboard windows.</summary>
public sealed partial class DashboardApplicationTests
{
    /// <summary>Names the optional browser-enabled dashboard executable.</summary>
    private const string BrowserApplicationVariable = "RPF_BROWSER_DASHBOARD_APP";

    /// <summary>Names the optional portable browser-enabled dashboard executable.</summary>
    private const string PortableBrowserApplicationVariable = "RPF_PORTABLE_BROWSER_DASHBOARD_APP";

    /// <summary>Explains the prerequisite for browser smoke tests.</summary>
    private const string BrowserApplicationRequired = "Set RPF_BROWSER_DASHBOARD_APP to a dashboard with a working browser engine.";

    /// <summary>Names the binding and style gallery probe phase.</summary>
    private const string BindingStyleGalleryPhase = "binding-style-gallery";

    /// <summary>The default dashboard process timeout in seconds.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The longer timeout for the expanded image gallery in seconds.</summary>
    private const int GalleryTimeoutSeconds = 60;

    /// <summary>Checks normal application startup, data updates, editing and shutdown.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardSharesLiveState(CancellationToken cancellationToken) =>
        RunDashboard(null, cancellationToken);

    /// <summary>Checks that the report checklist displays nested list content.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardDisplaysListContent(CancellationToken cancellationToken) =>
        RunDashboard("rich-list", cancellationToken);

    /// <summary>Checks the rich editor's in-memory text and RTF transfer.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardInspectsTransferFormats(CancellationToken cancellationToken) =>
        RunDashboard("rich-transfer", cancellationToken);

    /// <summary>Checks the plain and rich text spelling example.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesSpelling(CancellationToken cancellationToken) =>
        RunDashboard("spell-check", cancellationToken);

    /// <summary>Checks the binding-validation workspace in a separate bounded application run.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesBindingValidation(CancellationToken cancellationToken) =>
        RunDashboard("binding-validation", cancellationToken);

    /// <summary>Checks the MultiBinding workspace in a separate bounded application run.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesMultiBinding(CancellationToken cancellationToken) =>
        RunDashboard("multi-binding", cancellationToken);

    /// <summary>Checks the routed-command workspace in a separate bounded application run.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesRoutedCommands(CancellationToken cancellationToken) =>
        RunDashboard("routed-commands", cancellationToken);

    /// <summary>Checks style and template trigger transitions in a separate application run.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesTriggerStates(CancellationToken cancellationToken) =>
        RunDashboard("trigger-states", cancellationToken);

    /// <summary>Checks selector composition and workspace isolation.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesSelectorComposition(CancellationToken cancellationToken) =>
        RunDashboard("selector-composition", cancellationToken);

    /// <summary>Checks template selection and reusable composed controls.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesTemplateSelectors(CancellationToken cancellationToken) =>
        RunDashboard("template-selectors", cancellationToken);

    /// <summary>Checks reusable controls, dependency properties and editable bindings.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesAdvancedControls(CancellationToken cancellationToken) =>
        RunDashboard("advanced-controls", cancellationToken);

    /// <summary>Checks compiled bindings and their native WPF equivalents.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesCompiledBindings(CancellationToken cancellationToken) =>
        RunDashboard("compiled-bindings", cancellationToken);

    /// <summary>Checks the SDK-switch binding and templated button interaction.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesSdkSwitch(CancellationToken cancellationToken) =>
        RunDashboard("sdk-switch", cancellationToken);

    /// <summary>Checks reactive frame rendering and PNG saving.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesReactiveFrame(CancellationToken cancellationToken) =>
        RunDashboard("reactive-frame", cancellationToken);

    /// <summary>Checks date, custom and contextual value serialization round trips.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesValueSerialization(CancellationToken cancellationToken) =>
        RunDashboard("value-serialization", cancellationToken);

    /// <summary>Checks auto-generated data-grid columns, row context, selection and editing.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesDataGrid(CancellationToken cancellationToken) =>
        RunDashboard("data-grid", cancellationToken);

    /// <summary>Checks merged migration resources and the bound click counter.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesMigrationResources(CancellationToken cancellationToken) =>
        RunDashboard("migration-resources", cancellationToken);

    /// <summary>Checks the separately compiled reusable-control compatibility workspace.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesReusableControlCompatibility(CancellationToken cancellationToken) =>
        RunDashboard("reusable-control-compatibility", cancellationToken);

    /// <summary>Checks the relative-source binding workspace and its owned-window lifecycle.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesRelativeBindings(CancellationToken cancellationToken) =>
        RunDashboard("relative-bindings", cancellationToken);

    /// <summary>Checks the maintenance planner's date controls and shared selection.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesMaintenancePlanner(CancellationToken cancellationToken) =>
        RunDashboard("maintenance-planner", cancellationToken);

    /// <summary>Checks image conversion and navigation in the inspection gallery.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesInspectionGallery(CancellationToken cancellationToken) =>
        RunDashboard("inspection-gallery", cancellationToken);

    /// <summary>Checks collection currency, grouping and editing in an independently bounded application run.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesCollectionViews(CancellationToken cancellationToken) =>
        RunDashboard("collection-view", cancellationToken);

    /// <summary>Checks live resource replacement through local values and style setters.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesStyleResources(CancellationToken cancellationToken) =>
        RunDashboard("style-resources", cancellationToken);

    /// <summary>Checks the keyboard focus and navigation workspace scenario.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesKeyboardNavigation(CancellationToken cancellationToken) =>
        RunDashboard("keyboard-navigation", cancellationToken);

    /// <summary>Checks the asset hierarchy selection and removal scenario.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesAssetHierarchy(CancellationToken cancellationToken) =>
        RunDashboard("asset-hierarchy", cancellationToken);

    /// <summary>Checks the actual layout lab size and mode controls.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesLayoutLab(CancellationToken cancellationToken) =>
        RunDashboard("layout-controls", cancellationToken);

    /// <summary>Checks that the catalog's filter controls remain synchronized.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardSynchronizesCatalogPolicy(CancellationToken cancellationToken) =>
        RunDashboard("catalog-policy", cancellationToken);

    /// <summary>Checks the interaction lab's bounded background updates.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesBackgroundUpdates(CancellationToken cancellationToken) =>
        RunDashboard("interaction-background", cancellationToken);

    /// <summary>Checks the shared command across the desktop menu and button.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesDesktopMenus(CancellationToken cancellationToken) =>
        RunDashboard("desktop-menus", cancellationToken);

    /// <summary>Checks nested task editing, filtering, theme resources and rendering in the showcase.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesTaskBoard(CancellationToken cancellationToken) =>
        RunDashboard("task-board", cancellationToken);

    /// <summary>Checks binding, style, template and resource behavior in the showcase gallery.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesBindingStyleGallery(CancellationToken cancellationToken) =>
        RunDashboard(BindingStyleGalleryPhase, cancellationToken);

    /// <summary>Checks user input casing and the maximum length in the showcase.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesTextCasing(CancellationToken cancellationToken) =>
        RunDashboard("text-casing", cancellationToken);

    /// <summary>Checks retained drawing and gradient mutation scenarios in the showcase.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesRetainedDrawing(CancellationToken cancellationToken) =>
        RunDashboard("retained-drawing", cancellationToken);

    /// <summary>Checks document logical ownership and live resource transitions in the showcase.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesLogicalTreeResources(CancellationToken cancellationToken) =>
        RunDashboard("logical-tree-resources", cancellationToken);

    /// <summary>Checks typed 3D scene resources, camera changes and projected picking.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesViewport3DScene(CancellationToken cancellationToken) =>
        RunDashboard("viewport-3d-scene", cancellationToken);

    /// <summary>Checks the progress feedback workspace and its determinate and indeterminate modes.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesProgressFeedback(CancellationToken cancellationToken) =>
        RunDashboard("progress-feedback", cancellationToken);

    /// <summary>Checks parsing, serialization, routed events, and reload in the runtime XAML workspace.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesRuntimeXaml(CancellationToken cancellationToken) =>
        RunDashboard("runtime-xaml", cancellationToken);

    /// <summary>Checks C# and compiled-XAML initialization and independent template instances.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesInitializationLifecycle(CancellationToken cancellationToken) =>
        RunDashboard("initialization-lifecycle", cancellationToken);

    /// <summary>Checks live application observers, independent owned windows and subscription cleanup without ending a session.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesApplicationLifecycle(CancellationToken cancellationToken) =>
        RunDashboard("application-lifecycle", cancellationToken);

    /// <summary>Checks the interactive 3D mathematics workspace.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesMath3D(CancellationToken cancellationToken) =>
        RunDashboard("math-3d", cancellationToken);

    /// <summary>Checks content alignment and live template bindings in the showcase.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesContentAlignment(CancellationToken cancellationToken) =>
        RunDashboard("content-alignment", cancellationToken);

    /// <summary>Checks the shared style setter and trigger transitions.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesStyleSetterCard(CancellationToken cancellationToken) =>
        RunDashboard("style-setter-card", cancellationToken);

    /// <summary>Checks session, system and explicit D-Bus queries against a private daemon.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesLinuxDbus(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsLinux() || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RPF_DBUS_TEST_ADDRESS")))
        {
            Skip.Test("Run on Linux with a private D-Bus session and RPF_DBUS_TEST_ADDRESS set.");
        }

        return RunDashboard("linux-dbus", cancellationToken);
    }

    /// <summary>Checks parent-change failures and deferred loaded/unloaded observations.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesParentChangeLifecycle(CancellationToken cancellationToken) =>
        RunDashboard("parent-change-lifecycle", cancellationToken);

    /// <summary>Checks browser address validation and independent panes.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PublishedDashboardRejectsInvalidBrowserAddress(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(BrowserApplicationVariable);
        if (application is null)
        {
            Skip.Test(BrowserApplicationRequired);
            return;
        }

        await RunDashboard("browser-invalid", cancellationToken, application);
    }

    /// <summary>Checks independent browser documents and the WPF script API in the showcase.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PublishedDashboardExercisesBrowserScripts(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(BrowserApplicationVariable);
        if (application is null)
        {
            Skip.Test(BrowserApplicationRequired);
            return;
        }

        await RunDashboard("browser-laboratory", cancellationToken, application);
    }

    /// <summary>Checks the requested live WebGL pages in the portable browser laboratory.</summary>
    /// <param name="phase">The selected live website.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("browser-live-water")]
    [Arguments("browser-live-particles")]
    public async Task PublishedDashboardExercisesLiveBrowserPage(string phase, CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(PortableBrowserApplicationVariable);
        if (application is null)
        {
            Skip.Test("Set RPF_PORTABLE_BROWSER_DASHBOARD_APP to a portable dashboard with a working browser engine and network access.");
            return;
        }

        await RunDashboard(phase, cancellationToken, application);
    }

    /// <summary>Checks that browser tabs retain independent documents across selection changes.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PublishedDashboardRetainsBrowserTabs(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(BrowserApplicationVariable);
        if (application is null)
        {
            Skip.Test(BrowserApplicationRequired);
            return;
        }

        await RunDashboard("browser-tabs", cancellationToken, application);
    }

    /// <summary>Checks the address field follows history and page-initiated navigation.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PublishedDashboardUpdatesBrowserAddress(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(BrowserApplicationVariable);
        if (application is null)
        {
            Skip.Test(BrowserApplicationRequired);
            return;
        }

        await RunDashboard("browser-history", cancellationToken, application);
    }

    /// <summary>Checks adopted browser popup tabs and windows in the portable showcase.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PublishedDashboardExercisesBrowserPopups(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(PortableBrowserApplicationVariable);
        if (application is null)
        {
            Skip.Test("Set RPF_PORTABLE_BROWSER_DASHBOARD_APP to a portable dashboard with a working browser engine.");
            return;
        }

        await RunDashboard("browser-popups", cancellationToken, application);
    }

    /// <summary>Checks per-pane alert, confirm and prompt responses through the portable browser.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PublishedDashboardExercisesBrowserDialogs(CancellationToken cancellationToken)
    {
        var application = Environment.GetEnvironmentVariable(PortableBrowserApplicationVariable);
        if (application is null)
        {
            Skip.Test("Set RPF_PORTABLE_BROWSER_DASHBOARD_APP to a portable dashboard with a working browser engine.");
            return;
        }

        await RunDashboard("browser-dialogs", cancellationToken, application);
    }

    /// <summary>Checks that fleet rows remain reachable in a short window.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardScrollsFleet(CancellationToken cancellationToken) =>
        RunDashboard("fleet-scroll", cancellationToken);

    /// <summary>Checks the read-only system contrast and color resources workspace.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesSystemContrast(CancellationToken cancellationToken) =>
        RunDashboard("system-contrast", cancellationToken);

    /// <summary>Checks the media lab's actual viewport-picking commands.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardExercisesViewportPicking(CancellationToken cancellationToken) =>
        RunDashboard("viewport-picking", cancellationToken);

    /// <summary>Checks dashboard content remains reachable in a smaller window.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardScrollsAtSmallWindowSize(CancellationToken cancellationToken) =>
        RunDashboard("dashboard-scroll", cancellationToken);

    /// <summary>Checks resizing immediately after the dashboard's owned views close.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public Task PublishedDashboardResizesAfterClosingViews(CancellationToken cancellationToken) =>
        RunDashboard("dashboard-close-resize", cancellationToken);

    /// <summary>Starts the application and checks one selected probe phase.</summary>
    /// <param name="phase">The optional focused probe phase.</param>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <param name="applicationOverride">The optional browser-capable application path.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task RunDashboard(string? phase, CancellationToken cancellationToken, string? applicationOverride = null)
    {
        var timeoutSeconds = phase == "inspection-gallery" ? GalleryTimeoutSeconds : TimeoutSeconds;
        var application = applicationOverride ?? Environment.GetEnvironmentVariable("RPF_DASHBOARD_APP");
        if (application is null)
        {
            Skip.Test("Publish the dashboard through the repository smoke command.");
            return;
        }

        var directory = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT") ?? Path.GetDirectoryName(application)
            ?? throw new InvalidOperationException("The dashboard output directory is required.");
        _ = Directory.CreateDirectory(directory);
        var report = Path.Combine(directory, $"dashboard-{Guid.NewGuid():N}.txt");
        using var process = CreateDashboardProcess(application, report, phase);
        using var spellingDictionary = SpellCheckFixture.Install(process, phase);
        _ = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
        var timedOut = false;
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            timedOut = true;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }

        var diagnostics = await stdout + await stderr;
        await Assert.That(timedOut).IsFalse().Because($"Dashboard exceeded {timeoutSeconds} seconds. {diagnostics}");
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, 0)).IsTrue().Because(diagnostics);
        await Assert.That(File.Exists(report)).IsTrue().Because(diagnostics);
        var contents = await File.ReadAllTextAsync(report, cancellationToken);
        await VerifyPhase(phase, contents, diagnostics);
        await VerifySupplementaryEvidence(phase, contents, report, diagnostics);
    }

    /// <summary>Creates a probe process with scenario variables isolated.</summary>
    /// <param name="application">The dashboard assembly.</param>
    /// <param name="report">The report path.</param>
    /// <param name="phase">The optional scenario.</param>
    /// <returns>The unstarted process.</returns>
    private static Process CreateDashboardProcess(string application, string report, string? phase)
    {
        var process = new Process
        {
            StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true },
        };
        process.StartInfo.ArgumentList.Add(application);
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = report;
        _ = process.StartInfo.Environment.Remove("RPF_DASHBOARD_PROBE_PHASE");
        _ = process.StartInfo.Environment.Remove("RPF_ROUTED_COMMAND_SCENARIO");
        _ = process.StartInfo.Environment.Remove("RPF_ROUTED_COMMAND_RECEIPT_PATH");
        _ = process.StartInfo.Environment.Remove("RPF_TRIGGER_PARITY_SCENARIO");
        _ = process.StartInfo.Environment.Remove("RPF_SELECTOR_SCENARIO");
        _ = process.StartInfo.Environment.Remove("RPF_SELECTOR_RECEIPT_PATH");
        _ = process.StartInfo.Environment.Remove("RPF_TEMPLATE_SELECTOR_SCENARIO");
        if (phase is not null)
        {
            process.StartInfo.Environment["RPF_DASHBOARD_PROBE_PHASE"] = phase;
        }

        return process;
    }

    /// <summary>Checks aggregate diagnostics and the gallery or task board's behavioral and raster evidence.</summary>
    /// <param name="phase">The selected probe phase.</param>
    /// <param name="contents">The captured report.</param>
    /// <param name="report">The report and image path.</param>
    /// <param name="diagnostics">The captured application output.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifySupplementaryEvidence(string? phase, string contents, string report, string diagnostics)
    {
        await VerifyProbeDiagnostics(phase, diagnostics);
        await VerifyLogicalTreePaths(phase, contents, diagnostics);
        await VerifyVirtualizationScenario(phase, contents, diagnostics);
        if (phase is not ("task-board" or BindingStyleGalleryPhase))
        {
            return;
        }

        const int BoardWidth = 900;
        const int BoardHeight = 720;
        const int GalleryWidth = 820;
        const int GalleryHeight = 680;
        var gallery = phase == BindingStyleGalleryPhase;
        foreach (var expected in AdvancedApplicationTests.ExpectedReportLines(gallery))
        {
            await Assert.That(contents).Contains(expected).Because(diagnostics);
        }

        await AdvancedApplicationTests.VerifyImage(report, gallery ? GalleryWidth : BoardWidth, gallery ? GalleryHeight : BoardHeight);
    }

    /// <summary>Checks the observed document ancestry before and after reparenting.</summary>
    /// <param name="phase">The selected probe phase.</param>
    /// <param name="contents">The captured report.</param>
    /// <param name="diagnostics">The captured application output.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyLogicalTreePaths(string? phase, string contents, string diagnostics)
    {
        if (phase != "logical-tree-resources")
        {
            return;
        }

        await Assert.That(contents).Contains(
            "TargetRun -> PrimarySpan -> PrimaryParagraph -> PrimarySection -> PrimaryDocument -> DocumentHost -> Grid -> DockPanel -> MainWindow -> null").Because(diagnostics);
        await Assert.That(contents).Contains(
            "TargetRun -> SecondaryParagraph -> SecondaryDocument -> DocumentHost -> Grid -> DockPanel -> MainWindow -> null").Because(diagnostics);
    }

    /// <summary>Checks the aggregate probe emits its progress markers.</summary>
    /// <param name="phase">The optional focused phase.</param>
    /// <param name="diagnostics">The captured application output.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyProbeDiagnostics(string? phase, string diagnostics)
    {
        if (phase is not null)
        {
            return;
        }

        await Assert.That(diagnostics).Contains("dashboard probe: rich text: shown");
        await Assert.That(diagnostics).Contains("dashboard probe: aggregate: writing receipt");
    }

    /// <summary>Checks the receipt for the selected probe phase.</summary>
    /// <param name="phase">The optional focused probe phase.</param>
    /// <param name="contents">The application receipt.</param>
    /// <param name="diagnostics">The application process output.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyPhase(string? phase, string contents, string diagnostics)
    {
        if (phase is null)
        {
            await VerifyReport(contents, diagnostics);
        }
        else
        {
            foreach (var aspect in RequiredAspects(phase))
            {
                await Assert.That(contents).Contains($"{phase}-{aspect}=True").Because(diagnostics);
            }

            if (phase == "trigger-states")
            {
                await Assert.That(contents).Contains("trigger-states-template-contrast=True").Because(diagnostics);
                await Assert.That(contents).Contains("trigger-states-repeat=True").Because(diagnostics);
                await Assert.That(contents).Contains("dynamic-resource=initial:True,replacement:True,restored:True,reactivated:True").Because(diagnostics);
            }

            if (phase == "maintenance-planner")
            {
                await Assert.That(contents).Contains("maintenance-planner-french-date=True").Because(diagnostics);
                await Assert.That(contents).Contains("maintenance-planner-calendar-language=True").Because(diagnostics);
            }

            if (phase == "asset-hierarchy")
            {
                await Assert.That(contents).Contains("asset-hierarchy-detail=selection:AssetLine detail:Line: Packaging 01.").Because(diagnostics);
                await Assert.That(contents).Contains("asset-hierarchy-pressure=True").Because(diagnostics);
                await Assert.That(contents).Contains("asset-hierarchy-pressure-detail=added:True duplicate-prevented:True removed:True readded:True reset:True").Because(diagnostics);
            }

            if (phase == "compiled-bindings")
            {
                await Assert.That(contents).Contains("explicit:True/True").Because(diagnostics);
                await Assert.That(contents).Contains("null-source:True/True").Because(diagnostics);
            }

            if (phase == "collection-view")
            {
                await Assert.That(contents).Contains("collection-item-contrast=True").Because(diagnostics);
                await Assert.That(contents).Contains("collection-view-currency-actions=True").Because(diagnostics);
                await Assert.That(contents).Contains("collection-view-custom-filter=True").Because(diagnostics);
                await Assert.That(contents).Contains("currency[True] first=True,cancel=True,next=True,before=True,after=True,empty=True,restore=True").Because(diagnostics);
            }

            await VerifyViewportScenario(phase, contents, diagnostics);
            await VerifyAdvancedControls(phase, contents, diagnostics);
        }
    }

    /// <summary>Checks the advanced-control receipt for its focused phase.</summary>
    /// <param name="phase">The selected phase.</param>
    /// <param name="contents">The application receipt.</param>
    /// <param name="diagnostics">The application process output.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyAdvancedControls(string phase, string contents, string diagnostics)
    {
        if (phase != "advanced-controls")
        {
            return;
        }

        await Assert.That(contents).Contains("RPF_ADVANCED_USER_CONTROL_RECEIPT PASS").Because(diagnostics);
        await Assert.That(contents).Contains("multibinding=True").Because(diagnostics);
        await Assert.That(contents).Contains("one-way-to-source=True").Because(diagnostics);
        await Assert.That(contents).Contains("scope-lifecycle=True").Because(diagnostics);
        await Assert.That(contents).Contains("events=True").Because(diagnostics);
    }

    /// <summary>Gets the receipt checks required by a focused probe.</summary>
    /// <param name="phase">The selected probe phase.</param>
    /// <returns>The receipt aspects checked for that phase.</returns>
    private static string[] RequiredAspects(string phase)
    {
        string[] standard = ["open", "contrast", "scenario", "close"];
        return phase switch
        {
            "rich-list" => ["content", "roundtrip", "validation", "inherited-alignment", "alignment-roundtrip", "inset", "right-inset", "vertical-inset"],
            "rich-transfer" => ["formats", "text"],
            "spell-check" => [standard[0], "enabled", "errors", "direction", "output", "suggestions", "correct", "ignore", "reset", "photo", "overlap", "utf8", "related", "budget", standard[3]],
            "data-grid" => [.. standard, "boolean", "enum", "style", "value", "cancel", "group-commit", "nullable"],
            "value-serialization" => [.. standard, "resource", "binding", "multi-binding", "priority-binding", "template-binding", "property-provider",
                "type-attributes", "null-default-collection", "array", "typed-dictionary", "factory", "blocks",
                .. (OperatingSystem.IsLinux() ? new[] { "compiled-binding", "attribute-reader" } : Array.Empty<string>())],
            "runtime-xaml" => [standard[0], "repeat", "event", "reload", standard[3]],
            "routed-commands" => [.. standard, "slider", "literal-key", "unassigned-key", "suppressed-key", "cleared-during-match", "live-binding", "carried-context"],
            "browser-invalid" => [.. standard, "presets"],
            "browser-dialogs" => [.. standard, "compact"],
            "browser-laboratory" => [.. standard, "stream", "preset-routes", "media-fixture"],
            "fleet-scroll" => ["open", "minimum", "viewport", "scenario", "close"],
            "inspection-gallery" => [.. standard, "crop", "sizing", "profile", "profile-clr", "profile-resource", "profile-static", "profile-content", "profile-checkbox",
                "profile-header", "profile-custom", "profile-bitmap-property", "profile-converted-property", "profile-fallback", "profile-signed-component",
                "profile-semicolon-resource", "profile-escaped-resource", "template-custom",
                "decoded-bitmap", "resource-bitmap",
                "profile-brush", "profile-brush-rendered", "scoped-brush", "scoped-image-brush", "named-static-brush", "deferred-decoder", "png-metadata", "jpeg-metadata",
                "tiff-metadata", "gif-metadata",
                "grayscale-tiff", "grayscale-alpha-tiff", "inverted-grayscale-tiff", "planar-tiff", "planar-alpha-tiff", "planar-gray-tiff", "packbits-tiff",
                "packbits-alpha-tiff", "packbits-planar-tiff", "predicted-tiff", "deflate-tiff", "legacy-deflate-tiff", "lzw-tiff", "lzw-rgba-tiff", "palette-tiff",
                "packed-palette-tiff", "low-order-palette-tiff", "low-order-grayscale-tiff", "embedded-profile",
                "original-brush", "shared-brush", "native-brush", "nested-brush", "cropped-brush", "tiled-brush", "inline-brush", "inline-panel", "inline-control", "inline-control-border",
                "inline-canvas", "inline-checkbox", "inline-checkbox-border", "inline-text-foreground", "inline-text-pixels",
                "inline-control-foreground", "inline-text-background", "bound-brush", "bound-resource-brush", "qualified-bound-brush", "dynamic-brush", "dynamic-resource-brush",
                "dynamic-opacity-brush", "dynamic-opacity-object", "static-opacity-brush", "static-opacity-object", "literal-opacity-brush", "bound-opacity-brush",
                "bound-opacity-object", "bound-validation", "self-bound",
                "template-brush", "dynamic-template-brush"],
            "relative-bindings" => [.. standard, "limitation"],
            "parent-change-lifecycle" => [.. standard, "cancel"],
            "reusable-control-compatibility" => [.. standard, "card"],
            "asset-hierarchy" => [.. standard, "summary"],
            "interaction-background" => [.. standard, "stop"],
            "layout-controls" => [.. standard, "template"],
            "viewport-picking" => [standard[0], "layout", "projection", "resize", "empty", standard[3], "closed-rejected"],
            "dashboard-scroll" or "dashboard-close-resize" => ["resized", "viewport", "horizontal", "vertical", "reachable"],
            _ => standard,
        };
    }

    /// <summary>Checks the picking receipt for the corresponding phase.</summary>
    /// <param name="phase">The selected phase.</param>
    /// <param name="contents">The application receipt.</param>
    /// <param name="diagnostics">The captured process output.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyViewportScenario(string phase, string contents, string diagnostics)
    {
        if (phase != "viewport-picking")
        {
            return;
        }

        await VerifyViewportPick(contents, "perspective", diagnostics);
        await VerifyViewportPick(contents, "orthographic", diagnostics);
        await Assert.That(contents).Contains("viewport-picking-empty-observation=Center pick: no triangle result.").Because(diagnostics);
    }

    /// <summary>Validates the triangle data displayed by the actual showcase command.</summary>
    /// <param name="contents">The application receipt.</param>
    /// <param name="projection">The selected projection.</param>
    /// <param name="diagnostics">The captured process output.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task VerifyViewportPick(string contents, string projection, string diagnostics)
    {
        const double weightTolerance = 0.002;
        var prefix = $"viewport-picking-{projection}-observation=";
        var line = string.Empty;
        foreach (var item in contents.Split('\n'))
        {
            if (item.StartsWith(prefix, StringComparison.Ordinal))
            {
                line = item;
                break;
            }
        }

        var match = ViewportPickPattern().Match(line);
        await Assert.That(match.Success).IsTrue().Because(contents + diagnostics);
        if (!match.Success)
        {
            return;
        }

        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var distance = double.Parse(match.Groups[4].Value, culture);
        var first = double.Parse(match.Groups[5].Value, culture);
        var second = double.Parse(match.Groups[6].Value, culture);
        var third = double.Parse(match.Groups[7].Value, culture);
        await Assert.That(distance > 0).IsTrue().Because(match.Value);
        await Assert.That(first is >= 0 and <= 1 && second is >= 0 and <= 1 && third is >= 0 and <= 1).IsTrue().Because(match.Value);
        await Assert.That(Math.Abs(first + second + third - 1) <= weightTolerance).IsTrue().Because(match.Value);
    }

    /// <summary>Gets the invariant format emitted by the viewport command.</summary>
    /// <returns>The compiled expression.</returns>
    [System.Text.RegularExpressions.GeneratedRegex(@"Center pick: triangle vertices (\d+), (\d+), (\d+); ray distance ([\d.]+); barycentric weights ([\d.]+), ([\d.]+), ([\d.]+)\.")]
    private static partial System.Text.RegularExpressions.Regex ViewportPickPattern();

    /// <summary>Checks the shared native and portable application capabilities.</summary>
    /// <param name="contents">The application report.</param>
    /// <param name="diagnostics">The captured application process output.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyReport(string contents, string diagnostics)
    {
        foreach (var expected in new[]
        {
            "live-updates=True", "windows=4", "shared-data=True", "dashboard-dark-contrast=True", "pause=True", "operator=True", "filter=True",
            "runtime-xaml-open=True", "runtime-xaml-repeat=True", "runtime-xaml-event=True", "runtime-xaml-close=True",
            "collection-view-open=True", "collection-view-contrast=True", "collection-item-contrast=True", "collection-view-scenario=True",
            "collection-view-currency-actions=True", "collection-view-close=True",
            "alarms=True", "acknowledge=True", "layout=True", "catalog-editor=True", "catalog-slider=True", "catalog-pause=True", "catalog-control=True",
            "catalog-radio=True", "catalog-collapse=True", "catalog-header=True", "catalog-headered-template=True", "catalog-scroll=True",
            "catalog-listbox-selection=True", "catalog-multilist-selection=True", "catalog-listbox-live-items=True", "catalog-tabs-selection=True", "catalog-separator=True",
            "rich-layout=True", "rich-scroll-overflow=True", "rich-image=True", "rich-hyperlink=True", "rich-ribbon=True",
            "rich-list-content=True", "rich-list-roundtrip=True", "rich-list-validation=True", "rich-list-inherited-alignment=True",
            "rich-list-alignment-roundtrip=True", "rich-list-inset=True", "rich-list-right-inset=True", "rich-list-vertical-inset=True",
            "rich-ribbon-contrast=True", "rich-ribbon-controls-contrast=True", "rich-future-input=True", "rich-caret-format=True",
            "rich-hyperlink-foreground=True", "rich-hyperlink-decoration=True",
            "rich-transfer-label-contrast=True", "rich-format-contrast=True", "rich-save-contrast=True", "rich-load-contrast=True",
            "rich-inspect-contrast=True", "rich-status-contrast=True",
            "rich-transfer-formats=True", "rich-transfer-text=True",
            "rich-stream-Text=True", "rich-stream-Rich Text Format=True", "rich-stream-Xaml=True", "rich-stream-XamlPackage=True",
            "rich-clipboard=True",
            "rich-report-text-Rich Text Format=True", "rich-report-image-Rich Text Format=True", "rich-report-link-Rich Text Format=True", "rich-report-bold-Rich Text Format=True",
            "rich-report-text-XamlPackage=True", "rich-report-image-XamlPackage=True", "rich-report-link-XamlPackage=True", "rich-report-bold-XamlPackage=True",
            "rich-report-clipboard-image=True", "rich-report-clipboard-link=True",
        })
        {
            await Assert.That(contents).Contains(expected).Because(diagnostics);
        }
    }
}
