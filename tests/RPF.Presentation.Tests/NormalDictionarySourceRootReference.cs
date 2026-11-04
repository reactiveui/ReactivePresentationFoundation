// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Exposes the actual loaded dictionary so source storage and collection sharing can be observed.</summary>
public sealed class NormalDictionarySourceRootReference : MarkupExtension
{
    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        serviceProvider.GetService(typeof(IRootObjectProvider)) is IRootObjectProvider provider
            ? provider.RootObject
            : throw new InvalidOperationException("The source reader did not provide its root object.");
}
