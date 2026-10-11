// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Contains the native nested-recovery traces.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The native NestedRecoverySameHost trace.</summary>
    private const string NestedRecoverySameHost = """
        before: parent=null hostContains=False originalSpanContains=False otherContains=False otherSpanContains=False hostCount=1 originalSpanCount=0 otherCount=1 other↪
        SpanCount=0 host=[] other=[] range=[S]
        host callback: parent=null hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=1↪
         otherSpanCount=0 host=[S] other=[] range=[S]
        saved start=parent=Run,context=Text,text=[S] end=parent=Run,context=ElementEnd,text=[]
        add caught=InvalidOperationException same=True
        after add: parent=null hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=1 oth↪
        erSpanCount=0 host=[S] other=[] range=[S]
        host callback: parent=null hostContains=False originalSpanContains=False otherContains=False otherSpanContains=False hostCount=1 originalSpanCount=0 otherCount=↪
        1 otherSpanCount=0 host=[] other=[] range=[ERR:InvalidCastException]
        host callback: parent=null hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=1↪
         otherSpanCount=0 host=[S] other=[] range=[S]
        recovery returned
        after recovery: parent=host hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=↪
        1 otherSpanCount=0 host=[S] other=[] range=[S]
        saved start=parent=host,context=ElementStart,text=[S] end=parent=host,context=None,text=[] rangeStart=parent=host,context=ElementStart,text=[S] rangeEnd=parent=↪
        host,context=None,text=[]
        saved range=S
        current start=parent=Run,context=Text,text=[S] end=parent=Run,context=ElementEnd,text=[]
        """;

    /// <summary>The native NestedRecoverySameSpan trace.</summary>
    private const string NestedRecoverySameSpan = """
        before: parent=null hostContains=False originalSpanContains=False otherContains=False otherSpanContains=False hostCount=1 originalSpanCount=0 otherCount=1 other↪
        SpanCount=0 host=[] other=[] range=[S]
        host callback: parent=null hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=1↪
         otherSpanCount=0 host=[S] other=[] range=[S]
        saved start=parent=Run,context=Text,text=[S] end=parent=Run,context=ElementEnd,text=[]
        add caught=InvalidOperationException same=True
        after add: parent=null hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=1 oth↪
        erSpanCount=0 host=[S] other=[] range=[S]
        host callback: parent=null hostContains=False originalSpanContains=False otherContains=False otherSpanContains=False hostCount=1 originalSpanCount=0 otherCount=↪
        1 otherSpanCount=0 host=[] other=[] range=[ERR:InvalidCastException]
        host callback: parent=null hostContains=False originalSpanContains=True otherContains=False otherSpanContains=False hostCount=1 originalSpanCount=1 otherCount=1↪
         otherSpanCount=0 host=[S] other=[] range=[S]
        recovery returned
        after recovery: parent=originalSpan hostContains=False originalSpanContains=True otherContains=False otherSpanContains=False hostCount=1 originalSpanCount=1 oth↪
        erCount=1 otherSpanCount=0 host=[S] other=[] range=[S]
        saved start=parent=host,context=None,text=[] end=parent=host,context=None,text=[] rangeStart=parent=host,context=None,text=[] rangeEnd=parent=host,context=None,text=[]
        saved range=
        current start=parent=Run,context=Text,text=[S] end=parent=Run,context=ElementEnd,text=[]
        """;

    /// <summary>The native NestedRecoveryOtherSpan trace.</summary>
    private const string NestedRecoveryOtherSpan = """
        before: parent=null hostContains=False originalSpanContains=False otherContains=False otherSpanContains=False hostCount=1 originalSpanCount=0 otherCount=1 other↪
        SpanCount=0 host=[] other=[] range=[S]
        host callback: parent=null hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=1↪
         otherSpanCount=0 host=[S] other=[] range=[S]
        saved start=parent=Run,context=Text,text=[S] end=parent=Run,context=ElementEnd,text=[]
        add caught=InvalidOperationException same=True
        after add: parent=null hostContains=True originalSpanContains=False otherContains=False otherSpanContains=False hostCount=2 originalSpanCount=0 otherCount=1 oth↪
        erSpanCount=0 host=[S] other=[] range=[S]
        host callback: parent=null hostContains=False originalSpanContains=False otherContains=False otherSpanContains=True hostCount=1 originalSpanCount=0 otherCount=1↪
         otherSpanCount=1 host=[] other=[] range=[S]
        other callback: parent=null hostContains=False originalSpanContains=False otherContains=False otherSpanContains=True hostCount=1 originalSpanCount=0 otherCount=↪
        1 otherSpanCount=1 host=[] other=[S] range=[S]
        recovery returned
        after recovery: parent=otherSpan hostContains=False originalSpanContains=False otherContains=False otherSpanContains=True hostCount=1 originalSpanCount=0 otherC↪
        ount=1 otherSpanCount=1 host=[] other=[S] range=[S]
        saved start=parent=host,context=None,text=[] end=parent=host,context=None,text=[] rangeStart=parent=host,context=None,text=[] rangeEnd=parent=host,context=None,text=[]
        saved range=
        current start=parent=Run,context=Text,text=[S] end=parent=Run,context=ElementEnd,text=[]
        """;

    /// <summary>The native UnreadSameRead trace.</summary>
    private const string UnreadSameRead = """
        before: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-1: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        initial caught=InvalidOperationException/True
        captured: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        host-2: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        READ-host initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        READ-host savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        READ-host pendingStart=offset=2,parent=host,gravity=Backward,forward=None pendingEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-host rangeStart=offset=2,parent=host,gravity=Backward,forward=None rangeEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-host hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        READ-host itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        host-3: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        READ-host initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        READ-host savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        READ-host pendingStart=offset=2,parent=host,gravity=Backward,forward=ElementStart pendingEnd=offset=5,parent=host,gravity=Forward,forward=None
        READ-host rangeStart=offset=2,parent=host,gravity=Backward,forward=ElementStart rangeEnd=offset=5,parent=host,gravity=Forward,forward=None
        READ-host hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        READ-host itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        recovery returned
        after: parent=host hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        AFTER initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        AFTER savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        AFTER pendingStart=offset=2,parent=host,gravity=Backward,forward=ElementStart pendingEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER rangeStart=offset=2,parent=host,gravity=Backward,forward=ElementStart rangeEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        AFTER itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        """;

    /// <summary>The native UnreadSameUnread trace.</summary>
    private const string UnreadSameUnread = """
        before: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-1: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        initial caught=InvalidOperationException/True
        captured: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        host-2: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-3: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        recovery returned
        after: parent=host hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        AFTER initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        AFTER savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        AFTER pendingStart=offset=2,parent=host,gravity=Backward,forward=ElementStart pendingEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER rangeStart=offset=2,parent=host,gravity=Backward,forward=ElementStart rangeEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        AFTER itemRange=[S]/offset=3,parent=item,gravity=Backward,forward=Text/offset=4,parent=item,gravity=Forward,forward=ElementEnd/id=False/False
        """;

    /// <summary>The native UnreadSameSpanRead trace.</summary>
    private const string UnreadSameSpanRead = """
        before: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-1: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        initial caught=InvalidOperationException/True
        captured: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        host-2: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        READ-host initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        READ-host savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        READ-host pendingStart=offset=2,parent=host,gravity=Backward,forward=None pendingEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-host rangeStart=offset=2,parent=host,gravity=Backward,forward=None rangeEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-host hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        READ-host itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        host-3: parent=null hostContains=False spanContains=True otherSpanContains=False hostCount=1 spanCount=1 otherSpanCount=0 host=[S] other=[]
        READ-host initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        READ-host savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementStart savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementStart
        READ-host pendingStart=offset=5,parent=host,gravity=Backward,forward=None pendingEnd=offset=5,parent=host,gravity=Forward,forward=None
        READ-host rangeStart=offset=5,parent=host,gravity=Backward,forward=None rangeEnd=offset=5,parent=host,gravity=Forward,forward=None
        READ-host hostRange=[]/offset=2,parent=item,gravity=Backward,forward=Text/offset=2,parent=item,gravity=Backward,forward=Text/id=False/False
        READ-host itemRange=[]/offset=2,parent=item,gravity=Backward,forward=Text/offset=2,parent=item,gravity=Backward,forward=Text/id=False/False
        recovery returned
        after: parent=span hostContains=False spanContains=True otherSpanContains=False hostCount=1 spanCount=1 otherSpanCount=0 host=[S] other=[]
        AFTER initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        AFTER savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementStart savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementStart
        AFTER pendingStart=offset=5,parent=host,gravity=Backward,forward=None pendingEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER rangeStart=offset=5,parent=host,gravity=Backward,forward=None rangeEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER hostRange=[]/offset=2,parent=item,gravity=Backward,forward=Text/offset=2,parent=item,gravity=Backward,forward=Text/id=False/False
        AFTER itemRange=[]/offset=2,parent=item,gravity=Backward,forward=Text/offset=2,parent=item,gravity=Backward,forward=Text/id=False/False
        """;

    /// <summary>The native UnreadSameSpanUnread trace.</summary>
    private const string UnreadSameSpanUnread = """
        before: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-1: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        initial caught=InvalidOperationException/True
        captured: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        host-2: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-3: parent=null hostContains=False spanContains=True otherSpanContains=False hostCount=1 spanCount=1 otherSpanCount=0 host=[S] other=[]
        recovery returned
        after: parent=span hostContains=False spanContains=True otherSpanContains=False hostCount=1 spanCount=1 otherSpanCount=0 host=[S] other=[]
        AFTER initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        AFTER savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementStart savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementStart
        AFTER pendingStart=offset=5,parent=host,gravity=Backward,forward=None pendingEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER rangeStart=offset=5,parent=host,gravity=Backward,forward=None rangeEnd=offset=5,parent=host,gravity=Forward,forward=None
        AFTER hostRange=[]/offset=2,parent=item,gravity=Backward,forward=Text/offset=2,parent=item,gravity=Backward,forward=Text/id=False/False
        AFTER itemRange=[]/offset=3,parent=item,gravity=Backward,forward=ElementEnd/offset=3,parent=item,gravity=Backward,forward=ElementEnd/id=False/False
        """;

    /// <summary>The native UnreadOtherSpanRead trace.</summary>
    private const string UnreadOtherSpanRead = """
        before: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-1: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        initial caught=InvalidOperationException/True
        captured: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        host-2: parent=null hostContains=False spanContains=False otherSpanContains=True hostCount=1 spanCount=0 otherSpanCount=1 host=[] other=[]
        READ-host initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        READ-host savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        READ-host pendingStart=offset=2,parent=host,gravity=Backward,forward=None pendingEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-host rangeStart=offset=2,parent=host,gravity=Backward,forward=None rangeEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-host hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        READ-host itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        other-1: parent=null hostContains=False spanContains=False otherSpanContains=True hostCount=1 spanCount=0 otherSpanCount=1 host=[] other=[S]
        READ-other initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        READ-other savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        READ-other pendingStart=offset=2,parent=host,gravity=Backward,forward=None pendingEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-other rangeStart=offset=2,parent=host,gravity=Backward,forward=None rangeEnd=offset=2,parent=host,gravity=Forward,forward=None
        READ-other hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        READ-other itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        recovery returned
        after: parent=otherSpan hostContains=False spanContains=False otherSpanContains=True hostCount=1 spanCount=0 otherSpanCount=1 host=[] other=[S]
        AFTER initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        AFTER savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        AFTER pendingStart=offset=2,parent=host,gravity=Backward,forward=None pendingEnd=offset=2,parent=host,gravity=Forward,forward=None
        AFTER rangeStart=offset=2,parent=host,gravity=Backward,forward=None rangeEnd=offset=2,parent=host,gravity=Forward,forward=None
        AFTER hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        AFTER itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        """;

    /// <summary>The native UnreadOtherSpanUnread trace.</summary>
    private const string UnreadOtherSpanUnread = """
        before: parent=null hostContains=False spanContains=False otherSpanContains=False hostCount=1 spanCount=0 otherSpanCount=0 host=[] other=[]
        host-1: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        initial caught=InvalidOperationException/True
        captured: parent=null hostContains=True spanContains=False otherSpanContains=False hostCount=2 spanCount=0 otherSpanCount=0 host=[S] other=[]
        host-2: parent=null hostContains=False spanContains=False otherSpanContains=True hostCount=1 spanCount=0 otherSpanCount=1 host=[] other=[]
        other-1: parent=null hostContains=False spanContains=False otherSpanContains=True hostCount=1 spanCount=0 otherSpanCount=1 host=[] other=[S]
        recovery returned
        after: parent=otherSpan hostContains=False spanContains=False otherSpanContains=True hostCount=1 spanCount=0 otherSpanCount=1 host=[] other=[S]
        AFTER initialItemStart=ERR:ArgumentException initialItemEnd=ERR:ArgumentException
        AFTER savedHostStart=offset=1,parent=span,gravity=Backward,forward=ElementEnd savedHostEnd=offset=1,parent=span,gravity=Backward,forward=ElementEnd
        AFTER pendingStart=offset=2,parent=host,gravity=Backward,forward=None pendingEnd=offset=2,parent=host,gravity=Forward,forward=None
        AFTER rangeStart=offset=2,parent=host,gravity=Backward,forward=None rangeEnd=offset=2,parent=host,gravity=Forward,forward=None
        AFTER hostRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=True/True
        AFTER itemRange=[]/offset=1,parent=span,gravity=Backward,forward=ElementEnd/offset=1,parent=span,gravity=Backward,forward=ElementEnd/id=False/False
        """;
}
