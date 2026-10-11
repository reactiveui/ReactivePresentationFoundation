// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Presentation.Tests;

/// <summary>Checks native replacement and live sorting of repeated old references.</summary>
[NotInParallel]
public sealed class ListCollectionViewOldDuplicateReplaceTests
{
    /// <summary>Fixed identical native WPF 10 and 11 traces.</summary>
    private static readonly string[] NativeTraces =
    [
        "n=5,key=0,same=False REPLACE Replace:0>0:B,x1,x2,x3,A current=4:A\n A4 \n B-1 \n A-2 Move:4>0:A,B,x1,x2,x3\n B5 Move:1>4:A,x1,x2,x3,B",
        "n=5,key=0,same=True REPLACE Replace:0>0:A,x1,x2,x3,A current=4:A\n A4 Move:0>3:x1,x2,x3,A,A\n B-1 \n A-2 Move:4>0:A,x1,x2,x3,A|Move:4>1:A,A,x1,x2,x3\n B5 ",
        "n=5,key=1,same=False REPLACE Replace:0>0:B,x1,x2,x3,A current=4:A\n A4 \n B-1 \n A-2 Move:4>0:A,B,x1,x2,x3\n B5 Move:1>4:A,x1,x2,x3,B",
        "n=5,key=1,same=True REPLACE Replace:0>0:A,x1,x2,x3,A current=4:A\n A4 Move:0>3:x1,x2,x3,A,A\n B-1 \n A-2 Move:4>0:A,x1,x2,x3,A|Move:4>1:A,A,x1,x2,x3\n B5 ",
        "n=5,key=3,same=False REPLACE Remove:0>-1:x1,x2,x3,A,B|Add:-1>4:x1,x2,x3,A,B current=3:A" +
        "\n A4 Move:3>4:x1,x2,x3,B,A\n B-1 Move:3>0:B,x1,x2,x3,A\n A-2 Move:4>0:A,B,x1,x2,x3\n B5 Move:1>4:A,x1,x2,x3,B",
        "n=5,key=3,same=True REPLACE Replace:0>0:A,x1,x2,x3,A current=4:A\n A4 Move:0>3:x1,x2,x3,A,A\n B-1 \n A-2 Move:4>0:A,x1,x2,x3,A|Move:4>1:A,A,x1,x2,x3\n B5 ",
        "n=65,key=0,same=False REPLACE Replace:0>0:B,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63 current=64:x63\n A4 Move:1>64:B,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A\n B-1 \n A-2 Move:64>0:A,B,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63\n B5 Move:1>64:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,B",
        "n=65,key=0,same=True REPLACE Replace:0>0:A,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63 current=64:x63\n A4 Move:1>64:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A|Move:0>63:x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A,A\n B-1 \n A-2 Move:64>0:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A|Move:64>1:A,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63\n B5 ",
        "n=65,key=1,same=False REPLACE Replace:0>0:B,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63 current=64:x63\n A4 Move:1>64:B,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A\n B-1 \n A-2 Move:64>0:A,B,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63\n B5 Move:1>64:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,B",
        "n=65,key=1,same=True REPLACE Replace:0>0:A,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63 current=64:x63\n A4 Move:1>64:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A|Move:0>63:x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A,A\n B-1 \n A-2 Move:64>0:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A|Move:64>1:A,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63\n B5 ",
        "n=65,key=3,same=False REPLACE Remove:0>-1:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,B|Add:-1>64:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,B current=63:x63\n A4 Move:0>64:x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,B,A\n B-1 Move:63>0:B,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A\n A-2 Move:64>0:A,B,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63\n B5 Move:1>64:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,B",
        "n=65,key=3,same=True REPLACE Replace:0>0:A,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63 current=64:x63\n A4 Move:1>64:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A|Move:0>63:x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A,A\n B-1 \n A-2 Move:64>0:A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63,A|Move:64>1:A,A,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20,x21,x22,x23,x24,x25,x26,x27,x28,x29,x30,x31,x32,x33,x34,x35,x36,x37,x38,x39,x40,x41,x42,x43,x44,x45,x46,x47,x48,x49,x50,x51,x52,x53,x54,x55,x56,x57,x58,x59,x60,x61,x62,x63\n B5 ",
    ];

