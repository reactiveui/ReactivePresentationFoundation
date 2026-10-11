// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the Windows folder dialog's configuration without displaying UI.</summary>
[NotInParallel]
public sealed partial class WindowsFolderDialogConfigureTests
{
    /// <summary>The reason Shell item tests require Windows.</summary>
    private const string WindowsOnly = "Resolving Shell items requires Windows.";

    /// <summary>The recorded default-folder call name.</summary>
    private const string DefaultCall = "default";

    /// <summary>The configuration calls made without folders or shortcuts.</summary>
    private const string TextAndOptionsCalls = "title,name,options";

    /// <summary>The generic COM failure HRESULT.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>The invalid argument HRESULT.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>The COM apartment-threaded initialization flag.</summary>
    private const uint ApartmentThreaded = 2;

    /// <summary>The SetOptions vtable index.</summary>
    private const int OptionsSlot = 9;

    /// <summary>The SetFileTypes vtable index.</summary>
    private const int FileTypesSlot = 4;

    /// <summary>The SetFileTypeIndex vtable index.</summary>
    private const int FileTypeIndexSlot = 5;

    /// <summary>The SetDefaultExtension vtable index.</summary>
    private const int DefaultExtensionSlot = 22;

    /// <summary>The number of pointers in one native filter pair.</summary>
    private const int FilterPointerCount = 2;

    /// <summary>The SetDefaultFolder vtable index.</summary>
    private const int DefaultFolderSlot = 11;

    /// <summary>The SetFolder vtable index.</summary>
    private const int FolderSlot = 12;

    /// <summary>The SetFileName vtable index.</summary>
    private const int NameSlot = 15;

    /// <summary>The SetTitle vtable index.</summary>
    private const int TitleSlot = 17;

    /// <summary>The AddPlace vtable index.</summary>
    private const int PlaceSlot = 21;

    /// <summary>The SetClientGuid vtable index.</summary>
    private const int ClientGuidSlot = 24;

    /// <summary>The SetNavigationRoot vtable index.</summary>
    private const int RootSlot = 28;

    /// <summary>The sentinel folder pointer for platform-neutral fake dialog tests.</summary>
    private const int FakeFolder = 42;

    /// <summary>The ordered calls received by the fake dialog.</summary>
    private static readonly List<string> Calls = [];

    /// <summary>The filter pairs observed by the fake Shell dialog.</summary>
    private static readonly List<string> FilterPairs = [];

    /// <summary>The slot configured to fail.</summary>
    private static int _failureSlot;

    /// <summary>The HRESULT returned by the failing slot.</summary>
    private static int _failureResult;

    /// <summary>The client GUID supplied to the fake dialog.</summary>
    private static Guid _clientGuid;

    /// <summary>The options supplied to the fake dialog.</summary>
    private static uint _options;

    /// <summary>The title supplied to the fake dialog.</summary>
    private static string? _title;

    /// <summary>The name supplied to the fake dialog.</summary>
    private static string? _name;

    /// <summary>The position supplied when adding a place.</summary>
    private static int _placePosition;

    /// <summary>Whether the fake dialog retains its default folder for identity comparison.</summary>
    private static bool _retainDefaultFolder;

    /// <summary>The retained default Shell item.</summary>
    private static nint _retainedDefaultFolder;

    /// <summary>The default Shell item pointer observed by the fake dialog.</summary>
    private static nint _defaultFolder;

    /// <summary>The initial Shell item pointer observed by the fake dialog.</summary>
    private static nint _initialFolder;

    /// <summary>An optional temporary directory to remove during the default-folder callback.</summary>
    private static string? _removeOnDefault;

    /// <summary>The directory-removal failure observed in the unmanaged callback.</summary>
    private static Exception? _removeFailure;

    /// <summary>The configured default extension.</summary>
    private static string? _defaultExtension;

    /// <summary>The unsigned filter index observed by the fake Shell dialog.</summary>
    private static uint _filterIndex;

    /// <summary>Optional reentrant work during SetFileTypes.</summary>
    private static Action? _onFileTypes;

