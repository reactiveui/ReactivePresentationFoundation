// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/MsSpellCheckLib/SpellCheckerFactory/SpellCheckerFactory.cs.
using System.Runtime.CompilerServices;
using RPF.Platform.Windows.Shell;

namespace RPF.Platform.Windows.Spelling;

/// <summary>The <c>SpellCheckerFactory</c> object of Windows, called through the function pointers of its tables so that no runtime COM marshalling is needed.</summary>
internal sealed unsafe class WindowsComSpellCheckerFactory : IWindowsSpellCheckerFactory
{
    /// <summary>The slot of <c>IsSupported</c> in <c>ISpellCheckerFactory</c>.</summary>
    private const int IsSupportedSlot = 4;

    /// <summary>The slot of <c>CreateSpellChecker</c> in <c>ISpellCheckerFactory</c>.</summary>
    private const int CreateSpellCheckerSlot = 5;

    /// <summary>The slot of <c>RegisterUserDictionary</c> in <c>IUserDictionariesRegistrar</c>.</summary>
    private const int RegisterSlot = 3;

    /// <summary>The slot of <c>UnregisterUserDictionary</c> in <c>IUserDictionariesRegistrar</c>.</summary>
    private const int UnregisterSlot = 4;

    /// <summary>The <c>CLSID_SpellCheckerFactory</c> class.</summary>
    private static readonly Guid FactoryClass = new("7AB36653-1796-484B-BDFA-E74F1DB7C1DC");

    /// <summary>The <c>IID_ISpellCheckerFactory</c> interface.</summary>
    private static readonly Guid FactoryInterface = new("8E018A9D-2415-4677-BF08-794EA61F94BB");

    /// <summary>The <c>IID_IUserDictionariesRegistrar</c> interface.</summary>
    private static readonly Guid RegistrarInterface = new("AA176B85-0E12-4844-8E1A-EEF1DA77F586");

    /// <summary>The factory.</summary>
    private ComObject _factory;

    /// <summary>The registrar of user dictionaries, which is another interface of the factory object.</summary>
    private ComObject _registrar;

    /// <summary>Initializes a new instance of the <see cref="WindowsComSpellCheckerFactory"/> class.</summary>
    /// <param name="factory">The <c>ISpellCheckerFactory</c>; the instance releases it.</param>
    /// <param name="registrar">The <c>IUserDictionariesRegistrar</c>, or a null object; the instance releases it.</param>
    private WindowsComSpellCheckerFactory(ComObject factory, ComObject registrar)
    {
        _factory = factory;
        _registrar = registrar;
    }

    /// <inheritdoc/>
    public int IsSupported(string languageTag, out bool supported)
    {
        supported = false;
        if (_factory.IsNull)
        {
            return ComObject.Ok;
        }

        Unsafe.SkipInit(out int answer);
        int hr;
        fixed (char* tag = languageTag)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, char*, int*, int>)_factory.Method(IsSupportedSlot))(_factory.Handle, tag, &answer);
        }

        supported = hr >= ComObject.Ok && answer != 0;
        return hr;
    }

    /// <inheritdoc/>
    public int CreateSpellChecker(string languageTag, out IWindowsSpellChecker? checker)
    {
        checker = null;
        if (_factory.IsNull)
        {
            return ComObject.Ok;
        }

        Unsafe.SkipInit(out nint created);
        int hr;
        fixed (char* tag = languageTag)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, char*, nint*, int>)_factory.Method(CreateSpellCheckerSlot))(_factory.Handle, tag, &created);
        }

        if (hr >= ComObject.Ok && created != 0)
        {
            checker = new WindowsComSpellChecker(new(created));
        }

        return hr;
    }

    /// <inheritdoc/>
    public int RegisterUserDictionary(string dictionaryPath, string languageTag) => CallRegistrar(RegisterSlot, dictionaryPath, languageTag);

    /// <inheritdoc/>
    public int UnregisterUserDictionary(string dictionaryPath, string languageTag) => CallRegistrar(UnregisterSlot, dictionaryPath, languageTag);

    /// <inheritdoc/>
    public bool Reinitialize()
    {
        Release();
        _factory = ShellCom.Create(FactoryClass, FactoryInterface);
        if (_factory.IsNull)
        {
            return false;
        }

        _ = _factory.QueryInterface(RegistrarInterface, out _registrar);
        return true;
    }

    /// <inheritdoc/>
    public void Dispose() => Release();

    /// <summary>Creates the factory of the service.</summary>
    /// <returns>The factory, or null when the system has no spell checking service (before Windows 8, or the service is not installed).</returns>
    internal static WindowsComSpellCheckerFactory? TryCreate()
    {
        var factory = ShellCom.Create(FactoryClass, FactoryInterface);
        if (factory.IsNull)
        {
            return null;
        }

        _ = factory.QueryInterface(RegistrarInterface, out var registrar);
        return new(factory, registrar);
    }

    /// <summary>Calls a method of <c>IUserDictionariesRegistrar</c> that takes a path and a language.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="dictionaryPath">The path of the file.</param>
    /// <param name="languageTag">The IETF language tag.</param>
    /// <returns>The <c>HRESULT</c> of the call; <see cref="WindowsSpellingRetry.NoInterface"/> when the service has no registrar.</returns>
    private int CallRegistrar(int slot, string dictionaryPath, string languageTag)
    {
        if (_registrar.IsNull)
        {
            return WindowsSpellingRetry.NoInterface;
        }

        fixed (char* path = dictionaryPath)
        {
            fixed (char* tag = languageTag)
            {
                return ((delegate* unmanaged[MemberFunction]<nint, char*, char*, int>)_registrar.Method(slot))(_registrar.Handle, path, tag);
            }
        }
    }

    /// <summary>Releases the service object and its registrar.</summary>
    private void Release()
    {
        _registrar.Release();
        _registrar = default;
        _factory.Release();
        _factory = default;
    }
}
