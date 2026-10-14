// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.
namespace SDKConsumer;

/// <summary>Hosts the unchanged reusable generated view through the actual packaged SDK launcher.</summary>
public partial class App : System.Windows.Application
{
    /// <summary>Constructs the actual view and window before normal generated initialization and Run.</summary>
    public App()
    {
        var view = new ProgressFeedbackCard.ProgressFeedbackView();
        MainWindow = new System.Windows.Window
        {
            Title = "RPF packaged progress feedback card",
            Width = 560,
            Height = 340,
            Background = System.Windows.Media.Brushes.White,
            Content = view,
        };
#if RPF_PROGRESS_VALIDATION
        ProgramValidation.Install(this, view, MainWindow);
#endif
    }
}
