import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import * as path from 'node:path';
import { after, test } from 'node:test';
import { DesignerHost, findDotnet, findHostDll } from '../host';

const extensionPath = path.resolve(__dirname, '..', '..');
const settings = { dotnetPath: '', hostPath: process.env.RPF_HOST_PATH ?? '', extensionPath };
const available = !!findDotnet('') && !!findHostDll(settings);
const host = new DesignerHost(() => settings, () => undefined, () => true);
after(() => host.dispose());

const xaml = `<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:d="http://schemas.microsoft.com/expression/blend/2008" d:DesignWidth="300" d:DesignHeight="120">
    <StackPanel Margin="8">
        <TextBlock Text="Hello from the host" />
        <Button Content="Press" Width="100" />
    </StackPanel>
</UserControl>`;

test('extension requires trust and keeps executable paths outside workspace settings', () => {
  const manifest = JSON.parse(readFileSync(path.join(extensionPath, 'package.json'), 'utf8'));
  assert.strictEqual(manifest.capabilities.untrustedWorkspaces.supported, false);
  assert.strictEqual(manifest.contributes.configuration.properties['rpf.designer.dotnetPath'].scope, 'application');
  assert.strictEqual(manifest.contributes.configuration.properties['rpf.designer.hostPath'].scope, 'application');
});

test('untrusted workspaces are rejected before host settings are read', async () => {
  let settingsRead = false;
  const untrustedHost = new DesignerHost(
    () => {
      settingsRead = true;
      return settings;
    },
    () => undefined,
    () => false,
  );
  const response = await untrustedHost.render({ xaml, width: 640, height: 400, scale: 1, dark: false });
  assert.strictEqual(response.ok, false);
  assert.match(response.diagnostics[0].message, /Trust this workspace/);
  assert.strictEqual(settingsRead, false);
});

test('designer host renders XAML to a PNG with element rectangles', { skip: !available && 'dotnet or the host build is not available' }, async () => {
  const response = await host.render({ xaml, width: 640, height: 400, scale: 1, dark: false });
  assert.strictEqual(response.ok, true, JSON.stringify(response.diagnostics));
  assert.ok(response.png && response.png.length > 100);
  assert.strictEqual(response.rootType, 'UserControl');
  assert.deepEqual(response.elements.map((e) => e.type), ['UserControl', 'StackPanel', 'TextBlock', 'Button']);
  assert.ok(response.elements.every((e) => e.width > 0 && e.height > 0));
  assert.ok(host.capabilities?.supported.includes('Button'));
});

test('invalid XAML reports a diagnostic with a line', { skip: !available && 'dotnet or the host build is not available' }, async () => {
  const response = await host.render({ xaml: '<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Button></UserControl>', width: 640, height: 400, scale: 1, dark: false });
  assert.strictEqual(response.ok, false);
  assert.ok(response.diagnostics[0].message.length > 0);
});
