// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Contains fixed native WPF callback and endpoint observations for empty direct runs.</summary>
public sealed partial class TextBlockInlineFormattingEmptyRunParityTests
{
    /// <summary>The complete .NET 10 and .NET 11 native empty-run callback matrix.</summary>
    private const string NativeCases = """
        CASE first=[] last=[cd] measured=False value=[X] throw=0: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        returned
        after: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE first=[] last=[cd] measured=False value=[X] throw=1: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=False value=[X] throw=2: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        CASE first=[] last=[cd] measured=False value=[X] throw=3: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE first=[] last=[cd] measured=False value=[] throw=0: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 range: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        returned
        after: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first=[] last=[cd] measured=False value=[] throw=1: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=False value=[] throw=2: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 range: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first=[] last=[cd] measured=False value=[X\nY] throw=0: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=6/6 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        returned
        after: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        CASE first=[] last=[cd] measured=False value=[X\nY] throw=1: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=False value=[X\nY] throw=2: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=6/6 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=6/6 identity=False/False
        CASE first=[] last=[cd] measured=False value=[X\nY] throw=3: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=6/6 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X] throw=0: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        4 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        5 range: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        returned
        after: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X] throw=1: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=True value=[X] throw=2: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=True value=[X] throw=3: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        4 range: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X] throw=4: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        4 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        5 range: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X] throw=5: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        4 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=4/4 identity=False/False
        5 range: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE first=[] last=[cd] measured=True value=[] throw=0: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        4 range: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        returned
        after: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first=[] last=[cd] measured=True value=[] throw=1: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=True value=[] throw=2: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=True value=[] throw=3: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first=[] last=[cd] measured=True value=[] throw=4: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        4 range: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/null host= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X\nY] throw=0: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        4 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        5 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        returned
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X\nY] throw=1: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=True value=[X\nY] throw=2: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        CASE first=[] last=[cd] measured=True value=[X\nY] throw=3: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        4 range: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X\nY] throw=4: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        4 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        5 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        CASE first=[] last=[cd] measured=True value=[X\nY] throw=5: first=/TextBlock last=cd/TextBlock host= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        4 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=6/6 identity=False/False
        5 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=6/6 identity=False/False
        CASE first=[ab] last=[] measured=False value=[X] throw=0: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        returned
        after: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE first=[ab] last=[] measured=False value=[X] throw=1: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=False value=[X] throw=2: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        CASE first=[ab] last=[] measured=False value=[X] throw=3: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE first=[ab] last=[] measured=False value=[] throw=0: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 range: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE first=[ab] last=[] measured=False value=[] throw=1: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=False value=[] throw=2: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 range: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE first=[ab] last=[] measured=False value=[X\nY] throw=0: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/4 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        returned
        after: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        CASE first=[ab] last=[] measured=False value=[X\nY] throw=1: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=False value=[X\nY] throw=2: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/4 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/4 identity=False/False
        CASE first=[ab] last=[] measured=False value=[X\nY] throw=3: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/4 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X] throw=0: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        4 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        5 range: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        returned
        after: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X] throw=1: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=True value=[X] throw=2: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=True value=[X] throw=3: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        4 range: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X] throw=4: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        4 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        5 range: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X] throw=5: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        4 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/2 identity=False/False
        5 range: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE first=[ab] last=[] measured=True value=[] throw=0: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        4 range: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE first=[ab] last=[] measured=True value=[] throw=1: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=True value=[] throw=2: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=True value=[] throw=3: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE first=[ab] last=[] measured=True value=[] throw=4: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        4 range: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        caught=InvalidOperationException/True
        after: first=/null last=/TextBlock host= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X\nY] throw=0: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        4 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        5 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        returned
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X\nY] throw=1: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=True value=[X\nY] throw=2: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first=[ab] last=[] measured=True value=[X\nY] throw=3: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        4 range: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X\nY] throw=4: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        4 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        5 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        CASE first=[ab] last=[] measured=True value=[X\nY] throw=5: first=ab/TextBlock last=/TextBlock host= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        4 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/4 identity=False/False
        5 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/4 identity=False/False
        CASE first=[] last=[] measured=False value=[X] throw=0: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        returned
        after: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=False value=[X] throw=1: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=False value=[X] throw=2: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 first: first=X/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host= range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=False value=[] throw=0: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        returned
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        CASE first=[] last=[] measured=False value=[X\nY] throw=0: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        returned
        after: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=False value=[X\nY] throw=1: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=False value=[X\nY] throw=2: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 first: first=X\nY/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host= range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[X] throw=0: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        returned
        after: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[X] throw=1: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[X] throw=2: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[X] throw=3: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 first: first=X/TextBlock last=/TextBlock host=X range=/1/1/Backward/Backward saved=1/1 identity=False/False
        3 range: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X/TextBlock last=/TextBlock host=X range=X/1/2/Backward/Forward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[] throw=0: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        returned
        after: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        CASE first=[] last=[] measured=True value=[X\nY] throw=0: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        returned
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[X\nY] throw=1: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 range: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[X\nY] throw=2: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        CASE first=[] last=[] measured=True value=[X\nY] throw=3: first=/TextBlock last=/TextBlock host= range=/1/1/Backward/Backward saved=1/1 identity=True/True
        1 host: first=/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        2 first: first=X\nY/TextBlock last=/TextBlock host=X\nY range=/1/1/Backward/Backward saved=1/1 identity=False/False
        3 range: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        caught=InvalidOperationException/True
        after: first=X\nY/TextBlock last=/TextBlock host=X\nY range=X\nY/1/4/Backward/Forward saved=1/1 identity=False/False
        """;

