// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/XpsFontSubsetter.cs.
namespace System.Windows.Xps.Serialization;

/// <summary>Decides when the font subsets of a serialized document are complete: after a number of pages or documents, or at the end of the sequence.</summary>
internal sealed class XpsFontSubsetter
{
    /// <summary>Stores the part boundary at which the font subsets are committed.</summary>
    private FontSubsetterCommitPolicies _commitPolicy = FontSubsetterCommitPolicies.CommitEntireSequence;

    /// <summary>Stores the number of pages or documents after which the font subsets are committed.</summary>
    private int _commitCountPolicy = 1;

    /// <summary>Stores the number of boundaries passed since the last commit.</summary>
    private int _currentCommitCount;

    /// <summary>Sets the part boundary at which the font subsets are committed.</summary>
    /// <param name="policy">The boundary.</param>
    /// <exception cref="ArgumentOutOfRangeException">The whole sequence is chosen while the count is not one.</exception>
    internal void SetSubsetCommitPolicy(FontSubsetterCommitPolicies policy)
    {
        if (policy == FontSubsetterCommitPolicies.CommitEntireSequence && _commitCountPolicy != 1)
        {
            throw new ArgumentOutOfRangeException(nameof(policy), XpsSerializationMessages.SequenceCountMustBeOne);
        }

        _commitPolicy = policy;
    }

    /// <summary>Sets the number of pages or documents after which the font subsets are committed.</summary>
    /// <param name="commitCount">The number of boundaries.</param>
    /// <exception cref="ArgumentOutOfRangeException">The count is less than one, or not one while the whole sequence is chosen.</exception>
    internal void SetSubsetCommitCountPolicy(int commitCount)
    {
        if (_commitPolicy == FontSubsetterCommitPolicies.CommitEntireSequence && commitCount != 1)
        {
            throw new ArgumentOutOfRangeException(nameof(commitCount), XpsSerializationMessages.SequenceCountMustBeOne);
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(commitCount, 1);
        _commitCountPolicy = commitCount;
    }

    /// <summary>Reports that a page, a document or the sequence is complete.</summary>
    /// <param name="signal">The boundary that was reached.</param>
    /// <returns>Whether the font subsets are complete at this boundary.</returns>
    internal bool CommitFontSubsetsSignal(FontSubsetterCommitPolicies signal)
    {
        if (signal < _commitPolicy)
        {
            return false;
        }

        if (signal == _commitPolicy)
        {
            _currentCommitCount++;
            if (_currentCommitCount % _commitCountPolicy != 0)
            {
                return false;
            }
        }

        _currentCommitCount = 0;
        return true;
    }
}
