// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native lifecycle after a source replaces the pending occurrence.</summary>
[NotInParallel]
public sealed class ListCollectionViewPendingReplacementLifecycleTests
{
    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral0 =
        "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,a,b];cur=a@1;new=;adding=False#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=;adding=False|Changed:[PH,a,b];cur=a@1;new=;adding=False#a,b";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral1 =
        "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,a,b,q];cur=pending@1;new=pending;adding=True#Add:-1>4:>q#a,b,q";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral2 =
        "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,a,b];cur=pending@1;new=pending;adding=True##a,b";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral3 =
        "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,b];cur=pending@1;new=pending;adding=True#Remove:2>-1:a>#b,r";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral4 =
        "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH];cur=@-1;new=;adding=False#Changing:[PH,a,b];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral5 =
        "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True##InvalidOperationException#[PH,a,b];cur=pending@1;new=;adding=False##a,b,r";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral6 =
        "both";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral7 =
        "bothfilter";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral8 =
        "cancel";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral9 =
        "commit";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral10 =
        "filter";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral11 =
        "group";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral12 =
        "groupfilter";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral13 =
        "moveOther";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral14 =
        "movePending";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral15 =
        "plain";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral16 =
        "r";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral17 =
        "removeOther";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral18 =
        "removePending";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral19 =
        "replaceAgain";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral20 =
        "reset";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral21 =
        "sort";

    /// <summary>A shared native observation literal.</summary>
    private const string NativeLiteral22 =
        "sortfilter";

