import { XNode } from './scanner';

/** A text replacement over [start, end) of the original document. */
export interface TextChange {
  start: number;
  end: number;
  text: string;
}

export function escapeAttr(value: string): string {
  return value.replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;');
}

export function formatNumber(value: number): string {
  const rounded = Math.round(value);
  return Math.abs(value - rounded) < 0.05 ? String(rounded) : value.toFixed(1);
}

function lineStart(text: string, offset: number): number {
  let i = offset;
  while (i > 0 && text[i - 1] !== '\n') i--;
  return i;
}

function lineEnd(text: string, offset: number): number {
  const nl = text.indexOf('\n', offset);
  return nl < 0 ? text.length : nl;
}

export function indentAt(text: string, offset: number): string {
  const start = lineStart(text, offset);
  let end = start;
  while (end < text.length && (text[end] === ' ' || text[end] === '\t')) end++;
  return text.slice(start, end);
}

/** Sets (string) or removes (null) attributes of a node. Changes never overlap. */
export function setAttributes(text: string, node: XNode, values: Record<string, string | null>): TextChange[] {
  const changes: TextChange[] = [];
  let insertion = '';
  for (const [name, value] of Object.entries(values)) {
    const existing = node.attr(name);
    if (existing && value === null) {
      let from = existing.start;
      while (from > 0 && /\s/.test(text[from - 1]) && text[from - 1] !== '\n') from--;
      changes.push({ start: from, end: existing.end, text: '' });
    } else if (existing && value !== null) {
      changes.push({ start: existing.valueStart, end: existing.valueEnd, text: escapeAttr(value) });
    } else if (value !== null) {
      insertion += ` ${name}="${escapeAttr(value)}"`;
    }
  }
  if (insertion) {
    changes.push({ start: node.nameEnd, end: node.nameEnd, text: insertion });
  }
  return changes;
}

function withAttributes(snippet: string, extra: Record<string, string>): string {
  const entries = Object.entries(extra);
  if (!entries.length) return snippet;
  let at = snippet.search(/[\s>/]/);
  if (at < 0) at = snippet.length;
  const attrs = entries.map(([k, v]) => ` ${k}="${escapeAttr(v)}"`).join('');
  return snippet.slice(0, at) + attrs + snippet.slice(at);
}

/** Appends the snippet as the last child of parent, expanding a self-closing tag when needed. */
export function insertChild(text: string, parent: XNode, snippet: string, extra: Record<string, string> = {}): TextChange[] {
  const baseIndent = indentAt(text, parent.start);
  const childIndent = baseIndent + '    ';
  const body = withAttributes(snippet, extra)
    .split('\n')
    .map((l) => childIndent + l)
    .join('\n');
  if (parent.selfClosing) {
    let slash = text.lastIndexOf('/', parent.openEnd - 1);
    while (slash > parent.nameEnd && /\s/.test(text[slash - 1])) slash--;
    return [{ start: slash, end: parent.openEnd, text: `>\n${body}\n${baseIndent}</${parent.name}>` }];
  }
  const close = parent.closeStart;
  if (close < 0) {
    return [];
  }
  const ls = lineStart(text, close);
  if (text.slice(ls, close).trim() === '') {
    return [{ start: ls, end: ls, text: body + '\n' }];
  }
  return [{ start: close, end: close, text: `\n${body}\n${baseIndent}` }];
}

/** Inserts the snippet as the sibling immediately after node. */
export function insertAfter(text: string, node: XNode, snippet: string): TextChange[] {
  const indent = indentAt(text, node.start);
  const body = snippet
    .split('\n')
    .map((l) => indent + l)
    .join('\n');
  const le = lineEnd(text, node.end);
  const at = text.slice(node.end, le).trim() === '' ? le : node.end;
  return [{ start: at, end: at, text: '\n' + body }];
}

export function deleteNode(text: string, node: XNode): TextChange[] {
  const ls = lineStart(text, node.start);
  const le = lineEnd(text, node.end);
  const aloneBefore = text.slice(ls, node.start).trim() === '';
  const aloneAfter = text.slice(node.end, le).trim() === '';
  if (aloneBefore && aloneAfter) {
    return [{ start: ls, end: Math.min(le + 1, text.length), text: '' }];
  }
  return [{ start: node.start, end: node.end, text: '' }];
}

export function wrapNode(text: string, node: XNode, wrapper: string): TextChange[] {
  const indent = indentAt(text, node.start);
  const inner = text
    .slice(node.start, node.end)
    .split('\n')
    .map((l) => (l.trim() === '' ? l : '    ' + l))
    .join('\n');
  return [{ start: node.start, end: node.end, text: `<${wrapper}>\n${indent}    ${inner.trimStart()}\n${indent}</${wrapper}>` }];
}

/** Applies non-overlapping changes to the text (used by tests and for preview of edits). */
export function applyChanges(text: string, changes: TextChange[]): string {
  let result = text;
  for (const c of [...changes].sort((a, b) => b.start - a.start)) {
    result = result.slice(0, c.start) + c.text + result.slice(c.end);
  }
  return result;
}
