// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;

public static class RelativeSourceCaller
{
    public static int Contract()
    {
        Type type = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Border), 1).AncestorType;
        var source = new DerivedSource { Mode = RelativeSourceMode.Self };
        return type == typeof(Border) && ReferenceEquals(source.ProvideValue(new Services()), RelativeSource.Self)
            && new NullableSource().ProvideValue(new Services()) is null ? 31 : 1;
    }

    public static RelativeSource NullableAncestorConstructor(Type? ancestorType) => new(RelativeSourceMode.FindAncestor, ancestorType, 1);

    private sealed class DerivedSource : RelativeSource
    {
        public override object ProvideValue(IServiceProvider serviceProvider) => base.ProvideValue(serviceProvider);
    }

    private sealed class NullableSource : RelativeSource
    {
        public override object? ProvideValue(IServiceProvider? serviceProvider) => null;
    }

    private sealed class Services : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
