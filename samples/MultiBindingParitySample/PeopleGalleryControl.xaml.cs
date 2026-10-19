// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace MultiBindingParitySample;

/// <summary>Applies one DataTemplate with an independent MultiBinding expression per person.</summary>
public partial class PeopleGalleryControl : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="PeopleGalleryControl"/> class.</summary>
    public PeopleGalleryControl() => InitializeComponent();

    /// <summary>Checks realized template values and expression identity against the actual sources.</summary>
    /// <param name="model">The independently owned workspace model.</param>
    /// <returns>Whether each person has one live, independent aggregate expression.</returns>
    public bool MatchesPeople(WorkspaceModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var expressions = new HashSet<MultiBindingExpression>();
        var people = new HashSet<Person>(ReferenceEqualityComparer.Instance);
        foreach (var label in EnumerateLabels(PeopleItems))
        {
            if (label.DataContext is not Person person)
            {
                continue;
            }

            if (!model.People.Contains(person) || !people.Add(person) || label.Text != $"{person.LastName}, {person.FirstName}" ||
                BindingOperations.GetMultiBindingExpression(label, TextBlock.TextProperty) is not { } expression || !expressions.Add(expression))
            {
                return false;
            }
        }

        return people.Count == model.People.Count && expressions.Count == model.People.Count;
    }

    /// <summary>Traverses realized presentation without depending on backend implementation types.</summary>
    /// <param name="root">The current visual.</param>
    /// <returns>The descendant labels.</returns>
    private static IEnumerable<TextBlock> EnumerateLabels(DependencyObject root)
    {
        if (root is TextBlock label)
        {
            yield return label;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            foreach (var descendant in EnumerateLabels(VisualTreeHelper.GetChild(root, index)))
            {
                yield return descendant;
            }
        }
    }
}