    /// <summary>The native surviving endpoint construction and run-callback reentry cases.</summary>
    private const string SpecialCases = """
        CASE first-empty/run/X/none/none
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/block last=/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        4 first: first=X/block last=/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        5 range: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        returned
        after: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE first-empty/run/empty/none/none
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        4 range: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        returned
        after: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first-empty/elements/X/none/none
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/block last=/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        4 first: first=X/block last=/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        5 range: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        returned
        after: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE first-empty/elements/empty/none/none
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        2 host: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        3 host: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        4 range: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        returned
        after: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE last-empty/run/X/none/none
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        1 host: first=ab/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        2 first: first=abX/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        3 range: first=abX/block last=/block host=abX other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        returned
        after: first=abX/block last=/block host=abX other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        CASE last-empty/run/empty/none/none
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        returned
        after: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        CASE last-empty/elements/X/none/none
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/block last=/block host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        4 first: first=X/block last=/block host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        5 range: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        returned
        after: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE last-empty/elements/empty/none/none
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        2 host: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        4 range: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE both-empty/run/X/none/none
        before: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/True
        1 host: first=/block last=/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        2 first: first=X/block last=/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        3 range: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        returned
        after: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE both-empty/run/empty/none/none
        before: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/True
        returned
        after: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/True
        CASE both-empty/elements/X/none/none
        before: first=/block last=/block host= other= range=/3/3/Forward/Forward saved=3/3 identity=True/True
        1 host: first=/block last=/block host=X other= range=/4/4/Forward/Forward saved=4/4 identity=False/False
        2 last: first=/block last=X/block host=X other= range=/4/4/Forward/Forward saved=4/4 identity=False/False
        3 range: first=/block last=X/block host=X other= range=X/3/4/Backward/Forward saved=4/4 identity=False/False
        returned
        after: first=/block last=X/block host=X other= range=X/3/4/Backward/Forward saved=4/4 identity=False/False
        CASE both-empty/elements/empty/none/none
        before: first=/block last=/block host= other= range=/3/3/Forward/Forward saved=3/3 identity=True/True
        returned
        after: first=/block last=/block host= other= range=/3/3/Forward/Forward saved=3/3 identity=True/True
        CASE first-empty/host/X/last/setfirst
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter setfirst
        2 host: first=Q/block last=/block host=Q other= range=/4/4/Backward/Backward saved=4/4 identity=True/False
        3 first: first=Q/block last=/block host=Q other= range=/4/4/Backward/Backward saved=4/4 identity=True/False
        4 first: first=Q/block last=/block host=Q other= range=/4/4/Backward/Backward saved=4/4 identity=True/False
        leave setfirst
        5 host: first=Q/block last=/block host=Q other= range=/4/4/Backward/Backward saved=4/4 identity=True/False
        6 host: first=Q/block last=/block host=QX other= range=/2/2/Backward/Backward saved=5/5 identity=False/False
        7 first: first=QX/block last=/block host=QX other= range=/2/2/Backward/Backward saved=5/5 identity=False/False
        8 range: first=QX/block last=/block host=QX other= range=X/2/3/Backward/Forward saved=5/5 identity=False/False
        returned
        after: first=QX/block last=/block host=QX other= range=X/2/3/Backward/Forward saved=5/5 identity=False/False
        CASE first-empty/host/X/last/setlast
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter setlast
        2 last: first=/block last=Q/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        leave setlast
        3 host: first=/block last=Q/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        4 host: first=/block last=Q/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        5 first: first=X/block last=Q/block host=X other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        6 range: first=X/block last=Q/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        returned
        after: first=X/block last=Q/block host=X other= range=X/1/2/Backward/Forward saved=4/4 identity=False/False
        CASE first-empty/host/X/last/setrange
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter setrange
        2 host: first=/block last=/block host=Q other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        3 first: first=Q/block last=/block host=Q other= range=/1/1/Backward/Backward saved=4/4 identity=False/False
        leave setrange
        4 host: first=Q/block last=/block host=Q other= range=Q/1/2/Backward/Forward saved=4/4 identity=False/False
        5 host: first=Q/block last=/block host=XQ other= range=/1/1/Backward/Backward saved=5/5 identity=False/False
        6 first: first=XQ/block last=/block host=XQ other= range=/1/1/Backward/Backward saved=5/5 identity=False/False
        7 range: first=XQ/block last=/block host=XQ other= range=X/1/2/Backward/Forward saved=5/5 identity=False/False
        returned
        after: first=XQ/block last=/block host=XQ other= range=X/1/2/Backward/Forward saved=5/5 identity=False/False
        CASE first-empty/host/X/last/movefirst
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter movefirst
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        leave movefirst
        3 host: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        4 host: first=/other last=/block host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        5 last: first=/other last=X/block host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        6 range: first=/other last=X/block host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        returned
        after: first=/other last=X/block host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE first-empty/host/X/last/movelast
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter movelast
        2 host: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        leave movelast
        3 host: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        4 host: first=/block last=/other host=X other= range=/1/1/Backward/Backward saved=3/3 identity=False/False
        5 first: first=X/block last=/other host=X other= range=/1/1/Backward/Backward saved=3/3 identity=False/False
        6 range: first=X/block last=/other host=X other= range=X/1/2/Backward/Forward saved=3/3 identity=False/False
        returned
        after: first=X/block last=/other host=X other= range=X/1/2/Backward/Forward saved=3/3 identity=False/False
        CASE last-empty/host/X/first/setfirst
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter setfirst
        2 first: first=Q/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        leave setfirst
        3 host: first=Q/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        4 host: first=Q/block last=/block host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        5 first: first=X/block last=/block host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        6 range: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        returned
        after: first=X/block last=/block host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE last-empty/host/X/first/setlast
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter setlast
        2 host: first=/block last=Q/block host=Q other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 last: first=/block last=Q/block host=Q other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        4 last: first=/block last=Q/block host=Q other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        leave setlast
        5 host: first=/block last=Q/block host=Q other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        6 host: first=/block last=Q/block host=XQ other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        7 first: first=X/block last=Q/block host=XQ other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        8 range: first=X/block last=Q/block host=XQ other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        returned
        after: first=X/block last=Q/block host=XQ other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        CASE last-empty/host/X/first/setrange
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter setrange
        2 host: first=/block last=/block host=Q other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        leave setrange
        3 host: first=/block last=/block host=Q other= range=Q/1/2/Backward/Forward saved=1/2 identity=False/False
        4 host: first=/block last=/block host=XQ other= range=/1/1/Backward/Backward saved=1/3 identity=False/False
        5 first: first=XQ/block last=/block host=XQ other= range=/1/1/Backward/Backward saved=1/3 identity=False/False
        6 range: first=XQ/block last=/block host=XQ other= range=X/1/2/Backward/Forward saved=1/3 identity=False/False
        returned
        after: first=XQ/block last=/block host=XQ other= range=X/1/2/Backward/Forward saved=1/3 identity=False/False
        CASE last-empty/host/X/first/movefirst
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter movefirst
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        leave movefirst
        3 host: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        4 host: first=/other last=/block host=X other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        5 last: first=/other last=X/block host=X other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        6 range: first=/other last=X/block host=X other= range=X/1/2/Backward/Forward saved=0/0 identity=False/False
        returned
        after: first=/other last=X/block host=X other= range=X/1/2/Backward/Forward saved=0/0 identity=False/False
        CASE last-empty/host/X/first/movelast
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter movelast
        2 host: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        leave movelast
        3 host: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        4 host: first=/block last=/other host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        5 first: first=X/block last=/other host=X other= range=/1/1/Backward/Backward saved=1/2 identity=False/False
        6 range: first=X/block last=/other host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        returned
        after: first=X/block last=/other host=X other= range=X/1/2/Backward/Forward saved=1/2 identity=False/False
        """;

