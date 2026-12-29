import { randomBytes } from 'node:crypto';
import * as vscode from 'vscode';
import { attachedByPanel, containerTypes, toolbox } from './catalog';
import { TextChange, deleteNode, insertAfter, insertChild, setAttributes, wrapNode } from './edits';
import { DesignerHost } from './host';
import { ProjectInfo, detectProject } from './project';
import { HostResponse } from './protocol';
import { XNode, findAt, flatten, lineColumnToOffset, scan } from './scanner';

const contentHosts = new Set(['Border', 'ScrollViewer', 'GroupBox', 'Expander', 'UserControl', 'Window', 'Page', 'ContentControl']);

type WebviewMessage =
  | { type: 'ready'; dpr: number }
  | { type: 'select'; index: number }
  | { type: 'setProps'; index: number; values: Record<string, string | null> }
  | { type: 'delete'; index: number }
  | { type: 'wrap'; index: number; wrapper: string }
  | { type: 'insert'; parent: number; snippet: string; attrs?: Record<string, string> }
  | { type: 'options'; zoom: number; dark: boolean; dpr: number }
  | { type: 'reveal'; line: number }
  | { type: 'refresh' };

/** A live rendered view of one XAML document with selection, outline, toolbox and property editing. */
export class XamlPreview implements vscode.Disposable {
  private static readonly previews = new Map<string, XamlPreview>();

  private readonly panel: vscode.WebviewPanel;
  private readonly disposables: vscode.Disposable[] = [];
  private timer: NodeJS.Timeout | undefined;
  private rendering = false;
  private dirty = false;
  private zoom = 1;
  private dpr = 1;
  private dark: boolean;
  private project: ProjectInfo;
  private renderedVersion = -1;
  private renderedRoot: XNode | null = null;
  private pathByIndex = new Map<number, number[]>();
  private nodeByIndex = new Map<number, XNode>();
  private selectedIndex = -1;
  private webviewReady = false;

  static show(context: vscode.ExtensionContext, host: DesignerHost, diagnostics: vscode.DiagnosticCollection, document: vscode.TextDocument, column: vscode.ViewColumn): XamlPreview {
    const key = document.uri.toString();
    const existing = XamlPreview.previews.get(key);
    if (existing) {
      existing.panel.reveal(column, true);
      existing.scheduleRender(0);
      return existing;
    }
    const created = new XamlPreview(context, host, diagnostics, document, column);
    XamlPreview.previews.set(key, created);
    return created;
  }

  static refreshActive(editor: vscode.TextEditor | undefined): void {
    const preview = editor ? XamlPreview.previews.get(editor.document.uri.toString()) : undefined;
    for (const p of preview ? [preview] : XamlPreview.previews.values()) {
      p.scheduleRender(0);
    }
  }

  static refreshAll(): void {
    for (const p of XamlPreview.previews.values()) {
      p.scheduleRender(0);
    }
  }

  private constructor(
    context: vscode.ExtensionContext,
    private readonly host: DesignerHost,
    private readonly diagnostics: vscode.DiagnosticCollection,
    private readonly document: vscode.TextDocument,
    column: vscode.ViewColumn,
  ) {
    const config = vscode.workspace.getConfiguration('rpf.designer');
    this.dark = config.get<boolean>('darkSurface', false);
    this.project = detectProject(document.uri.fsPath, config.get<'auto' | 'wpf' | 'rpf'>('projectKind', 'auto'));
    const media = vscode.Uri.joinPath(context.extensionUri, 'media');
    this.panel = vscode.window.createWebviewPanel('rpf.xamlPreview', `Preview ${vscode.workspace.asRelativePath(document.uri, false)}`, { viewColumn: column, preserveFocus: true }, {
      enableScripts: true,
      retainContextWhenHidden: true,
      localResourceRoots: [media],
    });
    this.panel.iconPath = vscode.Uri.joinPath(media, 'icon.png');
    this.panel.webview.html = this.html(media);

    this.disposables.push(
      this.panel.webview.onDidReceiveMessage((m: WebviewMessage) => void this.onMessage(m)),
      this.panel.onDidDispose(() => this.dispose()),
      vscode.workspace.onDidChangeTextDocument((e) => {
        if (e.document === this.document && vscode.workspace.getConfiguration('rpf.designer').get('refreshOn', 'change') === 'change') {
          this.scheduleRender();
        }
      }),
      vscode.workspace.onDidSaveTextDocument((d) => {
        if (d === this.document) {
          this.scheduleRender(0);
        }
      }),
      vscode.window.onDidChangeTextEditorSelection((e) => {
        if (e.textEditor.document === this.document) {
          this.syncSelectionFromCaret(e.textEditor);
        }
      }),
      vscode.workspace.onDidCloseTextDocument((d) => {
        if (d === this.document) {
          this.panel.dispose();
        }
      }),
    );
  }

  dispose(): void {
    XamlPreview.previews.delete(this.document.uri.toString());
    clearTimeout(this.timer);
    this.diagnostics.delete(this.document.uri);
    this.disposables.forEach((d) => d.dispose());
    this.panel.dispose();
  }

