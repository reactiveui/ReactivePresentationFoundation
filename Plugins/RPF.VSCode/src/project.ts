import { existsSync, readdirSync, readFileSync } from 'node:fs';
import * as path from 'node:path';
import { ProjectKind } from './protocol';

export interface ProjectInfo {
  /** Directory of the nearest project file, if any. */
  directory?: string;
  projectFile?: string;
  kind: ProjectKind;
}

/** Detects the nearest .csproj/.vbproj/.fsproj above the XAML file and whether it uses RPF or Microsoft WPF. */
export function detectProject(xamlPath: string, override: 'auto' | 'wpf' | 'rpf'): ProjectInfo {
  let dir = path.dirname(xamlPath);
  for (let depth = 0; depth < 12; depth++) {
    const file = safeList(dir).find((f) => /\.(cs|vb|fs)proj$/i.test(f));
    if (file) {
      const projectFile = path.join(dir, file);
      return { directory: dir, projectFile, kind: override !== 'auto' ? override : classify(projectFile) };
    }
    const parent = path.dirname(dir);
    if (parent === dir) {
      break;
    }
    dir = parent;
  }
  return { kind: override !== 'auto' ? override : 'unknown' };
}

/** Classifies project text: ReactiveUI.RPF.Sdk or any RPF.* reference is RPF; UseWPF or the WindowsDesktop SDK is WPF. */
export function classifyProjectText(text: string): ProjectKind {
  if (/Sdk\s*=\s*"(?:ReactiveUI\.)?RPF\.Sdk|<Sdk\s+Name\s*=\s*"(?:ReactiveUI\.)?RPF\.Sdk|Include\s*=\s*"(?:ReactiveUI\.)?RPF\.[A-Za-z.]+"/i.test(text)) {
    return 'rpf';
  }
  if (/<UseWPF>\s*true\s*<\/UseWPF>|Microsoft\.NET\.Sdk\.WindowsDesktop/i.test(text)) {
    return 'wpf';
  }
  return 'unknown';
}

function classify(projectFile: string): ProjectKind {
  try {
    const kind = classifyProjectText(readFileSync(projectFile, 'utf8'));
    if (kind !== 'unknown') {
      return kind;
    }
    // Shared props may switch the SDK for a whole repository.
    for (const name of ['Directory.Build.props', 'Directory.Build.targets', 'global.json']) {
      let dir = path.dirname(projectFile);
      for (let depth = 0; depth < 8; depth++) {
        const candidate = path.join(dir, name);
        if (existsSync(candidate) && /RPF\.Sdk/.test(readFileSync(candidate, 'utf8'))) {
          return 'rpf';
        }
        const parent = path.dirname(dir);
        if (parent === dir) break;
        dir = parent;
      }
    }
  } catch {
    // unreadable project: fall through
  }
  return 'unknown';
}

function safeList(dir: string): string[] {
  try {
    return readdirSync(dir);
  } catch {
    return [];
  }
}
