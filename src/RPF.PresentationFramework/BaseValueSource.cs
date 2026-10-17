// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary> Identifies the property system source of a particular dependency property value. </summary>
public enum BaseValueSource
{
    /// <summary> Source is not known. This is the default value. </summary>
    Unknown = 0,

    /// <summary> Source is the default value, as defined by property metadata. </summary>
    Default = 1,

    /// <summary> Source is a value through property value inheritance. </summary>
    Inherited = 2,

    /// <summary> Source is from a setter in the default style. The default style comes from the current theme. </summary>
    DefaultStyle = 3,

    /// <summary> Source is from a trigger in the default style. The default style comes from the current theme. </summary>
    DefaultStyleTrigger = 4,

    /// <summary> Source is from a style setter of a non-theme style. </summary>
    Style = 5,

    /// <summary> Source is a trigger-based value in a template that is from a non-theme style. </summary>
    TemplateTrigger = 6,

    /// <summary> Source is a trigger-based value of a non-theme style. </summary>
    StyleTrigger = 7,

    /// <summary> Source is an implicit style reference (style was based on detected type or based type). This value is only returned for the Style property itself, not for
    /// properties that are set through setters or triggers of such a style. </summary>
    ImplicitStyleReference = 8,

    /// <summary> Source is based on a parent template being used by an element. </summary>
    ParentTemplate = 9,

    /// <summary> Source is a trigger-based value from a parent template that created the element. </summary>
    ParentTemplateTrigger = 10,

    /// <summary> Source is a locally set value. </summary>
    Local = 11,
}
