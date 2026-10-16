// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace WhitespaceAttributesValidation;

/// <summary>Public contract tests for the three attributes.</summary>
public sealed class Contracts
{
    /// <summary>Preserves language names and inherited attribute equality.</summary>
    [Test]
    public void PreserveLanguageNames() => ContractChecks.Names();

    /// <summary>Checks marker construction and inherited attribute methods.</summary>
    [Test]
    public void MarkerContracts()
    {
        var assembly = typeof(System.Windows.Markup.XmlLangPropertyAttribute).Assembly;
        var identity = assembly.GetName();
        if (identity.Name != "System.Xaml" || identity.Version != new Version(10, 0, 0, 0)
            || Convert.ToHexStringLower(identity.GetPublicKeyToken()!) != "b77a5c561934e089"
            || assembly.ManifestModule.ModuleVersionId == Guid.Empty)
        {
            throw new InvalidOperationException("The focused tests must execute the intended System.Xaml assembly identity.");
        }

        var evidence = System.Text.Json.JsonSerializer.Serialize(new
        {
            assembly = assembly.FullName,
            location = assembly.Location,
            mvid = assembly.ManifestModule.ModuleVersionId,
            sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(assembly.Location))),
            note = "The coverage collector may instrument this copied runtime DLL temporarily; prelaunch and postrestore hashes bind it to the actor.",
        }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine(evidence);
        var destination = Environment.GetEnvironmentVariable("RPF_WHITESPACE_RUNTIME_EVIDENCE");
        if (destination is not null)
        {
            File.WriteAllText(destination, evidence);
        }

        ContractChecks.Markers();
    }

    /// <summary>Checks inherited and directly declared metadata.</summary>
    [Test]
    public void AttributeInheritance() => ContractChecks.Inheritance();
}
