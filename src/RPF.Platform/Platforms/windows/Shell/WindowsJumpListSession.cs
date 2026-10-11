// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/JumpList.cs (AddCategory).
using System.Windows.Shell;
using RPF.Presentation;

namespace RPF.Platform.Windows.Shell;

/// <summary>Builds one destination list: tasks and custom categories as shell objects, then commits it.</summary>
internal sealed unsafe class WindowsJumpListSession : IJumpListSession
{
    /// <summary>The <c>KDC_FREQUENT</c> known category.</summary>
    private const int FrequentCategory = 1;

    /// <summary>The <c>KDC_RECENT</c> known category.</summary>
    private const int RecentCategory = 2;

    /// <summary>The slot of <c>AppendCategory</c> in <c>ICustomDestinationList</c>.</summary>
    private const int AppendCategorySlot = 5;

    /// <summary>The slot of <c>AppendKnownCategory</c> in <c>ICustomDestinationList</c>.</summary>
    private const int AppendKnownCategorySlot = 6;

    /// <summary>The slot of <c>AddUserTasks</c> in <c>ICustomDestinationList</c>.</summary>
    private const int AddUserTasksSlot = 7;

    /// <summary>The slot of <c>CommitList</c> in <c>ICustomDestinationList</c>.</summary>
    private const int CommitListSlot = 8;

    /// <summary>The slot of <c>AbortList</c> in <c>ICustomDestinationList</c>.</summary>
    private const int AbortListSlot = 11;

    /// <summary>The slot of <c>AddObject</c> in <c>IObjectCollection</c>.</summary>
    private const int AddObjectSlot = 5;

    /// <summary>The HRESULT that the shell gives when the application is not the handler of a kind of file in the list.</summary>
    private const int NoMatchingHandler = unchecked((int)0x80040F03);

    /// <summary>The HRESULT <c>E_NOINTERFACE</c>.</summary>
    private const int NoInterface = unchecked((int)0x80004002);

    /// <summary>The destination list.</summary>
    private readonly ComObject _list;

    /// <summary>Whether the list was committed, so that it is not aborted.</summary>
    private bool _committed;

    /// <summary>Initializes a new instance of the <see cref="WindowsJumpListSession"/> class.</summary>
    /// <param name="list">The destination list that the session owns, after <c>BeginList</c>.</param>
    /// <param name="removed">The items the user removed.</param>
    internal WindowsJumpListSession(ComObject list, IReadOnlyList<JumpItem?> removed)
    {
        _list = list;
        RemovedItems = removed;
    }

    /// <inheritdoc/>
    public IReadOnlyList<JumpItem?> RemovedItems { get; }

    /// <inheritdoc/>
    public void AppendKnownCategories(bool frequent, bool recent)
    {
        AppendKnownCategory(frequent, FrequentCategory);
        AppendKnownCategory(recent, RecentCategory);
    }

    /// <inheritdoc/>
    public void AddCategory(string? category, IReadOnlyList<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons) =>
        AddCategory(category, [.. items], rejected, reasons, true);

    /// <inheritdoc/>
    public void Commit()
    {
        var hr = ((delegate* unmanaged[MemberFunction]<nint, int>)_list.Method(CommitListSlot))(_list.Handle);
        if (hr < ComObject.Ok)
        {
            throw new InvalidOperationException("The shell did not accept the jump list.");
        }

        _committed = true;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_committed)
        {
            _list.Release();
            return;
        }