    /// <summary>The replacement field in a fixed native special-case header.</summary>
    private const int ValueColumn = 2;

    /// <summary>The callback field in a fixed native special-case header.</summary>
    private const int TriggerColumn = 3;

    /// <summary>The action field in a fixed native special-case header.</summary>
    private const int ActionColumn = 4;

    /// <summary>The distinct native collapsed trailing-empty caret failure cases.</summary>
    private const string CaretCases = """
        CASE False/X/0
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        1 first: first=abX/block last=/block host= other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        2 range: first=abX/block last=/block host= other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        returned
        after: first=abX/block last=/block host= other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        CASE False/X/1
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        1 first: first=abX/block last=/block host= other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        2 range: first=abX/block last=/block host= other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=abX/block last=/block host= other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        CASE False/X/2
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        1 first: first=abX/block last=/block host= other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        2 range: first=abX/block last=/block host= other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=abX/block last=/block host= other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        CASE True/X/1
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        1 host: first=ab/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        2 range: first=ab/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=ab/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        CASE True/X/2
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        1 host: first=ab/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        2 first: first=abX/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        3 range: first=abX/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=abX/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        CASE True/X/3
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        1 host: first=ab/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        2 first: first=abX/block last=/block host=abX other= range=/3/3/Backward/Backward saved=6/6 identity=False/False
        3 range: first=abX/block last=/block host=abX other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        caught=InvalidOperationException/True
        after: first=abX/block last=/block host=abX other= range=X/3/4/Backward/Forward saved=6/6 identity=False/False
        CASE False/empty/0
        before: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        returned
        after: first=ab/block last=/block host= other= range=/5/5/Backward/Backward saved=5/5 identity=True/True
        """;