    /// <summary>Checks that the native calls preserve WPF's ordering and values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigureAppliesClientTextAndOptionsInOrder()
    {
        var clientGuid = new Guid("32b955c5-d5a3-42c4-a833-a3b957ebc903");
        var model = new OpenFolderDialog
        {
            ClientGuid = clientGuid,
            Title = "Choose a folder",
            FolderName = "chosen",
            Multiselect = true,
            AddToRecent = false,
            DereferenceLinks = false,
            ShowHiddenItems = true,
            ValidateNames = false,
        };

        InvokeConfigure(model);
        await Assert.That(string.Join(",", Calls)).IsEqualTo("client,title,name,options");
        await Assert.That(_clientGuid).IsEqualTo(clientGuid);
        await Assert.That(_title).IsEqualTo("Choose a folder");
        await Assert.That(_name).IsEqualTo("chosen");
        await Assert.That(_options).IsEqualTo(0x32101b60U);
    }

    /// <summary>Empty title and name are still sent to the Shell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigurePassesEmptyTitleAndName()
    {
        InvokeConfigure(new());
        await Assert.That(string.Join(",", Calls)).IsEqualTo(TextAndOptionsCalls);
        await Assert.That(_title).IsEqualTo(string.Empty);
        await Assert.That(_name).IsEqualTo(string.Empty);
        await Assert.That(_options).IsEqualTo(0x20001860U);
    }

    /// <summary>The reusable Shell setup sends open-file options and live text in WPF order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedConfigurationMapsOpenFileOptions()
    {
        var dialog = new OpenFileDialog();
        InvokeItemConfigure(dialog);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(TextAndOptionsCalls);
        await Assert.That(_options).IsEqualTo(0x20001840U);

        dialog.Title = "Choose a file";
        dialog.FileName = "chosen.txt";
        dialog.CheckPathExists = false;
        dialog.CheckFileExists = false;
        dialog.RestoreDirectory = true;
        dialog.Multiselect = true;
        dialog.ForcePreviewPane = true;
        dialog.AddToRecent = false;
        dialog.DereferenceLinks = false;
        dialog.ShowHiddenItems = true;
        dialog.ValidateNames = false;
        InvokeItemConfigure(dialog);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(TextAndOptionsCalls);
        await Assert.That(_title).IsEqualTo("Choose a file");
        await Assert.That(_name).IsEqualTo("chosen.txt");
        await Assert.That(_options).IsEqualTo(0x72100348U);
    }

    /// <summary>Save options include the Shell write-test and directory-restoration flags.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedConfigurationMapsSaveFileOptions()
    {
        var dialog = new SaveFileDialog();
        InvokeItemConfigure(dialog);
        await Assert.That(_options).IsEqualTo(0x20000840U);
        dialog.CreateTestFile = false;
        dialog.RestoreDirectory = true;
        dialog.AddToRecent = false;
        InvokeItemConfigure(dialog);
        await Assert.That(_options).IsEqualTo(0x22010848U);
    }

    /// <summary>Each exposed option changes only its corresponding Shell flag.</summary>
    /// <param name="option">The option to change.</param>
    /// <param name="value">The value to assign.</param>
    /// <param name="flag">The expected changed bit.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(FileDialog.CheckPathExists), false, 0x800U)]
    [Arguments(nameof(FileDialog.CheckFileExists), false, 0x1000U)]
    [Arguments(nameof(FileDialog.RestoreDirectory), true, 0x8U)]
    [Arguments(nameof(OpenFileDialog.Multiselect), true, 0x200U)]
    [Arguments(nameof(OpenFileDialog.ForcePreviewPane), true, 0x40000000U)]
    [Arguments(nameof(FileDialog.AddToRecent), false, 0x02000000U)]
    [Arguments(nameof(FileDialog.DereferenceLinks), false, 0x00100000U)]
    [Arguments(nameof(FileDialog.ShowHiddenItems), true, 0x10000000U)]
    [Arguments(nameof(FileDialog.ValidateNames), false, 0x100U)]
    [Arguments(nameof(SaveFileDialog.CreateTestFile), false, 0x10000U)]
    public async Task SharedConfigurationMapsIndividualFileFlags(string option, bool value, uint flag)
    {
        FileDialog dialog = option == nameof(SaveFileDialog.CreateTestFile) ? new SaveFileDialog() : new OpenFileDialog();
        InvokeItemConfigure(dialog);
        var initial = _options;
        dialog.GetType().GetProperty(option)!.SetValue(dialog, value);
        InvokeItemConfigure(dialog);
        await Assert.That(initial ^ _options).IsEqualTo(flag);
    }

