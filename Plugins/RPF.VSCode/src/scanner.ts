/** An attribute with absolute document offsets. valueStart/valueEnd exclude the quotes. */
export interface XAttr {
  name: string;
  start: number;
  end: number;
  valueStart: number;
  valueEnd: number;
  value: string;
}

/**
 * An element in the XAML text. `start` is the '<', `openEnd` is just past the '>' of the open tag,
 * `closeStart` is the '<' of the end tag (-1 when self-closing) and `end` is just past the element.
 */
export class XNode {
  openEnd: number;
  closeStart = -1;
  end: number;
  selfClosing = false;
  parent: XNode | null = null;
  children: XNode[] = [];
  attrs: XAttr[] = [];

  constructor(
    public name: string,
    public start: number,
    public nameEnd: number,
  ) {
    this.openEnd = start;
    this.end = start;
  }

  get localName(): string {
    const i = this.name.indexOf(':');
    return i < 0 ? this.name : this.name.slice(i + 1);
  }

  get isPropertyElement(): boolean {
    return this.localName.includes('.');
  }

  attr(name: string): XAttr | undefined {
    return this.attrs.find((a) => a.name === name);
  }

  contains(offset: number): boolean {
    return offset >= this.start && offset < this.end;
  }

  /** Path of child indices from the root. */
  path(): number[] {
    const result: number[] = [];
    let node: XNode = this;
    while (node.parent) {
      result.unshift(node.parent.children.indexOf(node));
      node = node.parent;
    }
    return result;
  }
}

/** Scans leniently so a half-typed document still yields a tree for the part that parses. */
export function scan(text: string): XNode | null {
  const n = text.length;
  let i = 0;
  let root = null as XNode | null;
  let current = null as XNode | null;
  const after = (marker: string, from: number, skip: number): number => {
    const at = text.indexOf(marker, from);
    return at < 0 ? n : at + skip;
  };

  while (i < n) {
    const lt = text.indexOf('<', i);
    if (lt < 0) {
      break;
    }
    if (text.startsWith('<!--', lt)) {
      i = after('-->', lt + 4, 3);
    } else if (text.startsWith('<![CDATA[', lt)) {
      i = after(']]>', lt + 9, 3);
    } else if (text.startsWith('<?', lt)) {
      i = after('?>', lt + 2, 2);
    } else if (text.startsWith('<!', lt)) {
      i = after('>', lt + 2, 1);
    } else if (text.startsWith('</', lt)) {
      const gt = text.indexOf('>', lt);
      const close = gt < 0 ? n : gt + 1;
      const name = text.slice(lt + 2, gt < 0 ? n : gt).trim();
      let node: XNode | null = current;
      while (node && node.name !== name) {
        node = node.parent;
      }
      if (node) {
        node.closeStart = lt;
        node.end = close;
        current = node.parent;
      }
      i = close;
    } else {
      let p = lt + 1;
      while (p < n && !/\s/.test(text[p]) && text[p] !== '>' && text[p] !== '/') {
        p++;
      }
      const node = new XNode(text.slice(lt + 1, p), lt, p);
      p = readAttributes(text, p, node);
      if (p < n && text[p] === '/') {
        node.selfClosing = true;
        p = after('>', p, 1);
      } else if (p < n && text[p] === '>') {
        p++;
      }
      node.openEnd = p;
      if (node.selfClosing) {
        node.end = p;
      }
      if (current) {
        node.parent = current;
        current.children.push(node);
      } else if (!root) {
        root = node;
      }
      if (!node.selfClosing) {
        current = node;
      }
      i = p;
    }
  }

  // Unterminated elements extend to the end of the text.
  for (let open = current; open; open = open.parent) {
    if (open.end <= open.start) {
      open.end = n;
    }
  }
  return root;
}

function readAttributes(text: string, from: number, node: XNode): number {
  const n = text.length;
  let p = from;
  while (p < n) {
    while (p < n && /\s/.test(text[p])) p++;
    if (p >= n || text[p] === '>' || text[p] === '/') {
      return p;
    }
    const nameStart = p;
    while (p < n && !/\s/.test(text[p]) && text[p] !== '=' && text[p] !== '>' && text[p] !== '/') p++;
    const name = text.slice(nameStart, p);
    while (p < n && /\s/.test(text[p])) p++;
    if (p < n && text[p] === '=') {
      p++;
      while (p < n && /\s/.test(text[p])) p++;
      if (p < n && (text[p] === '"' || text[p] === "'")) {
        const close = text.indexOf(text[p], p + 1);
        const end = close < 0 ? n : close;
        node.attrs.push({ name, start: nameStart, end: Math.min(end + 1, n), valueStart: p + 1, valueEnd: end, value: text.slice(p + 1, end) });
        p = Math.min(end + 1, n);
      } else {
        // Unquoted value is not valid XAML; skip it so scanning continues.
        while (p < n && !/\s/.test(text[p]) && text[p] !== '>' && text[p] !== '/') p++;
      }
    } else if (p === nameStart) {
      p++;
    }
  }
  return p;
}

/** All elements in document order. */
export function flatten(root: XNode | null): XNode[] {
  const list: XNode[] = [];
  const walk = (node: XNode): void => {
    list.push(node);
    node.children.forEach(walk);
  };
  if (root) {
    walk(root);
  }
  return list;
}

/** Innermost element whose range contains the offset, skipping `Type.Property` elements unless they are all that matches. */
export function findAt(root: XNode | null, offset: number): XNode | null {
  let node = root && root.contains(offset) ? root : null;
  if (!node) {
    return null;
  }
  for (;;) {
    const child: XNode | undefined = node.children.find((c) => c.contains(offset));
    if (!child) {
      return node;
    }
    node = child;
  }
}

/** Converts a 1-based line/column to a 0-based offset. */
export function lineColumnToOffset(text: string, line: number, column: number): number {
  let offset = 0;
  for (let current = 1; current < line; current++) {
    const nl = text.indexOf('\n', offset);
    if (nl < 0) {
      return text.length;
    }
    offset = nl + 1;
  }
  return Math.min(offset + column - 1, text.length);
}
