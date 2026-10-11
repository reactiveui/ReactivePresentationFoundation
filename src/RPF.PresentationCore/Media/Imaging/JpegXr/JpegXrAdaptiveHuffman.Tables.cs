// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/adapthuff.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Holds the fixed Huffman decode tables and discriminant deltas the adaptive JPEG XR codes switch between.</summary>
internal sealed partial class JpegXrAdaptiveHuffman
{
    /// <summary>The decode table of the four-symbol alphabet.</summary>
    private static readonly short[] Table4 =
    [
        19, 19, 19, 19, 27, 27, 27, 27, 10, 10, 10, 10, 10, 10, 10, 10,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0,
    ];

    /// <summary>The decode tables of the five-symbol alphabet.</summary>
    private static readonly short[][] Table5 =
    [
        [
            28, 28, 36, 36, 19, 19, 19, 19, 10, 10, 10, 10, 10, 10, 10, 10,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            11, 11, 11, 11, 19, 19, 19, 19, 27, 27, 27, 27, 35, 35, 35, 35,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
    ];

    /// <summary>The decode tables of the six-symbol alphabet.</summary>
    private static readonly short[][] Table6 =
    [
        [
            13, 29, 44, 44, 19, 19, 19, 19, 34, 34, 34, 34, 34, 34, 34, 34,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            12, 12, 28, 28, 43, 43, 43, 43, 2, 2, 2, 2, 2, 2, 2, 2,
            18, 18, 18, 18, 18, 18, 18, 18, 34, 34, 34, 34, 34, 34, 34, 34,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            4, 4, 12, 12, 43, 43, 43, 43, 18, 18, 18, 18, 18, 18, 18, 18,
            26, 26, 26, 26, 26, 26, 26, 26, 34, 34, 34, 34, 34, 34, 34, 34,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            5, 13, 36, 36, 43, 43, 43, 43, 18, 18, 18, 18, 18, 18, 18, 18,
            25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25, 25,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
    ];

    /// <summary>The decode tables of the seven-symbol alphabet.</summary>
    private static readonly short[][] Table7 =
    [
        [
            45, 53, 36, 36, 27, 27, 27, 27, 2, 2, 2, 2, 2, 2, 2, 2,
            10, 10, 10, 10, 10, 10, 10, 10, 18, 18, 18, 18, 18, 18, 18, 18,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            -32_736, 37, 28, 28, 19, 19, 19, 19, 10, 10, 10, 10, 10, 10, 10, 10,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            5, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        ],
    ];

    /// <summary>The decode table of the eight-symbol alphabet.</summary>
    private static readonly short[] Table8 =
    [
        53, 21, 28, 28, 11, 11, 11, 11, 43, 43, 43, 43, 59, 59, 59, 59,
        2, 2, 2, 2, 2, 2, 2, 2, 34, 34, 34, 34, 34, 34, 34, 34,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    ];

    /// <summary>The decode tables of the nine-symbol alphabet.</summary>
    private static readonly short[][] Table9 =
    [
        [
            13, 29, 37, 61, 20, 20, 68, 68, 3, 3, 3, 3, 51, 51, 51, 51,
            41, 41, 41, 41, 41, 41, 41, 41, 41, 41, 41, 41, 41, 41, 41, 41,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0,
        ],
        [
            -32_736, 53, 28, 28, 11, 11, 11, 11, 19, 19, 19, 19, 43, 43, 43, 43,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            -32_734, 4, 7, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0,
        ],
    ];

    /// <summary>The decode tables of the twelve-symbol alphabet.</summary>
    private static readonly short[][] Table12 =
    [
        [
            -32_736, 5, 76, 76, 37, 53, 69, 85, 43, 43, 43, 43, 91, 91, 91, 91,
            57, 57, 57, 57, 57, 57, 57, 57, 57, 57, 57, 57, 57, 57, 57, 57,
            -32_734, 1, 2, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            -32_736, 85, 13, 53, 4, 4, 36, 36, 43, 43, 43, 43, 67, 67, 67, 67,
            75, 75, 75, 75, 91, 91, 91, 91, 58, 58, 58, 58, 58, 58, 58, 58,
            2, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            -32_736, 37, 92, 92, 11, 11, 11, 11, 43, 43, 43, 43, 59, 59, 59, 59,
            67, 67, 67, 67, 75, 75, 75, 75, 2, 2, 2, 2, 2, 2, 2, 2,
            -32_734, -32_732, 2, 3, 6, 10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            -32_736, 29, 37, 69, 3, 3, 3, 3, 43, 43, 43, 43, 59, 59, 59, 59,
            75, 75, 75, 75, 91, 91, 91, 91, 10, 10, 10, 10, 10, 10, 10, 10,
            -32_734, 10, 2, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
        ],
        [
            -32_736, 93, 28, 28, 60, 60, 76, 76, 3, 3, 3, 3, 43, 43, 43, 43,
            9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9,
            -32_734, -32_732, -32_730, 2, 4, 8, 6, 10, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0,
        ],
    ];

    /// <summary>The discriminant deltas of the five-symbol alphabet.</summary>
    private static readonly int[] Delta5 = [0, -1, 0, 1, 1];

    /// <summary>The discriminant deltas of the six-symbol alphabet.</summary>
    private static readonly int[] Delta6 =
    [
        -1, 1, 1, 1, 0, 1,
        -2, 0, 0, 2, 0, 0,
        -1, -1, 0, 1, -2, 0,
    ];

    /// <summary>The discriminant deltas of the seven-symbol alphabet.</summary>
    private static readonly int[] Delta7 = [1, 0, -1, -1, -1, -1, -1];

    /// <summary>The discriminant deltas of the nine-symbol alphabet.</summary>
    private static readonly int[] Delta9 = [2, 2, 1, 1, -1, -2, -2, -2, -3];

    /// <summary>The discriminant deltas of the twelve-symbol alphabet.</summary>
    private static readonly int[] Delta12 =
    [
        1, 1, 1, 1, 1, 0, 0, -1, 2, 1, 0, 0,
        2, 2, -1, -1, -1, 0, -2, -1, 0, 0, -2, -1,
        -1, 1, 0, 2, 0, 0, 0, 0, -2, 0, 1, 1,
        0, 1, 0, 1, -2, 0, -1, -1, -2, -1, -2, -2,
    ];

    /// <summary>The number of fixed tables of each alphabet size.</summary>
    private static readonly int[] TableCounts = [0, 0, 0, 0, 1, 2, 4, 2, 2, 2, 0, 0, 5];

    /// <summary>Whether each alphabet size uses a second discriminant.</summary>
    private static readonly bool[] SecondDiscriminant = [false, false, false, false, false, false, true, false, false, false, false, false, true];

    /// <summary>The encoder code tables of the four-symbol alphabet: the symbol count, then a code and length pair per symbol.</summary>
    private static readonly int[] Codes4 =
    [
        4, 1, 1, 1, 2, 0, 3, 1, 3,
    ];

    /// <summary>The encoder code tables of the five-symbol alphabet: the symbol count, then a code and length pair per symbol.</summary>
    private static readonly int[] Codes5 =
    [
        5, 1, 1, 1, 2, 1, 3, 0, 4, 1, 4,
        5, 1, 1, 0, 3, 1, 3, 2, 3, 3, 3,
    ];

    /// <summary>The encoder code tables of the six-symbol alphabet: the symbol count, then a code and length pair per symbol.</summary>
    private static readonly int[] Codes6 =
    [
        6, 1, 1, 0, 5, 1, 3, 1, 5, 1, 2, 1, 4,
        6, 1, 2, 0, 4, 2, 2, 1, 4, 3, 2, 1, 3,
        6, 0, 4, 1, 4, 1, 2, 2, 2, 3, 2, 1, 3,
        6, 0, 5, 1, 5, 1, 2, 1, 1, 1, 4, 1, 3,
    ];

    /// <summary>The encoder code tables of the seven-symbol alphabet: the symbol count, then a code and length pair per symbol.</summary>
    private static readonly int[] Codes7 =
    [
        7, 1, 2, 2, 2, 3, 2, 1, 3, 1, 4, 0, 5, 1, 5,
        7, 1, 1, 1, 2, 1, 3, 1, 4, 1, 5, 0, 6, 1, 6,
    ];

    /// <summary>The encoder code tables of the eight-symbol alphabet: the symbol count, then a code and length pair per symbol.</summary>
    private static readonly int[] Codes8 =
    [
        8, 2, 2, 1, 3, 1, 5, 1, 4, 3, 2, 2, 3, 0, 5, 3, 3,
        8, 1, 3, 2, 3, 1, 4, 3, 3, 4, 3, 5, 3, 0, 4, 3, 2,
    ];

    /// <summary>The encoder code tables of the nine-symbol alphabet: the symbol count, then a code and length pair per symbol.</summary>
    private static readonly int[] Codes9 =
    [
        9, 2, 3, 0, 5, 2, 4, 1, 5, 2, 5, 1, 1, 3, 3, 3, 5, 3, 4,
        9, 1, 1, 1, 3, 2, 3, 1, 4, 1, 6, 3, 3, 1, 5, 0, 7, 1, 7,
    ];

    /// <summary>The encoder code tables of the twelve-symbol alphabet: the symbol count, then a code and length pair per symbol.</summary>
    private static readonly int[] Codes12 =
    [
        12, 1, 5, 1, 6, 0, 7, 1, 7, 4, 5, 2, 3, 5, 5, 1, 1, 6, 5, 1, 4, 7, 5, 3, 3,
        12, 2, 4, 2, 5, 0, 6, 1, 6, 3, 4, 2, 3, 3, 5, 3, 2, 3, 3, 4, 3, 1, 5, 5, 3,
        12, 3, 2, 1, 3, 0, 7, 1, 7, 1, 5, 2, 3, 2, 7, 3, 3, 4, 3, 5, 3, 3, 7, 1, 4,
        12, 1, 3, 3, 2, 0, 7, 1, 5, 2, 5, 2, 3, 1, 7, 3, 3, 3, 5, 4, 3, 1, 6, 5, 3,
        12, 2, 3, 1, 1, 1, 7, 1, 4, 2, 7, 3, 3, 0, 8, 2, 4, 3, 7, 3, 4, 1, 8, 1, 5,
    ];
}
