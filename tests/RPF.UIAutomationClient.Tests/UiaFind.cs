// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Shortcuts for finding the elements of the test scene and for formatting what a test read.</summary>
internal static class UiaFind
{
    /// <summary>The automation identifier of the button.</summary>
    internal const string ButtonId = "okButton";

    /// <summary>The automation identifier of the check box.</summary>
    internal const string CheckBoxId = "rememberBox";

    /// <summary>The automation identifier of the list box.</summary>
    internal const string ListId = "list";

    /// <summary>The automation identifier of the text box.</summary>
    internal const string EditId = "edit";

    /// <summary>The automation identifier of the slider.</summary>
    internal const string SliderId = "slider";

    /// <summary>Gets the element of the window of a scene.</summary>
    /// <param name="scene">The scene.</param>
    /// <returns>The element.</returns>
    internal static AutomationElement WindowOf(UiaScene scene) => AutomationElement.FromHandle(scene.Handle);

    /// <summary>Finds a descendant by its automation identifier.</summary>
    /// <param name="scope">The element to search below.</param>
    /// <param name="id">The identifier.</param>
    /// <returns>The element, or null.</returns>
    internal static AutomationElement ById(AutomationElement scope, string id) =>
        scope.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));

    /// <summary>Finds a descendant of the window of a scene by its automation identifier.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="id">The identifier.</param>
    /// <returns>The element, or null.</returns>
    internal static AutomationElement ById(UiaScene scene, string id) => ById(WindowOf(scene), id);

    /// <summary>Creates a condition for a control type.</summary>
    /// <param name="type">The control type.</param>
    /// <returns>The condition.</returns>
    internal static PropertyCondition OfType(ControlType type) => new(AutomationElement.ControlTypeProperty, type);

    /// <summary>Formats values for comparison with an expected text.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The values separated by bars.</returns>
    internal static string Join(params object?[] values) => string.Join('|', values);

    /// <summary>Runs an action on an element and tells whether it threw an ArgumentException.</summary>
    /// <param name="action">The action.</param>
    /// <param name="element">The element.</param>
    /// <returns>True when it did.</returns>
    internal static bool ThrowsArgument(Action<AutomationElement> action, AutomationElement element) => Throws<ArgumentException, AutomationElement>(action, element);

    /// <summary>Runs an action on an element and tells whether it threw an ArgumentNullException.</summary>
    /// <param name="action">The action.</param>
    /// <param name="element">The element.</param>
    /// <returns>True when it did.</returns>
    internal static bool ThrowsNull(Action<AutomationElement> action, AutomationElement element) => Throws<ArgumentNullException, AutomationElement>(action, element);

    /// <summary>Runs an action and tells whether it threw exactly an exception of a type.</summary>
    /// <typeparam name="T">The type of exception.</typeparam>
    /// <typeparam name="TArg">The type of the argument.</typeparam>
    /// <param name="action">The action.</param>
    /// <param name="argument">The argument the action gets.</param>
    /// <returns>True when the action threw that type of exception.</returns>
    internal static bool Throws<T, TArg>(Action<TArg> action, TArg argument)
        where T : Exception
    {
        try
        {
            action(argument);
            return false;
        }
        catch (T exception) when (exception.GetType() == typeof(T))
        {
            return true;
        }
    }
}