    /// <summary>File-specific setup supplies every filter pair after the default extension.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileConfigurationSuppliesFiltersAndExtension()
    {
        var dialog = new OpenFileDialog { DefaultExt = ".txt", Filter = "Text|*.txt;*.md||*.bin|All|*.*", FilterIndex = -1 };
        InvokeItemConfigure(dialog, fileSpecific: true);
        await Assert.That(string.Join(",", Calls)).IsEqualTo("title,name,options,extension,types,index");
        await Assert.That(_defaultExtension).IsEqualTo("txt");
        await Assert.That(string.Join("/", FilterPairs)).IsEqualTo("Text=*.txt;*.md/=*.bin/All=*.*");
        await Assert.That(_filterIndex).IsEqualTo(uint.MaxValue);
    }

    /// <summary>An absent filter does not call either Shell file-type setter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileConfigurationOmitsEmptyFilter()
    {
        InvokeItemConfigure(new SaveFileDialog(), fileSpecific: true);
        await Assert.That(string.Join(",", Calls)).IsEqualTo("title,name,options,extension");
        await Assert.That(_defaultExtension).IsEqualTo(string.Empty);
        await Assert.That(FilterPairs).IsEmpty();
    }

    /// <summary>Shell filter strings use NUL-terminated UTF-16 while the public property remains intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileConfigurationPassesNativeStringPrefixes()
    {
        const string Filter = "Text\0hidden|*.txt\0ignored";
        var dialog = new SaveFileDialog { DefaultExt = "txt\0ignored", Filter = Filter };
        InvokeItemConfigure(dialog, fileSpecific: true);
        await Assert.That(_defaultExtension).IsEqualTo("txt");
        await Assert.That(string.Join("/", FilterPairs)).IsEqualTo("Text=*.txt");
        await Assert.That(dialog.Filter).IsEqualTo(Filter);
    }

    /// <summary>WPF samples FilterIndex after SetFileTypes returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileConfigurationSamplesIndexAfterFileTypes()
    {
        const int ReentrantIndex = 7;
        var dialog = new SaveFileDialog { Filter = "Text|*.txt", FilterIndex = 1 };
        InvokeItemConfigure(dialog, fileSpecific: true, onFileTypes: () => dialog.FilterIndex = ReentrantIndex);
        await Assert.That(_filterIndex).IsEqualTo((uint)ReentrantIndex);
    }

    /// <summary>Failed Shell setters stop subsequent file-specific configuration.</summary>
    /// <param name="slot">The failing native method.</param>
    /// <param name="calls">The calls expected before the failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(DefaultExtensionSlot, "title,name,options,extension")]
    [Arguments(FileTypesSlot, "title,name,options,extension,types")]
    [Arguments(FileTypeIndexSlot, "title,name,options,extension,types,index")]
    public async Task FileConfigurationPropagatesSetterFailure(int slot, string calls)
    {
        TargetInvocationException? failure = null;
        try
        {
            InvokeItemConfigure(new OpenFileDialog { Filter = "Text|*.txt" }, slot, Failure, fileSpecific: true);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(Failure);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(calls);
    }

    /// <summary>The Shell reads root and place hints through NUL-terminated UTF-16 strings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShellHintsUsePrefixBeforeNull()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            var path = $"{Path.GetTempPath()}\0\uD800";
            InvokeConfigure(new OpenFolderDialog { RootDirectory = path, CustomPlaces = [new FileDialogCustomPlace(path)] });
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("root,title,name,options,place");
    }