        _ = ((delegate* unmanaged[MemberFunction]<nint, int>)_list.Method(AbortListSlot))(_list.Handle);
        _list.Release();
    }

    /// <summary>Rejects every item for one reason.</summary>
    /// <param name="items">The items.</param>
    /// <param name="rejected">Receives the rejected items.</param>
    /// <param name="reasons">Receives the reasons.</param>
    /// <param name="reason">The reason.</param>
    private static void Reject(List<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons, JumpItemRejectionReason reason)
    {
        foreach (var item in items)
        {
            rejected.Add(item);
            reasons.Add(reason);
        }
    }

    /// <summary>Offers one category to the shell.</summary>
    /// <param name="category">The title, or null or empty for the tasks category.</param>
    /// <param name="items">The items.</param>
    /// <param name="rejected">Receives the items the shell did not take.</param>
    /// <param name="reasons">Receives the reason for each.</param>
    /// <param name="isHeterogeneous">Whether the items can be paths and tasks, so that a failure for lack of a handler is retried with the tasks alone.</param>
    private void AddCategory(string? category, List<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons, bool isHeterogeneous)
    {
        var collection = ShellCom.Create(ShellCom.ObjectCollectionClass, ShellCom.ObjectCollectionInterface);
        if (collection.IsNull)
        {
            Reject(items, rejected, reasons, JumpItemRejectionReason.InvalidItem);
            return;
        }

        var objects = new List<ComObject>(items.Count);
        var accepted = new List<JumpItem>(items.Count);
        try
        {
            foreach (var item in items)
            {
                var shellObject = item is JumpPath path ? ShellItems.FromPath(path) : ShellItems.FromTask((JumpTask)item);
                objects.Add(shellObject);
                if (shellObject.IsNull)
                {
                    rejected.Add(item);
                    reasons.Add(JumpItemRejectionReason.InvalidItem);
                    continue;
                }

                _ = ((delegate* unmanaged[MemberFunction]<nint, nint, int>)collection.Method(AddObjectSlot))(collection.Handle, shellObject.Handle);
                accepted.Add(item);
            }

            if (accepted.Count == 0)
            {
                return;
            }

            var hr = Append(category, collection);
            if (hr >= ComObject.Ok)
            {
                return;
            }

            HandleFailure(hr, category, accepted, rejected, reasons, isHeterogeneous);
        }
        finally
        {
            foreach (var shellObject in objects)
            {
                shellObject.Release();
            }

            collection.Release();
        }
    }

    /// <summary>Adds one of the known categories of the shell, when it is wanted.</summary>
    /// <param name="wanted">Whether the category is added.</param>
    /// <param name="category">The <c>KDC_*</c> value of the category.</param>
    private void AppendKnownCategory(bool wanted, int category)
    {
        if (!wanted)
        {
            return;
        }

        _ = ((delegate* unmanaged[MemberFunction]<nint, int, int>)_list.Method(AppendKnownCategorySlot))(_list.Handle, category);
    }

    /// <summary>Gives the shell the collection of a category.</summary>
    /// <param name="category">The title, or null or empty for the tasks category.</param>
    /// <param name="collection">The collection.</param>
    /// <returns>An HRESULT.</returns>
    private int Append(string? category, ComObject collection)
    {
        if (collection.QueryInterface(ShellCom.ObjectArrayInterface, out var array) < ComObject.Ok)
        {
            return NoInterface;
        }

        try
        {
            if (string.IsNullOrEmpty(category))
            {
                return ((delegate* unmanaged[MemberFunction]<nint, nint, int>)_list.Method(AddUserTasksSlot))(_list.Handle, array.Handle);
            }

            fixed (char* title = category)
            {
                return ((delegate* unmanaged[MemberFunction]<nint, char*, nint, int>)_list.Method(AppendCategorySlot))(_list.Handle, title, array.Handle);
            }
        }
        finally
        {
            array.Release();
        }
    }

    /// <summary>Handles a category the shell refused: when no handler is registered the paths are dropped and the tasks are offered again, otherwise everything is rejected.</summary>
    /// <param name="hr">The result of the shell.</param>
    /// <param name="category">The title.</param>
    /// <param name="items">The items that were offered.</param>
    /// <param name="rejected">Receives the rejected items.</param>
    /// <param name="reasons">Receives the reasons.</param>
    /// <param name="isHeterogeneous">Whether the items are of both kinds.</param>
    private void HandleFailure(int hr, string? category, List<JumpItem> items, IList<JumpItem> rejected, IList<JumpItemRejectionReason> reasons, bool isHeterogeneous)
    {
        if (!isHeterogeneous || hr != NoMatchingHandler)
        {
            Reject(items, rejected, reasons, JumpItemRejectionReason.InvalidItem);
            return;
        }

        var tasks = new List<JumpItem>(items.Count);
        foreach (var item in items)
        {
            if (item is JumpPath)
            {
                rejected.Add(item);
                reasons.Add(JumpItemRejectionReason.NoRegisteredHandler);
            }
            else
            {
                tasks.Add(item);
            }
        }

        if (tasks.Count == 0)
        {
            return;
        }

        AddCategory(category, tasks, rejected, reasons, false);
    }
}
