// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable
using System.Runtime.Serialization;

namespace System.Windows.Media.Animation;

/// <summary>Describes a failure while updating an animated property, retaining the clock, property, and target.</summary>
[Serializable]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "StyleSharp",
    "SST1488",
    Justification = "WPF exposes no public constructors; standard exception constructors would change the canonical contract.")]
public sealed class AnimationException : SystemException
{
    /// <summary>Stores the clock that invalidated the animated property.</summary>
    [NonSerialized]
    private readonly AnimationClock _clock;

    /// <summary>Stores the animated dependency property.</summary>
    [NonSerialized]
    private readonly DependencyProperty _property;

    /// <summary>Stores the target whose animated value could not be updated.</summary>
    [NonSerialized]
    private readonly IAnimatable _targetElement;

    /// <summary>Initializes a new instance of the <see cref="AnimationException"/> class.</summary>
    /// <param name="clock">The invalidating animation clock.</param>
    /// <param name="property">The animated property.</param>
    /// <param name="target">The animated target.</param>
    /// <param name="message">The localized diagnostic.</param>
    /// <param name="innerException">The original update failure.</param>
    internal AnimationException(AnimationClock clock, DependencyProperty property, IAnimatable target, string message, Exception innerException)
        : base(message, innerException)
    {
        _clock = clock;
        _property = property;
        _targetElement = target;
    }

    /// <summary>Initializes a new instance of the <see cref="AnimationException"/> class from serialized base exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST1426",
        Justification = "The compiler warning requires a pragma to retain the canonical serialization constructor without Obsolete metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1489", Justification = "The private legacy serialization constructor is required by the canonical WPF implementation.")]
#pragma warning disable SYSLIB0051 // Preserve the genuine private legacy deserialization constructor.
    private AnimationException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }
#pragma warning restore SYSLIB0051

    /// <summary>Gets the animation clock that was updating the property.</summary>
    public AnimationClock Clock => _clock;

    /// <summary>Gets the dependency property being animated.</summary>
    public DependencyProperty Property => _property;

    /// <summary>Gets the target on which the property is animated.</summary>
    public IAnimatable Target => _targetElement;
}
