// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks duplicate directive diagnostics against the pinned WPF writer source.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Duplicate construction directives retain their identity and current source location.</summary>
    /// <returns>The assertion task.</returns>
    /// <remarks>WPF Logic_DuplicatePropertyCheck applies ctx.WithLineInfo to XamlDuplicateMemberException.</remarks>
    [Test]
    public async Task DuplicateFactoryDirectivePreservesCoordinatesAndIdentity()
    {
        const int firstLine = 11;
        const int firstPosition = 3;
        const int duplicateLine = 27;
        const int duplicatePosition = 13;
        using var writer = new XamlObjectWriter(new());
        var type = writer.SchemaContext.GetXamlType(typeof(ParamsFactoryRoot));
        writer.WriteStartObject(type);
        writer.SetLineInfo(firstLine, firstPosition);
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(ParamsFactoryRoot.Create));
        writer.WriteEndMember();
        writer.SetLineInfo(duplicateLine, duplicatePosition);
        try
        {
            var error = await Assert.That(() => writer.WriteStartMember(XamlLanguage.FactoryMethod)).Throws<XamlDuplicateMemberException>();
            await Assert.That(error!.LineNumber).IsEqualTo(duplicateLine);
            await Assert.That(error.LinePosition).IsEqualTo(duplicatePosition);
            await Assert.That(error.DuplicateMember).IsSameReferenceAs(XamlLanguage.FactoryMethod);
            await Assert.That(error.ParentType).IsSameReferenceAs(type);
            await Assert.That(error.InnerException).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }
}
