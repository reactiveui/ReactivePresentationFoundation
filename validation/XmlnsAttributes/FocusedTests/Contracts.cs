// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace XmlnsAttributesValidation;

/// <summary>Checks namespace mapping behavior against the actual product assembly.</summary>
public sealed class Contracts
{
    /// <summary>Preserves constructor inputs.</summary>
    [Test]
    public void PreserveInputs() => ContractChecks.PreserveInputs();

    /// <summary>Rejects null constructor inputs in the correct order.</summary>
    [Test]
    public void RejectNulls() => ContractChecks.RejectNulls();

    /// <summary>Stores and clears the optional assembly name.</summary>
    [Test]
    public void ChangeAssemblyName() => ContractChecks.ChangeAssemblyName();

    /// <summary>Reflects repeated assembly attributes and their named property values.</summary>
    [Test]
    public void ReadAssemblyMetadata() => ContractChecks.ReadAssemblyMetadata();
}
