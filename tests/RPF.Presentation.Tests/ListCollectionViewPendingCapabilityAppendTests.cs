// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native source append during a retired transaction completion's CanAddNew callback.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingCapabilityAppendTests
{
    /// <summary>Retains native WPF complete traces, verified on both desktop frameworks.</summary>
    private static readonly (string Operation, string Shape, NewItemPlaceholderPosition Placeholder, string Expected)[] NativeCases =
    [
        ("cancel", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
clear-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>3:[PH,a,b,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[PH,a,b,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
clear-end:[PH,a,b,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>3:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
callback-end:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
after:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
clear-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>3:[PH,a,b,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,a,b,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[PH,a,b,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>3:[PH,a,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,a,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[PH,a,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[PH,a,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[PH,a,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Remove:1>-1:[PH,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:CanAddNew:[PH,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[PH,b,extra,follow,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
clear-end:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
callback-end:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
collection:Remove:4>-1:[a,b,extra,follow,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow,PH];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
changing:[a,b,extra,follow,PH];cur=pending@-1;new=;adding=False;source=[a,b,extra,follow]
changed:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
property:CurrentItem:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
after:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[a,b,extra,follow,pending,PH];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
collection:Remove:2>-1:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CanAddNew:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[a,b,follow,pending,PH];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
clear-end:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
callback-end:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
collection:Remove:4>-1:[a,b,extra,follow];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow];cur=pending@4;new=;adding=False;source=[a,b,extra,follow]
changing:[a,b,extra,follow];cur=pending@-1;new=;adding=False;source=[a,b,extra,follow]
changed:[a,b,extra,follow];cur=follow@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,extra,follow];cur=follow@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentItem:[a,b,extra,follow];cur=follow@3;new=;adding=False;source=[a,b,extra,follow]
after:[a,b,extra,follow];cur=follow@3;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[a,b,extra,follow,pending];cur=pending@4;new=;adding=False;source=[a,b,r,extra,follow]
collection:Remove:2>-1:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CanAddNew:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[a,b,follow,pending];cur=pending@3;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
clear-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>3:[PH,a,b,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[PH,a,b,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
clear-end:[PH,a,b,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>3:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
callback-end:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
after:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
clear-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>4:[PH,a,b,r,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,a,b,r,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[PH,a,b,r,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>4:[PH,a,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,a,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[PH,a,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[PH,a,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[PH,a,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Remove:1>-1:[PH,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
property:CanAddNew:[PH,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[PH,b,r,extra,follow];cur=a@1;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
clear-end:[a,b,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,extra,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
callback-end:[a,b,extra,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[a,b,extra,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[a,b,extra,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
after:[a,b,extra,follow,PH];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,r,extra,follow,b,PH];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,r,extra,follow,b,PH];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,r,extra,follow,b,PH];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[a,r,extra,follow,b,PH];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[a,r,extra,follow,b,PH];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[a,r,extra,follow,b,PH];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
collection:Remove:2>-1:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CanAddNew:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[a,r,follow,b,PH];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=b@1;new=;adding=False;source=[a,b,extra]
clear-start:[a,b];cur=b@1;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[a,b];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
clear-end:[a,b,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,extra,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
callback-end:[a,b,extra,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[a,b,extra,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[a,b,extra,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
after:[a,b,extra,follow];cur=b@1;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,r,extra,follow,b];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,r,extra,follow,b];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,r,extra,follow,b];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[a,r,extra,follow,b];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[a,r,extra,follow,b];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[a,r,extra,follow,b];cur=b@4;new=;adding=False;source=[a,b,r,extra,follow]
collection:Remove:2>-1:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CanAddNew:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[a,r,follow,b];cur=b@3;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,extra]
clear-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>3:[PH,a,b,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[PH,a,b,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
clear-end:[PH,a,b,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>3:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
callback-end:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
collection:Remove:1>-1:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
property:Count:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,extra,follow]
changing:[PH,a,b,extra,follow];cur=pending@-1;new=;adding=False;source=[a,b,extra,follow]
changed:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
property:CurrentItem:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
after:[PH,a,b,extra,follow];cur=a@1;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
clear-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>3:[PH,a,b,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,a,b,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[PH,a,b,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>3:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[PH,a,b,extra,follow];cur=pending@1;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentItem:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
clear-end:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
callback-end:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,extra,follow]
collection:Remove:2>-1:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
after:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentItem:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[a,b,follow,PH];cur={NewItemPlaceholder}@3;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[a,b,extra,follow,PH];cur={NewItemPlaceholder}@4;new=;adding=False;source=[a,b,r,extra,follow]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,extra]
clear-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,extra]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
property:IsCurrentAfterLast:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentItem:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
clear-end:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
collection:Add:-1>2:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,extra,follow]
callback-end:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,extra,follow]
property:IsAddingNew:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,extra,follow]
property:CanRemove:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,extra,follow]
collection:Remove:2>-1:[a,b,extra,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
property:Count:[a,b,extra,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
property:IsCurrentAfterLast:[a,b,extra,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
property:CurrentPosition:[a,b,extra,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
after:[a,b,extra,follow];cur=@3;new=;adding=False;source=[a,b,extra,follow]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
clear-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,extra]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,r,extra,follow]
property:IsCurrentAfterLast:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentItem:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,r,extra,follow]
clear-end:[a,b,follow];cur=@3;new=;adding=False;source=[a,b,r,extra,follow]
collection:Add:-1>2:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,r,extra,follow]
property:Count:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CurrentPosition:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,r,extra,follow]
callback-end:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,r,extra,follow]
property:IsAddingNew:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,r,extra,follow]
property:CanRemove:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,r,extra,follow]
exception:InvalidOperationException
after:[a,b,extra,follow];cur=@4;new=;adding=False;source=[a,b,r,extra,follow]
"""),
    ];

    /// <summary>Gets completion, shaping and placeholder cases with a nested source append.</summary>
    /// <returns>The complete native source-callback matrix.</returns>
    public static IEnumerable<(string Operation, string Shape, NewItemPlaceholderPosition Placeholder, string Expected)> Cases() => NativeCases;

    /// <summary>Checks append timing, nested continuation, exceptions and native currency.</summary>
    /// <param name="operation">The transaction completion operation.</param>
    /// <param name="shape">The sorting and grouping configuration.</param>
    /// <param name="placeholder">The placeholder location.</param>
    /// <param name="expected">The complete native observations.</param>
    /// <returns>The asynchronous complete-trace assertion.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task CapabilityAppendMatchesNative(string operation, string shape, NewItemPlaceholderPosition placeholder, string expected)
    {
        var scenario = new Scenario(shape, placeholder);
        await Assert.That(scenario.Run(operation)).IsEqualTo(expected);
    }

    /// <summary>Owns one independently shaped source and observes a reentrant completion.</summary>
    private sealed class Scenario
    {
        /// <summary>The original pending occurrence's positioned source slot.</summary>
        private const int PendingSourceIndex = 2;

        /// <summary>The source whose pending occurrence is replaced before completion.</summary>
        private readonly ObservableCollection<Row> _source = [new("a", "A"), new("b", "B")];

        /// <summary>The observed shaped view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The complete ordered native callback snapshots.</summary>
        private readonly List<string> _trace = [];

        /// <summary>Whether CanAddNew has already appended a follow-up item.</summary>
        private bool _appended;

        /// <summary>Whether the end-transaction callback has already initiated its mutation.</summary>
        private bool _callbackFired;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="shape">The sort and group configuration.</param>
        /// <param name="placeholder">The placeholder location.</param>
        public Scenario(string shape, NewItemPlaceholderPosition placeholder)
        {
            _view = new(_source);
            if (shape != "group")
            {
                _view.SortDescriptions.Add(new(nameof(Row.Name), ListSortDirection.Ascending));
            }

            if (shape != "sort")
            {
                _view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
            }

            _view.NewItemPlaceholderPosition = placeholder;
            _ = _view.AddNewItem(new Row("pending", "P"));
            ReplacePendingSource();
            Record("before");
            ((INotifyPropertyChanged)_view).PropertyChanged += OnPropertyChanged;
            ((INotifyCollectionChanged)_view).CollectionChanged += (_, args) => Record($"collection:{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}");
            _view.CurrentChanging += (_, _) => Record("changing");
            _view.CurrentChanged += (_, _) => Record("changed");
        }

        /// <summary>Completes the original transaction and returns all callback observations.</summary>
        /// <param name="operation">The commit or cancellation operation.</param>
        /// <returns>The complete callback snapshots, including native exceptions.</returns>
        public string Run(string operation)
        {
            try
            {
                if (operation == "commit")
                {
                    _view.CommitNew();
                }
                else
                {
                    _view.CancelNew();
                }
            }
            catch (Exception exception)
            {
                _trace.Add($"exception:{exception.GetType().Name}");
            }

            Record("after");
            return string.Join('\n', _trace);
        }

        /// <summary>Replaces the positioned pending occurrence while retaining native index failures.</summary>
        private void ReplacePendingSource()
        {
            try
            {
                _source[PendingSourceIndex] = new("r", "R");
            }
            catch (ArgumentOutOfRangeException)
            {
                // Native sorted paths preserve the active transaction after this failed replacement.
            }
        }

        /// <summary>Observes transaction properties and starts a fresh transaction or ordinary source addition.</summary>
        /// <param name="sender">The observed view.</param>
        /// <param name="args">The property notification.</param>
        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            Record($"property:{args.PropertyName}");
            AppendSourceDuringAddNotification(args);
            if (_callbackFired || args.PropertyName != nameof(ListCollectionView.CurrentAddItem) || _view.IsAddingNew)
            {
                return;
            }

            _callbackFired = true;
            Record("callback-start");
            try
            {
                _source.Add(new("extra", "E"));
            }
            catch (Exception exception)
            {
                _trace.Add($"callback-exception:{exception.GetType().Name}");
            }

            Record("callback-end");
        }

        /// <summary>Appends a follow-up item from the nested addition's capability notification.</summary>
        /// <param name="args">The property notification raised by the view.</param>
        private void AppendSourceDuringAddNotification(PropertyChangedEventArgs args)
        {
            if (!_callbackFired || _appended || args.PropertyName != nameof(ListCollectionView.CanAddNew))
            {
                return;
            }

            _appended = true;
            Record("clear-start");
            _source.Add(new("follow", "G"));
            Record("clear-end");
        }

        /// <summary>Records the current callback alongside independently readable public state.</summary>
        /// <param name="name">The callback name.</param>
        private void Record(string name)
        {
            var items = new List<string?>();
            foreach (var item in _view)
            {
                items.Add(ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : item?.ToString());
            }

            var current = $"cur={_view.CurrentItem}@{_view.CurrentPosition};new={_view.CurrentAddItem};adding={_view.IsAddingNew}";
            _trace.Add($"{name}:[{string.Join(',', items)}];{current};source=[{string.Join(',', _source)}]");
        }
    }

    /// <summary>Provides stable display and grouping payloads.</summary>
    /// <param name="Name">The displayed sort key.</param>
    /// <param name="Group">The grouping key.</param>
    private sealed record Row(string Name, string Group)
    {
        /// <summary>Returns the displayed source payload.</summary>
        /// <returns>The source payload.</returns>
        public override string ToString() => Name;
    }
}