  private readonly messageToken = randomBytes(32).toString('hex');

  private html(media: vscode.Uri): string {
    const web = this.panel.webview;
    const nonce = randomBytes(16).toString('base64');
    const css = web.asWebviewUri(vscode.Uri.joinPath(media, 'preview.css'));
    const js = web.asWebviewUri(vscode.Uri.joinPath(media, 'preview.js'));
    const icon = web.asWebviewUri(vscode.Uri.joinPath(media, 'icon.png'));
    return `<!doctype html>
<html lang="en"><head><meta charset="utf-8">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data: ${web.cspSource}; style-src ${web.cspSource}; script-src 'nonce-${nonce}';">
<meta name="viewport" content="width=device-width, initial-scale=1">
<link rel="stylesheet" href="${css}"><title>XAML Preview</title></head>
<body data-message-token="${this.messageToken}" data-icon="${icon}"><div id="app"></div><script nonce="${nonce}" src="${js}"></script></body></html>`;
  }

  private scheduleRender(delay?: number): void {
    clearTimeout(this.timer);
    const wait = delay ?? vscode.workspace.getConfiguration('rpf.designer').get<number>('refreshDelay', 400);
    this.timer = setTimeout(() => void this.render(), wait);
  }

  private post(message: unknown): void {
    void this.panel.webview.postMessage({ ...(message as Record<string, unknown>), messageToken: this.messageToken });
  }

  private async render(): Promise<void> {
    if (!this.webviewReady) {
      return;
    }
    if (this.rendering) {
      this.dirty = true;
      return;
    }
    this.rendering = true;
    this.post({ type: 'busy' });
    try {
      do {
        this.dirty = false;
        const config = vscode.workspace.getConfiguration('rpf.designer');
        const text = this.document.getText();
        const version = this.document.version;
        const scale = Math.min(4, Math.max(0.25, this.zoom * this.dpr));
        const response = await this.host.render({
          xaml: text,
          filePath: this.document.uri.fsPath,
          projectDirectory: this.project.directory ?? vscode.workspace.getWorkspaceFolder(this.document.uri)?.uri.fsPath,
          width: config.get<number>('defaultWidth', 640),
          height: config.get<number>('defaultHeight', 400),
          scale,
          dark: this.dark,
        });
        this.apply(response, text, version, scale);
      } while (this.dirty);
    } finally {
      this.rendering = false;
    }
  }

  private apply(response: HostResponse, text: string, version: number, scale: number): void {
    const uri = this.document.uri;
    const platform = this.host.capabilities?.platform ?? process.platform;
    const common = { type: 'render', ok: response.ok, kind: this.project.kind, platform, project: this.project.projectFile ? vscode.workspace.asRelativePath(this.project.projectFile, false) : undefined };
    if (!response.ok) {
      const items = response.diagnostics.map((d) => {
        const line = Math.max(0, Math.min(d.line - 1, this.document.lineCount - 1));
        const range = this.document.lineAt(line).range;
        const diagnostic = new vscode.Diagnostic(range, d.message, d.severity === 'warning' ? vscode.DiagnosticSeverity.Warning : vscode.DiagnosticSeverity.Error);
        diagnostic.source = 'RPF Designer';
        return diagnostic;
      });
      this.diagnostics.set(uri, items);
      this.post({ ...common, diagnostics: response.diagnostics });
      return;
    }

    this.diagnostics.delete(uri);
    this.renderedVersion = version;
    this.renderedRoot = scan(text);
    this.pathByIndex.clear();
    this.nodeByIndex.clear();
    const byStart = new Map<number, XNode>();
    for (const node of flatten(this.renderedRoot)) {
      byStart.set(node.start, node);
    }
    for (const element of response.elements) {
      const offset = lineColumnToOffset(text, element.line, element.column) - 1;
      const node = byStart.get(offset) ?? byStart.get(offset + 1);
      if (node) {
        this.nodeByIndex.set(element.index, node);
        this.pathByIndex.set(element.index, node.path());
      }
    }

    const elements = response.elements
      .filter((e) => this.nodeByIndex.has(e.index))
      .map((e) => {
        const node = this.nodeByIndex.get(e.index)!;
        const set: Record<string, string> = {};
        for (const a of node.attrs) {
          set[a.name] = a.value;
        }
        return { ...e, set, container: containerTypes.has(e.type) };
      });

    const editor = vscode.window.visibleTextEditors.find((e) => e.document === this.document);
    this.selectedIndex = editor ? this.indexAtCaret(editor) : -1;
    this.post({
      ...common,
      png: response.png,
      width: response.width,
      height: response.height,
      scale,
      rootType: response.rootType,
      elements,
      types: response.types,
      supported: this.host.capabilities?.supported ?? [],
      selected: this.selectedIndex,
      diagnostics: response.diagnostics,
    });
  }

