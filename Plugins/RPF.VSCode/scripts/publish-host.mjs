// Publishes Plugins/RPF.Designer.Host (framework-dependent) into ./host, keeping only desktop Skia natives.
import { spawnSync } from 'node:child_process';
import { existsSync, readdirSync, rmSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const project = resolve(root, '..', 'RPF.Designer.Host', 'RPF.Designer.Host.csproj');
const out = join(root, 'host');
rmSync(out, { recursive: true, force: true });

const result = spawnSync('dotnet', ['publish', project, '-c', 'Release', '-o', out, '-p:DebugType=None', '-p:DebugSymbols=false', '-p:GenerateDocumentationFile=false', '-p:TreatWarningsAsErrors=false', '-p:RunAnalyzers=false', '-p:EnforceCodeStyleInBuild=false'], {
  stdio: 'inherit',
  shell: process.platform === 'win32',
});
if (result.status !== 0) {
  process.exit(result.status ?? 1);
}

// Same keep-list as the Rider plugin: Windows, Linux and macOS on x64/arm64.
const keep = new Set(['win-x64', 'win-arm64', 'linux-x64', 'linux-arm64', 'linux-musl-x64', 'osx']);
const runtimes = join(out, 'runtimes');
if (existsSync(runtimes)) {
  for (const name of readdirSync(runtimes)) {
    if (!keep.has(name)) {
      rmSync(join(runtimes, name), { recursive: true, force: true });
    }
  }
}
// Native debug symbols are ~200 MB and useless to end users.
const stripPdb = (dir) => {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) stripPdb(full);
    else if (entry.name.endsWith('.pdb')) rmSync(full);
  }
};
stripPdb(out);
console.log(`Host published to ${out}`);
