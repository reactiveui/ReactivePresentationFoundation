// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace AdvancedUserControlLab;

/// <summary>A reusable exact-source UserControl that exercises editable MultiBinding aggregation.</summary>
public partial class EditableNamePanel : UserControl
{
    /// <summary>Identifies the person dependency property.</summary>
    public static readonly DependencyProperty PersonProperty = DependencyProperty.Register(
        nameof(Person),
        typeof(PersonName),
        typeof(EditableNamePanel),
        new FrameworkPropertyMetadata(null));

    /// <summary>The number of name sources aggregated by the editor.</summary>
    private const int NamePartCount = 2;

    /// <summary>Initializes a new instance of the <see cref="EditableNamePanel"/> class.</summary>
    public EditableNamePanel() => InitializeComponent();

    /// <summary>Gets or sets the independently owned person model.</summary>
    public PersonName? Person { get => (PersonName?)GetValue(PersonProperty); set => SetValue(PersonProperty, value); }

    /// <summary>Gets the current aggregate editor text.</summary>
    public string AggregateText => AggregateEditor.Text;

    /// <summary>Gets the current format-only aggregate text.</summary>
    public string DisplayText => DisplayNameText.Text;

    /// <summary>Gets the local converter resource.</summary>
    public DelimitedNameConverter NameConverter => (DelimitedNameConverter)Resources["DelimitedNameConverter"];

    /// <summary>Gets whether a two-way aggregate with both child expressions remains installed.</summary>
    public bool HasInstalledTwoWayBinding
    {
        get
        {
            var expression = BindingOperations.GetMultiBindingExpression(AggregateEditor, TextBox.TextProperty);
            return expression is not null && expression.ParentMultiBinding.Mode == BindingMode.TwoWay &&
                expression.BindingExpressions.Count == NamePartCount;
        }
    }

    /// <summary>Applies a target edit through the dependency-property current-value path.</summary>
    /// <param name="value">The delimited aggregate value.</param>
    public void EditAggregate(string value) => AggregateEditor.Text = value;

    /// <summary>Checks the two aggregate views and retained binding against one model.</summary>
    /// <param name="firstName">The expected first name.</param>
    /// <param name="lastName">The expected last name.</param>
    /// <returns>Whether the reusable control matches the model.</returns>
    public bool VerifyContract(string firstName, string lastName) =>
        Person?.FirstName == firstName && Person.LastName == lastName &&
        AggregateText == $"{firstName}|{lastName}" && DisplayText == $"{firstName} {lastName}" &&
        HasInstalledTwoWayBinding && ReferenceEquals(FindName(nameof(AggregateEditor)), AggregateEditor);

    /// <summary>Describes the stable observable editor state.</summary>
    /// <returns>The diagnostic contract.</returns>
    public string DescribeContract() => string.Join(",", new[]
    {
        $"aggregate={AggregateText}",
        $"display={DisplayText}",
        $"first={Person?.FirstName}",
        $"last={Person?.LastName}",
        $"binding={HasInstalledTwoWayBinding}",
        $"convertBack={NameConverter.ConvertBackCallCount}",
        $"types={NameConverter.LastTargetTypesMatch}",
    });
}