    /// <summary>An empty native prefix can still produce a Shell root and custom place.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShellHintsWithEmptyPrefixCanResolve()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            const string path = "\0ignored";
            InvokeConfigure(new OpenFolderDialog { RootDirectory = path, CustomPlaces = [new FileDialogCustomPlace(path)] });
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("root,title,name,options,place");
    }

    /// <summary>A failing native configuration call aborts subsequent calls.</summary>
    /// <param name="slot">The method that fails.</param>
    /// <param name="expectedCalls">The expected sequence through the failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(24, "client")]
    [Arguments(17, "client,title")]
    [Arguments(15, "client,title,name")]
    [Arguments(9, "client,title,name,options")]
    public async Task ConfigurePropagatesFailureAndStops(int slot, string expectedCalls)
    {
        TargetInvocationException? failure = null;
        try
        {
            InvokeConfigure(new OpenFolderDialog { ClientGuid = Guid.NewGuid() }, slot, Failure);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(Failure);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(expectedCalls);
    }

    /// <summary>Resolved directory hints and custom places surround text and options in the WPF sequence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigureAppliesResolvedFoldersAndPlacesInOrder()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            var path = Path.GetTempPath();
            var model = new OpenFolderDialog
            {
                ClientGuid = Guid.NewGuid(),
                DefaultDirectory = path,
                InitialDirectory = path,
                RootDirectory = path,
                CustomPlaces = [new FileDialogCustomPlace(path)],
            };
            InvokeConfigure(model);
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("client,default,folder,root,title,name,options,place");
        await Assert.That(_placePosition).IsEqualTo(0);
    }

    /// <summary>Without a separate default, both setters receive the same live Shell item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InitialDirectoryIsReusedForDefaultAndInitialFolder()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            InvokeConfigure(new OpenFolderDialog { InitialDirectory = Path.GetTempPath() }, retainDefaultFolder: true);
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("default,folder,title,name,options");
        await Assert.That(_defaultFolder).IsNotEqualTo(nint.Zero);
        await Assert.That(_initialFolder).IsEqualTo(_defaultFolder);
    }

    /// <summary>The initial Shell item remains available when its path disappears after default-folder setup.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InitialFolderDoesNotReparseAfterDefaultSetter()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-setup-");
        var child = Directory.CreateDirectory(Path.Combine(root.FullName, "initial"));
        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            InvokeConfigure(new OpenFolderDialog { InitialDirectory = child.FullName }, retainDefaultFolder: true, removeOnDefault: child.FullName);
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }

            if (Directory.Exists(child.FullName))
            {
                child.Delete();
            }

            root.Delete();
        }

        await Assert.That(_removeFailure).IsNull();
        await Assert.That(string.Join(",", Calls)).IsEqualTo("default,folder,title,name,options");
        await Assert.That(_initialFolder).IsEqualTo(_defaultFolder);
    }

    /// <summary>A missing initial directory is ignored without calling either folder setter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingInitialDirectorySkipsBothFolderSetters()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            var missing = Path.Combine(Path.GetTempPath(), $"rpf-missing-{Guid.NewGuid():N}");
            InvokeConfigure(new OpenFolderDialog { InitialDirectory = missing });
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo(TextAndOptionsCalls);
    }

    /// <summary>A folder setter failure stops configuration at the failing call.</summary>
    /// <param name="failureSlot">The native setter that fails.</param>
    /// <param name="expectedCalls">The calls made before the failure.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(DefaultFolderSlot, DefaultCall)]
    [Arguments(FolderSlot, "default,folder")]
    public async Task FolderSetterFailureStopsConfiguration(int failureSlot, string expectedCalls)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        TargetInvocationException? failure = null;
        try
        {
            try
            {
                InvokeConfigure(new OpenFolderDialog { InitialDirectory = Path.GetTempPath() }, failureSlot, Failure, retainDefaultFolder: true);
            }
            catch (TargetInvocationException exception)
            {
                failure = exception;
            }
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(Failure);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(expectedCalls);
    }

    /// <summary>A supplied but missing default does not cause the initial folder to become the default.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingExplicitDefaultDoesNotReuseInitialAsDefault()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            var missing = Path.Combine(Path.GetTempPath(), $"rpf-missing-{Guid.NewGuid():N}");
            InvokeConfigure(new OpenFolderDialog { DefaultDirectory = missing, InitialDirectory = Path.GetTempPath() });
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("folder,title,name,options");
    }

    /// <summary>A resolved item is passed unchanged to the requested folder slots.</summary>
    /// <param name="setDefaultFirst">Whether the default folder is set first.</param>
    /// <param name="expected">The expected native calls.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, "folder")]
    [Arguments(true, "default,folder")]
    public async Task ResolvedFolderUsesTheSameItem(bool setDefaultFirst, string expected)
    {
        InvokeFolderItem(setDefaultFirst);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(expected);
        await Assert.That(_initialFolder).IsEqualTo((nint)FakeFolder);
        await Assert.That(_defaultFolder).IsEqualTo(setDefaultFirst ? (nint)FakeFolder : 0);
    }

    /// <summary>A failed default setter prevents the initial setter on every host.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ResolvedFolderStopsOnDefaultFailure()
    {
        TargetInvocationException? failure = null;
        try
        {
            InvokeFolderItem(setDefaultFirst: true, failureSlot: DefaultFolderSlot);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(Failure);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(DefaultCall);
    }

    /// <summary>WPF ignores argument failures for an unusable custom place but propagates other errors.</summary>
    /// <param name="result">The HRESULT returned by AddPlace.</param>
    /// <param name="throws">Whether the HRESULT should be propagated.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(InvalidArgument, false)]
    [Arguments(unchecked((int)0x80131502), false)]
    [Arguments(Failure, true)]
    public async Task ConfigureHandlesPlaceHResults(int result, bool throws)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        TargetInvocationException? failure = null;
        try
        {
            try
            {
                InvokeConfigure(new OpenFolderDialog { CustomPlaces = [new FileDialogCustomPlace(Path.GetTempPath())] }, PlaceSlot, result);
            }
            catch (TargetInvocationException exception)
            {
                failure = exception;
            }
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(failure is not null).IsEqualTo(throws);
        if (throws)
        {
            await Assert.That(failure?.InnerException?.HResult).IsEqualTo(result);
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("title,name,options,place");
    }

    /// <summary>Invokes the native configuration routine with a fake COM dialog.</summary>
    /// <param name="model">The dialog model.</param>
    /// <param name="failureSlot">The vtable slot that should fail.</param>
    /// <param name="failureResult">The HRESULT to return on failure.</param>
    /// <param name="retainDefaultFolder">Whether to retain the default Shell item until configuration completes.</param>
    /// <param name="removeOnDefault">An optional empty directory to remove inside the default-folder callback.</param>
    private static void InvokeConfigure(OpenFolderDialog model, int failureSlot = -1, int failureResult = 0, bool retainDefaultFolder = false, string? removeOnDefault = null)
        => InvokeItemConfigure(model, failureSlot, failureResult, retainDefaultFolder, removeOnDefault);

    /// <summary>Invokes shared native configuration for any item-dialog model.</summary>
    /// <param name="model">The dialog model.</param>
    /// <param name="failureSlot">The vtable slot that should fail.</param>
    /// <param name="failureResult">The HRESULT to return on failure.</param>
    /// <param name="retainDefaultFolder">Whether to retain the default Shell item.</param>
    /// <param name="removeOnDefault">An optional directory to remove during configuration.</param>
    /// <param name="fileSpecific">Whether to invoke file-specific Shell configuration.</param>
    /// <param name="onFileTypes">Optional reentrant work during SetFileTypes.</param>
    private static unsafe void InvokeItemConfigure(
        CommonItemDialog model,
        int failureSlot = -1,
        int failureResult = 0,
        bool retainDefaultFolder = false,
        string? removeOnDefault = null,
        bool fileSpecific = false,
        Action? onFileTypes = null)
    {
        Calls.Clear();
        _failureSlot = failureSlot;
        _failureResult = failureResult;
        _clientGuid = default;
        _options = 0;
        _title = null;
        _name = null;
        _placePosition = -1;
        _retainDefaultFolder = retainDefaultFolder;
        Volatile.Write(ref _retainedDefaultFolder, 0);
        _defaultFolder = 0;
        _initialFolder = 0;
        _removeOnDefault = removeOnDefault;
        _removeFailure = null;
        FilterPairs.Clear();
        _defaultExtension = null;
        _filterIndex = 0;
        _onFileTypes = onFileTypes;
        Span<nint> slots = stackalloc nint[29];
        FillDialogSlots(slots);
        fixed (nint* table = slots)
        {
            var instance = (nint)table;
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            try
            {
                var method = model is OpenFolderDialog ? "Configure" : "ConfigureItemDialog";
                if (fileSpecific)
                {
                    method = "ConfigureFileDialog";
                }

                _ = type.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [(nint)(&instance), model]);
            }
            finally
            {
                ReleaseRetainedFolder();
                _removeOnDefault = null;
                _onFileTypes = null;
            }
        }
    }

    /// <summary>Installs the fake native methods used by the configuration tests.</summary>
    /// <param name="slots">The dialog's virtual method table.</param>
    private static unsafe void FillDialogSlots(Span<nint> slots)
    {
        slots.Clear();
        slots[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&QueryInterface;
        slots[2] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Release;
        slots[FileTypesSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&SetFileTypes;
        slots[FileTypeIndexSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&SetFileTypeIndex;
        slots[9] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&SetOptions;
        slots[11] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetDefaultFolder;
        slots[12] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetFolder;
        slots[15] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&SetName;
        slots[17] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&SetTitle;
        slots[21] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int, int>)&AddPlace;
        slots[DefaultExtensionSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&SetDefaultExtension;
        slots[24] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, int>)&SetClientGuid;
        slots[28] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetRoot;
    }

    /// <summary>Balances the fake dialog's retained Shell item reference.</summary>
    private static unsafe void ReleaseRetainedFolder()
    {
        var retained = Interlocked.Exchange(ref _retainedDefaultFolder, 0);
        if (retained == 0)
        {
            return;
        }

        _ = ((delegate* unmanaged[Stdcall]<nint, uint>)(*(nint**)retained)[2])(retained);
    }

    /// <summary>Calls the resolved-item path using a fake dialog without accessing the operating-system Shell.</summary>
    /// <param name="setDefaultFirst">Whether to set the default before the initial folder.</param>
    /// <param name="failureSlot">The slot that should return a failure.</param>
    private static unsafe void InvokeFolderItem(bool setDefaultFirst, int failureSlot = -1)
    {
        Calls.Clear();
        _failureSlot = failureSlot;
        _failureResult = Failure;
        _retainDefaultFolder = false;
        _defaultFolder = 0;
        _initialFolder = 0;
        _removeOnDefault = null;
        _removeFailure = null;
        Span<nint> slots = stackalloc nint[FolderSlot + 1];
        slots.Clear();
        slots[DefaultFolderSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetDefaultFolder;
        slots[FolderSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetFolder;
        fixed (nint* table = slots)
        {
            var instance = (nint)table;
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            _ = type.GetMethod("SetFolderItem", BindingFlags.Static | BindingFlags.NonPublic)!
                .Invoke(null, [(nint)(&instance), (nint)FakeFolder, FolderSlot, setDefaultFirst]);
        }
    }

    /// <summary>Records a call and returns its configured HRESULT.</summary>
    /// <param name="call">The call name.</param>
    /// <param name="slot">The vtable slot.</param>
    /// <returns>The configured HRESULT.</returns>
    private static int Record(string call, int slot)
    {
        Calls.Add(call);
        return _failureSlot == slot ? _failureResult : 0;
    }

    /// <summary>Records a Shell default extension.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="value">The extension text.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetDefaultExtension(nint instance, char* value)
    {
        _defaultExtension = Marshal.PtrToStringUni((nint)value);
        return Record("extension", DefaultExtensionSlot);
    }

    /// <summary>Copies the native filter pairs while their pointers are valid.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="count">The filter-pair count.</param>
    /// <param name="values">The native pair array.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetFileTypes(nint instance, uint count, nint* values)
    {
        for (var index = 0U; index < count; index++)
        {
            var name = Marshal.PtrToStringUni(values[index * FilterPointerCount]);
            var pattern = Marshal.PtrToStringUni(values[(index * FilterPointerCount) + 1]);
            FilterPairs.Add($"{name}={pattern}");
        }

        _onFileTypes?.Invoke();
        return Record("types", FileTypesSlot);
    }

    /// <summary>Records the selected Shell file-type index.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="value">The one-based index.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetFileTypeIndex(nint instance, uint value)
    {
        _filterIndex = value;
        return Record("index", FileTypeIndexSlot);
    }

    /// <summary>Provides the fake dialog interface.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="id">The requested interface ID.</param>
    /// <param name="result">Receives the fake interface.</param>
    /// <returns>A success HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int QueryInterface(nint instance, Guid* id, nint* result)
    {
        *result = instance;
        return 0;
    }

    /// <summary>Releases the fake interface.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <returns>The reference count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Release(nint instance) => 1;

    /// <summary>Records the client GUID.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="value">The client GUID.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetClientGuid(nint instance, Guid* value)
    {
        _clientGuid = *value;
        return Record("client", ClientGuidSlot);
    }

    /// <summary>Records the default folder.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="folder">The Shell folder.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetDefaultFolder(nint instance, nint folder)
    {
        _defaultFolder = folder;
        if (_retainDefaultFolder)
        {
            _ = ((delegate* unmanaged[Stdcall]<nint, uint>)(*(nint**)folder)[1])(folder);
            Volatile.Write(ref _retainedDefaultFolder, folder);
        }

        if (_removeOnDefault is { } path)
        {
            try
            {
                Directory.Delete(path);
            }
            catch (Exception exception)
            {
                _removeFailure = exception;
                return Failure;
            }
        }

        return Record(DefaultCall, DefaultFolderSlot);
    }

    /// <summary>Records the initial folder.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="folder">The Shell folder.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetFolder(nint instance, nint folder)
    {
        _initialFolder = folder;
        return Record("folder", FolderSlot);
    }

    /// <summary>Records the navigation root.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="folder">The Shell folder.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetRoot(nint instance, nint folder) => Record("root", RootSlot);

    /// <summary>Records the dialog title.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="text">The title.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetTitle(nint instance, char* text)
    {
        _title = Marshal.PtrToStringUni((nint)text);
        return Record("title", TitleSlot);
    }

    /// <summary>Records the folder name.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="text">The folder name.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetName(nint instance, char* text)
    {
        _name = Marshal.PtrToStringUni((nint)text);
        return Record("name", NameSlot);
    }

    /// <summary>Records the dialog options.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="options">The options.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetOptions(nint instance, uint options)
    {
        _options = options;
        return Record("options", OptionsSlot);
    }

    /// <summary>Records the custom place and position.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="item">The Shell item.</param>
    /// <param name="position">The place position.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AddPlace(nint instance, nint item, int position)
    {
        _placePosition = position;
        return Record("place", PlaceSlot);
    }

    /// <summary>Native COM apartment initialization methods.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Initializes COM for the current thread.</summary>
        /// <param name="reserved">Reserved; must be zero.</param>
        /// <param name="apartment">The apartment model.</param>
        /// <returns>The initialization HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial int CoInitializeEx(nint reserved, uint apartment);

        /// <summary>Balances a successful COM initialization.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial void CoUninitialize();
    }
}