    /// <summary>The failing callback column in a caret oracle header.</summary>
    private const int CaretFailureColumn = 2;

    /// <summary>The fixed native case separator.</summary>
    private const string CaseMarker = "CASE ";

    /// <summary>The absence of callback reentry.</summary>
    private const string NoAction = "none";

    /// <summary>The native empty-replacement run transfer callback matrix.</summary>
    private const string MoveCases = """
        CASE first-empty/last/movefirst/true
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter movefirst
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        leave movefirst
        3 host: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        4 range: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        returned
        after: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first-empty/last/movefirst/false
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter movefirst
        leave movefirst
        2 range: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        returned
        after: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE first-empty/last/movelast/true
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter movelast
        2 host: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        leave movelast
        3 host: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        4 range: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        returned
        after: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first-empty/last/movelast/false
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter movelast
        leave movelast
        2 range: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        returned
        after: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=2/2 identity=False/False
        CASE first-empty/last/moveboth/true
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter moveboth
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        3 host: first=/other last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave moveboth
        4 host: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 range: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        CASE first-empty/last/moveboth/false
        before: first=/block last=cd/block host= other= range=cd/3/5/Backward/Forward saved=3/5 identity=True/True
        1 last: first=/block last=/block host= other= range=/3/3/Backward/Backward saved=3/3 identity=True/False
        enter moveboth
        leave moveboth
        2 range: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        CASE last-empty/first/movefirst/true
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter movefirst
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        leave movefirst
        3 host: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        4 range: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE last-empty/first/movefirst/false
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter movefirst
        leave movefirst
        2 range: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/other last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        CASE last-empty/first/movelast/true
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter movelast
        2 host: first=/block last=/null host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        leave movelast
        3 host: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        4 range: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        returned
        after: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE last-empty/first/movelast/false
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter movelast
        leave movelast
        2 range: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        returned
        after: first=/block last=/other host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        CASE last-empty/first/moveboth/true
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter moveboth
        2 host: first=/null last=/block host= other= range=/1/1/Backward/Backward saved=0/0 identity=False/False
        3 host: first=/other last=/null host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        leave moveboth
        4 host: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        5 range: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        CASE last-empty/first/moveboth/false
        before: first=ab/block last=/block host= other= range=ab/1/3/Backward/Forward saved=1/3 identity=True/True
        1 first: first=/block last=/block host= other= range=/1/1/Backward/Backward saved=1/1 identity=True/False
        enter moveboth
        leave moveboth
        2 range: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        returned
        after: first=/other last=/other host= other= range=/0/0/Backward/Backward saved=0/0 identity=False/False
        """;

    /// <summary>The action column in a run transfer header.</summary>
    private const int MoveActionColumn = 2;

    /// <summary>The layout column in a run transfer header.</summary>
    private const int MoveMeasuredColumn = 3;
}
