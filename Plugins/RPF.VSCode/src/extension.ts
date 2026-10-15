import * as vscode from 'vscode';
import { DesignerHost, HostSettings } from './host';
import { XamlPreview } from './preview';

export function activate(context: vscode.ExtensionContext): void {
  const output = vscode.window.createOutputChannel('RPF XAML Designer');
  const diagnostics = vscode.languages.createDiagnosticCollection('rpf-xaml');
  const settings = (): HostSettings => {
    const config = vscode.workspace.getConfiguration('rpf.designer');
    return { dotnetPath: config.get('dotnetPath', ''), hostPath: config.get('hostPath', ''), extensionPath: context.extensionPath };
  };
  const host = new DesignerHost(settings, (message) => output.appendLine(message));

  const activeXaml = (): vscode.TextDocument | undefined => {
    const document = vscode.window.activeTextEditor?.document;
    return document && (document.languageId === 'xaml' || document.uri.fsPath.toLowerCase().endsWith('.xaml')) ? document : undefined;
  };

  const open = async (target: vscode.Uri | undefined, column: vscode.ViewColumn): Promise<void> => {
    const document = target ? await vscode.workspace.openTextDocument(target) : activeXaml();
    if (!document) {
      void vscode.window.showInformationMessage('Open a .xaml file to preview it.');
      return;
    }
    XamlPreview.show(context, host, diagnostics, document, column);
  };

  context.subscriptions.push(
    output,
    diagnostics,
    { dispose: () => host.dispose() },
    vscode.commands.registerCommand('rpf.openPreview', (uri?: vscode.Uri) => open(uri instanceof vscode.Uri ? uri : undefined, vscode.ViewColumn.Beside)),
    vscode.commands.registerCommand('rpf.openPreviewHere', (uri?: vscode.Uri) => open(uri instanceof vscode.Uri ? uri : undefined, vscode.ViewColumn.Active)),
    vscode.commands.registerCommand('rpf.refreshPreview', () => XamlPreview.refreshActive(vscode.window.activeTextEditor)),
    vscode.commands.registerCommand('rpf.restartHost', () => {
      host.restart();
      XamlPreview.refreshAll();
    }),
    vscode.commands.registerCommand('rpf.showLog', () => output.show()),
    vscode.workspace.onDidChangeConfiguration((e) => {
      if (e.affectsConfiguration('rpf.designer.dotnetPath') || e.affectsConfiguration('rpf.designer.hostPath')) {
        host.restart();
      }
      if (e.affectsConfiguration('rpf.designer')) {
        XamlPreview.refreshAll();
      }
    }),
  );

  if (vscode.workspace.getConfiguration('rpf.designer').get('autoOpen', false)) {
    const opened = new Set<string>();
    context.subscriptions.push(
      vscode.window.onDidChangeActiveTextEditor((editor) => {
        const document = editor?.document;
        if (document?.languageId === 'xaml' && !opened.has(document.uri.toString())) {
          opened.add(document.uri.toString());
          XamlPreview.show(context, host, diagnostics, document, vscode.ViewColumn.Beside);
        }
      }),
    );
  }
}

export function deactivate(): void {
  // Disposables registered in activate() stop the host process.
}
