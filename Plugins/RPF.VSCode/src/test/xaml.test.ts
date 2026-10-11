import assert from 'node:assert/strict';
import { test } from 'node:test';
import { applyChanges, deleteNode, insertAfter, insertChild, setAttributes, wrapNode } from '../edits';
import { classifyProjectText } from '../project';
import { findAt, flatten, lineColumnToOffset, scan } from '../scanner';

const doc = `<Window x:Class="A.B">
    <Grid>
        <Button Content="Hi" />
        <TextBlock Text="x"></TextBlock>
    </Grid>
</Window>`;

test('scanner builds the element tree with offsets', () => {
  const root = scan(doc)!;
  assert.strictEqual(root.name, 'Window');
  assert.deepEqual(flatten(root).map((n) => n.name), ['Window', 'Grid', 'Button', 'TextBlock']);
  const button = flatten(root)[2];
  assert.strictEqual(button.selfClosing, true);
  assert.strictEqual(doc.slice(button.start, button.end), '<Button Content="Hi" />');
  assert.strictEqual(button.attr('Content')!.value, 'Hi');
  assert.deepEqual(button.path(), [0, 0]);
});

test('scanner tolerates half-typed documents', () => {
  const root = scan('<Grid><Button Content="a" ')!;
  assert.strictEqual(root.name, 'Grid');
  assert.strictEqual(root.children[0].name, 'Button');
});

test('findAt returns the innermost element and lineColumnToOffset maps host positions', () => {
  const root = scan(doc)!;
  const offset = doc.indexOf('Content');
  assert.strictEqual(findAt(root, offset)!.name, 'Button');
  assert.strictEqual(lineColumnToOffset(doc, 3, 10), doc.indexOf('<Button') + 1);
});

test('setAttributes replaces, inserts and removes', () => {
  const button = flatten(scan(doc)!)[2];
  const out = applyChanges(doc, setAttributes(doc, button, { Content: 'A "q"', Width: '10' }));
  assert.match(out, /<Button Width="10" Content="A &quot;q&quot;" \/>/);
  const removed = applyChanges(doc, setAttributes(doc, button, { Content: null }));
  assert.match(removed, /<Button \/>/);
});

test('insertChild expands self-closing and appends before the end tag', () => {
  const grid = flatten(scan(doc)!)[1];
  const out = applyChanges(doc, insertChild(doc, grid, '<Label Content="L" />', { 'Grid.Row': '1' }));
  assert.match(out, /<Label Grid\.Row="1" Content="L" \/>\n    <\/Grid>/);
  const empty = '<Grid />';
  const expanded = applyChanges(empty, insertChild(empty, scan(empty)!, '<Button />'));
  assert.strictEqual(expanded, '<Grid>\n    <Button />\n</Grid>');
  assert.ok(scan(out));
});

test('insertAfter, deleteNode and wrapNode keep the document well formed', () => {
  const button = flatten(scan(doc)!)[2];
  const after = applyChanges(doc, insertAfter(doc, button, '<CheckBox />'));
  assert.deepEqual(flatten(scan(after)!).map((n) => n.name), ['Window', 'Grid', 'Button', 'CheckBox', 'TextBlock']);
  const removed = applyChanges(doc, deleteNode(doc, button));
  assert.deepEqual(flatten(scan(removed)!).map((n) => n.name), ['Window', 'Grid', 'TextBlock']);
  const wrapped = applyChanges(doc, wrapNode(doc, button, 'Border'));
  assert.deepEqual(flatten(scan(wrapped)!).map((n) => n.name), ['Window', 'Grid', 'Border', 'Button', 'TextBlock']);
});

test('project kind is detected for RPF and WPF projects', () => {
  assert.strictEqual(classifyProjectText('<Project Sdk="ReactiveUI.RPF.Sdk/0.1.0"><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>'), 'rpf');
  assert.strictEqual(classifyProjectText('<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="RPF.Reactive" Version="1" /></ItemGroup></Project>'), 'rpf');
  assert.strictEqual(classifyProjectText('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>'), 'wpf');
  assert.strictEqual(classifyProjectText('<Project Sdk="Microsoft.NET.Sdk"></Project>'), 'unknown');
});
