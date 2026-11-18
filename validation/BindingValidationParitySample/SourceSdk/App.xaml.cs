// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace BindingValidationParitySample;

/// <summary>Hosts the shared WPF and Portable RPF binding-validation sample.</summary>
public partial class App : System.Windows.Application
{
    /// <summary>Interval between checks for the completed scenario receipt.</summary>
    private const int ReceiptPollMilliseconds = 100;

    /// <inheritdoc />
    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);
        var receiptPath = Environment.GetEnvironmentVariable("RPF_VALIDATION_RECEIPT_PATH");
        if (string.IsNullOrEmpty(receiptPath))
        {
            return;
        }

        var receiptTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ReceiptPollMilliseconds) };
        receiptTimer.Tick += (_, _) =>
        {
            if (MainWindow?.FindName("ResultStatus") is not System.Windows.Controls.TextBlock status ||
                !status.Text.Contains("xaml-object=", StringComparison.Ordinal))
            {
                return;
            }

            receiptTimer.Stop();
            System.IO.File.WriteAllText(receiptPath, status.Text);
            Shutdown(status.Text.StartsWith("PASS |", StringComparison.Ordinal) ? 0 : 1);
        };
        receiptTimer.Start();
    }
}
