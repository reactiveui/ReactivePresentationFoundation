// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Native live353 transaction timing, hierarchy and currency observations.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingTransactionTests
{
    /// <summary>Compares each transaction stage with the native WPF trace.</summary>
    /// <param name="position">The placeholder position.</param>
    /// <param name="adding">Whether to add a pending item instead of editing.</param>
    /// <param name="unrelated">Whether the changed row is outside the transaction.</param>
    /// <param name="commit">Whether to commit instead of cancel.</param>
    /// <param name="pumpFirst">Whether to dispatch before ending the transaction.</param>
    /// <param name="expected">The native stage snapshots.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(NewItemPlaceholderPosition.None, true, false, true, true, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];C:[n]|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];C:[n]|count=4|current=n@3")]
    [Arguments(NewItemPlaceholderPosition.None, true, false, false, true, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, true, true, true, true, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];C:[b];n|count=4|current=n@3\nflat=a,c,n,b|groups=A:[a,c,n];C:[b]|count=4|current=b@3\nflat=a,c,n,b|groups=A:[a,c,n];C:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.None, true, true, false, true, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];C:[b];n|count=4|current=n@3\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, false, true, true, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=c,a,b|groups=A:[c];C:[a];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=C:[a];A:[c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=C:[a];A:[c];B:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, false, false, true, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=c,a,b|groups=A:[c];C:[a];B:[b]|count=3|current=b@2\nflat=c,a,b|groups=A:[c];C:[a];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, true, true, true, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, true, false, true, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, false, true, true, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,a,c,b,n|groups=PH;A:[a,c];B:[b];C:[n]|count=5|current=a@1\nflat=PH,a,c,b,n|groups=PH;A:[a,c];B:[b];C:[n]|count=5|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, false, false, true, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=a@1\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, true, true, true, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];C:[b]|count=5|current=n@1\nflat=PH,a,c,n,b|groups=PH;A:[a,c,n];C:[b]|count=5|current=a@1\nflat=PH,a,c,n,b|groups=PH;A:[a,c,n];C:[b]|count=5|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, true, false, true, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];C:[b]|count=5|current=n@1\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=a@1\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, false, true, true, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,c,a,b|groups=PH;A:[c];C:[a];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;C:[a];A:[c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;C:[a];A:[c];B:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, false, false, true, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,c,a,b|groups=PH;A:[c];C:[a];B:[b]|count=4|current=b@3\nflat=PH,c,a,b|groups=PH;A:[c];C:[a];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, true, true, true, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, true, false, true, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, false, true, true, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];C:[n];PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];C:[n];PH|count=5|current=n@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, false, false, true, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=PH@3\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=PH@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, true, true, true, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];C:[b];n;PH|count=5|current=n@3\nflat=a,c,n,b,PH|groups=A:[a,c,n];C:[b];PH|count=5|current=b@3\nflat=a,c,n,b,PH|groups=A:[a,c,n];C:[b];PH|count=5|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, true, false, true, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];C:[b];n;PH|count=5|current=n@3\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=PH@3\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=PH@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, false, true, true, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=c,a,b,PH|groups=A:[c];C:[a];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=C:[a];A:[c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=C:[a];A:[c];B:[b];PH|count=4|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, false, false, true, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=c,a,b,PH|groups=A:[c];C:[a];B:[b];PH|count=4|current=b@2\nflat=c,a,b,PH|groups=A:[c];C:[a];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, true, true, true, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, true, false, true, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, true, false, true, false, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];C:[n]|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];C:[n]|count=4|current=n@3")]
    [Arguments(NewItemPlaceholderPosition.None, true, false, false, false, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, true, true, true, false, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,n,b|groups=A:[a,c,n];B:[b]|count=4|current=b@3\nflat=a,c,n,b|groups=A:[a,c,n];C:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.None, true, true, false, false, "flat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b,n|groups=A:[a,c];B:[b];n|count=4|current=n@3\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, false, true, false, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=C:[a];A:[c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=C:[a];A:[c];B:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, false, false, false, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, true, true, false, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.None, false, true, false, false, "flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];B:[b]|count=3|current=b@2\nflat=a,c,b|groups=A:[a,c];C:[b]|count=3|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, false, true, false, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,a,c,b,n|groups=PH;A:[a,c];B:[b];C:[n]|count=5|current=a@1\nflat=PH,a,c,b,n|groups=PH;A:[a,c];B:[b];C:[n]|count=5|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, false, false, false, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=a@1\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, true, true, false, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,a,c,n,b|groups=PH;A:[a,c,n];B:[b]|count=5|current=a@1\nflat=PH,a,c,n,b|groups=PH;A:[a,c,n];C:[b]|count=5|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, true, true, false, false, "flat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,n,a,c,b|groups=PH;n;A:[a,c];B:[b]|count=5|current=n@1\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=a@1\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=a@1")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, false, true, false, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;C:[a];A:[c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;C:[a];A:[c];B:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, false, false, false, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, true, true, false, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtBeginning, false, true, false, false, "flat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];B:[b]|count=4|current=b@3\nflat=PH,a,c,b|groups=PH;A:[a,c];C:[b]|count=4|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, false, true, false, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];C:[n];PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];C:[n];PH|count=5|current=n@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, false, false, false, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=PH@3\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=PH@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, true, true, false, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,n,b,PH|groups=A:[a,c,n];B:[b];PH|count=5|current=b@3\nflat=a,c,n,b,PH|groups=A:[a,c,n];C:[b];PH|count=5|current=b@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, true, true, false, false, "flat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,n,PH|groups=A:[a,c];B:[b];n;PH|count=5|current=n@3\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=PH@3\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=PH@3")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, false, true, false, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=C:[a];A:[c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=C:[a];A:[c];B:[b];PH|count=4|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, false, false, false, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, true, true, false, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2")]
    [Arguments(NewItemPlaceholderPosition.AtEnd, false, true, false, false, "flat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];B:[b];PH|count=4|current=b@2\nflat=a,c,b,PH|groups=A:[a,c];C:[b];PH|count=4|current=b@2")]
    public Task TransactionStagesMatchNative(
        NewItemPlaceholderPosition position,
        bool adding,
        bool unrelated,
        bool commit,
        bool pumpFirst,
        string expected) => VerifyTransactionStages(position, adding, unrelated, commit, pumpFirst, expected);

    /// <summary>Runs the transaction and compares its staged native observations.</summary>
    /// <param name="position">The placeholder position.</param>
    /// <param name="adding">Whether to add a pending item instead of editing.</param>
    /// <param name="unrelated">Whether the changed row is outside the transaction.</param>
    /// <param name="commit">Whether to commit instead of cancel.</param>
    /// <param name="pumpFirst">Whether to dispatch before ending the transaction.</param>
    /// <param name="expected">The native stage snapshots.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyTransactionStages(
        NewItemPlaceholderPosition position,
        bool adding,
        bool unrelated,
        bool commit,
        bool pumpFirst,
        string expected)
    {
        var first = new Row("a", "A");
        var second = new Row("b", "B");
        var pending = new Row("n", "A");
        var view = CreateView(first, second, position);
        if (adding)
        {
            _ = view.AddNewItem(pending);
        }
        else
        {
            view.EditItem(first);
        }

        var stages = new List<string> { Snapshot(view) };
        var transactionRow = adding ? pending : first;
        var changedRow = unrelated ? second : transactionRow;
        changedRow.Group = "C";
        stages.Add(Snapshot(view));
        if (pumpFirst)
        {
            Pump();
            stages.Add(Snapshot(view));
        }

        EndTransaction(view, adding, commit);
        stages.Add(Snapshot(view));
        Pump();
        stages.Add(Snapshot(view));

        await Assert.That(string.Join("\n", stages)).IsEqualTo(expected);
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(view.IsEditingItem).IsFalse();
    }

    /// <summary>Creates the native probe's three-row grouped view.</summary>
    /// <param name="first">The first editable row.</param>
    /// <param name="second">The unrelated row.</param>
    /// <param name="position">The placeholder position.</param>
    /// <returns>The configured view.</returns>
    private static ListCollectionView CreateView(Row first, Row second, NewItemPlaceholderPosition position)
    {
        var view = new ListCollectionView(new ObservableCollection<Row> { first, second, new("c", "A") });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.LiveGroupingProperties.Add(nameof(Row.Group));
        view.IsLiveGrouping = true;
        view.NewItemPlaceholderPosition = position;
        _ = view.MoveCurrentTo(second);
        return view;
    }

    /// <summary>Ends the selected add or edit transaction.</summary>
    /// <param name="view">The view holding the transaction.</param>
    /// <param name="adding">Whether an add transaction is active.</param>
    /// <param name="commit">Whether to commit instead of cancel.</param>
    private static void EndTransaction(ListCollectionView view, bool adding, bool commit)
    {
        if (adding)
        {
            if (commit)
            {
                view.CommitNew();
            }
            else
            {
                view.CancelNew();
            }
        }
        else if (commit)
        {
            view.CommitEdit();
        }
        else
        {
            view.CancelEdit();
        }
    }

    /// <summary>Records projected order, hierarchy, count and currency.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The corresponding native probe snapshot.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var flatItems = new List<string>();
        foreach (var item in view)
        {
            flatItems.Add(Name(item));
        }

        var groupItems = new List<string>();
        foreach (var item in view.Groups!)
        {
            groupItems.Add(item is CollectionViewGroup group ? SnapshotGroup(group) : Name(item));
        }

        var flat = string.Join(",", flatItems);
        var groups = string.Join(";", groupItems);
        return $"flat={flat}|groups={groups}|count={view.Count}|current={Name(view.CurrentItem)}@{view.CurrentPosition}";
    }

    /// <summary>Records the identities in a bottom-level group.</summary>
    /// <param name="group">The observed group.</param>
    /// <returns>The group name and its ordered row identities.</returns>
    private static string SnapshotGroup(CollectionViewGroup group)
    {
        var items = new List<string>();
        foreach (var item in group.Items)
        {
            items.Add(Name(item));
        }

        return $"{group.Name}:[{string.Join(",", items)}]";
    }

    /// <summary>Gets the probe identity of a row or placeholder.</summary>
    /// <param name="item">The projected item.</param>
    /// <returns>The stable native probe identity.</returns>
    private static string Name(object? item) =>
        ReferenceEquals(item, CollectionView.NewItemPlaceholder) ? "PH" : (item as Row)?.Name ?? "null";

    /// <summary>Drains queued live grouping work.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>An observable editable row with native probe cancellation behavior.</summary>
    /// <param name="name">The stable row identity.</param>
    /// <param name="group">The initial group.</param>
    private sealed class Row(string name, string group) : INotifyPropertyChanged, IEditableObject
    {
        /// <summary>The group saved by the active edit.</summary>
        private string _savedGroup = string.Empty;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable row identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the observable group.</summary>
        public string Group
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Group)));
            }
        } = group;

        /// <inheritdoc />
        public void BeginEdit() => _savedGroup = Group;

        /// <inheritdoc />
        public void CancelEdit() => Group = _savedGroup;

        /// <inheritdoc />
        public void EndEdit()
        {
        }
    }
}
