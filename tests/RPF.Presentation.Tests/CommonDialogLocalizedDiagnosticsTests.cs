// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks common-dialog diagnostic resources and thread-check ordering.</summary>
[NotInParallel]
public sealed class CommonDialogLocalizedDiagnosticsTests
{
    /// <summary>The six combinations of dialog type and presentation overload.</summary>
    private const int PresentationCount = 6;

    /// <summary>The maximum time allowed for the non-UI probe thread.</summary>
    private const int ThreadTimeoutSeconds = 10;

    /// <summary>Compares resource selection and wrong-thread behavior with WPF's diagnostics.</summary>
    /// <param name="culture">The caller's UI culture.</param>
    /// <param name="threadMessage">The expected thread-affinity diagnostic.</param>
    /// <param name="interactiveMessage">The expected noninteractive diagnostic.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("", "Cannot show a dialog that was created on a different thread.", "Cannot show a file dialog unless the application is running in UserInteractive mode.")]
    [Arguments("en-GB", "Cannot show a dialog that was created on a different thread.", "Cannot show a file dialog unless the application is running in UserInteractive mode.")]
    [Arguments(
        "fr-FR",
        "Impossible d'afficher une boîte de dialogue créée au niveau d'un thread différent.",
        "Impossible d'afficher une boîte de dialogue fichier à moins que l'application ne s'exécute en mode UserInteractive.")]
    [Arguments(
        "fr-CA",
        "Impossible d'afficher une boîte de dialogue créée au niveau d'un thread différent.",
        "Impossible d'afficher une boîte de dialogue fichier à moins que l'application ne s'exécute en mode UserInteractive.")]
    [Arguments(
        "de-DE",
        "Ein Dialogfeld, das in einem anderen Thread erstellt wurde, kann nicht angezeigt werden.",
        "Es kann kein Dateidialogfeld angezeigt werden, wenn die Anwendung nicht im UserInteractive-Modus ausgeführt wird.")]
    [Arguments("ja-JP", "異なるスレッドで作成されたダイアログを表示することはできません。", "アプリケーションが UserInteractive モードで実行されていない限り、ファイル ダイアログを表示することはできません。")]
    [Arguments("zh-CN", "无法显示在其他线程上创建的对话框。", "无法显示文件对话框，除非应用程序在 UserInteractive 模式下运行。")]
    [Arguments("zh-TW", "無法顯示在不同執行緒上建立的對話方塊。", "除非應用程式以 UserInteractive 模式執行，否則無法顯示檔案對話方塊。")]
    [Arguments("cs-CZ", "Dialog, který byl vytvořen v jiném vlákně, nelze zobrazit.", "Nelze zobrazit dialog souboru, pokud aplikace neběží v interaktivním režimu UserInteractive.")]
    [Arguments(
        "pt-BR",
        "Não é possível mostrar uma caixa de diálogo criada em um thread diferente.",
        "Não é possível exibir uma caixa de diálogo a menos que o aplicativo esteja sendo executado no modo UserInteractive.")]
    public async Task DiagnosticsFollowCallerUiCulture(string culture, string threadMessage, string interactiveMessage)
    {
        var probe = new ProbeDialog();
        var folder = new OpenFolderDialog();
        var owner = new Window();
        var failures = new Exception?[PresentationCount];
        Exception? interactiveFailure = null;
        var guard = typeof(CommonDialog).GetMethod("EnsureInteractive", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Action<bool>>();
        var thread = new Thread(() =>
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            Action[] calls =
            [
                () => _ = probe.ShowDialog(),
                () => _ = probe.ShowDialog(null!),
                () => _ = probe.ShowDialog(owner),
                () => _ = folder.ShowDialog(),
                () => _ = folder.ShowDialog(null!),
                () => _ = folder.ShowDialog(owner),
            ];
            for (var index = 0; index < calls.Length; index++)
            {
                failures[index] = Capture(calls[index]);
            }

            interactiveFailure = Capture(() => guard(false));
        }) { IsBackground = true };
        thread.Start();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds))).IsTrue();
        foreach (var failure in failures)
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo(threadMessage);
        }

        await Assert.That(probe.Runs).IsEqualTo(0);
        await Assert.That(interactiveFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(interactiveFailure!.Message).IsEqualTo(interactiveMessage);
    }

    /// <summary>Captures an exception from a synchronous dialog operation.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The failure, or null if the operation completed.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records whether native presentation was reached.</summary>
    private sealed class ProbeDialog : CommonDialog
    {
        /// <summary>Gets the count of native presentations.</summary>
        public int Runs { get; private set; }

        /// <inheritdoc/>
        public override void Reset()
        {
        }

        /// <inheritdoc/>
        protected override bool RunDialog(IntPtr hwndOwner)
        {
            Runs++;
            return false;
        }
    }
}
