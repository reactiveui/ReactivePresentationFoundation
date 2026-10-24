// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using System.Xaml.Schema;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Combines an explicit framework default constructor with ordinary XAML invocation behavior.</summary>
internal sealed class WpfRuntimeFactoryInvoker : XamlTypeInvoker
{
    /// <summary>The directly callable default constructor.</summary>
    private readonly Func<object> _factory;

    /// <summary>Initializes a new instance of the <see cref="WpfRuntimeFactoryInvoker"/> class.</summary>
    /// <param name="type">The schema type whose remaining invocation behavior is retained.</param>
    /// <param name="factory">The exact framework type's default constructor.</param>
    internal WpfRuntimeFactoryInvoker(XamlType type, Func<object> factory)
        : base(type)
    {
        _factory = factory;
    }

    /// <summary>Constructs a framework instance directly when no arguments are supplied.</summary>
    /// <param name="arguments">The constructor arguments, or null for the default constructor.</param>
    /// <returns>The constructed instance.</returns>
    public override object CreateInstance(object[] arguments) =>
        arguments is null || arguments.Length == 0 ? _factory() : base.CreateInstance(arguments);
}
