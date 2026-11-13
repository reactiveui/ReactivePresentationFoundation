// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps.Serialization;

/// <summary>
/// Describes the part of XPS serialization that knows the document types of PresentationFramework. The complete ReachFramework assembly
/// supplies it; the first-stage assembly, which PresentationFramework itself compiles against, has none.
/// </summary>
internal interface IXpsSerializationEngine
{
    /// <summary>Gets a value indicating whether the parts that wrap the saved objects are open.</summary>
    bool IsSimulating { get; }

    /// <summary>Checks an object, opens the parts that wrap it and returns the steps that serialize it.</summary>
    /// <param name="serializedObject">The object to serialize.</param>
    /// <returns>The steps. Each step writes one page; the last one closes the parts that are complete.</returns>
    /// <exception cref="XpsSerializationException">The object is of a kind that cannot be serialized.</exception>
    IEnumerator<bool> BeginSave(object serializedObject);

    /// <summary>Completes the document and the sequence of a batch. Nothing happens outside batch mode or before the first visual is saved.</summary>
    void Commit();

    /// <summary>Sets the number of pages or documents after which the font subsets are committed.</summary>
    /// <param name="countPolicy">The number of pages or documents.</param>
    void SetFontSubsettingCountPolicy(int countPolicy);

    /// <summary>Sets the part boundary at which the font subsets are committed.</summary>
    /// <param name="policy">The boundary.</param>
    void SetFontSubsettingPolicy(FontSubsetterCommitPolicies policy);
}
