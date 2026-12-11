// Test-only dashboard probe. The native chooser is still created by the application.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace OperationsDashboard.App;

internal static partial class FolderDialogApplicationProbe
{
    private static readonly string[] ReopenExcludedEnvironmentVariables =
    [
        "RPF_FOLDER_LAB_MULTI_ROOT",
        "RPF_FOLDER_LAB_DENIED_ROOT",
        "RPF_FOLDER_LAB_INVALID_ROOT",
        "RPF_FOLDER_LAB_ATSPI_SELECT_ROOT",
        "RPF_FOLDER_LAB_ATSPI_CLIENT",
        "RPF_FOLDER_LAB_CUSTOM_PLACES_ROOT",
        "RPF_FOLDER_LAB_EXPECT_VIDEOS",
        "RPF_FOLDER_LAB_EXPECT_PROFILE",
        "RPF_FOLDER_LAB_EXPECT_CONTACTS",
        "RPF_FOLDER_LAB_EXPECT_DOWNLOADS",
        "RPF_FOLDER_LAB_EXPECT_DISABLED_DOWNLOADS",
        "RPF_FOLDER_LAB_EXPECT_DISABLED_VIDEOS",
        "RPF_FOLDER_LAB_EXPECT_INVALID_PROFILE",
        "RPF_FOLDER_LAB_EXPECT_INVALID_CONTACTS",
        "RPF_FOLDER_LAB_EXPECT_INVALID_MUSIC",
        "RPF_FOLDER_LAB_EXPECT_INDEPENDENT_MUSIC",
    ];

    private static DispatcherTimer? _startup;
    private static DispatcherTimer? _cancel;
    private static int _startupTicks;
    private static int _ticks;
    private static bool _gtkNativeSeen;
    private static bool _deniedSubmitted;
    private static bool _deniedAlert;
    private static bool _vetoSubmitted;
    private static bool _vetoDisplayed;
    private static bool _reopeningAccepted;
    private static bool _resetRetainedVeto;
    private static bool _contactsSeen;
    private static bool _videosSeen;
    private static bool _videosOmitted;
    private static bool _profileSeen;
    private static bool _invalidHomeOmitted;
    private static bool _independentMusicSeen;
    private static bool _downloadsSeen;
    private static bool _downloadsOmitted;
    private static bool _customPlacesSeen;
    private static FolderDialogWindow? _customPlacesLab;
    private static bool _invalidSubmitted;
    private static bool _invalidWarning;
    private static Process? _accessibleClient;
    private static string? _accessibleClientMode;
    private static readonly ResponseHandler _responseHandler = RecordResponse;
    private static nint _observedWindow;
    private static string _responses = string.Empty;
    private static bool _probeCancelled;
    private static bool _rpfAccessible;
    private static bool _gtkAccessible;
    private static bool _accessibleActivated;
    private static string? _accessibleError;
#if RPF_DASHBOARD_ATSPI
    private static RPF.Linux.AtSpi.AtSpiBridge? _bridge;
#endif

