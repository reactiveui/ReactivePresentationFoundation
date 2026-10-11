// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies native history preservation for documents stranded by detachment reentry.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class RichTextBoxStrandedHistoryTests
{
    /// <summary>A stranded change reports Clear while preserving populated active undo or redo history.</summary>
    /// <param name="useRedo">Whether the active edit is undone before the stranded mutation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task StrandedMutationPreservesPopulatedHistory(bool useRedo)
    {
        var old = new FlowDocument();
        var editor = new RichTextBox(old) { DataContext = new() };
        var active = new FlowDocument();
        var stranded = new FlowDocument();
        var entered = false;
        old.DataContextChanged += (_, args) =>
        {
            if (args.NewValue is not null || entered)
            {
                return;
            }

            entered = true;
            editor.Document = stranded;
        };
        editor.Document = active;
        editor.AppendText("active edit");
        stranded.Blocks.Add(new Paragraph(new Run("populate stranded")));
        if (useRedo)
        {
            await Assert.That(editor.Undo()).IsTrue();
        }

        var beforeUndo = editor.CanUndo;
        var beforeRedo = editor.CanRedo;
        var beforeText = new TextRange(active.ContentStart, active.ContentEnd).Text;
        var actions = new List<UndoAction>();
        editor.TextChanged += (_, args) => actions.Add(args.UndoAction);
        stranded.Blocks.Add(new Paragraph(new Run("stranded edit")));

        await Assert.That(entered).IsTrue();
        await Assert.That(beforeUndo).IsEqualTo(!useRedo);
        await Assert.That(beforeRedo).IsEqualTo(useRedo);
        await Assert.That(actions.Count).IsEqualTo(1);
        await Assert.That(actions[0]).IsEqualTo(UndoAction.Clear);
        await Assert.That(editor.CanUndo).IsEqualTo(beforeUndo);
        await Assert.That(editor.CanRedo).IsEqualTo(beforeRedo);
        await Assert.That(new TextRange(active.ContentStart, active.ContentEnd).Text).IsEqualTo(beforeText);
        await Assert.That(editor.Document).IsSameReferenceAs(active);
        await Assert.That(stranded.Parent).IsSameReferenceAs(editor);
    }
}
