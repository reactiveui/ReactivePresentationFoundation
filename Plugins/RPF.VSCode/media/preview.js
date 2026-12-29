// @ts-check
/* RPF XAML Designer preview webview. Talks to the extension host with postMessage; all edits are text edits there. */
(function () {
  'use strict';
  const vscode = acquireVsCodeApi();
  const saved = vscode.getState() || {};

  /** @type {any} */
  let data = null;
  let selected = -1;
  let zoom = saved.zoom || 1;
  let showGrid = !!saved.grid;
  let dark = !!saved.dark;
  let leftTab = saved.leftTab || 'toolbox';
  let setOnly = false;
  let filter = '';
  let toolboxFilter = '';
  let toolbox = [];
  let attached = {};
  let busy = false;
  let drag = null;

  const app = document.getElementById('app');

  /** Small DOM helper. */
  function h(tag, props, ...children) {
    const el = document.createElement(tag);
    for (const [k, v] of Object.entries(props || {})) {
      if (v === undefined || v === null || v === false) continue;
      if (k === 'class') el.className = v;
      else if (k === 'style') el.style.cssText = v;
      else if (k.startsWith('on')) el.addEventListener(k.slice(2), v);
      else if (k in el && k !== 'list') el[k] = v;
      else el.setAttribute(k, v === true ? '' : v);
    }
    for (const c of children.flat()) {
      if (c === undefined || c === null || c === false) continue;
      el.append(c.nodeType ? c : document.createTextNode(String(c)));
    }
    return el;
  }

  const dpr = () => window.devicePixelRatio || 1;
  const persist = () => vscode.setState({ zoom, grid: showGrid, dark, leftTab });
  const sendOptions = () => vscode.postMessage({ type: 'options', zoom, dark, dpr: dpr() });
  let elementsByIndex = new Map();
  function el(i) { return elementsByIndex.get(i); }
  const fmt = (n) => (Math.abs(n - Math.round(n)) < 0.05 ? String(Math.round(n)) : n.toFixed(1));

  // ---------- layout ----------
  const kindBadge = h('span', { class: 'badge', title: '' });
  const logo = document.body.dataset.icon;
  const zoomLabel = h('span', { class: 'zoom-label' });
  const status = h('span', { class: 'status' });
  const spinner = h('span', { class: 'spinner', hidden: true });
  const gridBtn = h('button', { class: 'tb', title: 'Toggle grid', onclick: () => { showGrid = !showGrid; persist(); renderSurface(); updateToolbar(); } }, 'Grid');
  const darkBtn = h('button', { class: 'tb', title: 'Dark artboard', onclick: () => { dark = !dark; persist(); updateToolbar(); sendOptions(); } }, 'Dark');
  const toolbar = h('div', { class: 'toolbar' },
    kindBadge,
    h('button', { class: 'tb', title: 'Zoom out', onclick: () => setZoom(zoom / 1.25) }, '−'),
    zoomLabel,
    h('button', { class: 'tb', title: 'Zoom in', onclick: () => setZoom(zoom * 1.25) }, '+'),
    h('button', { class: 'tb', title: 'Actual size', onclick: () => setZoom(1) }, '1:1'),
    gridBtn,
    darkBtn,
    h('button', { class: 'tb', title: 'Re-render', onclick: () => vscode.postMessage({ type: 'refresh' }) }, '↻'),
    spinner,
    status,
  );

  const leftBody = h('div', { class: 'panel-body' });
  const tabToolbox = h('button', { class: 'tab', onclick: () => setLeftTab('toolbox') }, 'Toolbox');
  const tabOutline = h('button', { class: 'tab', onclick: () => setLeftTab('outline') }, 'Outline');
  const left = h('div', { class: 'left' }, h('div', { class: 'tabs' }, tabToolbox, tabOutline), leftBody);

  const artboard = h('div', { class: 'artboard', tabIndex: 0 });
  const center = h('div', { class: 'center' }, artboard);
  const right = h('div', { class: 'right' });
  app.append(toolbar, h('div', { class: 'main' }, left, center, right));

  function setLeftTab(tab) {
    leftTab = tab;
    persist();
    renderLeft();
  }

  function setZoom(value) {
    zoom = Math.min(4, Math.max(0.25, Math.round(value * 100) / 100));
    persist();
    updateToolbar();
    renderSurface();
    sendOptions();
  }

  function updateToolbar() {
    zoomLabel.textContent = Math.round(zoom * 100) + '%';
    gridBtn.classList.toggle('on', showGrid);
    darkBtn.classList.toggle('on', dark);
    spinner.hidden = !busy;
    if (data) {
      const labels = { wpf: 'WPF', rpf: 'RPF', unknown: 'XAML' };
      kindBadge.className = 'badge ' + (data.kind || 'unknown');
      kindBadge.textContent = '';
      if (data.kind === 'rpf' && logo) {
        kindBadge.append(h('img', { src: logo, alt: 'RPF', class: 'logo' }));
      } else {
        kindBadge.textContent = labels[data.kind] || 'XAML';
      }
      kindBadge.title = (data.project ? data.project + ' · ' : '') + 'rendered by the RPF Skia runtime on ' + data.platform;
    } else {
      kindBadge.textContent = 'XAML';
    }
  }

  function setStatus(text, error, line) {
    status.textContent = text;
    status.className = 'status' + (error ? ' error' : '');
    status.onclick = line ? () => vscode.postMessage({ type: 'reveal', line }) : null;
    status.style.cursor = line ? 'pointer' : '';
  }

  // ---------- surface ----------
  function renderSurface() {
    artboard.textContent = '';
    if (!data || !data.png) {
      artboard.append(h('div', { class: 'empty' }, data && data.diagnostics && data.diagnostics.length ? data.diagnostics[0].message : 'Rendering…'));
      return;
    }
    const w = data.width * zoom;
    const hgt = data.height * zoom;
    const stage = h('div', { class: 'stage' + (showGrid ? ' grid' : ''), style: `width:${w}px;height:${hgt}px;--cell:${Math.max(4, 8 * zoom)}px` });
    const img = h('img', { src: 'data:image/png;base64,' + data.png, width: w, height: hgt, draggable: false });
    const overlay = h('div', { class: 'overlay' });
    if (!data.ok) stage.classList.add('stale');
    stage.append(img, overlay);

    for (const e of data.elements) {
      const box = h('div', { class: 'box' + (e.index === selected ? ' sel' : ''), 'data-i': e.index, style: boxStyle(e), title: e.type + (e.name ? ' · ' + e.name : '') });
      overlay.append(box);
    }
    const s = el(selected);
    if (s) overlay.append(...selectionHandles(s));
    artboard.append(stage);

    overlay.addEventListener('mousedown', onSurfaceDown);
    overlay.addEventListener('dragover', (ev) => { ev.preventDefault(); markDrop(ev, overlay); });
    overlay.addEventListener('dragleave', () => clearDrop(overlay));
    overlay.addEventListener('drop', (ev) => onDrop(ev, overlay));
  }

  function boxStyle(e, override) {
    const r = override || e;
    return `left:${r.x * zoom}px;top:${r.y * zoom}px;width:${Math.max(1, r.width * zoom)}px;height:${Math.max(1, r.height * zoom)}px`;
  }

  const handleDefs = [
    ['nw', 0, 0], ['n', 0.5, 0], ['ne', 1, 0], ['e', 1, 0.5], ['se', 1, 1], ['s', 0.5, 1], ['sw', 0, 1], ['w', 0, 0.5],
  ];

  function selectionHandles(e) {
    const frame = h('div', { class: 'frame', style: boxStyle(e) });
    for (const [dir, fx, fy] of handleDefs) {
      frame.append(h('div', { class: 'handle h-' + dir, 'data-dir': dir, style: `left:${fx * 100}%;top:${fy * 100}%` }));
    }
    frame.append(h('div', { class: 'tag' }, e.type + (e.name ? ' · ' + e.name : '')));
    return [frame];
  }

  function hit(ev, overlay) {
    const r = overlay.getBoundingClientRect();
    const x = (ev.clientX - r.left) / zoom;
    const y = (ev.clientY - r.top) / zoom;
    let best = null;
    for (const e of data.elements) {
      if (x >= e.x && y >= e.y && x < e.x + e.width && y < e.y + e.height) {
        if (!best || e.depth > best.depth || (e.depth === best.depth && e.width * e.height <= best.width * best.height)) best = e;
      }
    }
    return { element: best, x, y };
  }

  function onSurfaceDown(ev) {
    if (ev.button !== 0 || !data) return;
    artboard.focus({ preventScroll: true });
    const overlay = ev.currentTarget;
    const dir = ev.target && ev.target.dataset ? ev.target.dataset.dir : undefined;
    const current = el(selected);
    if (dir && current) {
      startDrag(ev, current, 'resize', dir);
      return;
    }
    const { element } = hit(ev, overlay);
    if (!element) return;
    select(element.index, true);
    if (parentType(element) === 'Canvas') startDrag(ev, element, 'move');
  }

  const parentOf = (e) => (e.parent >= 0 ? el(e.parent) : undefined);
  const parentType = (e) => (parentOf(e) ? parentOf(e).type : undefined);

  function startDrag(ev, element, mode, dir) {
    drag = { mode, dir, element, sx: ev.clientX, sy: ev.clientY, rect: { x: element.x, y: element.y, width: element.width, height: element.height }, moved: false };
    window.addEventListener('mousemove', onDragMove);
    window.addEventListener('mouseup', onDragEnd);
    ev.preventDefault();
  }

  function onDragMove(ev) {
    if (!drag) return;
    const dx = (ev.clientX - drag.sx) / zoom;
    const dy = (ev.clientY - drag.sy) / zoom;
    if (!drag.moved && Math.abs(dx) + Math.abs(dy) < 3) return;
    drag.moved = true;
    const r = { ...drag.rect };
    if (drag.mode === 'move') {
      r.x += dx;
      r.y += dy;
    } else {
      const d = drag.dir;
      if (d.includes('e')) r.width = Math.max(4, r.width + dx);
      if (d.includes('s')) r.height = Math.max(4, r.height + dy);
      if (d.includes('w')) { r.width = Math.max(4, r.width - dx); r.x += dx; }
      if (d.includes('n')) { r.height = Math.max(4, r.height - dy); r.y += dy; }
    }
    drag.current = r;
    const frame = artboard.querySelector('.frame');
    if (frame) frame.style.cssText = boxStyle(drag.element, r);
  }

  function onDragEnd() {
    window.removeEventListener('mousemove', onDragMove);
    window.removeEventListener('mouseup', onDragEnd);
    const d = drag;
    drag = null;
    if (!d || !d.moved || !d.current) return;
    const e = d.element;
    const r = d.current;
    const values = {};
    const parent = parentOf(e);
    if (d.mode === 'move') {
      values['Canvas.Left'] = fmt(r.x - (parent ? parent.x : 0));
      values['Canvas.Top'] = fmt(r.y - (parent ? parent.y : 0));
    } else {
      if (r.width !== d.rect.width) values.Width = fmt(r.width);
      if (r.height !== d.rect.height) values.Height = fmt(r.height);
      if (parent && parent.type === 'Canvas' && (r.x !== d.rect.x || r.y !== d.rect.y)) {
        values['Canvas.Left'] = fmt(r.x - parent.x);
        values['Canvas.Top'] = fmt(r.y - parent.y);
      }
    }
    vscode.postMessage({ type: 'setProps', index: e.index, values });
  }

  artboard.addEventListener('keydown', (ev) => {
    const e = el(selected);
    if (!e) return;
    if (ev.key === 'Delete' || ev.key === 'Backspace') {
      vscode.postMessage({ type: 'delete', index: e.index });
      ev.preventDefault();
    } else if (parentType(e) === 'Canvas' && ev.key.startsWith('Arrow')) {
      const step = ev.shiftKey ? 10 : 1;
      const left = parseFloat(e.values['Canvas.Left'] ?? e.set['Canvas.Left'] ?? '0') || 0;
      const top = parseFloat(e.values['Canvas.Top'] ?? e.set['Canvas.Top'] ?? '0') || 0;
      const dx = ev.key === 'ArrowRight' ? step : ev.key === 'ArrowLeft' ? -step : 0;
      const dy = ev.key === 'ArrowDown' ? step : ev.key === 'ArrowUp' ? -step : 0;
      vscode.postMessage({ type: 'setProps', index: e.index, values: { 'Canvas.Left': fmt(left + dx), 'Canvas.Top': fmt(top + dy) } });
      ev.preventDefault();
    }
  });

  // ---------- drag & drop from toolbox ----------
  function dropTarget(ev, overlay) {
    const { element, x, y } = hit(ev, overlay);
    let target = element;
    while (target && !target.container) target = parentOf(target);
    return { target: target || data.elements[0], x, y };
  }

  function markDrop(ev, overlay) {
    clearDrop(overlay);
    const { target } = dropTarget(ev, overlay);
    const box = target && overlay.querySelector(`.box[data-i="${target.index}"]`);
    if (box) box.classList.add('drop');
  }

  function clearDrop(overlay) {
    overlay.querySelectorAll('.box.drop').forEach((b) => b.classList.remove('drop'));
  }

  function onDrop(ev, overlay) {
    ev.preventDefault();
    clearDrop(overlay);
    const name = ev.dataTransfer && ev.dataTransfer.getData('text/plain');
    const item = toolbox.find((t) => t.name === name);
    if (!item || !data) return;
    const { target, x, y } = dropTarget(ev, overlay);
    const attrs = {};
    const lx = fmt(x - target.x);
    const ly = fmt(y - target.y);
    if (target.type === 'Canvas') {
      attrs['Canvas.Left'] = lx;
      attrs['Canvas.Top'] = ly;
    } else if (target.type === 'Grid') {
      attrs.HorizontalAlignment = 'Left';
      attrs.VerticalAlignment = 'Top';
      attrs.Margin = `${lx},${ly},0,0`;
    }
    vscode.postMessage({ type: 'insert', parent: target.index, snippet: item.snippet, attrs });
  }

  // ---------- left panel ----------
  const supportedSet = () => (data && data.supported && data.supported.length ? new Set(data.supported) : null);

  function renderLeft() {
    tabToolbox.classList.toggle('active', leftTab === 'toolbox');
    tabOutline.classList.toggle('active', leftTab === 'outline');
    leftBody.textContent = '';
    if (leftTab === 'outline') {
      renderOutline();
      return;
    }
    const supported = supportedSet();
    leftBody.append(h('input', { class: 'search', placeholder: 'Search toolbox', value: toolboxFilter, oninput: (ev) => { toolboxFilter = ev.target.value; renderToolboxList(list); } }));
    const list = h('div', { class: 'list' });
    leftBody.append(list);
    renderToolboxList(list, supported);
  }

  function renderToolboxList(list, supported = supportedSet()) {
    list.textContent = '';
    const q = toolboxFilter.toLowerCase();
    let category = '';
    for (const item of toolbox) {
      if (q && !item.name.toLowerCase().includes(q)) continue;
      if (supported && !supported.has(item.name)) continue;
      if (item.category !== category) {
        category = item.category;
        list.append(h('div', { class: 'group' }, category));
      }
      list.append(h('div', {
        class: 'item', draggable: true, title: 'Drag onto the artboard, or double-click to add to the selection',
        ondragstart: (ev) => { ev.dataTransfer.setData('text/plain', item.name); ev.dataTransfer.effectAllowed = 'copy'; },
        ondblclick: () => vscode.postMessage({ type: 'insert', parent: selected, snippet: item.snippet, attrs: {} }),
      }, item.name));
    }
  }

  function renderOutline() {
    if (!data) return;
    const list = h('div', { class: 'list' });
    for (const e of data.elements) {
      list.append(h('div', {
        class: 'item outline' + (e.index === selected ? ' active' : ''), style: `padding-left:${8 + e.depth * 14}px`,
        onclick: () => select(e.index, true),
      }, h('span', { class: 'type' }, e.type), e.name ? h('span', { class: 'name' }, ' ' + e.name) : null));
    }
    leftBody.append(list);
  }

  // ---------- properties ----------
  function select(index, notify) {
    selected = index;
    if (notify) vscode.postMessage({ type: 'select', index });
    renderSurface();
    renderProps();
    if (leftTab === 'outline') renderLeft();
  }

  function renderProps() {
    right.textContent = '';
    const e = el(selected);
    if (!e) {
      right.append(h('div', { class: 'hint' }, 'Select an element on the artboard, in the outline, or place the caret in the XAML.'));
      return;
    }
    right.append(
      h('div', { class: 'prop-head' }, h('b', {}, e.type), e.name ? h('span', { class: 'name' }, ' ' + e.name) : null),
      h('div', { class: 'prop-tools' },
        h('input', { class: 'search', placeholder: 'Search properties', value: filter, oninput: (ev) => { filter = ev.target.value; renderPropRows(rows, e); } }),
        h('label', { class: 'chk' }, h('input', { type: 'checkbox', checked: setOnly, onchange: (ev) => { setOnly = ev.target.checked; renderPropRows(rows, e); } }), 'Set only'),
      ),
    );
    const rows = h('div', { class: 'rows' });
    right.append(rows);
    renderPropRows(rows, e);
    const wrappers = ['Grid', 'StackPanel', 'Border', 'ScrollViewer', 'Canvas'];
    function wrapSelection(ev) {
      const wrapper = ev.currentTarget.value;
      if (wrappers.includes(wrapper) && el(selected) === e) {
        vscode.postMessage({ type: 'wrap', index: selected, wrapper });
      }
      ev.currentTarget.value = '';
    }
    const wrap = h('select', { class: 'wrap', onchange: wrapSelection },
      h('option', { value: '' }, 'Wrap in…'), ...wrappers.map((w) => h('option', { value: w }, w)));
    right.append(h('div', { class: 'actions' }, wrap, h('button', { class: 'danger', onclick: () => vscode.postMessage({ type: 'delete', index: e.index }) }, 'Delete')));
  }

  function renderPropRows(rows, e) {
    rows.textContent = '';
    const props = [...(data.types[e.type] || [])];
    const parent = parentOf(e);
    for (const a of (parent && attached[parent.type]) || []) {
      props.push({ n: a.name, k: a.values ? 'enum' : 'string', c: 'Attached', e: a.values });
    }
    const q = filter.toLowerCase();
    const groups = new Map();
    for (const p of props) {
      if (q && !p.n.toLowerCase().includes(q)) continue;
      if (setOnly && !(p.n in e.set)) continue;
      if (!groups.has(p.c)) groups.set(p.c, []);
      groups.get(p.c).push(p);
    }
    const order = ['Attached', 'Common', 'Text', 'Brush', 'Layout', 'Other'];
    const keys = [...groups.keys()].sort((a, b) => (order.indexOf(a) + 100) % 100 - (order.indexOf(b) + 100) % 100);
    for (const key of keys) {
      rows.append(h('div', { class: 'group' }, key));
      for (const p of groups.get(key)) rows.append(propRow(e, p));
    }
    if (!keys.length) rows.append(h('div', { class: 'hint' }, 'No matching properties.'));
  }

  function propRow(e, p) {
    const isSet = p.n in e.set;
    const value = isSet ? e.set[p.n] : (e.values[p.n] ?? '');
    const commit = (v) => {
      if (v === value) return;
      vscode.postMessage({ type: 'setProps', index: e.index, values: { [p.n]: v === '' ? null : v } });
    };
    let editor;
    const options = p.k === 'bool' ? ['True', 'False'] : p.k === 'enum' ? (p.e || []) : null;
    if (options) {
      const list = options.includes(value) || value === '' ? options : [value, ...options];
      editor = h('select', { onchange: (ev) => commit(ev.target.value) }, h('option', { value: '' }, isSet ? '(clear)' : value), ...list.map((o) => h('option', { value: o, selected: o === value && isSet }, o)));
      if (!isSet) editor.selectedIndex = 0;
    } else {
      const input = h('input', { type: 'text', value, spellcheck: false, onchange: (ev) => commit(ev.target.value), onkeydown: (ev) => { if (ev.key === 'Enter') ev.target.blur(); } });
      editor = input;
      if (p.k === 'brush') {
        const m = /^#([0-9a-fA-F]{2})?([0-9a-fA-F]{6})$/.exec(value);
        const color = h('input', { type: 'color', class: 'swatch', value: m ? '#' + m[2] : '#000000',
          onchange: (ev) => { const alpha = m && m[1] ? m[1] : ''; commit('#' + alpha + ev.target.value.slice(1).toUpperCase()); } });
        editor = h('div', { class: 'brush' }, color, input);
      }
    }
    return h('div', { class: 'row' + (isSet ? ' set' : '') }, h('label', { title: p.n + (isSet ? ' (set in XAML)' : ' (default)') }, p.n), editor);
  }

  function record(v) {
    return v !== null && typeof v === 'object' && Object.getPrototypeOf(v) === Object.prototype;
  }

  function strings(v) { return Array.isArray(v) && v.every((s) => typeof s === 'string'); }
  function props(v) { return record(v) && strings(Object.values(v)); }
  function index(v) { return Number.isSafeInteger(v) && v >= -1; }

  function validMessage(m) {
    switch (m.type) {
      case 'busy': return true;
      case 'select': return index(m.index);
      case 'init':
        return typeof m.dark === 'boolean' && Array.isArray(m.toolbox) &&
          m.toolbox.every((t) => record(t) && ['name', 'category', 'snippet'].every((k) => typeof t[k] === 'string')) &&
          record(m.attached) && Object.values(m.attached).every((a) => Array.isArray(a) &&
            a.every((p) => record(p) && typeof p.name === 'string' && (p.values === undefined || strings(p.values))));
      case 'render':
        return typeof m.ok === 'boolean' && ['wpf', 'rpf', 'unknown'].includes(m.kind) &&
          typeof m.platform === 'string' && (m.project === undefined || typeof m.project === 'string') &&
          Array.isArray(m.diagnostics) && m.diagnostics.every((d) => record(d) && typeof d.message === 'string' && Number.isSafeInteger(d.line)) &&
          (!m.ok || (index(m.selected) && typeof m.rootType === 'string' && typeof m.png === 'string' &&
            Number.isFinite(m.width) && m.width >= 0 && Number.isFinite(m.height) && m.height >= 0 &&
            (m.supported === undefined || strings(m.supported)) &&
            record(m.types) && Object.values(m.types).every((a) => Array.isArray(a) && a.every((p) =>
              record(p) && ['n', 'k', 'c'].every((k) => typeof p[k] === 'string') && (p.e == null || strings(p.e)))) &&
            Array.isArray(m.elements) && m.elements.every((e) => record(e) && index(e.index) && index(e.parent) &&
              e.parent < e.index && typeof e.container === 'boolean' &&
              typeof e.type === 'string' && (e.name == null || typeof e.name === 'string') &&
              ['x', 'y', 'width', 'height', 'depth'].every((k) => Number.isFinite(e[k])) && props(e.set) && props(e.values))));
      default: return false;
    }
  }
  // ---------- messages ----------
  const token = document.body.dataset.messageToken;
  delete document.body.dataset.messageToken;

  function receiveHostMessage(ev) {
    // VS Code forwards from its same-origin wrapper and masks window.parent.
    if (!ev.isTrusted || !ev.origin || ev.origin === 'null' || ev.origin !== window.origin) return;
    const m = ev.data;
    if (!token || !record(m) || m.messageToken !== token || !validMessage(m)) return;
    switch (m.type) {
      case 'init':
        dark = saved.dark !== undefined ? dark : m.dark;
        toolbox = m.toolbox || [];
        attached = m.attached || {};
        updateToolbar();
        renderLeft();
        sendOptions();
        break;
      case 'busy':
        busy = true;
        updateToolbar();
        break;
      case 'select':
        selected = m.index;
        renderSurface();
        renderProps();
        if (leftTab === 'outline') renderLeft();
        break;
      case 'render': {
        const previous = data;
        if (m.ok) {
          const entries = new Map();
          for (const element of m.elements) {
            if (entries.has(element.index)) return;
            entries.set(element.index, element);
          }
          elementsByIndex = entries;
          data = m;
          selected = m.selected;
          setStatus(`${m.rootType} · ${m.width}×${m.height} · ${m.elements.length} elements`, false);
        } else {
          data = previous ? { ...previous, ok: false, kind: m.kind, platform: m.platform, project: m.project } : m;
          const d = (m.diagnostics || [])[0];
          setStatus(d ? `Line ${d.line}: ${d.message}` : 'Render failed', true, d ? d.line : 0);
        }
        busy = false;
        updateToolbar();
        renderSurface();
        renderProps();
        renderLeft();
        break;
      }
    }
  }

  window.addEventListener('message', receiveHostMessage);
  updateToolbar();
  renderSurface();
  vscode.postMessage({ type: 'ready', dpr: dpr() });
})();
