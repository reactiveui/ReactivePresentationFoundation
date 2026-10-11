// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Contains the native recovery-transfer traces.</summary>
public sealed partial class TextBlockInlineParentPublicationParityTests
{
    /// <summary>The native TransferSuccess trace.</summary>
    private const string TransferSuccess = """
        before: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=False destFirst=False destCount=0 destText=[]
        before pointers: savedHost=[] savedDest=[] savedItem=[S] currentItem=[S] savedElement=[S] currentHost=[] currentDest=[]
        before compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=0 hostStart/currentItemStart=Argume↪
        ntException destStart/currentItemStart=ArgumentException
        event1-host: parent=null hostContains=True hostFirst=True hostCount=1 hostText=[S] destContains=False destFirst=False destCount=0 destText=[]
        event1-host pointers: savedHost=[S] savedDest=[] savedItem=[] currentItem=[S] savedElement=[] currentHost=[S] currentDest=[]
        event1-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=-1 destStart/currentItemStart=ArgumentException
        host throwing
        host caught=InvalidOperationException expected=True
        after-host: parent=null hostContains=True hostFirst=True hostCount=1 hostText=[S] destContains=False destFirst=False destCount=0 destText=[]
        after-host pointers: savedHost=[S] savedDest=[] savedItem=[] currentItem=[S] savedElement=[] currentHost=[S] currentDest=[]
        after-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cur↪
        rentItemStart=-1 destStart/currentItemStart=ArgumentException
        event2-host: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[]
        event2-host pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        event2-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=ArgumentException destStart/currentItemStart=-1
        event3-dest: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[S]
        event3-dest pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        event3-dest compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=ArgumentException destStart/currentItemStart=-1
        dest add returned
        after-dest: parent=dest hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[S]
        after-dest pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        after-dest compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cur↪
        rentItemStart=ArgumentException destStart/currentItemStart=-1
        """;

    /// <summary>The native TransferHostFailure trace.</summary>
    private const string TransferHostFailure = """
        before: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=False destFirst=False destCount=0 destText=[]
        before pointers: savedHost=[] savedDest=[] savedItem=[S] currentItem=[S] savedElement=[S] currentHost=[] currentDest=[]
        before compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=0 hostStart/currentItemStart=Argume↪
        ntException destStart/currentItemStart=ArgumentException
        event1-host: parent=null hostContains=True hostFirst=True hostCount=1 hostText=[S] destContains=False destFirst=False destCount=0 destText=[]
        event1-host pointers: savedHost=[S] savedDest=[] savedItem=[] currentItem=[S] savedElement=[] currentHost=[S] currentDest=[]
        event1-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=-1 destStart/currentItemStart=ArgumentException
        host throwing
        host caught=InvalidOperationException expected=True
        after-host: parent=null hostContains=True hostFirst=True hostCount=1 hostText=[S] destContains=False destFirst=False destCount=0 destText=[]
        after-host pointers: savedHost=[S] savedDest=[] savedItem=[] currentItem=[S] savedElement=[] currentHost=[S] currentDest=[]
        after-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cur↪
        rentItemStart=-1 destStart/currentItemStart=ArgumentException
        event2-host: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[]
        event2-host pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        event2-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=ArgumentException destStart/currentItemStart=-1
        transfer host throwing
        dest caught=InvalidOperationException transfer host
        after-dest: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[]
        after-dest pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        after-dest compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cur↪
        rentItemStart=ArgumentException destStart/currentItemStart=-1
        """;

    /// <summary>The native TransferDestinationFailure trace.</summary>
    private const string TransferDestinationFailure = """
        before: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=False destFirst=False destCount=0 destText=[]
        before pointers: savedHost=[] savedDest=[] savedItem=[S] currentItem=[S] savedElement=[S] currentHost=[] currentDest=[]
        before compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=0 hostStart/currentItemStart=Argume↪
        ntException destStart/currentItemStart=ArgumentException
        event1-host: parent=null hostContains=True hostFirst=True hostCount=1 hostText=[S] destContains=False destFirst=False destCount=0 destText=[]
        event1-host pointers: savedHost=[S] savedDest=[] savedItem=[] currentItem=[S] savedElement=[] currentHost=[S] currentDest=[]
        event1-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=-1 destStart/currentItemStart=ArgumentException
        host throwing
        host caught=InvalidOperationException expected=True
        after-host: parent=null hostContains=True hostFirst=True hostCount=1 hostText=[S] destContains=False destFirst=False destCount=0 destText=[]
        after-host pointers: savedHost=[S] savedDest=[] savedItem=[] currentItem=[S] savedElement=[] currentHost=[S] currentDest=[]
        after-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cur↪
        rentItemStart=-1 destStart/currentItemStart=ArgumentException
        event2-host: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[]
        event2-host pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        event2-host compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=ArgumentException destStart/currentItemStart=-1
        event3-dest: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[S]
        event3-dest pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        event3-dest compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cu↪
        rrentItemStart=ArgumentException destStart/currentItemStart=-1
        transfer dest throwing
        dest caught=InvalidOperationException transfer dest
        after-dest: parent=null hostContains=False hostFirst=False hostCount=0 hostText=[] destContains=True destFirst=True destCount=1 destText=[S]
        after-dest pointers: savedHost=[] savedDest=[S] savedItem=[] currentItem=[S] savedElement=[] currentHost=[] currentDest=[S]
        after-dest compares: savedHostStart/itemStart=ArgumentException savedDestStart/itemStart=ArgumentException savedItemStart/currentItemStart=ArgumentException hostStart/cur↪
        rentItemStart=ArgumentException destStart/currentItemStart=-1
        """;
}
