// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native reset during a nested AddNew initiated by retired transaction completion.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingNestedAddResetTests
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
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,fresh]
clear-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[]
changing:[PH,a,b];cur=a@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>1:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentPosition:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentItem:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
callback-end:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
after:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,fresh]
clear-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[]
changing:[PH,a,b,r];cur=a@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>1:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentPosition:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentItem:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
callback-end:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
collection:Remove:1>-1:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
property:Count:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanAddNew:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
exception:InvalidOperationException
after:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,fresh]
clear-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[]
changing:[a,b,pending,PH];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
after:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("commit", "both", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
clear-start:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[a,b,pending,PH];cur=pending@2;new=;adding=False;source=[]
changing:[a,b,pending,PH];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
exception:ArgumentOutOfRangeException
after:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("cancel", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,fresh]
clear-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[]
changing:[a,b,pending];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[];cur=@-1;new=;adding=False;source=[]
property:Count:[];cur=@-1;new=;adding=False;source=[]
property:IsEmpty:[];cur=@-1;new=;adding=False;source=[]
changed:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentAfterLast:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[];cur=@-1;new=;adding=False;source=[]
clear-end:[];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsEmpty:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsCurrentAfterLast:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
after:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("commit", "both", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
clear-start:[a,b,pending];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[a,b,pending];cur=pending@2;new=;adding=False;source=[]
changing:[a,b,pending];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[];cur=@-1;new=;adding=False;source=[]
property:Count:[];cur=@-1;new=;adding=False;source=[]
property:IsEmpty:[];cur=@-1;new=;adding=False;source=[]
changed:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentAfterLast:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[];cur=@-1;new=;adding=False;source=[]
clear-end:[];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsEmpty:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsCurrentAfterLast:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
exception:ArgumentOutOfRangeException
after:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
collection:Remove:3>-1:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:Count:[PH,a,b];cur=a@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,fresh]
clear-start:[PH,a,b];cur=a@1;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[PH,a,b];cur=a@1;new=;adding=False;source=[]
changing:[PH,a,b];cur=a@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>1:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentPosition:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentItem:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
callback-end:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
after:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,a,b,r];cur=a@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,fresh]
clear-start:[PH,a,b,r];cur=a@1;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[PH,a,b,r];cur=a@1;new=;adding=False;source=[]
changing:[PH,a,b,r];cur=a@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>1:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentPosition:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentItem:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
callback-end:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
collection:Remove:1>-1:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
property:Count:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanAddNew:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
exception:InvalidOperationException
after:[PH];cur=fresh@1;new=fresh;adding=True;source=[]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b,PH];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,fresh]
clear-start:[a,b,PH];cur=b@1;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[a,b,PH];cur=b@1;new=;adding=False;source=[]
changing:[a,b,PH];cur=b@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
after:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("commit", "group", NewItemPlaceholderPosition.AtEnd, """
before:[a,r,b,PH];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,fresh]
clear-start:[a,r,b,PH];cur=b@2;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[a,r,b,PH];cur=b@2;new=;adding=False;source=[]
changing:[a,r,b,PH];cur=b@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
exception:ArgumentOutOfRangeException
after:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("cancel", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
collection:Remove:1>-1:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:Count:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentPosition:[a,b];cur=b@1;new=pending;adding=True;source=[a,b]
property:CurrentAddItem:[a,b];cur=b@1;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=b@1;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=b@1;new=;adding=False;source=[a,b,fresh]
clear-start:[a,b];cur=b@1;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[a,b];cur=b@1;new=;adding=False;source=[]
changing:[a,b];cur=b@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[];cur=@-1;new=;adding=False;source=[]
property:Count:[];cur=@-1;new=;adding=False;source=[]
property:IsEmpty:[];cur=@-1;new=;adding=False;source=[]
changed:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentAfterLast:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[];cur=@-1;new=;adding=False;source=[]
clear-end:[];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsEmpty:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsCurrentAfterLast:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
after:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("commit", "group", NewItemPlaceholderPosition.None, """
before:[a,r,b];cur=b@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
callback-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,fresh]
clear-start:[a,r,b];cur=b@2;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[a,r,b];cur=b@2;new=;adding=False;source=[]
changing:[a,r,b];cur=b@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[];cur=@-1;new=;adding=False;source=[]
property:Count:[];cur=@-1;new=;adding=False;source=[]
property:IsEmpty:[];cur=@-1;new=;adding=False;source=[]
changed:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentAfterLast:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[];cur=@-1;new=;adding=False;source=[]
clear-end:[];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsEmpty:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsCurrentAfterLast:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
exception:ArgumentOutOfRangeException
after:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,fresh]
clear-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[]
changing:[PH,a,b];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>1:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentPosition:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentItem:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
callback-end:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
exception:ArgumentOutOfRangeException
after:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtBeginning, """
before:[PH,pending,a,b];cur=pending@1;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
callback-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,fresh]
clear-start:[PH,a,b];cur=pending@1;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[PH,a,b];cur=pending@1;new=;adding=False;source=[]
changing:[PH,a,b];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>1:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[PH,fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentPosition:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CurrentItem:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
callback-end:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:IsAddingNew:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
property:CanRemove:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
exception:InvalidOperationException
after:[PH,fresh];cur=fresh@1;new=fresh;adding=True;source=[]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,fresh]
clear-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[]
changing:[a,b,PH];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
collection:Remove:2>-1:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:Count:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
after:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.AtEnd, """
before:[a,b,pending,PH];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
clear-start:[a,b,PH];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[a,b,PH];cur=pending@2;new=;adding=False;source=[]
changing:[a,b,PH];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[PH];cur=@-1;new=;adding=False;source=[]
property:Count:[PH];cur=@-1;new=;adding=False;source=[]
changed:[PH];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[PH];cur=@-1;new=;adding=False;source=[]
clear-end:[PH];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh,PH];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
exception:InvalidOperationException
after:[fresh,PH];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("cancel", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,fresh]
clear-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,fresh]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[]
changing:[a,b];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[];cur=@-1;new=;adding=False;source=[]
property:Count:[];cur=@-1;new=;adding=False;source=[]
property:IsEmpty:[];cur=@-1;new=;adding=False;source=[]
changed:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentAfterLast:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[];cur=@-1;new=;adding=False;source=[]
clear-end:[];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsEmpty:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsCurrentAfterLast:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
collection:Remove:2>-1:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:Count:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
after:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
        ("commit", "sort", NewItemPlaceholderPosition.None, """
before:[a,b,pending];cur=pending@2;new=pending;adding=True;source=[a,b,r]
property:CurrentAddItem:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
callback-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
clear-start:[a,b];cur=pending@2;new=;adding=False;source=[a,b,r,fresh]
property:CanAddNew:[a,b];cur=pending@2;new=;adding=False;source=[]
changing:[a,b];cur=pending@-1;new=;adding=False;source=[]
collection:Reset:-1>-1:[];cur=@-1;new=;adding=False;source=[]
property:Count:[];cur=@-1;new=;adding=False;source=[]
property:IsEmpty:[];cur=@-1;new=;adding=False;source=[]
changed:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentAfterLast:[];cur=@-1;new=;adding=False;source=[]
property:IsCurrentBeforeFirst:[];cur=@-1;new=;adding=False;source=[]
property:CurrentPosition:[];cur=@-1;new=;adding=False;source=[]
property:CurrentItem:[];cur=@-1;new=;adding=False;source=[]
clear-end:[];cur=@-1;new=;adding=False;source=[]
property:CurrentAddItem:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=@-1;new=fresh;adding=True;source=[]
collection:Add:-1>0:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:Count:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsEmpty:[fresh];cur=@-1;new=fresh;adding=True;source=[]
property:IsCurrentAfterLast:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changing:[fresh];cur=@-1;new=fresh;adding=True;source=[]
changed:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsCurrentBeforeFirst:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentPosition:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CurrentItem:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
callback-end:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:IsAddingNew:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
property:CanRemove:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
exception:InvalidOperationException
after:[fresh];cur=fresh@0;new=fresh;adding=True;source=[]
"""),
    ];

    /// <summary>Gets completion, shaping and placeholder cases with a nested source reset.</summary>
    /// <returns>The complete native nested-add callback matrix.</returns>
    public static IEnumerable<(string Operation, string Shape, NewItemPlaceholderPosition Placeholder, string Expected)> Cases() => NativeCases;

    /// <summary>Checks reset timing, stale continuation, exceptions and native currency.</summary>
    /// <param name="operation">The transaction completion operation.</param>
    /// <param name="shape">The sorting and grouping configuration.</param>
    /// <param name="placeholder">The placeholder location.</param>
    /// <param name="expected">The complete native observations.</param>
    /// <returns>The asynchronous complete-trace assertion.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task NestedAddResetMatchesNative(string operation, string shape, NewItemPlaceholderPosition placeholder, string expected)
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

        /// <summary>The fresh pending item requested from the completion callback.</summary>
        private readonly Row _fresh = new("fresh", "F");

        /// <summary>The observed shaped view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The complete ordered native callback snapshots.</summary>
        private readonly List<string> _trace = [];

        /// <summary>Whether CanAddNew has already cleared the source.</summary>
        private bool _cleared;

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
            ClearSourceDuringAddNotification(args);
            if (_callbackFired || args.PropertyName != nameof(ListCollectionView.CurrentAddItem) || _view.IsAddingNew)
            {
                return;
            }

            _callbackFired = true;
            Record("callback-start");
            try
            {
                _ = _view.AddNewItem(_fresh);
            }
            catch (Exception exception)
            {
                _trace.Add($"callback-exception:{exception.GetType().Name}");
            }

            Record("callback-end");
        }

        /// <summary>Resets the source from the nested addition's capability notification.</summary>
        /// <param name="args">The property notification raised by the view.</param>
        private void ClearSourceDuringAddNotification(PropertyChangedEventArgs args)
        {
            if (!_callbackFired || _cleared || args.PropertyName != nameof(ListCollectionView.CanAddNew))
            {
                return;
            }

            _cleared = true;
            Record("clear-start");
            _source.Clear();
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
