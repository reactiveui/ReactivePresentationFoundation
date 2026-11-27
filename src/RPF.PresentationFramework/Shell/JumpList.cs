// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/JumpList.cs.
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using RPF.Presentation;

namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Describes the jump list of an application, which holds its tasks and recent items.</summary>
/// <remarks>The list is applied through <see cref="PresentationRuntime.JumpListBackend"/>. Without one every item is rejected, as WPF does without jump lists.</remarks>
[ContentProperty("JumpItems")]
public sealed partial class JumpList : ISupportInitialize
{
    /// <summary>Stores the jump list that each application uses.</summary>
    private static readonly ConditionalWeakTable<Application, JumpList> ApplicationLists = new();

    /// <summary>Stores the application the list is the jump list of.</summary>
    private Application _application;

    /// <summary>Stores whether the list is between BeginInit and EndInit (true), was initialized or built with a constructor (false), or was not touched yet (null).</summary>
    private bool? _initializing;

    /// <summary>Initializes a new instance of the <see cref="JumpList"/> class with no items.</summary>
    public JumpList()
        : this(null, false, false)
    {
        // The parameterless constructor keeps the ability to use ISupportInitialize.
        _initializing = null;
    }

    /// <summary>Initializes a new instance of the <see cref="JumpList"/> class.</summary>
    /// <param name="items">The jump items to start with.</param>
    /// <param name="showFrequent">Whether the frequent category is shown.</param>
    /// <param name="showRecent">Whether the recent category is shown.</param>
    public JumpList(IEnumerable<JumpItem> items, bool showFrequent, bool showRecent)
    {
        JumpItems = items is null ? [] : [.. items];
        ShowFrequentCategory = showFrequent;
        ShowRecentCategory = showRecent;

        // Using this constructor precludes using ISupportInitialize.
        _initializing = false;
    }

    /// <summary>Occurs when the taskbar rejects some of the jump items.</summary>
    public event EventHandler<JumpItemsRejectedEventArgs> JumpItemsRejected;

    /// <summary>Occurs when the user removes jump items from the list.</summary>
    public event EventHandler<JumpItemsRemovedEventArgs> JumpItemsRemovedByUser;

    /// <summary>Gets the jump items in the list. After the list is applied it holds the items that the platform accepted.</summary>
    public List<JumpItem> JumpItems { get; private set; }

    /// <summary>Gets or sets whether the frequent category is shown.</summary>
    public bool ShowFrequentCategory { get; set; }

    /// <summary>Gets or sets whether the recent category is shown.</summary>
    public bool ShowRecentCategory { get; set; }

    /// <summary>Gets whether nothing was done to the list yet.</summary>
    private bool IsUnmodified => _initializing is null && JumpItems.Count == 0 && !ShowRecentCategory && !ShowFrequentCategory;

    /// <summary>Adds a file path to the recent category.</summary>
    /// <param name="itemPath">The path of the file to add.</param>
    /// <exception cref="ArgumentNullException"><paramref name="itemPath"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="itemPath"/> is empty or names no file.</exception>
    public static void AddToRecentCategory(string itemPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(itemPath);
        if (!File.Exists(itemPath))
        {
            throw new ArgumentException($"No file exists at '{itemPath}'.", nameof(itemPath));
        }

        PresentationRuntime.JumpListBackend?.AddToRecent(Path.GetFullPath(itemPath));
    }

    /// <summary>Adds a path item to the recent category.</summary>
    /// <param name="jumpPath">The path item to add.</param>
    public static void AddToRecentCategory(JumpPath jumpPath)
    {
        ArgumentNullException.ThrowIfNull(jumpPath);
        AddToRecentCategory(jumpPath.Path);
    }

    /// <summary>Adds a task to the recent category. A task without a title is ignored.</summary>
    /// <param name="jumpTask">The task to add.</param>
    public static void AddToRecentCategory(JumpTask jumpTask)
    {
        ArgumentNullException.ThrowIfNull(jumpTask);
        if (!JumpItemRules.IsValidTask(jumpTask, false))
        {
            return;
        }

        PresentationRuntime.JumpListBackend?.AddToRecent(jumpTask);
    }

    /// <summary>Gets the jump list that an application uses.</summary>
    /// <param name="application">The application.</param>
    /// <returns>The application's jump list, or null when none was set.</returns>
    public static JumpList GetJumpList(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        return ApplicationLists.TryGetValue(application, out var list) ? list : null;
    }

    /// <summary>Sets the jump list that an application uses and applies it unless it is still being initialized.</summary>
    /// <param name="application">The application.</param>
    /// <param name="value">The jump list to use.</param>
    public static void SetJumpList(Application application, JumpList value)
    {
        ArgumentNullException.ThrowIfNull(application);
        lock (ApplicationLists)
        {
            // A list that belonged to the application before no longer does.
            if (ApplicationLists.TryGetValue(application, out var oldValue) && oldValue is not null)
            {
                oldValue._application = null;
            }

            ApplicationLists.AddOrUpdate(application, value);
            value?._application = application;
        }

        // Changes only get applied if the list is not in an ISupportInitialize block.
        value?.ApplyFromApplication();
    }

    /// <summary>Starts initializing the list. The list is applied by <see cref="EndInit"/> once it is the list of the current application.</summary>
    /// <exception cref="InvalidOperationException">The list was modified or BeginInit was called already.</exception>
    public void BeginInit()
    {
        if (!IsUnmodified)
        {
            throw new InvalidOperationException("Cannot nest calls to BeginInit nor call it after modifying the JumpList.");
        }

        _initializing = true;
    }

    /// <summary>Ends initializing the list and applies it when it is the list of the current application.</summary>
    /// <exception cref="NotSupportedException">BeginInit was not called.</exception>
    public void EndInit()
    {
        if (_initializing != true)
        {
            throw new NotSupportedException("Cannot call EndInit without previously calling BeginInit.");
        }

        _initializing = false;

        // EndInit only applies the list when the current application has it as its attached property.
        ApplyFromApplication();
    }

    /// <summary>Applies the list to the taskbar. Items the platform does not accept are removed from <see cref="JumpItems"/> and reported through <see cref="JumpItemsRejected"/>.</summary>
    /// <exception cref="InvalidOperationException">BeginInit was called and EndInit was not.</exception>
    public void Apply()
    {
        if (_initializing == true)
        {
            throw new InvalidOperationException("The JumpList cannot be applied after calling BeginInit until there has been a matching call to EndInit.");
        }

        // After this, using ISupportInitialize is invalid.
        _initializing = false;
        ApplyList();
    }

    /// <summary>Applies the list when it is the list of the current application and its initialization is over.</summary>
    private void ApplyFromApplication()
    {
        // A caller that modified the list without ISupportInitialize still wants the changes applied.
        if (_initializing != true && !IsUnmodified)
        {
            _initializing = false;
        }

        if (_application != Application.CurrentOrNull || _initializing != false)
        {
            return;
        }

        ApplyList();
    }
}

#nullable restore annotations
