// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text.Json;
using NameCompatibilityFixture;

/// <summary>Runs shared callers on an actual Windows WPF runtime when one is available.</summary>
internal static class ConverterFixtureOracle
{
    private static int Main(string[] args)
    {
        string[] all = ["ThicknessDocumentedStringGrammar", "ThicknessDocumentedLengthUnits", "CornerRadiusDocumentedStringGrammar", "TypeDescriptorFindsFunctionalConverters", "InvariantFiniteStringRoundTrips", "ObserveAcceptedTypesAndErrors", "ObserveCulturesSeparatorsAndContext", "ObserveNullCultureConvenienceCalls"];
        var methods = args.Length == 0 ? all : args;
        var failed = false;
        foreach (var name in methods)
        {
            try
            {
                var method = typeof(KnownSignatureGaps).GetMethod(name, BindingFlags.Public | BindingFlags.Static) ?? throw new MissingMethodException(name);
                var marker = (int)method.Invoke(null, null)!;
                Console.WriteLine(JsonSerializer.Serialize(new { method = name, observed = name.StartsWith("Observe", StringComparison.Ordinal), marker }));
                failed |= marker != 31;
            }
            catch (Exception error)
            {
                var actual = error is TargetInvocationException wrapper && wrapper.InnerException is { } inner ? inner : error;
                Console.WriteLine(JsonSerializer.Serialize(new { method = name, error = actual.GetType().FullName, actual.Message }));
                failed = true;
            }
        }
        return failed ? 1 : 0;
    }
}