    /// <summary>Preserves the native occurrence replacement and subsequent live notifications.</summary>
    /// <param name="n">The source population.</param>
    /// <param name="key">The replacement key.</param>
    /// <param name="same">Whether replacement retains the old reference.</param>
    /// <param name="traceIndex">The fixed WPF 10 and 11 receipt index.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(5, 0, false, 0)]
    [Arguments(5, 0, true, 1)]
    [Arguments(5, 1, false, 2)]
    [Arguments(5, 1, true, 3)]
    [Arguments(5, 3, false, 4)]
    [Arguments(5, 3, true, 5)]
    [Arguments(65, 0, false, 6)]
    [Arguments(65, 0, true, 7)]
    [Arguments(65, 1, false, 8)]
    [Arguments(65, 1, true, 9)]
    [Arguments(65, 3, false, 10)]
    [Arguments(65, 3, true, 11)]

    public async Task ReplacesFirstVisibleOldOccurrenceAndPreservesLiveSubscriptions(int n, int key, bool same, int traceIndex)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Capture(n, key, same));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        await Assert.That(await completion.Task).IsEqualTo(NativeTraces[traceIndex]);
    }

    /// <summary>Preserves the native incremental Add after replacement and live sorting.</summary>
    /// <param name="key">The replacement key.</param>
    /// <param name="same">Whether to retain the old reference.</param>
    /// <param name="expected">The native Add receipt.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, false, "Add:-1>1:A,C,x1,x2,x3,B")]
    [Arguments(0, true, "Add:-1>2:A,A,C,x1,x2,x3")]
    [Arguments(1, false, "Add:-1>1:A,C,x1,x2,x3,B")]
    [Arguments(1, true, "Add:-1>2:A,A,C,x1,x2,x3")]
    [Arguments(3, false, "Add:-1>1:A,C,x1,x2,x3,B")]
    [Arguments(3, true, "Add:-1>2:A,A,C,x1,x2,x3")]
    public async Task FollowOnEqualKeyAddPreservesIncrementalNotification(int key, bool same, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                const int sourceCount = 5;
                completion.SetResult(Capture(sourceCount, key, same, true));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        await Assert.That(await completion.Task).IsEqualTo(expected);
    }

    /// <summary>Captures the native replacement and live notification receipt.</summary>
    /// <param name="count">The source count.</param>
    /// <param name="key">The replacement key.</param>
    /// <param name="same">Whether to retain the old reference.</param>
    /// <param name="followOn">Whether to capture a subsequent equal-key Add.</param>
    /// <returns>The receipt.</returns>
    private static string Capture(int count, int key, bool same, bool followOn = false)
    {
        const int firstHighKey = 4;
        const int firstLowKey = -2;
        const int secondHighKey = 5;
        var trace = new List<string>();
        var old = new Row("A", 1);
        var replacement = new Row("B", key);
        var source = new ObservableCollection<Row>();
        for (var index = 0; index < count; index++)
        {
            source.Add(index == 0 || index == count - 1 ? old : new Row($"x{index}", 1));
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        var changes = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, change) =>
            changes.Add($"{change.Action}:{change.OldStartingIndex}>{change.NewStartingIndex}:{Names(view)}");
        _ = view.MoveCurrentToPosition(count - 1);
        source[count - 1] = same ? old : replacement;
        trace.Add($"n={count},key={key},same={same} REPLACE {string.Join("|", changes)} current={view.CurrentPosition}:{view.CurrentItem}");
        changes.Clear();
        old.Key = firstHighKey;
        Pump();
        trace.Add($" A4 {string.Join("|", changes)}");
        changes.Clear();
        replacement.Key = -1;
        Pump();
        trace.Add($" B-1 {string.Join("|", changes)}");
        changes.Clear();
        old.Key = firstLowKey;
        Pump();
        trace.Add($" A-2 {string.Join("|", changes)}");
        changes.Clear();
        replacement.Key = secondHighKey;
        Pump();
        trace.Add($" B5 {string.Join("|", changes)}");
        if (followOn)
        {
            changes.Clear();
            source.Add(new("C", 1));
            return string.Join("|", changes);
        }

        return string.Join("\n", trace);
    }

    /// <summary>Reads the visible identity order.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The identity list.</returns>
    private static string Names(ListCollectionView view)
    {
        var names = new List<string>();
        foreach (Row row in view)
        {
            names.Add(row.Id);
        }

        return string.Join(",", names);
    }

    /// <summary>Processes queued live changes.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Provides an observable key and stable identity.</summary>
    /// <param name="id">The identity.</param>
    /// <param name="key">The initial key.</param>
    private sealed class Row(string id, int key) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the occurrence identity.</summary>
        public string Id => id;

        /// <summary>Gets or sets the live sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;

        /// <inheritdoc/>
        public override string ToString() => id;
    }
}
