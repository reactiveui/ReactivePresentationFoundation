// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Contains native continuation observations after callbacks remove both original roots.</summary>
public sealed partial class TextBlockInlineFormattingEmptyRunParityTests
{
    /// <summary>The action column in an absent-root oracle header.</summary>
    private const int ReentryActionColumn = 2;

    /// <summary>The layout column in an absent-root oracle header.</summary>
    private const int ReentryMeasuredColumn = 3;

    /// <summary>The detailed scope column in an absent-root oracle header.</summary>
    private const int ReentryScopeColumn = 4;

    /// <summary>The failing callback column in an absent-root oracle header.</summary>
    private const int ReentryFailureColumn = 5;

    /// <summary>The fixed native absent-root success and shell-publication failure matrix.</summary>
    private const string AbsentRootCases = """
        CASE first-empty/last/moveboth/False/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter moveboth
        leave moveboth
        2 range: first=/other last=/other host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/other last=/other host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/moveboth/True/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter moveboth
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/other last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave moveboth
        4 host: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/other last=/other host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/other last=/other host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        7 range: first=/other last=/other host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/other last=/other host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/dropboth/False/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter dropboth
        leave dropboth
        2 range: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/dropboth/True/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter dropboth
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave dropboth
        4 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/null last=/null host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        7 range: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/clear/False/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter clear
        leave clear
        2 range: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/clear/True/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter clear
        2 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave clear
        3 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        5 host: first=/null last=/null host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        6 range: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/clearselect/False/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter clearselect
        leave clearselect
        2 range: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/clearselect/True/False/0
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter clearselect
        2 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave clearselect
        3 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        5 host: first=/null last=/null host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        6 range: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/moveboth/False/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter moveboth
        leave moveboth
        2 range: first=/other last=/other host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/other last=/other host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/moveboth/True/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter moveboth
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/other last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave moveboth
        4 host: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/other last=/other host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/other last=/other host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        7 range: first=/other last=/other host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/other last=/other host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/dropboth/False/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter dropboth
        leave dropboth
        2 range: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/dropboth/True/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter dropboth
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave dropboth
        4 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/null last=/null host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        7 range: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/clear/False/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter clear
        leave clear
        2 range: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/clear/True/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter clear
        2 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave clear
        3 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        5 host: first=/null last=/null host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        6 range: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/clearselect/False/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter clearselect
        leave clearselect
        2 range: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host= other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE last-empty/first/clearselect/True/False/0
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter clearselect
        2 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave clearselect
        3 host: first=/null last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= other= range=/1/1/Backward/Backward saved=0/2 identity=False/False
        5 host: first=/null last=/null host=X other= range=/1/1/Backward/Backward saved=0/3 identity=False/False
        6 range: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        returned
        after: first=/null last=/null host=X other= range=X/1/2/Backward/Forward saved=0/3 identity=False/False
        CASE first-empty/last/remove-span/True/True/0
        before: first=/block last=cd/block host= span=none range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= span=none range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter remove-span
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave remove-span
        5 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        7 host: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        8 range: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        returned
        after: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        root children: Span:
        span children: Run:X
        CASE first-empty/last/clear-span/True/True/0
        before: first=/block last=cd/block host= span=none range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= span=none range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter clear-span
        2 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave clear-span
        4 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        5 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        6 host: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        7 range: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        returned
        after: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        root children: Span:
        span children: Run:X
        CASE last-empty/first/remove-span/True/True/0
        before: first=ab/block last=/block host= span=none range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter remove-span
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave remove-span
        5 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        7 host: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        8 range: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        returned
        after: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        root children: Span:
        span children: Run:X
        CASE last-empty/first/clear-span/True/True/0
        before: first=ab/block last=/block host= span=none range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter clear-span
        2 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave clear-span
        4 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        5 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        6 host: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        7 range: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        returned
        after: first=/null last=/null host=X span=block range=X/2/3/Backward/Forward saved=0/5 identity=False/False
        root children: Span:
        span children: Run:X
        CASE first-empty/last/remove/True/True/5
        before: first=/block last=cd/block host= span=none range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= span=none range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter remove
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave remove
        4 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 range: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        root children: Run:
        CASE first-empty/last/remove/True/True/6
        before: first=/block last=cd/block host= span=none range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= span=none range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter remove
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave remove
        4 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host=X span=none range=/1/1/Backward/Backward saved=0/3 identity=False/False
        7 range: first=/null last=/null host=X span=none range=/1/1/Backward/Backward saved=0/3 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host=X span=none range=/1/1/Backward/Backward saved=0/3 identity=False/False
        root children: Run:
        CASE first-empty/last/remove-span/True/True/6
        before: first=/block last=cd/block host= span=none range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= span=none range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter remove-span
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave remove-span
        5 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        7 range: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        root children: Span:
        span children: Run:
        CASE first-empty/last/remove-span/True/True/7
        before: first=/block last=cd/block host= span=none range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= span=none range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter remove-span
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave remove-span
        5 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        7 host: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        8 range: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        root children: Span:
        span children: Run:
        CASE last-empty/first/remove/True/True/5
        before: first=ab/block last=/block host= span=none range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter remove
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave remove
        4 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 range: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        root children: Run:
        CASE last-empty/first/remove/True/True/6
        before: first=ab/block last=/block host= span=none range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter remove
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave remove
        4 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 host: first=/null last=/null host= span=none range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host=X span=none range=/1/1/Backward/Backward saved=0/3 identity=False/False
        7 range: first=/null last=/null host=X span=none range=/1/1/Backward/Backward saved=0/3 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host=X span=none range=/1/1/Backward/Backward saved=0/3 identity=False/False
        root children: Run:
        CASE last-empty/first/remove-span/True/True/6
        before: first=ab/block last=/block host= span=none range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter remove-span
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave remove-span
        5 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        7 range: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        root children: Span:
        span children: Run:
        CASE last-empty/first/remove-span/True/True/7
        before: first=ab/block last=/block host= span=none range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= span=none range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter remove-span
        2 host: first=/null last=/block host= span=none range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        removed: first=/null last=/null host= span=none range=/0/0/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/null last=/null host= span=detached range=/1/1/Backward/Backward saved=0/2 identity=False/False
        added span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        selected span: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        leave remove-span
        5 host: first=/null last=/null host= span=block range=/1/1/Backward/Backward saved=0/2 identity=False/False
        6 host: first=/null last=/null host= span=block range=/2/2/Backward/Backward saved=0/4 identity=False/False
        7 host: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        8 range: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/null host=X span=block range=/2/2/Backward/Backward saved=0/5 identity=False/False
        root children: Span:
        span children: Run:
        """;
}
