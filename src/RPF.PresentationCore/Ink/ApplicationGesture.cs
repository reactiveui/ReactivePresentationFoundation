// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

/// <summary>Specifies the available application-specific <c>gesture</c>.</summary>
public enum ApplicationGesture
{
    /// <summary>Recognizes all application-specific gestures.</summary>
    AllGestures = 0,

    /// <summary>Recognizes no application-specific gestures.</summary>
    NoGesture = 61_440,

    /// <summary>Erases content. This gesture must be drawn as a single stroke that has at least three back-and-forth motions.</summary>
    ScratchOut = 61_441,

    /// <summary>Has no suggested semantic behavior or action. The triangle must be drawn in a single stroke, without lifting the pen.</summary>
    Triangle = 61_442,

    /// <summary>
    /// Has no suggested semantic behavior or action. The square can be drawn in one or two strokes.
    /// In one stroke, draw the entire square without lifting the pen. In two strokes, draw three sides
    /// of the square and use another stroke to draw the remaining side. Do not use more than two strokes
    /// to draw the square.
    /// </summary>
    Square = 61_443,

    /// <summary>Has no suggested semantic behavior or action. The star must have exactly five points and be drawn in a single stroke without lifting the pen.</summary>
    Star = 61_444,

    /// <summary>Has no suggested semantic behavior or action. The upward stroke must be twice as long as the smaller downward stroke.</summary>
    Check = 61_445,

    /// <summary>Has no suggested semantic behavior or action. Start the curlicue on the word you intend to cut.</summary>
    Curlicue = 61_456,

    /// <summary>Has no suggested semantic behavior or action. Start the double-curlicue on the word you intend to copy.</summary>
    DoubleCurlicue = 61_457,

    /// <summary>Has no suggested semantic behavior or action. The circle must be drawn in a single stroke without lifting the pen.</summary>
    Circle = 61_472,

    /// <summary>Has no suggested semantic behavior or action. The two circles must overlap each other and be drawn in a single stroke without lifting the pen.</summary>
    DoubleCircle = 61_473,

    /// <summary>Has no suggested semantic behavior or action. The semicircle must be drawn from left to right. The two ends of the semicircle should be as horizontally even as possible.</summary>
    SemicircleLeft = 61_480,

    /// <summary>Has no suggested semantic behavior or action. The semicircle must be drawn from right to left. The two ends of the semicircle should be as horizontally even as possible.</summary>
    SemicircleRight = 61_481,

    /// <summary>Has no suggested semantic behavior or action. Both sides of the chevron must be drawn as equal as possible. The angle must be sharp and end in a point.</summary>
    ChevronUp = 61_488,

    /// <summary>Has no suggested semantic behavior or action. Both sides of the chevron must be drawn as equal as possible. The angle must be sharp and end in a point.</summary>
    ChevronDown = 61_489,

    /// <summary>Has no suggested semantic behavior or action. Both sides of the chevron must be drawn as equal as possible. The angle must be sharp and end in a point.</summary>
    ChevronLeft = 61_490,

    /// <summary>Has no suggested semantic behavior or action. Both sides of the chevron must be drawn as equal as possible. The angle must be sharp and end in a point.</summary>
    ChevronRight = 61_491,

    /// <summary>
    /// Has no suggested semantic behavior or action. The arrow can be drawn in single stroke or in two
    /// strokes where one stroke is the line and the other is the arrow head. Do not use more than two
    /// strokes to draw the arrow.
    /// </summary>
    ArrowUp = 61_496,

    /// <summary>
    /// Has no suggested semantic behavior or action. The arrow can be drawn in single stroke or in two
    /// strokes where one stroke is the line and the other is the arrow head. Do not use more than two
    /// strokes to draw the arrow.
    /// </summary>
    ArrowDown = 61_497,

    /// <summary>
    /// Has no suggested semantic behavior or action. The arrow can be drawn in single stroke or in two
    /// strokes where one stroke is the line and the other is the arrow head. Do not use more than two
    /// strokes to draw the arrow.
    /// </summary>
    ArrowLeft = 61_498,

