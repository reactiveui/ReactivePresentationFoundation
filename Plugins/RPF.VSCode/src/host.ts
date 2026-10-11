import { ChildProcessWithoutNullStreams, spawn } from 'node:child_process';
import { existsSync, statSync } from 'node:fs';
import { homedir } from 'node:os';
import * as path from 'node:path';
import * as readline from 'node:readline';
import { HostReady, HostResponse, RenderRequest } from './protocol';

export interface HostLocation {
  dotnet: string;
  dll: string;
}

export interface HostSettings {
  dotnetPath: string;
  hostPath: string;
  extensionPath: string;
}

const exe = process.platform === 'win32' ? 'dotnet.exe' : 'dotnet';

export function findDotnet(configured: string): string | undefined {
  const candidates: string[] = [];
  if (configured.trim()) {
    candidates.push(configured.trim());
  }
  if (process.env.DOTNET_ROOT) {
    candidates.push(path.join(process.env.DOTNET_ROOT, exe));
  }
  for (const dir of (process.env.PATH ?? '').split(path.delimiter)) {
    if (dir) {
      candidates.push(path.join(dir, exe));
    }
  }
  candidates.push(
    path.join(process.env.ProgramFiles ?? 'C:\\Program Files', 'dotnet', exe),
    '/usr/local/share/dotnet/dotnet',
    '/usr/share/dotnet/dotnet',
    '/usr/lib/dotnet/dotnet',
    '/opt/homebrew/opt/dotnet/libexec/dotnet',
    path.join(homedir(), '.dotnet', exe),
  );
  return candidates.find((c) => existsSync(c) && statSync(c).isFile());
}

/** Bundled host, then a repository build of Plugins/RPF.Designer.Host when running from source. */
export function findHostDll(settings: HostSettings): string | undefined {
  const configured = settings.hostPath.trim();
  const candidates: string[] = [];
  if (configured) {
    candidates.push(configured, path.join(configured, 'RPF.Designer.Host.dll'));
  }
  candidates.push(path.join(settings.extensionPath, 'host', 'RPF.Designer.Host.dll'));
  for (const config of ['Release', 'Debug']) {
    candidates.push(path.join(settings.extensionPath, '..', 'RPF.Designer.Host', 'bin', config, 'net10.0', 'RPF.Designer.Host.dll'));
  }
  return candidates.find((c) => existsSync(c) && statSync(c).isFile());
}

type Pending = { resolve: (r: HostResponse) => void };

/** Owns the cross-platform .NET designer host process and serialises render requests to it. */
export class DesignerHost {
  private process: ChildProcessWithoutNullStreams | undefined;
  private pending = new Map<number, Pending>();
  private nextId = 0;
  private ready: HostReady | undefined;
  private starting: Promise<void> | undefined;

  constructor(
    private readonly getSettings: () => HostSettings,
    private readonly log: (message: string) => void,
    private readonly isTrusted: () => boolean,
  ) {}

  get capabilities(): HostReady | undefined {
    return this.ready;
  }

  /** Renders a document; failures are returned as a response with an error diagnostic. */
  async render(request: Omit<RenderRequest, 'id' | 'command'>): Promise<HostResponse> {
    const id = ++this.nextId;
    if (!this.isTrusted()) {
      return failure(id, 'Trust this workspace before using the RPF XAML Designer.');
    }
    try {
      await this.ensureStarted();
    } catch (error) {
      return failure(id, error instanceof Error ? error.message : String(error));
    }
    return new Promise<HostResponse>((resolve) => {
      const timer = setTimeout(() => {
        this.pending.delete(id);
        resolve(failure(id, 'The designer host did not answer within 120 seconds.'));
      }, 120_000);
      this.pending.set(id, {
        resolve: (r) => {
          clearTimeout(timer);
          resolve(r);
        },
      });
      const payload: RenderRequest = { ...request, id, command: 'render' };
      this.process!.stdin.write(JSON.stringify(payload) + '\n');
    });
  }

  private ensureStarted(): Promise<void> {
    if (this.process && !this.process.killed && this.ready) {
      return Promise.resolve();
    }
    this.starting ??= this.start().finally(() => {
      this.starting = undefined;
    });
    return this.starting;
  }

  private start(): Promise<void> {
    const settings = this.getSettings();
    const dotnet = findDotnet(settings.dotnetPath);
    if (!dotnet) {
      return Promise.reject(new Error('The .NET runtime was not found. Install .NET 10 or newer, or set "rpf.designer.dotnetPath".'));
    }
    const dll = findHostDll(settings);
    if (!dll) {
      return Promise.reject(new Error('RPF.Designer.Host.dll was not found. Run "npm run host" in Plugins/RPF.VSCode, or set "rpf.designer.hostPath".'));
    }
    this.log(`Starting host: ${dotnet} ${dll}`);
    return new Promise<void>((resolve, reject) => {
      const child = spawn(dotnet, [dll], {
        cwd: path.dirname(dll),
        env: { ...process.env, DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1', DOTNET_ROLL_FORWARD: process.env.DOTNET_ROLL_FORWARD ?? 'LatestMajor' },
      });
      this.process = child;
      let stderr = '';
      child.stderr.setEncoding('utf8');
      child.stderr.on('data', (chunk: string) => {
        stderr += chunk;
        this.log(`host: ${chunk.trimEnd()}`);
      });
      child.on('error', (error) => {
        this.process = undefined;
        reject(new Error(`Could not start dotnet: ${error.message}`));
      });
      child.on('exit', (code) => {
        this.log(`Host exited with code ${code}`);
        this.process = undefined;
        this.ready = undefined;
        const message = stderr.trim() ? `The designer host exited: ${stderr.trim().split('\n')[0]}` : 'The designer host exited.';
        for (const [id, p] of this.pending) {
          p.resolve(failure(id, message));
        }
        this.pending.clear();
        reject(new Error(message));
      });
      const lines = readline.createInterface({ input: child.stdout, crlfDelay: Infinity });
      lines.on('line', (line) => {
        let message: HostReady | HostResponse;
        try {
          message = JSON.parse(line);
        } catch {
          this.log(`host (unparsed): ${line}`);
          return;
        }
        if ('ready' in message) {
          this.ready = message;
          resolve();
          return;
        }
        const pending = this.pending.get(message.id);
        if (pending) {
          this.pending.delete(message.id);
          pending.resolve({ ...message, elements: message.elements ?? [], diagnostics: message.diagnostics ?? [], types: message.types ?? {} });
        }
      });
    });
  }

  restart(): void {
    this.dispose();
  }

  dispose(): void {
    const child = this.process;
    this.process = undefined;
    this.ready = undefined;
    if (child && !child.killed) {
      try {
        child.stdin.write('{"command":"shutdown"}\n');
      } catch {
        // already closed
      }
      setTimeout(() => child.kill(), 500).unref();
    }
  }
}

function failure(id: number, message: string): HostResponse {
  return { id, ok: false, width: 0, height: 0, elements: [], types: {}, diagnostics: [{ severity: 'error', message, line: 1, column: 1 }] };
}
