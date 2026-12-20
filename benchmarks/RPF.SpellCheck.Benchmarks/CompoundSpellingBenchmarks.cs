// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;

namespace RPF.SpellCheck.Benchmarks;

/// <summary>Measures checking and suggestions of the Hunspell engine over a generated compound dictionary.</summary>
public class CompoundSpellingBenchmarks
{
    /// <summary>The number of words a check benchmark checks.</summary>
    private const int Checks = 256;

    /// <summary>The number of words a suggestion benchmark makes suggestions for.</summary>
    private const int Suggestions = 4;

    /// <summary>The workload.</summary>
    private CompoundSpellingWorkload? _workload;

    /// <summary>Gets or sets the number of words of the list.</summary>
    [Params(1_000, 20_000)]
    public int Stems { get; set; }

    /// <summary>Registers the dictionary.</summary>
    [GlobalSetup]
    public void Setup() => _workload = CompoundSpellingWorkload.Create(Stems);

    /// <summary>Removes the dictionary.</summary>
    [GlobalCleanup]
    public void Cleanup() => _workload?.Dispose();

    /// <summary>Checks correct words: words of the list, plurals and compound words.</summary>
    /// <returns>The number of correct words.</returns>
    [Benchmark(OperationsPerInvoke = Checks)]
    public int CheckCorrect() => Count(_workload!.CorrectWords);

    /// <summary>Checks misspelled words, which fail every lookup and the compound search.</summary>
    /// <returns>The number of correct words.</returns>
    [Benchmark(OperationsPerInvoke = Checks)]
    public int CheckMisspelled() => Count(_workload!.MisspelledWords);

    /// <summary>Finds the suggestions for misspelled compound words.</summary>
    /// <returns>The number of suggestions.</returns>
    [Benchmark(OperationsPerInvoke = Suggestions)]
    public int SuggestCompound()
    {
        var workload = _workload!;
        var words = workload.SuggestionWords;
        var total = 0;
        for (var index = 0; index < words.Length; index++)
        {
            total += workload.Suggest(words[index]).Count;
        }

        return total;
    }

    /// <summary>Checks words.</summary>
    /// <param name="words">The words.</param>
    /// <returns>The number of correct words.</returns>
    private int Count(string[] words)
    {
        var workload = _workload!;
        var correct = 0;
        for (var index = 0; index < words.Length; index++)
        {
            correct += workload.IsCorrect(words[index]) ? 1 : 0;
        }

        return correct;
    }
}