    /// <summary>
    /// Has no suggested semantic behavior or action. The arrow can be drawn in single stroke or in two
    /// strokes where one stroke is the line and the other is the arrow head. Do not use more than two
    /// strokes to draw the arrow.
    /// </summary>
    ArrowRight = 61_499,

    /// <summary>Has no suggested semantic behavior or action. This gesture must be drawn as a single fast flick in the upward direction.</summary>
    Up = 61_528,

    /// <summary>Has no suggested semantic behavior or action. This gesture must be drawn as a single fast flick in the downward direction.</summary>
    Down = 61_529,

    /// <summary>Specifies a backspace. This gesture must be drawn as a single fast flick to the left.</summary>
    Left = 61_530,

    /// <summary>Signifies a space. This gesture must be drawn as a single fast flick to the right.</summary>
    Right = 61_531,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the up stroke. The two strokes must be as close to each other as possible.
    /// </summary>
    UpDown = 61_536,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the down stroke. The two strokes must be as close to each other as possible.
    /// </summary>
    DownUp = 61_537,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the left stroke. The two sides are as equal in length as possible and at a right angle.
    /// </summary>
    LeftRight = 61_538,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the right stroke. The two strokes must be as close to each other as possible.
    /// </summary>
    RightLeft = 61_539,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the up stroke. The left stroke must be about twice as long as the up stroke,
    /// and the two strokes must be at a right angle.
    /// </summary>
    UpLeftLong = 61_540,

    /// <summary>
    /// Signifies pressing a TAB key. This gesture must be drawn in a single stroke starting with the up
    /// stroke. The right stroke must be about twice as long as the up stroke, and the two strokes must
    /// be at a right angle.
    /// </summary>
    UpRightLong = 61_541,

    /// <summary>
    /// Signifies pressing an ENTER key. This gesture must be drawn in a single stroke starting with the
    /// down stroke. The left stroke is about twice as long as the up stroke, and the two strokes must
    /// be at a right angle.
    /// </summary>
    DownLeftLong = 61_542,

    /// <summary>
    /// Signifies pressing the spacebar. This gesture must be drawn in a single stroke starting with the
    /// down stroke. The right stroke must be about twice as long as the up stroke, and the two strokes
    /// must be at a right angle.
    /// </summary>
    DownRightLong = 61_543,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the up stroke. The two sides must be as equal in length as possible and at a right angle.
    /// </summary>
    UpLeft = 61_544,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the up stroke. The two sides must be as equal in length as possible and at a right angle.
    /// </summary>
    UpRight = 61_545,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the down stroke. The two sides must be as equal in length as possible and at a right angle.
    /// </summary>
    DownLeft = 61_546,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the down stroke. The two sides must be as equal in length as possible and at a right angle.
    /// </summary>
    DownRight = 61_547,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the left stroke. The two sides must be as equal in length as possible and at a right angle.
    /// </summary>
    LeftUp = 61_548,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the left stroke. The two sides are as equal in length as possible and at a right angle.
    /// </summary>
    LeftDown = 61_549,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the right stroke. The two sides must be as equal in length as possible and at a right angle.
    /// </summary>
    RightUp = 61_550,

    /// <summary>
    /// Has no suggested semantic behavior or action. This gesture must be drawn in a single stroke
    /// starting with the right stroke. The two sides must be as equal in length as possible and at a right angle.
    /// </summary>
    RightDown = 61_551,

    /// <summary>Has no suggested semantic behavior or action. The line must be drawn first and then the dot drawn quickly and as close to the line as possible.</summary>
    Exclamation = 61_604,

    /// <summary>Signifies a mouse click. For the least amount of slippage, the tap must be made quickly.</summary>
    Tap = 61_680,

    /// <summary>
    /// Signifies a mouse double-click. The two taps must be made quickly to result in the least amount
    /// of slippage and the least duration between taps. In addition, the taps must be as close to each
    /// other as possible.
    /// </summary>
    DoubleTap = 61_681,
}
