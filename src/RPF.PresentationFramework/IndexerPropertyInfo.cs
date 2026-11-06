// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, PresentationFramework/MS/Internal/Data/IndexerPropertyInfo.cs.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace MS.Internal.Data;

/// <summary>Represents the placeholder for a named indexed property in a binding path.</summary>
[SuppressMessage("Performance", "PSH1411", Justification = "The WPF placeholder is observably unsealed through PropertyInfo.GetType().")]
[SuppressMessage("Design", "RCS1225", Justification = "The WPF placeholder is observably unsealed through PropertyInfo.GetType().")]
internal class IndexerPropertyInfo : PropertyInfo
{
    /// <summary>Initializes a new instance of the <see cref="IndexerPropertyInfo"/> class.</summary>
    private IndexerPropertyInfo()
    {
    }

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override PropertyAttributes Attributes => throw new NotImplementedException();

    /// <inheritdoc/>
    public override bool CanRead => true;

    /// <inheritdoc/>
    public override bool CanWrite => false;

    /// <inheritdoc/>
    public override Type PropertyType => typeof(object);

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override Type? DeclaringType => throw new NotImplementedException();

    /// <inheritdoc/>
    public override string Name => "IndexerProperty";

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override Type? ReflectedType => throw new NotImplementedException();

    /// <summary>Gets the singleton placeholder.</summary>
    internal static IndexerPropertyInfo Instance { get; } = new();

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override MethodInfo[] GetAccessors(bool nonPublic) => throw new NotImplementedException();

    /// <inheritdoc/>
    public override MethodInfo? GetGetMethod(bool nonPublic) => null;

    /// <inheritdoc/>
    public override ParameterInfo[] GetIndexParameters() => [];

    /// <inheritdoc/>
    public override MethodInfo? GetSetMethod(bool nonPublic) => null;

    /// <inheritdoc/>
    public override object? GetValue(object? obj, BindingFlags invokeAttr, Binder? binder, object?[]? index, CultureInfo? culture) => obj;

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override void SetValue(object? obj, object? value, BindingFlags invokeAttr, Binder? binder, object?[]? index, CultureInfo? culture) => throw new NotImplementedException();

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override object[] GetCustomAttributes(Type attributeType, bool inherit) => throw new NotImplementedException();

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override object[] GetCustomAttributes(bool inherit) => throw new NotImplementedException();

    /// <inheritdoc/>
    [SuppressMessage("Design", "RCS1079", Justification = "WPF's observable placeholder throws for this member.")]
    [SuppressMessage("Design", "SST2485", Justification = "WPF's observable placeholder throws for this member.")]
    public override bool IsDefined(Type attributeType, bool inherit) => throw new NotImplementedException();
}
