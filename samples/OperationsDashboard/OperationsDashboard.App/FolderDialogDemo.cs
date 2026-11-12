using Microsoft.Win32;

namespace OperationsDashboard.App;

/// <summary>Builds the shared folder chooser demonstration.</summary>
internal static class FolderDialogDemo
{
    /// <summary>Applies the laboratory options to a fresh dialog.</summary>
    internal static OpenFolderDialog Create(FolderDialogOptions options)
    {
        var dialog = new OpenFolderDialog
        {
            Title = options.Title,
            InitialDirectory = options.InitialDirectory,
            DefaultDirectory = options.DefaultDirectory,
            RootDirectory = options.RootDirectory,
            FolderName = options.FolderName,
            ClientGuid = options.ClientGuid,
            Multiselect = options.Multiselect,
            AddToRecent = options.AddToRecent,
            DereferenceLinks = options.DereferenceLinks,
            ShowHiddenItems = options.ShowHiddenItems,
            ValidateNames = options.ValidateNames,
        };
        if (!string.IsNullOrWhiteSpace(options.CustomPlace))
        {
            dialog.CustomPlaces.Add(new FileDialogCustomPlace(options.CustomPlace));
        }

        if (options.RejectSelection)
        {
            dialog.FolderOk += (_, e) => e.Cancel = true;
        }

        return dialog;
    }

    /// <summary>Formats the result without treating cancellation as an accepted selection.</summary>
    internal static string Describe(bool? result, OpenFolderDialog dialog) => result == true
        ? "Selected folders:" + Environment.NewLine + string.Join(Environment.NewLine, dialog.FolderNames)
        : "Selection cancelled.";
}

/// <summary>Options exposed by the folder chooser laboratory.</summary>
internal sealed record FolderDialogOptions(
    string Title,
    string InitialDirectory,
    string DefaultDirectory,
    string RootDirectory,
    string FolderName,
    string CustomPlace,
    Guid? ClientGuid,
    bool Multiselect,
    bool AddToRecent,
    bool DereferenceLinks,
    bool ShowHiddenItems,
    bool ValidateNames,
    bool RejectSelection);
