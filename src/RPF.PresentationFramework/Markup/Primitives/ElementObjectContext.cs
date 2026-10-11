// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Forwards serializer queries to a base context and reports the instance of its markup object.</summary>
internal sealed class ElementObjectContext : ValueSerializerContextWrapper
{
    /// <summary>The markup object whose instance is reported.</summary>
    private readonly ElementMarkupObject _object;

    /// <summary>Initializes a new instance of the <see cref="ElementObjectContext"/> class.</summary>
    /// <param name="obj">The markup object.</param>
    /// <param name="baseContext">The context to forward to, or null.</param>
    internal ElementObjectContext(ElementMarkupObject obj, IValueSerializerContext baseContext)
        : base(baseContext) => _object = obj;

    /// <inheritdoc/>
    public override object Instance => _object.Instance;
}