    [ModuleInitializer]
    internal static void Initialize()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_REPORT") is null) return;
        _startup = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _startup.Tick += Start;
        _startup.Start();
    }

    private static async void Start(object? sender, EventArgs e)
    {
        if (++_startupTicks > 200)
        {
            _startup!.Stop();
            Write("Dashboard main window did not become ready.");
            Application.Current?.Shutdown();
            return;
        }

        if (Application.Current?.MainWindow is not MainWindow main || !main.IsLoaded) return;
        _startup!.Stop();
        try
        {
            var launcher = Descendants(main).OfType<ButtonBase>().Single(b => Equals(b.Content, "Folder chooser"));
            launcher.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, launcher));
            var lab = main.LiveViews.OfType<FolderDialogWindow>().Single();
            var controls = Descendants(lab).ToArray();
            if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_ATSPI_CLIENT") is not null)
            {
#if RPF_DASHBOARD_ATSPI
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                _bridge = await RPF.Linux.AtSpi.AtSpiBridge.StartAsync(Application.Current, new RPF.Linux.AtSpi.AtSpiBridgeOptions { ApplicationName = "Nexus Operations" }, timeout.Token);
                if (_bridge is null) throw new InvalidOperationException("The RPF accessibility bridge did not start.");
#else
                throw new InvalidOperationException("The RPF accessibility bridge is unavailable in this build.");
#endif
            }

            await Task.CompletedTask;
            VerifyInitialFolderState(lab, controls);
            var choose = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Choose folder"));
            var reopen = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Reopen last dialog"));
            if (reopen.IsEnabled) throw new InvalidOperationException("Reopen was enabled before a dialog was shown.");
            var reset = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Reset dialog options"));
            var recent = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Add to recent"));
            var reject = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Reject selection in FolderOk"));
            var rejectFirst = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Reject first selection once per dialog"));
            if (!controls.OfType<TextBlock>().Any(t => t.Text == "The first-selection rejection is used once for each dialog. Reopening or resetting that dialog keeps the handler and its used state; Choose folder creates a new dialog."))
                throw new InvalidOperationException("The first-selection veto lifetime was not explained.");
            var multiple = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Allow multiple folders"));
            var links = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Follow links"));
            var hidden = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Show hidden items"));
            var validate = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Validate names"));
            var implicitOwner = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Use the active window as owner"));
            var nullPlaces = controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Ignore places (null collection)"));
            if (implicitOwner.IsChecked == true || UIElementAutomationPeer.CreatePeerForElement(implicitOwner)!.GetName() != "Use the active window as owner")
                throw new InvalidOperationException("The implicit-owner option is not accessible or defaults to enabled.");
            if (nullPlaces.IsChecked == true || UIElementAutomationPeer.CreatePeerForElement(nullPlaces)!.GetName() != "Ignore places (null collection)")
                throw new InvalidOperationException("The null custom-place option is not accessible or defaults to enabled.");
            var fields = controls.OfType<TextBox>().ToArray();
            var presets = controls.OfType<ComboBox>().Single(c => c.Items.Count > 0 && Equals(c.Items[0], "Choose a known folder"));
            var languages = controls.OfType<ComboBox>().Single(c => c.Items.Count > 0 && Equals(c.Items[0], "Current language"));
            VerifyFolderFieldNames(fields);
            VerifyCustomPlaces(lab, fields);
            VerifyOrderedCustomPlaces(lab, fields, controls);
            if (UIElementAutomationPeer.CreatePeerForElement(presets)!.GetName() != "Predefined known folder" ||
                UIElementAutomationPeer.CreatePeerForElement(languages)!.GetName() != "Dialog UI language")
                throw new InvalidOperationException("The folder selectors do not expose their captions to automation.");
            if (languages.Items.Count != 5) throw new InvalidOperationException("The dialog language choices are incomplete.");
            VerifyKnownFolderPresets(presets, fields[8]);
            foreach (var field in fields.Take(6)) field.Text = "changed";
            fields[6].Text = "invalid GUID";
            fields[7].Text = "operator context";
            var attemptText = controls.OfType<TextBlock>().Single(t => t.Text.StartsWith("FolderOk attempts:", StringComparison.Ordinal));
            var lastAttemptText = controls.OfType<TextBlock>().Single(t => t.Text == "No FolderOk selection yet.");
            attemptText.Text = "FolderOk attempts: 7";
            lastAttemptText.Text = "Last FolderOk: vetoed";
            var previousCulture = CultureInfo.CurrentUICulture;
            if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_FRENCH") == "1") languages.SelectedIndex = 2;
            choose.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, choose));
            if (CultureInfo.CurrentUICulture != previousCulture) throw new InvalidOperationException("The dialog UI culture was not restored.");
            if (!controls.OfType<TextBlock>().Any(t => t.Text == "Enter a valid client GUID or leave it empty."))
                throw new InvalidOperationException("Invalid client GUID did not prevent opening the chooser.");
            if (attemptText.Text != "FolderOk attempts: 0")
                throw new InvalidOperationException("Invalid client GUID retained the previous attempt count.");
            if (lastAttemptText.Text != "No FolderOk selection yet.")
                throw new InvalidOperationException("Invalid client GUID retained the previous selection.");
            fields[6].Text = string.Empty;
            fields[8].Text = "invalid GUID";
            attemptText.Text = "FolderOk attempts: 7";
            lastAttemptText.Text = "Last FolderOk: vetoed";
            choose.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, choose));
            if (!controls.OfType<TextBlock>().Any(t => t.Text == "Enter a valid known-folder GUID or leave it empty."))
                throw new InvalidOperationException("Invalid known-folder GUID did not prevent opening the chooser.");
            if (attemptText.Text != "FolderOk attempts: 0")
                throw new InvalidOperationException("Invalid known-folder GUID retained the previous attempt count.");
            if (lastAttemptText.Text != "No FolderOk selection yet.")
                throw new InvalidOperationException("Invalid known-folder GUID retained the previous selection.");
            fields[6].Text = "invalid GUID";
            recent.IsChecked = false;
            multiple.IsChecked = true;
            links.IsChecked = false;
            hidden.IsChecked = true;
            validate.IsChecked = false;
            reject.IsChecked = true;
            rejectFirst.IsChecked = true;
            fields[10].Text = "known:not-a-guid";
            reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reset));
            var resetPassed = fields.Take(7).All(field => field.Text == string.Empty) && fields[7].Text == "operator context" && fields[8].Text == string.Empty && fields[9].Text == string.Empty && fields[10].Text == string.Empty && presets.SelectedIndex == 0 && recent.IsChecked == true &&
                multiple.IsChecked == false && links.IsChecked == true && hidden.IsChecked == false &&
                validate.IsChecked == true && reject.IsChecked == true && rejectFirst.IsChecked == true &&
                controls.OfType<TextBlock>().Any(t => t.Text == "Dialog options reset. Tag and the FolderOk rejection setting are retained.");
            if (!resetPassed) throw new InvalidOperationException("Folder dialog reset did not restore the expected values.");
            fields[0].Text = "Choose a folder";
            presets.SelectedIndex = SelectPreset(presets);
            reject.IsChecked = false;
            rejectFirst.IsChecked = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_VETO_ONCE") == "1";
            recent.IsChecked = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_RECENT") == "1";
            nullPlaces.IsChecked = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_NULL_PLACES") == "1";
            if (nullPlaces.IsChecked == true) fields[8].Text = "invalid known-folder GUID";
            implicitOwner.IsChecked = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_IMPLICIT_OWNER") == "1";
            var followLinks = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_FOLLOW_LINKS");
            if (followLinks is not null) links.IsChecked = followLinks == "1";
            var multiRoot = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_MULTI_ROOT");
            var deniedRoot = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_DENIED_ROOT");
            var invalidRoot = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_INVALID_ROOT");
            var accessibleRoot = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_ATSPI_SELECT_ROOT");
            var customPlacesRoot = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_CUSTOM_PLACES_ROOT");
            ConfigureNativeCustomPlaces(lab, fields, controls, customPlacesRoot);
            if (multiRoot is null && deniedRoot is null && invalidRoot is null)
                fields[4].Text = "previous-folder";
            if (multiRoot is not null)
            {
                controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Allow multiple folders")).IsChecked = true;
                controls.OfType<TextBox>().ElementAt(1).Text = multiRoot;
            }
            if (deniedRoot is not null)
            {
                fields[1].Text = deniedRoot;
                fields[4].Text = Path.Combine(deniedRoot, "unreadable");
            }
            if (invalidRoot is not null)
            {
                fields[1].Text = invalidRoot;
                multiple.IsChecked = true;
            }
            if (accessibleRoot is not null)
            {
                fields[1].Text = accessibleRoot;
            }
            var apartment = OperatingSystem.IsWindows() ? Thread.CurrentThread.GetApartmentState().ToString() : "not-windows";
            var handle = new System.Windows.Interop.WindowInteropHelper(lab).Handle;
            var diagnostics = $"launcher=True{Environment.NewLine}automation-names=True{Environment.NewLine}safe-names=True{Environment.NewLine}reset=True{Environment.NewLine}invalid-attempts-reset=True{Environment.NewLine}recent-enabled={recent.IsChecked}{Environment.NewLine}apartment={apartment}{Environment.NewLine}owner-hwnd={handle}{Environment.NewLine}chooser-starting=True{Environment.NewLine}";
            Write(diagnostics);
            var autoMulti = multiRoot is not null && Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_AUTO_MULTI") == "1";
            if (OperatingSystem.IsLinux() && (multiRoot is null || autoMulti))
            {
                _cancel = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                _cancel.Tick += invalidRoot is not null ? SubmitGtkInvalid : deniedRoot is not null ? AcceptGtkUnreadable : autoMulti ? AcceptGtkMultiple : CancelGtk;
                _cancel.Start();
            }

            try { choose.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, choose)); }
            finally { _cancel?.Stop(); CancelGtkMultiple(); }
            await CompleteAccessibleActivationAsync(accessibleRoot);
            if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_RECENT_WAIT") == "1")
                await Task.Delay(TimeSpan.FromSeconds(3));
            if (CultureInfo.CurrentUICulture != previousCulture) throw new InvalidOperationException("The dialog UI culture was not restored after the chooser closed.");
            if (invalidRoot is not null && !_invalidWarning) throw new InvalidOperationException("The localized invalid-folder warning was not shown.");
            var result = Descendants(lab).OfType<TextBlock>().Select(t => t.Text)
                .SingleOrDefault(t => t == "Selection cancelled." || t.StartsWith("Selected folders:", StringComparison.Ordinal));
            var displayedNames = controls.OfType<TextBlock>().Select(t => t.Text).SingleOrDefault(t => t.StartsWith("First folder:", StringComparison.Ordinal));
            var attempts = controls.OfType<TextBlock>().Select(t => t.Text).Single(t => t.StartsWith("FolderOk attempts:", StringComparison.Ordinal));
            var cancelledState = result == "Selection cancelled." && controls.OfType<TextBlock>().Any(t => t.Text ==
                $"Folder name after cancellation: previous-folder{Environment.NewLine}Stored folder count: 1{Environment.NewLine}Safe name after cancellation: previous-folder");
            var observedNullPlaces = nullPlaces.IsChecked == true && lab.LastDialog is { CustomPlaces: null };
            var initialVetoDisplayed = _vetoDisplayed;
            diagnostics += VerifyReopen(lab, reopen, controls, cancelledState);
            diagnostics += VerifyAcceptedReopen(lab, reopen, controls, result);
            diagnostics += $"custom-places={_customPlacesSeen}{Environment.NewLine}null-places={observedNullPlaces}{Environment.NewLine}implicit-owner={implicitOwner.IsChecked == true}{Environment.NewLine}videos-shortcut={_videosSeen}{Environment.NewLine}videos-omitted={_videosOmitted}{Environment.NewLine}profile-shortcut={_profileSeen}{Environment.NewLine}invalid-home-omitted={_invalidHomeOmitted}{Environment.NewLine}independent-music={_independentMusicSeen}{Environment.NewLine}downloads-shortcut={_downloadsSeen}{Environment.NewLine}downloads-omitted={_downloadsOmitted}{Environment.NewLine}";
            var nativeNames = false;
            var nativeAttempt = false;
            if (result is not null && result.StartsWith("Selected folders:", StringComparison.Ordinal))
            {
                var paths = result.Split(Environment.NewLine).Skip(1).ToArray();
                var expected = paths.Length == 0 ? string.Empty : $"First folder: {paths[0]}{Environment.NewLine}First safe name: {Path.GetFileName(paths[0])}{Environment.NewLine}Safe names:{Environment.NewLine}{string.Join(Environment.NewLine, paths.Select(Path.GetFileName))}";
                nativeNames = displayedNames == expected;
                nativeAttempt = lastAttemptText.Text == ExpectedAttempt(paths, false);
            }
            var lastAttempt = lastAttemptText.Text.Replace(Environment.NewLine, " | ", StringComparison.Ordinal);
            var multipleWitness = autoMulti ? $"gtk-multiple-owner={_gtkMultipleOwnerVerified}{Environment.NewLine}gtk-multiple-cancelled={_gtkMultipleCancellationVerified}{Environment.NewLine}gtk-multiple-entered-cancelled={_gtkMultipleEnteredCancellationVerified}{Environment.NewLine}gtk-multiple-pending={Volatile.Read(ref _gtkMultipleHandles)}{Environment.NewLine}" : string.Empty;
            Write($"{diagnostics}{multipleWitness}native-cancel={result == "Selection cancelled."}{Environment.NewLine}cancelled-state={cancelledState}{Environment.NewLine}gtk-native-seen={_gtkNativeSeen}{Environment.NewLine}responses={_responses}{Environment.NewLine}probe-cancelled={_probeCancelled}{Environment.NewLine}ticks={_ticks}{Environment.NewLine}rpf-accessible={_rpfAccessible}{Environment.NewLine}gtk-accessible={_gtkAccessible}{Environment.NewLine}accessible-activated={_accessibleActivated}{Environment.NewLine}accessible-mode={_accessibleClientMode}{Environment.NewLine}accessible-error={_accessibleError}{Environment.NewLine}denied-alert={_deniedAlert}{Environment.NewLine}invalid-warning={_invalidWarning}{Environment.NewLine}contacts-shortcut={_contactsSeen}{Environment.NewLine}native-safe-names={nativeNames}{Environment.NewLine}native-last-attempt={nativeAttempt}{Environment.NewLine}veto-displayed={initialVetoDisplayed}{Environment.NewLine}last-attempt={lastAttempt}{Environment.NewLine}{attempts}{Environment.NewLine}result={result}{Environment.NewLine}");
        }
        catch (Exception error)
        {
            Write(error.ToString());
        }
        finally
        {
            if (_accessibleClient is { } client)
            {
                if (!client.HasExited) client.Kill(entireProcessTree: true);
                client.Dispose();
            }
#if RPF_DASHBOARD_ATSPI
            _bridge?.Dispose();
#endif
            Application.Current.Shutdown();
        }
    }

    private static void VerifyInitialFolderState(FolderDialogWindow lab, DependencyObject[] controls)
    {
        if (!controls.OfType<TextBlock>().Any(t => t.Text == "Selecting a folder does not grant permission to access its contents."))
            throw new InvalidOperationException("The folder access guidance was not displayed.");
        if (!controls.OfType<TextBlock>().Any(t => t.Text == "To try folder validation, allow multiple folders and enter quoted folder names in the chooser, including a name that does not exist."))
            throw new InvalidOperationException("The folder validation guidance was not displayed.");
        var whitespaceOptions = new FolderDialogOptions(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, " ", null, false, true, true, false, true, false);
        var whitespaceDialog = FolderDialogDemo.Create(whitespaceOptions);
        if (whitespaceDialog.CustomPlaces.Count != 1 || whitespaceDialog.CustomPlaces[0].Path != " ")
            throw new InvalidOperationException("The whitespace custom-place path was discarded.");
        var knownFolder = Guid.Parse("B4BFCC3A-DB2C-424C-B029-7FE99A87C641");
        var knownDialog = FolderDialogDemo.Create(whitespaceOptions with { KnownFolder = knownFolder });
        if (knownDialog.CustomPlaces.Count != 2 || knownDialog.CustomPlaces[1].KnownFolder != knownFolder)
            throw new InvalidOperationException("The known-folder shortcut was not configured.");
        var selectedPath = Path.Combine("parent", "child");
        var selectedDialog = new Microsoft.Win32.OpenFolderDialog { FolderName = selectedPath };
        lab.DisplayResult(true, selectedDialog);
        if (!controls.OfType<TextBlock>().Any(t => t.Text == $"Dialog description: {selectedDialog}"))
            throw new InvalidOperationException("The dialog description was not displayed.");
        var namesText = $"First folder: {selectedPath}{Environment.NewLine}First safe name: child{Environment.NewLine}Safe names:{Environment.NewLine}child";
        if (!controls.OfType<TextBlock>().Any(t => t.Text == namesText))
            throw new InvalidOperationException("Accepted safe names were not displayed.");
        lab.DisplayResult(false, selectedDialog);
        if (!controls.OfType<TextBlock>().Any(t => t.Text == $"Dialog description: {selectedDialog}"))
            throw new InvalidOperationException("Cancellation did not display the dialog description.");
        var retainedText = $"Folder name after cancellation: {selectedPath}{Environment.NewLine}Stored folder count: 1{Environment.NewLine}Safe name after cancellation: child";
        if (!controls.OfType<TextBlock>().Any(t => t.Text == retainedText))
            throw new InvalidOperationException("Cancellation did not display the retained folder state.");
    }

    private static int SelectPreset(ComboBox presets)
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INVALID_MUSIC") is not null ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INDEPENDENT_MUSIC") is not null) return 3;
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_DOWNLOADS") is not null ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_DISABLED_DOWNLOADS") is not null) return presets.Items.Count - 1;
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_PROFILE") is not null ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INVALID_PROFILE") is not null) return presets.Items.Count - 2;
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_VIDEOS") is not null ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_DISABLED_VIDEOS") is not null) return presets.Items.Count - 3;
        return Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_CONTACTS") is null &&
            Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INVALID_CONTACTS") is null ? 1 : 7;
    }

    private static void VerifyFolderFieldNames(TextBox[] fields)
    {
        var expectedNames = new[] { "Dialog title", "Initial directory", "Default directory", "Root directory hint", "Initial folder name", "Custom place", "Client GUID (optional)", "Tag (retained on reset)", "Known-folder GUID (optional)", "Additional custom places (one per line)", "Ordered custom places (path: or known: per line)" };
        if (fields.Length != expectedNames.Length || fields.Where((field, index) => UIElementAutomationPeer.CreatePeerForElement(field)!.GetName() != expectedNames[index]).Any())
            throw new InvalidOperationException("The folder fields do not expose their captions to automation.");
    }

    private static void VerifyKnownFolderPresets(ComboBox presets, TextBox field)
    {
        var expectedPresets = new[]
        {
            Microsoft.Win32.FileDialogCustomPlaces.Desktop,
            Microsoft.Win32.FileDialogCustomPlaces.Documents,
            Microsoft.Win32.FileDialogCustomPlaces.Music,
            Microsoft.Win32.FileDialogCustomPlaces.Pictures,
            Microsoft.Win32.FileDialogCustomPlaces.RoamingApplicationData,
            Microsoft.Win32.FileDialogCustomPlaces.LocalApplicationData,
            Microsoft.Win32.FileDialogCustomPlaces.Contacts,
            Microsoft.Win32.FileDialogCustomPlaces.Cookies,
            Microsoft.Win32.FileDialogCustomPlaces.Favorites,
            Microsoft.Win32.FileDialogCustomPlaces.Programs,
            Microsoft.Win32.FileDialogCustomPlaces.SendTo,
            Microsoft.Win32.FileDialogCustomPlaces.StartMenu,
            Microsoft.Win32.FileDialogCustomPlaces.Startup,
            Microsoft.Win32.FileDialogCustomPlaces.System,
            Microsoft.Win32.FileDialogCustomPlaces.Templates,
            Microsoft.Win32.FileDialogCustomPlaces.ProgramFiles,
            Microsoft.Win32.FileDialogCustomPlaces.ProgramFilesCommon,
            new Microsoft.Win32.FileDialogCustomPlace(new Guid("18989B1D-99B5-455B-841C-AB7C74E4DDFC")),
            new Microsoft.Win32.FileDialogCustomPlace(new Guid("5E6C858F-0E22-4760-9AFE-EA3317B67173")),
            new Microsoft.Win32.FileDialogCustomPlace(new Guid("374DE290-123F-4565-9164-39C4925E467B")),
        };
        if (presets.Items.Count != expectedPresets.Length + 1)
            throw new InvalidOperationException("The predefined known-folder list is incomplete.");
        for (var index = 0; index < expectedPresets.Length; index++)
        {
            presets.SelectedIndex = index + 1;
            if (!Guid.TryParse(field.Text, out var selectedFolder) || selectedFolder != expectedPresets[index].KnownFolder)
                throw new InvalidOperationException($"Known-folder preset {index} populated the wrong GUID.");
        }
    }

    private static void VerifyCustomPlaces(FolderDialogWindow lab, TextBox[] fields)
    {
        fields[5].Text = "first place";
        fields[9].Text = $"second place{Environment.NewLine}third place";
        var dialog = lab.CreateDialog() ?? throw new InvalidOperationException("The custom-place options were rejected.");
        if (dialog.CustomPlaces.Count != 3 || dialog.CustomPlaces[0].Path != fields[5].Text ||
            dialog.CustomPlaces[1].Path != "second place" || dialog.CustomPlaces[2].Path != "third place")
            throw new InvalidOperationException("The custom places were not retained in order.");
        fields[5].Text = string.Empty;
    }

    private static void ConfigureNativeCustomPlaces(FolderDialogWindow lab, TextBox[] fields, DependencyObject[] controls, string? customPlacesRoot)
    {
        if (customPlacesRoot is not null)
        {
            _customPlacesLab = lab;
            fields[8].Text = string.Empty;
            if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_MIXED_PLACES") == "1")
            {
                var addPath = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Add path to ordered list"));
                var addKnown = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Add known folder to ordered list"));
                fields[5].Text = Path.Combine(customPlacesRoot, "First");
                addPath.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, addPath));
                fields[8].Text = Microsoft.Win32.FileDialogCustomPlaces.RoamingApplicationData.KnownFolder.ToString();
                addKnown.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, addKnown));
                fields[5].Text = Path.Combine(customPlacesRoot, "Third 日本語");
                addPath.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, addPath));
                var configured = lab.CreateDialog() ?? throw new InvalidOperationException("The mixed ordered places were rejected.");
                if (configured.CustomPlaces.Count != 3 || configured.CustomPlaces[0].Path != Path.Combine(customPlacesRoot, "First") ||
                    configured.CustomPlaces[1].KnownFolder != Microsoft.Win32.FileDialogCustomPlaces.RoamingApplicationData.KnownFolder ||
                    configured.CustomPlaces[2].Path != Path.Combine(customPlacesRoot, "Third 日本語") || fields[5].Text.Length != 0 || fields[8].Text.Length != 0)
                    throw new InvalidOperationException("The mixed ordered editor did not preserve the path-known-path entries.");
            }
            else
            {
                fields[5].Text = Path.Combine(customPlacesRoot, "First");
                fields[9].Text = $"{Path.Combine(customPlacesRoot, "Second 日本語")}{Environment.NewLine}{Path.Combine(customPlacesRoot, "Third")}";
            }
        }
    }

    private static void VerifyOrderedCustomPlaces(FolderDialogWindow lab, TextBox[] fields, DependencyObject[] controls)
    {
        fields[9].Text = string.Empty;
        var addPath = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Add path to ordered list"));
        var addKnown = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Add known folder to ordered list"));
        var first = Microsoft.Win32.FileDialogCustomPlaces.Desktop.KnownFolder;
        var second = Microsoft.Win32.FileDialogCustomPlaces.Documents.KnownFolder;
        fields[8].Text = first.ToString();
        addKnown.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, addKnown));
        fields[5].Text = "interleaved path";
        addPath.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, addPath));
        fields[8].Text = second.ToString();
        addKnown.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, addKnown));
        var dialog = lab.CreateDialog() ?? throw new InvalidOperationException("The ordered custom places were rejected.");
        if (dialog.CustomPlaces.Count != 3 || dialog.CustomPlaces[0].KnownFolder != first ||
            dialog.CustomPlaces[1].Path != "interleaved path" || dialog.CustomPlaces[2].KnownFolder != second ||
            fields[5].Text.Length != 0 || fields[8].Text.Length != 0)
            throw new InvalidOperationException("The ordered custom places were not transferred in sequence.");
        fields[10].Text = "known:not-a-guid";
        if (lab.CreateDialog() is not null)
            throw new InvalidOperationException("An invalid ordered known-folder GUID was accepted.");
        fields[10].Text = string.Empty;
    }

    private static string VerifyReopen(FolderDialogWindow lab, ButtonBase reopen, DependencyObject[] controls, bool cancelledState)
    {
        if (!OperatingSystem.IsLinux() || !cancelledState ||
            ReopenExcludedEnvironmentVariables
                .Any(name => Environment.GetEnvironmentVariable(name) is not null))
            return string.Empty;

        var original = lab.LastDialog ?? throw new InvalidOperationException("The last dialog was not retained.");
        if (!reopen.IsEnabled) throw new InvalidOperationException("Reopen was not enabled after showing a dialog.");
        _ticks = 0;
        _observedWindow = 0;
        _cancel!.Start();
        reopen.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reopen));
        _cancel.Stop();
        if (!ReferenceEquals(original, lab.LastDialog) || original.FolderName != "previous-folder" ||
            !controls.OfType<TextBlock>().Any(t => t.Text == "FolderOk attempts: 0"))
            throw new InvalidOperationException("Reopening did not retain the dialog instance and cancelled state.");
        var tag = original.Tag;
        var reset = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Reset dialog options"));
        reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reset));
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_NULL_PLACES") == "1" &&
            (original.CustomPlaces is null || controls.OfType<CheckBox>().Single(c => Equals(c.Content, "Ignore places (null collection)")).IsChecked != false))
            throw new InvalidOperationException("Reset did not restore the custom-place collection and option.");
        if (!ReferenceEquals(original, lab.LastDialog) || !reopen.IsEnabled || original.FolderNames.Length != 0 ||
            !Equals(original.Tag, tag) || original.Title != string.Empty ||
            !controls.OfType<TextBlock>().Any(t => t.Text == $"Dialog description: {original}"))
            throw new InvalidOperationException("Reset did not reset the retained dialog while preserving its tag.");
        original.Title = "Choose a folder";
        _ticks = 0;
        _observedWindow = 0;
        _cancel.Start();
        reopen.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reopen));
        _cancel.Stop();
        if (!ReferenceEquals(original, lab.LastDialog) || original.FolderNames.Length != 0 ||
            !controls.OfType<TextBlock>().Any(t => t.Text == "FolderOk attempts: 0"))
            throw new InvalidOperationException("The reset dialog could not be reopened with its cleared selection.");
        return $"reopened=True{Environment.NewLine}reset-last=True{Environment.NewLine}";
    }

    private static string VerifyAcceptedReopen(FolderDialogWindow lab, ButtonBase reopen, DependencyObject[] controls, string? result)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_REOPEN_ACCEPTED") != "1")
            return string.Empty;

        var original = lab.LastDialog ?? throw new InvalidOperationException("The accepted dialog was not retained.");
        var paths = original.FolderNames;
        if (!reopen.IsEnabled || paths.Length != 2 || result is null || !result.StartsWith("Selected folders:", StringComparison.Ordinal))
            throw new InvalidOperationException("The initial multiple selection was not retained for reopening.");
        _ticks = 0;
        _observedWindow = 0;
        _reopeningAccepted = true;
        try
        {
            _cancel!.Start();
            reopen.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reopen));
        }
        finally
        {
            _cancel!.Stop();
            CancelGtkMultiple();
            _reopeningAccepted = false;
        }
        if (!ReferenceEquals(original, lab.LastDialog) || !original.FolderNames.Order(StringComparer.Ordinal).SequenceEqual(paths.Order(StringComparer.Ordinal)) ||
            !controls.OfType<TextBlock>().Any(t => t.Text == "FolderOk attempts: 1") ||
            !controls.OfType<TextBlock>().Any(t => t.Text == FolderDialogDemo.Describe(true, original)))
            throw new InvalidOperationException("Reopening did not accept the retained dialog selection exactly once.");
        return $"reopened-accepted=True{Environment.NewLine}" + VerifyResetAfterReopen(lab, reopen, controls, original);
    }

    private static string VerifyResetAfterReopen(FolderDialogWindow lab, ButtonBase reopen, DependencyObject[] controls, Microsoft.Win32.OpenFolderDialog dialog)
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_RESET_AFTER_REOPEN") != "1") return string.Empty;
        var calls = 0;
        System.ComponentModel.CancelEventHandler retained = (_, args) => args.Cancel |= ++calls == 1;
        dialog.FolderOk += retained;
        try
        {
            var tag = dialog.Tag;
            var reset = controls.OfType<ButtonBase>().Single(b => Equals(b.Content, "Reset dialog options"));
            reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reset));
            if (!ReferenceEquals(dialog, lab.LastDialog) || !reopen.IsEnabled || dialog.FolderNames.Length != 0 || !Equals(dialog.Tag, tag))
                throw new InvalidOperationException("Reset did not preserve the dialog and tag while clearing the selection.");
            dialog.Title = "Choose a folder";
            dialog.InitialDirectory = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_MULTI_ROOT")!;
            dialog.Multiselect = true;
            _ticks = 0;
            _vetoSubmitted = false;
            _vetoDisplayed = false;
            _resetRetainedVeto = true;
            _cancel!.Start();
            reopen.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, reopen));
            _cancel.Stop();
            if (calls != 2 || !_vetoDisplayed || dialog.FolderNames.Length != 2 || !controls.OfType<TextBlock>().Any(t => t.Text == "FolderOk attempts: 2"))
                throw new InvalidOperationException("The reset dialog did not retain its veto handler through a successful retry.");
            return $"reset-handler-retained=True{Environment.NewLine}reset-veto-displayed=True{Environment.NewLine}";
        }
        finally
        {
            _resetRetainedVeto = false;
            _cancel!.Stop();
            CancelGtkMultiple();
            dialog.FolderOk -= retained;
        }
    }

    private static void CancelGtk(object? sender, EventArgs e)
    {
        if (++_ticks > 200) throw new TimeoutException("GTK chooser did not appear.");
        var windows = NativeMethods.GtkWindows();
        try
        {
            for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (NativeMethods.GtkVisible(window) != 0 &&
                    string.Equals(Marshal.PtrToStringUTF8(NativeMethods.GtkTitle(window)), "Choose a folder", StringComparison.Ordinal))
                {
                    _gtkNativeSeen = true;
                    if (_observedWindow == 0)
                    {
                        _observedWindow = window;
                        _ = NativeMethods.Connect(window, "response", Marshal.GetFunctionPointerForDelegate(_responseHandler), 0, 0, 0);
                    }
                    var accessibleRoot = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_ATSPI_SELECT_ROOT");
                    if (accessibleRoot is not null && !_gtkAccessible && !ChooserHasFolder(window, accessibleRoot)) return;
                    if (accessibleRoot is not null && _gtkAccessible && _accessibleClient is null && !_accessibleActivated)
                    {
                        var cancel = NativeMethods.WidgetForResponse(window, -6);
                        if (cancel == 0) throw new InvalidOperationException("The GTK Cancel button was not found.");
                        NativeMethods.GrabFocus(cancel);
                    }
                    if (accessibleRoot is not null && _accessibleClientMode == "--edit-activate-retry")
                        SignalAccessibleRetry(window, accessibleRoot);
                    if (!ObserveAccessibleBridges()) return;
                    if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_FRENCH") == "1" && CultureInfo.CurrentUICulture.Name != "fr-FR")
                        throw new InvalidOperationException("The folder chooser did not use the selected UI culture.");
                    var expected = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_CONTACTS");
                    if (expected is not null)
                    {
                        var chooser = FindChooser(window);
                        if (chooser == 0 || !HasShortcut(chooser, expected)) continue;
                        _contactsSeen = true;
                    }
                    var videos = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_VIDEOS");
                    if (videos is not null)
                    {
                        var chooser = FindChooser(window);
                        if (chooser == 0 || !HasShortcut(chooser, videos)) continue;
                        _videosSeen = true;
                    }
                    var disabledVideos = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_DISABLED_VIDEOS");
                    if (disabledVideos is not null)
                    {
                        var chooser = FindChooser(window);
                        var accept = NativeMethods.WidgetForResponse(window, 1);
                        if (chooser == 0 || accept == 0 || NativeMethods.WidgetSensitive(accept) == 0) continue;
                        if (HasShortcut(chooser, disabledVideos) || HasShortcut(chooser, Environment.GetEnvironmentVariable("HOME")!))
                            throw new InvalidOperationException("A disabled Videos directory was added as a shortcut.");
                        _videosOmitted = true;
                    }
                    var profile = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_PROFILE");
                    if (profile is not null)
                    {
                        var chooser = FindChooser(window);
                        if (chooser == 0 || !HasShortcut(chooser, profile)) continue;
                        _profileSeen = true;
                    }
                    var invalidHome = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INVALID_PROFILE") ??
                        Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INVALID_CONTACTS") ??
                        Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INVALID_MUSIC");
                    if (invalidHome is not null)
                    {
                        var chooser = FindChooser(window);
                        var accept = NativeMethods.WidgetForResponse(window, 1);
                        if (chooser == 0 || accept == 0 || NativeMethods.WidgetSensitive(accept) == 0) continue;
                        if (HasShortcut(chooser, invalidHome)) throw new InvalidOperationException("Invalid native home bytes selected a different directory.");
                        _invalidHomeOmitted = true;
                    }
                    var independentMusic = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_INDEPENDENT_MUSIC");
                    if (independentMusic is not null)
                    {
                        var chooser = FindChooser(window);
                        if (chooser == 0 || !HasShortcut(chooser, independentMusic)) continue;
                        _independentMusicSeen = true;
                    }
                    var downloads = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_DOWNLOADS");
                    if (downloads is not null)
                    {
                        var chooser = FindChooser(window);
                        if (chooser == 0 || !HasShortcut(chooser, downloads)) continue;
                        _downloadsSeen = true;
                    }
                    var disabledDownloads = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_EXPECT_DISABLED_DOWNLOADS");
                    if (disabledDownloads is not null)
                    {
                        var chooser = FindChooser(window);
                        var accept = NativeMethods.WidgetForResponse(window, 1);
                        if (chooser == 0 || accept == 0 || NativeMethods.WidgetSensitive(accept) == 0) continue;
                        if (HasShortcut(chooser, disabledDownloads)) throw new InvalidOperationException("An unusable Downloads path was added as a shortcut.");
                        _downloadsOmitted = true;
                    }
                    var customRoot = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_CUSTOM_PLACES_ROOT");
                    if (customRoot is not null)
                    {
                        var chooser = FindChooser(window);
                        if (Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_MIXED_PLACES") == "1")
                        {
                            var config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") ?? throw new InvalidOperationException("The mixed-place probe needs isolated XDG_CONFIG_HOME.");
                            if (chooser == 0 || !HasOrderedShortcuts(chooser, Path.Combine(customRoot, "First"), config, Path.Combine(customRoot, "Third 日本語"))) continue;
                        }
                        else if (chooser == 0 || !HasOrderedShortcuts(chooser, Path.Combine(customRoot, "First"), Path.Combine(customRoot, "Second 日本語"), Path.Combine(customRoot, "Third"))) continue;
                        _customPlacesSeen = true;
                    }
                    _cancel!.Stop();
                    _probeCancelled = true;
                    NativeMethods.GtkRespond(window, -6);
                    return;
                }
            }
        }
        finally { NativeMethods.FreeList(windows); }
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ResponseHandler(nint dialog, int response, nint data);

    private static void RecordResponse(nint dialog, int response, nint data)
    {
        var focus = NativeMethods.GtkFocus(dialog);
        var defaultWidget = NativeMethods.GtkDefault(dialog);
        _responses += $"{response}@{_ticks}(focus={NativeMethods.ResponseForWidget(dialog, focus)},default={NativeMethods.ResponseForWidget(dialog, defaultWidget)}),";
    }

    private static bool ChooserHasFolder(nint window, string folder)
    {
        var chooser = FindChooser(window);
        if (chooser == 0 || _ticks < 10) return false;
        var current = NativeMethods.CurrentFolder(chooser);
        try { return Marshal.PtrToStringUTF8(current) == folder; }
        finally { NativeMethods.Free(current); }
    }

    private static string ExpectedAttempt(string[] paths, bool vetoed) => string.Join(Environment.NewLine,
        $"Last FolderOk: {(vetoed ? "vetoed" : "allowed")}", string.Join(Environment.NewLine, paths),
        $"FolderName: {paths[0]}", "FolderNames:", string.Join(Environment.NewLine, paths),
        $"SafeFolderName: {Path.GetFileName(paths[0])}", "SafeFolderNames:",
        string.Join(Environment.NewLine, paths.Select(Path.GetFileName)), "Tag: operator context");

    private static void SignalAccessibleRetry(nint window, string root)
    {
        if (_vetoDisplayed || window != _observedWindow || Application.Current.MainWindow is not MainWindow main) return;
        var texts = main.LiveViews.OfType<FolderDialogWindow>().SelectMany(Descendants).OfType<TextBlock>().Select(t => t.Text).ToArray();
        var expected = ExpectedAttempt([Path.Combine(root, "a 日本語 100%")], true);
        if (!texts.Contains("FolderOk attempts: 1") || !texts.Contains(expected)) return;
        _vetoDisplayed = true;
        File.WriteAllText(Path.Combine(root, ".rpf-accessibility-retry"), string.Empty);
    }

    private static bool ObserveAccessibleBridges()
    {
        var clientPath = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_ATSPI_CLIENT");
        var activate = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_ATSPI_SELECT_ROOT") is not null;
        if (clientPath is null || _accessibleError is not null || (_gtkAccessible && !activate)) return true;
        if (_accessibleActivated) return false;
        if (_accessibleClient is null)
        {
            var start = new ProcessStartInfo("dotnet") { UseShellExecute = false };
            start.ArgumentList.Add(clientPath);
            var retry = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_VETO_ONCE") == "1";
            _accessibleClientMode = !_rpfAccessible ? "--rpf-entry" : !_gtkAccessible ? "--entry" : retry ? "--edit-activate-retry" : "--edit-activate-entry";
            start.ArgumentList.Add(_accessibleClientMode);
            start.ArgumentList.Add(_rpfAccessible ? AccessibleFolderName() : "Dialog title");
            if (_gtkAccessible) start.ArgumentList.Add("a 日本語 100%");
            if (_accessibleClientMode == "--edit-activate-retry")
                start.ArgumentList.Add(Path.Combine(Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_ATSPI_SELECT_ROOT")!, ".rpf-accessibility-retry"));
            _accessibleClient = Process.Start(start) ?? throw new InvalidOperationException("Could not start the AT-SPI client.");
            return false;
        }

        if (!_accessibleClient.HasExited) return false;
        var exit = _accessibleClient.ExitCode;
        _accessibleClient.Dispose();
        _accessibleClient = null;
        if (exit != 0)
        {
            _accessibleError = $"AT-SPI client exited with code {exit}.";
            return true;
        }

        if (!_rpfAccessible) _rpfAccessible = true;
        else if (!_gtkAccessible) _gtkAccessible = true;
        else _accessibleActivated = _accessibleClientMode is "--edit-activate-entry" or "--edit-activate-retry";
        return _gtkAccessible && !activate;
    }

    private static async Task CompleteAccessibleActivationAsync(string? accessibleRoot)
    {
        if (accessibleRoot is null || _accessibleClient is not { } client) return;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await client.WaitForExitAsync(timeout.Token);
        if (client.ExitCode != 0) _accessibleError = $"AT-SPI activation exited with code {client.ExitCode}.";
        else _accessibleActivated = _accessibleClientMode is "--edit-activate-entry" or "--edit-activate-retry";
        client.Dispose();
        _accessibleClient = null;
    }

    private static string AccessibleFolderName() => CultureInfo.CurrentUICulture.Name switch
    {
        "fr-FR" or "fr-CA" => "Nom du dossier :",
        "ja-JP" => "フォルダー名(N):",
        _ => "Folder name:",
    };

    private static bool HasShortcut(nint chooser, string expected)
    {
        var folders = NativeMethods.ShortcutFolders(chooser);
        var found = false;
        try
        {
            for (var node = folders; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var path = Marshal.ReadIntPtr(node);
                try { found |= Marshal.PtrToStringUTF8(path) == expected; }
                finally { NativeMethods.Free(path); }
            }
        }
        finally { NativeMethods.FreeSList(folders); }
        return found;
    }

    private static bool HasOrderedShortcuts(nint chooser, params string[] expected)
    {
        // GTK 3.24 adds the process working directory when the chooser is mapped.
        // Require this exact fixture baseline as well as every configured shortcut.
        var workingDirectory = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_SHORTCUT_CWD")
            ?? throw new InvalidOperationException("The ordered shortcut probe requires an explicit working-directory baseline.");
        if (Environment.CurrentDirectory != workingDirectory)
            throw new InvalidOperationException("The ordered shortcut probe has an unexpected working directory.");
        expected = [workingDirectory, .. expected];
        var folders = NativeMethods.ShortcutFolders(chooser);
        var paths = new List<string>();
        try
        {
            for (var node = folders; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var path = Marshal.ReadIntPtr(node);
                try { paths.Add(Marshal.PtrToStringUTF8(path)!); }
                finally { NativeMethods.Free(path); }
            }
        }
        finally { NativeMethods.FreeSList(folders); }
        if (!paths.SequenceEqual(expected, StringComparer.Ordinal) && _ticks < 195) return false;
        if (!paths.SequenceEqual(expected, StringComparer.Ordinal))
            throw new InvalidOperationException($"GTK shortcut API order: [{string.Join(" | ", paths)}]; expected [{string.Join(" | ", expected)}]; configured [{string.Join(" | ", _customPlacesLab!.LastDialog!.CustomPlaces.Select(place => place.Path ?? place.KnownFolder.ToString()))}].");
        return true;
    }

    private static void AcceptGtkUnreadable(object? sender, EventArgs e)
    {
        if (++_ticks > 200) throw new TimeoutException("GTK unreadable-folder check did not complete.");
        var windows = NativeMethods.GtkWindows();
        try
        {
            for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (NativeMethods.GtkVisible(window) == 0) continue;
                if (NativeMethods.IsInstance(window, NativeMethods.MessageType()) != 0)
                {
                    _deniedAlert = true;
                    NativeMethods.GtkRespond(window, -5);
                    return;
                }

                if (Marshal.PtrToStringUTF8(NativeMethods.GtkTitle(window)) != "Choose a folder") continue;
                _gtkNativeSeen = true;
                if (_deniedAlert)
                {
                    _cancel!.Stop();
                    NativeMethods.GtkRespond(window, -6);
                    return;
                }

                if (_deniedSubmitted || _ticks < 10) continue;
                var chooser = FindChooser(window);
                if (chooser == 0) continue;
                var current = NativeMethods.CurrentFolder(chooser);
                try
                {
                    if (Marshal.PtrToStringUTF8(current) != Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_DENIED_ROOT")) continue;
                }
                finally { NativeMethods.Free(current); }
                _deniedSubmitted = true;
                NativeMethods.GtkRespond(window, 1);
                return;
            }
        }
        finally { NativeMethods.FreeList(windows); }
    }

    private static void SubmitGtkInvalid(object? sender, EventArgs e)
    {
        if (++_ticks > 200) throw new TimeoutException("GTK invalid-folder warning did not complete.");
        var windows = NativeMethods.GtkWindows();
        try
        {
            for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (NativeMethods.GtkVisible(window) == 0) continue;
                if (NativeMethods.IsInstance(window, NativeMethods.MessageType()) != 0)
                {
                    var expected = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_FRENCH") == "1"
                        ? "Le dossier ne peut pas être ouvert ou n'existe pas."
                        : "Folder cannot be opened or does not exist.";
                    if (!ContainsGtkLabel(window, expected)) throw new InvalidOperationException("The invalid-folder warning used the wrong language.");
                    _invalidWarning = true;
                    NativeMethods.GtkRespond(window, -5);
                    return;
                }

                if (Marshal.PtrToStringUTF8(NativeMethods.GtkTitle(window)) != "Choose a folder") continue;
                _gtkNativeSeen = true;
                var expectedLabel = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_FRENCH") == "1" ? "Nom du dossier :" : "Folder name:";
                var label = FindGtkLabel(window, expectedLabel);
                var nameEntry = FindNamedEntry(window);
                var expectedMnemonic = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_FRENCH") == "1" ? 'd' : 'n';
                if (label == 0 || nameEntry == 0 || NativeMethods.MnemonicWidget(label) != nameEntry || NativeMethods.MnemonicKey(label) != expectedMnemonic)
                    throw new InvalidOperationException("The folder-name label or its mnemonic was incorrect.");
                var accessible = NativeMethods.WidgetAccessible(nameEntry);
                if (accessible == 0 || Marshal.PtrToStringUTF8(NativeMethods.AccessibleName(accessible)) != expectedLabel)
                    throw new InvalidOperationException("The folder-name entry has the wrong accessible name.");
                if (_invalidWarning)
                {
                    _cancel!.Stop();
                    NativeMethods.GtkRespond(window, -6);
                    return;
                }

                if (_invalidSubmitted || _ticks < 10) continue;
                var chooser = FindChooser(window);
                var entry = FindNamedEntry(window);
                if (chooser == 0 || entry == 0) continue;
                var current = NativeMethods.CurrentFolder(chooser);
                try
                {
                    if (Marshal.PtrToStringUTF8(current) != Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_INVALID_ROOT")) continue;
                }
                finally { NativeMethods.Free(current); }
                if (NativeMethods.ActivateMnemonic(label, 0) == 0 || NativeMethods.GtkFocus(window) != entry)
                    throw new InvalidOperationException("The folder-name mnemonic did not focus its entry.");
                NativeMethods.SetEntryText(entry, "\"child\" \"missing folder\"");
                _invalidSubmitted = true;
                NativeMethods.GtkRespond(window, 1);
                return;
            }
        }
        finally { NativeMethods.FreeList(windows); }
    }

    private static nint FindNamedEntry(nint widget)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.EntryType()) != 0 && Marshal.PtrToStringUTF8(NativeMethods.WidgetName(widget)) == "rpf-folder-name") return widget;
        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0) return 0;
        var children = NativeMethods.Children(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = FindNamedEntry(Marshal.ReadIntPtr(node));
                if (found != 0) return found;
            }
            return 0;
        }
        finally { NativeMethods.FreeList(children); }
    }

    private static bool ContainsGtkLabel(nint widget, string expected) => FindGtkLabel(widget, expected) != 0;

    private static nint FindGtkLabel(nint widget, string expected)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.LabelType()) != 0 && Marshal.PtrToStringUTF8(NativeMethods.LabelText(widget)) == expected) return widget;
        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0) return 0;
        var children = NativeMethods.Children(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = FindGtkLabel(Marshal.ReadIntPtr(node), expected);
                if (found != 0) return found;
            }
            return 0;
        }
        finally { NativeMethods.FreeList(children); }
    }

    private static GtkMultipleRequest? _gtkMultiplePending;
    private static int _gtkMultipleHandles;
    private static int _gtkMultipleCancelledExecutions;
    private static bool _gtkMultipleCancellationVerified;
    private static bool _gtkMultipleEnteredCancellationVerified;
    private static int _gtkMultipleOwnerThread;
    private static readonly GtkDestroyCallback MultipleDestroyCallback = ReleaseGtkMultiple;
    private static bool _gtkMultiplePendingVeto;
    private static bool _gtkMultipleOwnerVerified;
    private static readonly GtkIdleCallback MultipleIdleCallback = RunGtkMultipleIdle;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GtkIdleCallback(nint data);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GtkDestroyCallback(nint data);

    private sealed class GtkMultipleRequest(string root, int callerThread, int cancellationProbe = 0) : IDisposable
    {
        private nint _source;
        private int _cancelled;
        internal string Root { get; } = root;
        internal int CallerThread { get; } = callerThread;
        internal int CancellationProbe { get; } = cancellationProbe;
        internal TaskCompletionSource<bool> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal bool IsCancelled => Volatile.Read(ref _cancelled) != 0;
        internal bool Released { get; set; }

        internal void Queue()
        {
            _source = NativeMethods.NewGtkIdleSource();
            if (_source == 0) throw new InvalidOperationException("Could not create GTK selection source.");
            var handle = GCHandle.Alloc(this);
            Interlocked.Increment(ref _gtkMultipleHandles);
            NativeMethods.SetGtkSourceCallback(_source, Marshal.GetFunctionPointerForDelegate(MultipleIdleCallback),
                GCHandle.ToIntPtr(handle), Marshal.GetFunctionPointerForDelegate(MultipleDestroyCallback));
            if (NativeMethods.AttachGtkSource(_source, 0) == 0)
            {
                Dispose();
                throw new InvalidOperationException("Could not attach GTK selection source.");
            }
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref _cancelled, 1);
            var source = Interlocked.Exchange(ref _source, 0);
            if (source == 0) return;
            // GSource destruction is thread-safe; the owned reference avoids reused source IDs.
            NativeMethods.DestroyGtkSource(source);
            NativeMethods.UnrefGtkSource(source);
        }
    }

    private static void CancelGtkMultiple()
    {
        _gtkMultiplePending?.Dispose();
        _gtkMultiplePending = null;
    }

    private static void ReleaseGtkMultiple(nint data)
    {
        var handle = GCHandle.FromIntPtr(data);
        var request = (GtkMultipleRequest)handle.Target!;
        request.Released = true;
        request.Completion.TrySetResult(false);
        Interlocked.Decrement(ref _gtkMultipleHandles);
        handle.Free();
    }

    private static void AcceptGtkMultiple(object? sender, EventArgs e)
    {
        if (++_ticks > 200) throw new TimeoutException("GTK multi-selection did not become ready.");
        if (_ticks == 1) CancelGtkMultiple();
        if (_gtkMultiplePending is { } pending)
        {
            if (!pending.Completion.Task.IsCompleted) return;
            var submitted = pending.Completion.Task.GetAwaiter().GetResult();
            CancelGtkMultiple();
            if (submitted)
            {
                if (_gtkMultiplePendingVeto) _vetoSubmitted = true;
                else { _cancel!.Stop(); return; }
            }
        }

        var veto = _resetRetainedVeto || (!_reopeningAccepted && Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_VETO_ONCE") == "1");
        if (veto && _vetoSubmitted)
        {
            var texts = ((MainWindow)Application.Current.MainWindow).LiveViews.OfType<FolderDialogWindow>()
                .SelectMany(Descendants).OfType<TextBlock>().Select(t => t.Text).ToArray();
            if (!texts.Contains("FolderOk attempts: 1")) return;
            var root = Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_MULTI_ROOT")!;
            var text = texts.Single(t => t.StartsWith("Last FolderOk:", StringComparison.Ordinal));
            var paths = text.Split(Environment.NewLine).Skip(1).Take(2).ToArray();
            _vetoDisplayed = paths.Order(StringComparer.Ordinal).SequenceEqual(
                new[] { Path.Combine(root, "First"), Path.Combine(root, "Second") }.Order(StringComparer.Ordinal)) &&
                text == ExpectedAttempt(paths, true);
        }

        _gtkMultiplePendingVeto = veto && !_vetoSubmitted;
        var request = new GtkMultipleRequest(Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_MULTI_ROOT")!, Environment.CurrentManagedThreadId,
            cancellationProbe: _gtkMultipleEnteredCancellationVerified ? 0 : 2);
        _gtkMultiplePending = request;
        request.Queue();
    }

    private static int RunGtkMultipleIdle(nint data)
    {
        var handle = GCHandle.FromIntPtr(data);
        var request = (GtkMultipleRequest)handle.Target!;
        try
        {
            var thread = Environment.CurrentManagedThreadId;
            var previousOwner = Interlocked.CompareExchange(ref _gtkMultipleOwnerThread, thread, 0);
            _gtkMultipleOwnerVerified = thread != request.CallerThread && (previousOwner == 0 || previousOwner == thread) &&
                Thread.CurrentThread.Name == "RPF GTK dialog dispatcher";
            if (!_gtkMultipleOwnerVerified) throw new InvalidOperationException("GTK multi-selection ran outside its owner dispatcher.");
            if (request.IsCancelled) return 0;
            if (request.CancellationProbe == 2)
            {
                // Cancel an already-entered source from another thread, without retaining GTK widgets.
                Task.Run(request.Dispose).GetAwaiter().GetResult();
                _gtkMultipleEnteredCancellationVerified = request.IsCancelled;
                if (!_gtkMultipleEnteredCancellationVerified) throw new InvalidOperationException("Entered GTK source did not observe cancellation.");
                return 0;
            }
            if (request.CancellationProbe == 1)
            {
                Interlocked.Increment(ref _gtkMultipleCancelledExecutions);
                throw new InvalidOperationException("Cancelled GTK selection source executed.");
            }
            if (!_gtkMultipleCancellationVerified)
            {
                using var cancelled = new GtkMultipleRequest(request.Root, request.CallerThread, cancellationProbe: 1);
                // The same owner cannot dispatch this source between attaching and destroying it.
                cancelled.Queue();
                cancelled.Dispose();
                _gtkMultipleCancellationVerified = cancelled.Released && cancelled.Completion.Task.IsCompletedSuccessfully &&
                    !cancelled.Completion.Task.Result && Volatile.Read(ref _gtkMultipleCancelledExecutions) == 0;
                if (!_gtkMultipleCancellationVerified) throw new InvalidOperationException("Cancelled GTK selection source was not released.");
            }
            request.Completion.TrySetResult(SubmitGtkMultiple(request));
        }
        catch (Exception error) { request.Completion.TrySetException(error); }
        return 0;
    }

    private static bool SubmitGtkMultiple(GtkMultipleRequest request)
    {
        var root = request.Root;
        var windows = NativeMethods.GtkWindows();
        try
        {
            for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                if (request.IsCancelled) return false;
                var window = Marshal.ReadIntPtr(node);
                if (NativeMethods.GtkVisible(window) == 0 || Marshal.PtrToStringUTF8(NativeMethods.GtkTitle(window)) != "Choose a folder") continue;
                var chooser = FindChooser(window);
                var accept = NativeMethods.WidgetForResponse(window, 1);
                if (chooser == 0 || accept == 0 || NativeMethods.GtkVisible(accept) == 0 || NativeMethods.WidgetSensitive(accept) == 0) continue;
                var current = NativeMethods.CurrentFolder(chooser);
                try { if (Marshal.PtrToStringUTF8(current) != root) continue; }
                finally { NativeMethods.Free(current); }
                if (request.IsCancelled) return false;
                NativeMethods.SelectAll(chooser);
                var selected = NativeMethods.SelectedFiles(chooser);
                try
                {
                    var paths = new List<string>();
                    for (var item = selected; item != 0; item = Marshal.ReadIntPtr(item, IntPtr.Size))
                    {
                        var path = Marshal.ReadIntPtr(item);
                        try { paths.Add(Marshal.PtrToStringUTF8(path)!); }
                        finally { NativeMethods.Free(path); }
                    }
                    if (paths.Count != 2 || !paths.Contains(Path.Combine(root, "First")) || !paths.Contains(Path.Combine(root, "Second"))) continue;
                }
                finally { NativeMethods.FreeSList(selected); }
                if (request.IsCancelled) return false;
                _gtkNativeSeen = true;
                NativeMethods.GtkRespond(window, 1);
                return true;
            }
            return false;
        }
        finally { NativeMethods.FreeList(windows); }
    }

    private static nint FindChooser(nint widget)
    {
        if (NativeMethods.IsInstance(widget, NativeMethods.ChooserType()) != 0) return widget;
        if (NativeMethods.IsInstance(widget, NativeMethods.ContainerType()) == 0) return 0;
        var children = NativeMethods.Children(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = FindChooser(Marshal.ReadIntPtr(node));
                if (found != 0) return found;
            }
            return 0;
        }
        finally { NativeMethods.FreeList(children); }
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject item)
    {
        yield return item;
        IEnumerable<DependencyObject> children = item switch
        {
            Panel panel => panel.Children.Cast<DependencyObject>(),
            Decorator { Child: { } child } => [child],
            ContentControl { Content: DependencyObject child } => [child],
            _ => [],
        };
        foreach (var child in children)
        foreach (var descendant in Descendants(child)) yield return descendant;
    }

    private static void Write(string text) => File.WriteAllText(Environment.GetEnvironmentVariable("RPF_FOLDER_LAB_REPORT")!, text);

    private static partial class NativeMethods
    {
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_widget_for_response")]
        internal static partial nint WidgetForResponse(nint dialog, int response);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_sensitive")]
        internal static partial int WidgetSensitive(nint widget);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_grab_focus")]
        internal static partial void GrabFocus(nint widget);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_default_widget")]
        internal static partial nint GtkDefault(nint window);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_response_for_widget")]
        internal static partial int ResponseForWidget(nint dialog, nint widget);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_connect_data", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nuint Connect(nint instance, string signal, nint handler, nint data, nint destroy, int flags);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_entry_get_type")]
        internal static partial nuint EntryType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_name")]
        internal static partial nint WidgetName(nint widget);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_entry_set_text", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial void SetEntryText(nint entry, string text);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_type")]
        internal static partial nuint LabelType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_text")]
        internal static partial nint LabelText(nint label);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_mnemonic_widget")]
        internal static partial nint MnemonicWidget(nint label);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_accessible")]
        internal static partial nint WidgetAccessible(nint widget);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libatk-1.0.so.0", EntryPoint = "atk_object_get_name")]
        internal static partial nint AccessibleName(nint accessible);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_label_get_mnemonic_keyval")]
        internal static partial uint MnemonicKey(nint label);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_mnemonic_activate")]
        internal static partial int ActivateMnemonic(nint widget, int groupCycling);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_focus")]
        internal static partial nint GtkFocus(nint window);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_widget_get_type")]
        internal static partial nuint ChooserType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_type")]
        internal static partial nuint ContainerType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_message_dialog_get_type")]
        internal static partial nuint MessageType();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_check_instance_is_a")]
        internal static partial int IsInstance(nint instance, nuint type);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_container_get_children")]
        internal static partial nint Children(nint container);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_current_folder")]
        internal static partial nint CurrentFolder(nint chooser);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_select_all")]
        internal static partial void SelectAll(nint chooser);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_filenames")]
        internal static partial nint SelectedFiles(nint chooser);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_list_shortcut_folders")]
        internal static partial nint ShortcutFolders(nint chooser);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_slist_free")]
        internal static partial void FreeSList(nint list);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
        internal static partial void Free(nint memory);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
        internal static partial nint GtkWindows();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        internal static partial int GtkVisible(nint widget);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
        internal static partial nint GtkTitle(nint window);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        internal static partial void GtkRespond(nint dialog, int response);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_idle_source_new")]
        internal static partial nint NewGtkIdleSource();
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_set_callback")]
        internal static partial void SetGtkSourceCallback(nint source, nint callback, nint data, nint destroy);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_attach")]
        internal static partial uint AttachGtkSource(nint source, nint context);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_destroy")]
        internal static partial void DestroyGtkSource(nint source);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_unref")]
        internal static partial void UnrefGtkSource(nint source);
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        internal static partial void FreeList(nint list);
    }
}
