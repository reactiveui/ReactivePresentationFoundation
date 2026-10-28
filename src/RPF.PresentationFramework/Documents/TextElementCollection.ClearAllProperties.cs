// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Coalesces inline owners while preserving connected character positions.</summary>
public partial class TextElementCollection<TextElementType>
    where TextElementType : TextElement
{
    /// <summary>Transfers adjoining run text into its surviving first owner.</summary>
    /// <param name="index">The index value.</param>
    internal void MergeResetRuns(int index)
    {
        var first = (Run)(TextElement)this[index];
        var second = (Run)(TextElement)this[index + 1];
        var document = first.RootDocument ?? throw new InvalidOperationException("The run has no document.");
        document.PrepareResetRunMerge(first, second);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        document.BeginMutation();
        try
        {
            Items.RemoveAt(index + 1);
            second.SetContainerParentWithoutNotification(null);
            first.MergeResetText(second);
            PublishEditingParentChange(second, ref failure);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                FinishChange(document);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }
}
