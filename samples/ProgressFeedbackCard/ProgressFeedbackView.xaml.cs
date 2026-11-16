// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace ProgressFeedbackCard;

/// <summary>Hosts real default determinate and continuous progress controls in a reusable view.</summary>
public partial class ProgressFeedbackView : System.Windows.Controls.UserControl
{
    /// <summary>The actual demonstration value, independent of continuous feedback.</summary>
    private const double DemonstrationValue = 75;

    /// <summary>Initializes a new instance of the <see cref="ProgressFeedbackView"/> class.</summary>
    public ProgressFeedbackView() => InitializeComponent();

    /// <summary>Displays an actual range value without manufacturing task completion.</summary>
    /// <param name="sender">The actual activation source.</param>
    /// <param name="args">The actual routed click.</param>
    private void ShowActualValue(object sender, System.Windows.RoutedEventArgs args)
    {
        Feedback.Value = DemonstrationValue;
        Feedback.IsIndeterminate = false;
        FeedbackDescription.Text = "Known duration: actual value 75%";
    }

    /// <summary>Displays continuous feedback when no actual duration is available.</summary>
    /// <param name="sender">The actual activation source.</param>
    /// <param name="args">The actual routed click.</param>
    private void ShowContinuousFeedback(object sender, System.Windows.RoutedEventArgs args)
    {
        Feedback.IsIndeterminate = true;
        FeedbackDescription.Text = "Unknown duration: continuous feedback, without a percentage claim";
    }
}