    /// <summary>Gets fixed native lifecycle observations.</summary>
    /// <returns>Shaping, placeholder, operation and expected observations.</returns>
    private static readonly (string Shape, NewItemPlaceholderPosition Placeholder, string Operation, string Expected)[] NativeCases =
    [
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral14,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True##[r,a,b,pending];cur=r@0;new=pending;adding=True#Move:2>0:r>r#r,a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral13,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True##[b,a,r,pending];cur=r@2;new=pending;adding=True#Move:0>1:a>a#b,a,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral19,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True##[a,b,q,pending];cur=q@2;new=pending;adding=True#Replace:2>2:r>q|Changing:[a,b,q,pending];cur=r@-1;new=pending;adding=True|Changed:[a,b,q,pending];cur=q@2;new=pending;adding=True#a,b,q"),
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral18,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True##[a,b,pending];cur=b@1;new=pending;adding=True#Remove:2>-1:r>|Changing:[a,b,pending];cur=r@-1;new=pending;adding=True|Changed:[a,b,pending];cur=b@1;new=pending;adding=True#a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral17,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True##[b,r,pending];cur=r@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral20,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True##[];cur=@-1;new=;adding=False#Changing:[];cur=r@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral9,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True#InvalidOperationException#[a,b,r];cur=r@2;new=;adding=False##a,b,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.None, NativeLiteral8,
            "#[a,b,r,pending];cur=r@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending];cur=r@2;new=pending;adding=True##[a,b];cur=b@1;new=;adding=False#Remove:2>-1:r>|Changing:[a,b,pending];cur=r@-1;new=pending;adding=True|Changed:[a,b,pending];cur=b@1;new=pending;adding=True|Remove:2>-1:pending>#a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True###[PH,pending,r,a,b];cur=pending@1;new=pending;adding=True#Move:4>2:r>r#r,a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True###[PH,pending,b,a,r];cur=pending@1;new=pending;adding=True#Move:2>3:a>a#b,a,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True###[PH,pending,a,b,q];cur=pending@1;new=pending;adding=True#Replace:4>4:r>q#a,b,q"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True###[PH,pending,a,b];cur=pending@1;new=pending;adding=True#Remove:4>-1:r>#a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True###[PH,pending,b,r];cur=pending@1;new=pending;adding=True#Remove:2>-1:a>#b,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True###[PH];cur=@-1;new=;adding=False#Changing:[PH];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True##InvalidOperationException#[PH,a,b,r];cur=pending@1;new=;adding=False##a,b,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            "ArgumentOutOfRangeException#[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True###[PH,a,b];cur=a@1;new=;adding=False#Remove:4>-1:r>|Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=;adding=False|Changed:[PH,a,b];cur=a@1;new=;adding=False#a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True##[r,a,b,pending,PH];cur=a@0;new=pending;adding=True#Move:2>0:r>r#r,a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True##[b,a,r,pending,PH];cur=pending@2;new=pending;adding=True#Move:0>1:a>a#b,a,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,q,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:r>q|Changing:[a,b,q,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,q,pending,PH];cur=pending@2;new=pending;adding=True#a,b,q"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,pending,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:r>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#a,b"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True##[b,r,pending,PH];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[PH];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#InvalidOperationException#[a,b,r,PH];cur=pending@2;new=;adding=False##a,b,r"),
        (NativeLiteral15, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "#[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True#Replace:2>2:pending>r|Changing:[a,b,r,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,r,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#Remove:2>-1:r>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True|Remove:2>-1:pending>|Changing:[a,b,PH];cur={NewItemPlaceholder}@-1;new=;adding=False|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#a,b"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral14,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b,pending];cur=pending@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral13,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[b,a,pending];cur=pending@2;new=pending;adding=True#Move:0>1:a>a#b,a,r"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral19,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b,q,pending];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral18,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b,pending];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral17,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[b,pending];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral20,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[];cur=@-1;new=;adding=False#Changing:[a,b];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral9,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True#InvalidOperationException#[a,b];cur=pending@2;new=;adding=False##a,b,r"),
        (NativeLiteral10, NewItemPlaceholderPosition.None, NativeLiteral8,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b];cur=b@1;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=;adding=False|Changed:[a,b];cur=b@1;new=;adding=False#a,b"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,a,b];cur=pending@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,b,a];cur=pending@1;new=pending;adding=True#Move:2>3:a>a#b,a,r"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            NativeLiteral1),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            NativeLiteral2),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            NativeLiteral3),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            NativeLiteral4),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            NativeLiteral5),
        (NativeLiteral10, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            NativeLiteral0),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,pending,PH];cur=pending@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[b,a,pending,PH];cur=pending@2;new=pending;adding=True#Move:0>1:a>a#b,a,r"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,q,pending,PH];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,pending,PH];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[b,pending,PH];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[a,b,PH];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True#InvalidOperationException#[a,b,PH];cur=pending@2;new=;adding=False##a,b,r"),
        (NativeLiteral10, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=;adding=False|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral14,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True##[a,r,b];cur=b@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral13,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True##[a,r,b];cur=b@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral19,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True##[a,q,b];cur=b@2;new=pending;adding=True#Remove:1>-1:r>|Add:-1>1:>q#a,b,q"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral18,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True##[a,b];cur=b@1;new=pending;adding=True#Remove:1>-1:r>#a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral17,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True##[r,b];cur=b@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral20,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True##[];cur=@-1;new=;adding=False#Changing:[a,r,b];cur=b@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral9,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True#InvalidOperationException#[a,r];cur=b@2;new=;adding=False#Remove:2>-1:pending>#a,b,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.None, NativeLiteral8,
            "#[a,r,b];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b];cur=@-1;new=pending;adding=True|Changed:[a,r,b];cur=b@2;new=pending;adding=True##[a,b];cur=b@1;new=;adding=False#Remove:1>-1:r>#a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b,r];cur=a@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b,r];cur=a@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b,q];cur=a@1;new=pending;adding=True#Remove:3>-1:r>|Add:-1>3:>q#a,b,q"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True#Remove:3>-1:r>#a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,b,r];cur=b@1;new=pending;adding=True#Remove:1>-1:a>|Changing:[PH,b,r];cur=a@-1;new=pending;adding=True|Changed:[PH,b,r];cur=b@1;new=pending;adding=True#b,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[PH,a,b,r];cur=a@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True#InvalidOperationException#[PH,b,r];cur=a@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=;adding=False#Remove:3>-1:r>#a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True##[a,r,b,PH];cur=b@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True##[a,r,b,PH];cur=b@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True##[a,q,b,PH];cur=b@2;new=pending;adding=True#Remove:1>-1:r>|Add:-1>1:>q#a,b,q"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True##[a,b,PH];cur=b@1;new=pending;adding=True#Remove:1>-1:r>#a,b"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True##[r,b,PH];cur=b@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[a,r,b,PH];cur=b@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True#InvalidOperationException#[a,r,PH];cur=b@2;new=;adding=False#Remove:2>-1:pending>#a,b,r"),
        (NativeLiteral11, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "#[a,r,b,PH];cur=b@2;new=pending;adding=True#Remove:2>-1:pending>|Add:-1>1:>r|Changing:[a,r,b,PH];cur={NewItemPlaceholder}@-1;new=pending;adding=True|Changed:[a,r,b,PH];cur=b@2;new=pending;adding=True##[a,b,PH];cur=b@1;new=;adding=False#Remove:1>-1:r>#a,b"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral14,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,r,pending];cur=pending@3;new=pending;adding=True#Add:-1>2:>r#r,a,b"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral13,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,pending];cur=pending@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral19,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,q,pending];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral18,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,pending];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral17,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[b,pending];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral20,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[];cur=@-1;new=;adding=False#Changing:[a,b];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral9,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True##InvalidOperationException#[a,b];cur=pending@2;new=;adding=False##a,b,r"),
        (NativeLiteral21, NewItemPlaceholderPosition.None, NativeLiteral8,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b];cur=b@1;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=;adding=False|Changed:[a,b];cur=b@1;new=;adding=False#a,b"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,a,b,r];cur=pending@1;new=pending;adding=True#Add:-1>4:>r#r,a,b"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,a,b];cur=pending@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            NativeLiteral1),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            NativeLiteral2),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            NativeLiteral3),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            NativeLiteral4),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            NativeLiteral5),
        (NativeLiteral21, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            NativeLiteral0),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,r,pending,PH];cur=pending@3;new=pending;adding=True#Add:-1>2:>r#r,a,b"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,pending,PH];cur=pending@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,q,pending,PH];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,pending,PH];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[b,pending,PH];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[PH];cur=@-1;new=;adding=False#Changing:[a,b,PH];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True##InvalidOperationException#[a,b,PH];cur=pending@2;new=;adding=False##a,b,r"),
        (NativeLiteral21, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=;adding=False|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral14,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,r,pending];cur=pending@3;new=pending;adding=True#Add:-1>2:>r#r,a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral13,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,pending];cur=pending@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral19,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,q,pending];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral18,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b,pending];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral17,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[b,pending];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral20,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[];cur=@-1;new=;adding=False#Changing:[a,b,pending];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral9,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True##InvalidOperationException#[a,b];cur=pending@2;new=;adding=False#Remove:2>-1:pending>#a,b,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.None, NativeLiteral8,
            "ArgumentOutOfRangeException#[a,b,pending];cur=pending@2;new=pending;adding=True###[a,b];cur=b@1;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=;adding=False|Changed:[a,b];cur=b@1;new=;adding=False#a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b,r];cur=a@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b,r];cur=a@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b,q];cur=a@1;new=pending;adding=True#Remove:3>-1:r>|Add:-1>3:>q#a,b,q"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True#Remove:3>-1:r>#a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,b,r];cur=b@1;new=pending;adding=True#Remove:1>-1:a>|Changing:[PH,b,r];cur=a@-1;new=pending;adding=True|Changed:[PH,b,r];cur=b@1;new=pending;adding=True#b,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[PH,a,b,r];cur=a@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True#InvalidOperationException#[PH,b,r];cur=a@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            "#[PH,a,b,r];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Add:-1>3:>r|Changing:[PH,a,b,r];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b,r];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=;adding=False#Remove:3>-1:r>#a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,r,pending,PH];cur=pending@3;new=pending;adding=True#Add:-1>2:>r#r,a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,pending,PH];cur=pending@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,q,pending,PH];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,pending,PH];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[b,pending,PH];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[PH];cur=@-1;new=;adding=False#Changing:[a,b,pending,PH];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True##InvalidOperationException#[a,b,PH];cur=pending@2;new=;adding=False#Remove:2>-1:pending>#a,b,r"),
        (NativeLiteral6, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "ArgumentOutOfRangeException#[a,b,pending,PH];cur=pending@2;new=pending;adding=True###[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=;adding=False|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral14,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral13,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral19,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,q,b];cur=b@2;new=pending;adding=True#Add:-1>1:>q#a,b,q"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral18,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=pending;adding=True##a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral17,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[b];cur=b@0;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral20,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[];cur=@-1;new=;adding=False#Changing:[a,b];cur=b@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral9,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True#InvalidOperationException#[a];cur=b@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.None, NativeLiteral8,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=;adding=False##a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b,q];cur=a@1;new=pending;adding=True#Add:-1>3:>q#a,b,q"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True##a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,b];cur=b@1;new=pending;adding=True#Remove:1>-1:a>|Changing:[PH,b];cur=a@-1;new=pending;adding=True|Changed:[PH,b];cur=b@1;new=pending;adding=True#b,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[PH,a,b];cur=a@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True#InvalidOperationException#[PH,b];cur=a@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=;adding=False##a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,q,b,PH];cur={NewItemPlaceholder}@3;new=pending;adding=True#Add:-1>1:>q#a,b,q"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##a,b"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[b,PH];cur={NewItemPlaceholder}@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[PH];cur={NewItemPlaceholder}@0;new=;adding=False#Changing:[a,b,PH];cur={NewItemPlaceholder}@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur={NewItemPlaceholder}@0;new=;adding=False#"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#InvalidOperationException#[a,PH];cur={NewItemPlaceholder}@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral12, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False##a,b"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral14,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b,pending];cur=pending@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral13,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b,pending];cur=pending@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral19,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b,q,pending];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral18,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b,pending];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral17,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[b,pending];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral20,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[];cur=@-1;new=;adding=False#Changing:[a,b];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral9,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True#InvalidOperationException#[a,b];cur=pending@2;new=;adding=False##a,b,r"),
        (NativeLiteral22, NewItemPlaceholderPosition.None, NativeLiteral8,
            "#[a,b,pending];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending];cur=pending@2;new=pending;adding=True##[a,b];cur=b@1;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=;adding=False|Changed:[a,b];cur=b@1;new=;adding=False#a,b"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,a,b];cur=pending@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "ArgumentOutOfRangeException#[PH,pending,a,b];cur=pending@1;new=pending;adding=True###[PH,pending,a,b];cur=pending@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            NativeLiteral1),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            NativeLiteral2),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            NativeLiteral3),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            NativeLiteral4),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            NativeLiteral5),
        (NativeLiteral22, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            NativeLiteral0),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,pending,PH];cur=pending@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,pending,PH];cur=pending@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,q,pending,PH];cur=pending@3;new=pending;adding=True#Add:-1>2:>q#a,b,q"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,pending,PH];cur=pending@2;new=pending;adding=True##a,b"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[b,pending,PH];cur=pending@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[a,b,PH];cur=pending@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True#InvalidOperationException#[a,b,PH];cur=pending@2;new=;adding=False##a,b,r"),
        (NativeLiteral22, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "#[a,b,pending,PH];cur=pending@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,pending,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,pending,PH];cur=pending@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=;adding=False|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False#a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral14,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral13,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral19,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,q,b];cur=b@2;new=pending;adding=True#Add:-1>1:>q#a,b,q"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral18,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=pending;adding=True##a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral17,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[b];cur=b@0;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral20,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[];cur=@-1;new=;adding=False#Changing:[a,b];cur=b@-1;new=;adding=False|Reset:-1>-1:>|Changed:[];cur=@-1;new=;adding=False#"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral9,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True#InvalidOperationException#[a];cur=b@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.None, NativeLiteral8,
            "#[a,b];cur=b@1;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b];cur=pending@-1;new=pending;adding=True|Changed:[a,b];cur=b@1;new=pending;adding=True##[a,b];cur=b@1;new=;adding=False##a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral14,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True##r,a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral13,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True##b,a,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral19,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b,q];cur=a@1;new=pending;adding=True#Add:-1>3:>q#a,b,q"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral18,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=pending;adding=True##a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral17,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,b];cur=b@1;new=pending;adding=True#Remove:1>-1:a>|Changing:[PH,b];cur=a@-1;new=pending;adding=True|Changed:[PH,b];cur=b@1;new=pending;adding=True#b,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral20,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH];cur=@-1;new=;adding=False#Changing:[PH,a,b];cur=a@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur=@-1;new=;adding=False#"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral9,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True#InvalidOperationException#[PH,b];cur=a@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtBeginning, NativeLiteral8,
            "#[PH,a,b];cur=a@1;new=pending;adding=True#Remove:1>-1:pending>|Changing:[PH,a,b];cur=pending@-1;new=pending;adding=True|Changed:[PH,a,b];cur=a@1;new=pending;adding=True##[PH,a,b];cur=a@1;new=;adding=False##a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral14,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##r,a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral13,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##b,a,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral19,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,q,b,PH];cur={NewItemPlaceholder}@3;new=pending;adding=True#Add:-1>1:>q#a,b,q"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral18,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##a,b"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral17,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[b,PH];cur={NewItemPlaceholder}@1;new=pending;adding=True#Remove:0>-1:a>#b,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral20,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[PH];cur={NewItemPlaceholder}@0;new=;adding=False#Changing:[a,b,PH];cur={NewItemPlaceholder}@-1;new=;adding=False|Reset:-1>-1:>|Changed:[PH];cur={NewItemPlaceholder}@0;new=;adding=False#"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral9,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#InvalidOperationException#[a,PH];cur={NewItemPlaceholder}@1;new=;adding=False#Remove:1>-1:pending>#a,b,r"),
        (NativeLiteral7, NewItemPlaceholderPosition.AtEnd, NativeLiteral8,
            "#[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True#Remove:2>-1:pending>|Changing:[a,b,PH];cur=pending@-1;new=pending;adding=True|Changed:[a,b,PH];cur={NewItemPlaceholder}@2;new=pending;adding=True##[a,b,PH];cur={NewItemPlaceholder}@2;new=;adding=False##a,b"),
    ];

    /// <summary>Gets the native observation matrix.</summary>
    /// <returns>The native cases.</returns>
    public static IEnumerable<(string Shape, NewItemPlaceholderPosition Placeholder, string Operation, string Expected)> Cases() => NativeCases;

    /// <summary>Preserves mutation events, currency and pending lifecycle.</summary>
    /// <param name="shape">The configured shaping modes.</param>
    /// <param name="placeholder">The placeholder location.</param>
    /// <param name="operation">The follow-on operation.</param>
    /// <param name="expected">The native observation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task MatchesNative(string shape, NewItemPlaceholderPosition placeholder, string operation, string expected)
    {
        ObservableCollection<Row> source = [new() { Name = "a", Group = "A" }, new() { Name = "b", Group = "B" }];
        ListCollectionView view = new(source);
        if (shape.Contains(NativeLiteral11, StringComparison.Ordinal) || shape.StartsWith(NativeLiteral6, StringComparison.Ordinal))
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        }

        if (shape.Contains(NativeLiteral21, StringComparison.Ordinal) || shape.StartsWith(NativeLiteral6, StringComparison.Ordinal))
        {
            view.SortDescriptions.Add(new(nameof(Row.Name), ListSortDirection.Ascending));
        }

        if (shape.Contains(NativeLiteral10, StringComparison.Ordinal))
        {
            view.Filter = static item => ((Row)item).Name != NativeLiteral16;
        }

        view.NewItemPlaceholderPosition = placeholder;
        _ = view.AddNewItem(new Row());
        List<string> events = [];
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(
            $"{args.Action}:{args.OldStartingIndex}>{args.NewStartingIndex}:{Names(args.OldItems)}>{Names(args.NewItems)}");
        view.CurrentChanging += (_, _) => events.Add($"Changing:{State(view)}");
        view.CurrentChanged += (_, _) => events.Add($"Changed:{State(view)}");
        const int pendingIndex = 2;
        var first = Mutate(() => source[pendingIndex] = new Row { Name = NativeLiteral16, Group = "R" });
        var before = State(view);
        var initialEvents = string.Join('|', events);
        events.Clear();
        var second = Mutate(() => Continue(source, view, operation));
        var actual = $"{first}#{before}#{initialEvents}#{second}#{State(view)}#{string.Join('|', events)}#{Names(source)}";
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Applies a follow-on operation.</summary>
    /// <param name="source">The observable source.</param>
    /// <param name="view">The pending view.</param>
    /// <param name="operation">The requested operation.</param>
    private static void Continue(ObservableCollection<Row> source, ListCollectionView view, string operation)
    {
        const int pendingIndex = 2;
        if (operation == NativeLiteral14)
        {
            source.Move(pendingIndex, 0);
        }
        else if (operation == NativeLiteral13)
        {
            source.Move(0, 1);
        }
        else if (operation == NativeLiteral19)
        {
            source[pendingIndex] = new Row { Name = "q", Group = "Q" };
        }
        else if (operation == NativeLiteral18)
        {
            source.RemoveAt(pendingIndex);
        }
        else if (operation == NativeLiteral17)
        {
            source.RemoveAt(0);
        }
        else if (operation == NativeLiteral20)
        {
            source.Clear();
        }
        else if (operation == NativeLiteral9)
        {
            view.CommitNew();
        }
        else if (operation == NativeLiteral8)
        {
            view.CancelNew();
        }
    }

    /// <summary>Records native mutation exception types.</summary>
    /// <param name="action">The source operation.</param>
    /// <returns>The exception type or empty string.</returns>
    private static string Mutate(Action action)
    {
        try
        {
            action();
            return string.Empty;
        }
        catch (ArgumentOutOfRangeException)
        {
            return nameof(ArgumentOutOfRangeException);
        }
        catch (InvalidOperationException)
        {
            return nameof(InvalidOperationException);
        }
    }

    /// <summary>Formats observable identities.</summary>
    /// <param name="items">The observed items.</param>
    /// <returns>The comma separated identities.</returns>
    private static string Names(IEnumerable? items)
    {
        List<string> names = [];
        if (items is not null)
        {
            foreach (var item in items)
            {
                names.Add(ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : ((Row)item).Name);
            }
        }

        return string.Join(',', names);
    }

    /// <summary>Captures view, currency and transaction state.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The stable observation.</returns>
    private static string State(ListCollectionView view) =>
        $"[{Names(view)}];cur={view.CurrentItem}@{view.CurrentPosition};new={view.CurrentAddItem};adding={view.IsAddingNew}";

    /// <summary>A mutable source row.</summary>
    private sealed class Row
    {
        /// <summary>Gets or sets the sort key.</summary>
        public string Name { get; set; } = "pending";

        /// <summary>Gets or sets the group key.</summary>
        public string Group { get; set; } = "P";

        /// <inheritdoc/>
        public override string ToString() => Name;
    }
}