  private indexAtCaret(editor: vscode.TextEditor): number {
    if (this.renderedVersion !== this.document.version) {
      return this.selectedIndex;
    }
    let node: XNode | null = findAt(this.renderedRoot, this.document.offsetAt(editor.selection.active));
    while (node) {
      for (const [index, candidate] of this.nodeByIndex) {
        if (candidate === node) {
          return index;
        }
      }
      node = node.parent;
    }
    return -1;
  }

  private syncSelectionFromCaret(editor: vscode.TextEditor): void {
    const index = this.indexAtCaret(editor);
    if (index !== this.selectedIndex) {
      this.selectedIndex = index;
      this.post({ type: 'select', index });
    }
  }

  /** Resolves an element index against the live text, so edits stay correct while the user is typing. */
  private liveNode(index: number): { node: XNode; text: string; root: XNode } | undefined {
    const path = this.pathByIndex.get(index);
    if (!path) {
      return undefined;
    }
    const text = this.document.getText();
    const root = scan(text);
    let node = root;
    for (const step of path) {
      node = node?.children[step] ?? null;
    }
    return node && root ? { node, text, root } : undefined;
  }

  private async applyChanges(label: string, changes: TextChange[]): Promise<boolean> {
    if (!changes.length) {
      return false;
    }
    const edit = new vscode.WorkspaceEdit();
    for (const c of changes) {
      edit.replace(this.document.uri, new vscode.Range(this.document.positionAt(c.start), this.document.positionAt(c.end)), c.text);
    }
    const ok = await vscode.workspace.applyEdit(edit);
    if (!ok) {
      void vscode.window.showWarningMessage(`RPF Designer: could not apply "${label}".`);
    }
    return ok;
  }

  private async reveal(offset: number): Promise<void> {
    const position = this.document.positionAt(offset);
    const column = vscode.window.visibleTextEditors.find((e) => e.document === this.document)?.viewColumn;
    await vscode.window.showTextDocument(this.document, { viewColumn: column ?? vscode.ViewColumn.One, preserveFocus: true, selection: new vscode.Range(position, position) });
  }

  private async onMessage(message: WebviewMessage): Promise<void> {
    switch (message.type) {
      case 'ready':
        this.webviewReady = true;
        this.dpr = message.dpr || 1;
        this.post({ type: 'init', dark: this.dark, toolbox, attached: attachedByPanel });
        this.scheduleRender(0);
        break;
      case 'refresh':
        this.scheduleRender(0);
        break;
      case 'options': {
        const changed = message.zoom !== this.zoom || message.dark !== this.dark || message.dpr !== this.dpr;
        this.zoom = message.zoom;
        this.dark = message.dark;
        this.dpr = message.dpr || 1;
        if (changed) {
          this.scheduleRender(0);
        }
        break;
      }
      case 'select': {
        this.selectedIndex = message.index;
        const live = this.liveNode(message.index);
        if (live) {
          await this.reveal(live.node.start);
        }
        break;
      }
      case 'reveal': {
        const line = Math.max(0, Math.min(message.line - 1, this.document.lineCount - 1));
        await this.reveal(this.document.offsetAt(new vscode.Position(line, 0)));
        break;
      }
      case 'setProps': {
        const live = this.liveNode(message.index);
        if (live) {
          await this.applyChanges('Set property', setAttributes(live.text, live.node, message.values));
        }
        break;
      }
      case 'delete': {
        const live = this.liveNode(message.index);
        if (live && live.node !== live.root) {
          this.selectedIndex = -1;
          await this.applyChanges('Delete', deleteNode(live.text, live.node));
        }
        break;
      }
      case 'wrap': {
        const live = this.liveNode(message.index);
        if (live && live.node !== live.root) {
          await this.applyChanges('Wrap', wrapNode(live.text, live.node, message.wrapper));
        }
        break;
      }
      case 'insert':
        await this.insert(message.parent, message.snippet, message.attrs ?? {});
        break;
    }
  }

  private async insert(parentIndex: number, snippet: string, attrs: Record<string, string>): Promise<void> {
    const live = this.liveNode(parentIndex >= 0 ? parentIndex : 0);
    if (!live) {
      return;
    }
    const typeName = live.node.localName;
    const changes = this.insertionChanges(live.text, live.node, typeName, snippet, attrs);
    if (await this.applyChanges('Add control', changes)) {
      this.scheduleRender(0);
    }
  }

  private insertionChanges(text: string, node: XNode, typeName: string, snippet: string, attrs: Record<string, string>): TextChange[] {
    const objectChildren = node.children.filter((c) => !c.isPropertyElement);
    if (contentHosts.has(typeName) && objectChildren.length > 0) {
      const first = objectChildren[0];
      return containerTypes.has(first.localName) && !contentHosts.has(first.localName)
        ? insertChild(text, first, snippet, attrs)
        : insertAfter(text, first, snippet);
    }
    if (containerTypes.has(typeName)) {
      return insertChild(text, node, snippet, attrs);
    }
    return node.parent ? insertAfter(text, node, snippet) : [];
  }
}
