// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;

namespace BindingSourceSdk;

/// <summary>Exercises unchanged source and binding markup through the actual SDK backend targets.</summary>
public partial class BindingCard : UserControl
{
    /// <summary>Initializes a new instance of the <see cref="BindingCard"/> class.</summary>
    public BindingCard() => InitializeComponent();

    /// <summary>Creates a compiled view and checks real source replacement and clearing.</summary>
    /// <returns>The unchanged fixture completion marker.</returns>
    public static int Probe()
    {
        const string Initial = "source-sdk-initial";
        const string Changed = "source-sdk-changed";
        const int Success = 31;
        var source = new TextBlock { Text = Initial };
        var view = new BindingCard { DataContext = source };
        var initial = view.BoundText.Text;
        source.Text = Changed;
        var changed = view.BoundText.Text;
        BindingOperations.ClearBinding(view.BoundText, TextBlock.TextProperty);
        var target = new TextBlock();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = source };
        var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var actualParent = ReferenceEquals(expression.ParentBindingBase, definition) && ReferenceEquals(target.GetBindingExpression(dp: TextBlock.TextProperty), expression);
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        source.Text = Initial;
        return initial == Initial && changed == Changed && actualParent && view.BoundText.Text.Length == 0 ? Success : 0;
    }
}
