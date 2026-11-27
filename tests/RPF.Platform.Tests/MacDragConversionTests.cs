// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the conversion of drag operations, modifier keys and pasteboard types of macOS drags, which needs no AppKit APIs.</summary>
public sealed class MacDragConversionTests
{
    /// <summary>The mask the source of a drag from Finder reports.</summary>
    private const ulong FinderMask = MacDragOperations.Copy | MacDragOperations.Link | MacDragOperations.Generic | MacDragOperations.Move;

    /// <summary>The operations of a source map to the effects a target may apply.</summary>
    /// <param name="mask">The operation mask.</param>
    /// <param name="expected">The effects.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(MacDragOperations.None, DragDropEffects.None)]
    [Arguments(MacDragOperations.Copy, DragDropEffects.Copy)]
    [Arguments(MacDragOperations.Move, DragDropEffects.Move)]
    [Arguments(MacDragOperations.Link, DragDropEffects.Link)]
    [Arguments(MacDragOperations.Generic, DragDropEffects.Copy | DragDropEffects.Move)]
    [Arguments(MacDragOperations.Every, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link)]
    public async Task OperationsMapToEffects(ulong mask, DragDropEffects expected) =>
        await Assert.That(MacDragOperations.ToEffects(mask)).IsEqualTo(expected);

    /// <summary>The effect a target applies becomes one operation the source allows, move first.</summary>
    /// <param name="effect">The effect.</param>
    /// <param name="mask">The operations the source allows.</param>
    /// <param name="expected">The operation of the answer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(DragDropEffects.Copy | DragDropEffects.Move, FinderMask, MacDragOperations.Move)]
    [Arguments(DragDropEffects.Copy | DragDropEffects.Move, MacDragOperations.Copy, MacDragOperations.Copy)]
    [Arguments(DragDropEffects.Link, FinderMask, MacDragOperations.Link)]
    [Arguments(DragDropEffects.Move, MacDragOperations.Generic, MacDragOperations.Generic)]
    [Arguments(DragDropEffects.Move, MacDragOperations.Copy, MacDragOperations.None)]
    [Arguments(DragDropEffects.None, FinderMask, MacDragOperations.None)]
    public async Task EffectBecomesOneAllowedOperation(DragDropEffects effect, ulong mask, ulong expected) =>
        await Assert.That(MacDragOperations.ToOperation(effect, mask)).IsEqualTo(expected);

    /// <summary>The effects a drag source allows map to the operations offered to the destination.</summary>
    /// <param name="effects">The effects.</param>
    /// <param name="expected">The mask.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(DragDropEffects.None, MacDragOperations.None)]
    [Arguments(DragDropEffects.Copy, MacDragOperations.Copy)]
    [Arguments(DragDropEffects.Copy | DragDropEffects.Move, MacDragOperations.Copy | MacDragOperations.Move)]
    [Arguments(DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link, MacDragOperations.Copy | MacDragOperations.Move | MacDragOperations.Link)]
    [Arguments(DragDropEffects.All, MacDragOperations.Copy | MacDragOperations.Move)]
    public async Task EffectsMapToTheMaskOfASource(DragDropEffects effects, ulong expected) =>
        await Assert.That(MacDragOperations.ToMask(effects)).IsEqualTo(expected);

    /// <summary>The operation a destination performed becomes the effect the source reports.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="expected">The effect.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(MacDragOperations.None, DragDropEffects.None)]
    [Arguments(MacDragOperations.Copy, DragDropEffects.Copy)]
    [Arguments(MacDragOperations.Generic, DragDropEffects.Copy)]
    [Arguments(MacDragOperations.Move, DragDropEffects.Move)]
    [Arguments(MacDragOperations.Delete, DragDropEffects.Move)]
    [Arguments(MacDragOperations.Link, DragDropEffects.Link)]
    public async Task PerformedOperationBecomesTheEffect(ulong operation, DragDropEffects expected) =>
        await Assert.That(MacDragOperations.ToEffect(operation)).IsEqualTo(expected);

    /// <summary>Modifier keys and buttons map to the key states of the drag events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModifiersAndButtonsMapToKeyStates()
    {
        var all = MacDragKeyStates.From(MacDragKeyStates.ShiftFlag | MacDragKeyStates.ControlFlag | MacDragKeyStates.OptionFlag, MacDragKeyStates.LeftButton);
        var right = MacDragKeyStates.From(0, MacDragKeyStates.RightButton);

        using (Assert.Multiple())
        {
            await Assert.That(all).IsEqualTo(DragDropKeyStates.LeftMouseButton | DragDropKeyStates.ShiftKey | DragDropKeyStates.ControlKey | DragDropKeyStates.AltKey);
            await Assert.That(right).IsEqualTo(DragDropKeyStates.RightMouseButton);
        }
    }

    /// <summary>A drag that reports no button is taken as a drag with the left button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoReportedButtonMeansTheLeftButton() =>
        await Assert.That(MacDragKeyStates.From(0, 0)).IsEqualTo(DragDropKeyStates.LeftMouseButton);

    /// <summary>The pasteboard types of a drag give the formats of the host, each once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasteboardTypesGiveFormats()
    {
        var formats = MacDragFormats.FormatsOf([MacDragFormats.TiffType, MacDragFormats.TextType, MacDragFormats.PngType, MacDragFormats.FileUrlType, "dyn.unknown"]);

        await Assert.That(formats).IsEquivalentTo([MacDragFormats.FileDropFormat, MacDragFormats.UnicodeTextFormat, MacDragFormats.BitmapFormat]);
    }

    /// <summary>A window registers the types of the files, text, HTML, rich text and images.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredTypesCoverTheStandardTypes() =>
        await Assert.That(MacDragFormats.RegisteredTypes).Contains(MacDragFormats.FileUrlType)
            .And.Contains(MacDragFormats.TextType).And.Contains(MacDragFormats.HtmlType).And.Contains(MacDragFormats.RtfType)
            .And.Contains(MacDragFormats.TiffType).And.Contains(MacDragFormats.PngType);

    /// <summary>The standard formats have their standard type and other formats keep their name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormatsHaveTheirTypes()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacDragFormats.TypeOf(MacDragFormats.UnicodeTextFormat)).IsEqualTo(MacDragFormats.TextType);
            await Assert.That(MacDragFormats.TypeOf(MacDragFormats.TextFormat)).IsEqualTo(MacDragFormats.TextType);
            await Assert.That(MacDragFormats.TypeOf(MacDragFormats.FileDropFormat)).IsEqualTo(MacDragFormats.FileUrlType);
            await Assert.That(MacDragFormats.TypeOf("com.example.custom")).IsEqualTo("com.example.custom");
        }
    }
}
