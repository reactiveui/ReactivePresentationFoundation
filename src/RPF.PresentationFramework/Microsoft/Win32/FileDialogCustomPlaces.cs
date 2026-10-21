// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Provides WPF known-folder shortcut descriptors without resolving platform paths.</summary>
public static class FileDialogCustomPlaces
{
    /// <summary>Gets a shortcut for the RoamingApplicationData known folder.</summary>
    public static FileDialogCustomPlace RoamingApplicationData => new(new Guid("3EB685DB-65F9-4CF6-A03A-E3EF65729F3D"));

    /// <summary>Gets a shortcut for the LocalApplicationData known folder.</summary>
    public static FileDialogCustomPlace LocalApplicationData => new(new Guid("F1B32785-6FBA-4FCF-9D55-7B8E7F157091"));

    /// <summary>Gets a shortcut for the Cookies known folder.</summary>
    public static FileDialogCustomPlace Cookies => new(new Guid("2B0F765D-C0E9-4171-908E-08A611B84FF6"));

    /// <summary>Gets a shortcut for the Contacts known folder.</summary>
    public static FileDialogCustomPlace Contacts => new(new Guid("56784854-C6CB-462B-8169-88E350ACB882"));

    /// <summary>Gets a shortcut for the Favorites known folder.</summary>
    public static FileDialogCustomPlace Favorites => new(new Guid("1777F761-68AD-4D8A-87BD-30B759FA33DD"));

    /// <summary>Gets a shortcut for the Programs known folder.</summary>
    public static FileDialogCustomPlace Programs => new(new Guid("A77F5D77-2E2B-44C3-A6A2-ABA601054A51"));

    /// <summary>Gets a shortcut for the Music known folder.</summary>
    public static FileDialogCustomPlace Music => new(new Guid("4BD8D571-6D19-48D3-BE97-422220080E43"));

    /// <summary>Gets a shortcut for the Pictures known folder.</summary>
    public static FileDialogCustomPlace Pictures => new(new Guid("33E28130-4E1E-4676-835A-98395C3BC3BB"));

    /// <summary>Gets a shortcut for the SendTo known folder.</summary>
    public static FileDialogCustomPlace SendTo => new(new Guid("8983036C-27C0-404B-8F08-102D10DCFD74"));

    /// <summary>Gets a shortcut for the StartMenu known folder.</summary>
    public static FileDialogCustomPlace StartMenu => new(new Guid("625B53C3-AB48-4EC1-BA1F-A1EF4146FC19"));

    /// <summary>Gets a shortcut for the Startup known folder.</summary>
    public static FileDialogCustomPlace Startup => new(new Guid("B97D20BB-F46A-4C97-BA10-5E3608430854"));

    /// <summary>Gets a shortcut for the System known folder.</summary>
    public static FileDialogCustomPlace System => new(new Guid("1AC14E77-02E7-4E5D-B744-2EB1AE5198B7"));

    /// <summary>Gets a shortcut for the Templates known folder.</summary>
    public static FileDialogCustomPlace Templates => new(new Guid("A63293E8-664E-48DB-A079-DF759E0509F7"));

    /// <summary>Gets a shortcut for the Desktop known folder.</summary>
    public static FileDialogCustomPlace Desktop => new(new Guid("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"));

    /// <summary>Gets a shortcut for the Documents known folder.</summary>
    public static FileDialogCustomPlace Documents => new(new Guid("FDD39AD0-238F-46AF-ADB4-6C85480369C7"));

    /// <summary>Gets a shortcut for the ProgramFiles known folder.</summary>
    public static FileDialogCustomPlace ProgramFiles => new(new Guid("905E63B6-C1BF-494E-B29C-65B732D3D21A"));

    /// <summary>Gets a shortcut for the ProgramFilesCommon known folder.</summary>
    public static FileDialogCustomPlace ProgramFilesCommon => new(new Guid("F7F1ED05-9F6D-47A2-AAAE-29D317C6F066"));
}
