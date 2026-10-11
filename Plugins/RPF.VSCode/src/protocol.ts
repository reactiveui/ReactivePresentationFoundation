/** Wire types shared with RPF.Designer.Host (line-delimited JSON, camelCase). */

export interface RenderRequest {
  id: number;
  command: 'render' | 'shutdown';
  xaml: string;
  filePath?: string;
  projectDirectory?: string;
  width: number;
  height: number;
  scale: number;
  dark: boolean;
}

export interface HostDiagnostic {
  severity: string;
  message: string;
  line: number;
  column: number;
}

export interface HostElement {
  index: number;
  type: string;
  name?: string;
  line: number;
  column: number;
  x: number;
  y: number;
  width: number;
  height: number;
  depth: number;
  parent: number;
  values: Record<string, string>;
}

/** An editable property: kind is string | bool | number | enum | brush | thickness. */
export interface HostProp {
  n: string;
  k: string;
  c: string;
  e?: string[];
}

export interface HostResponse {
  id: number;
  ok: boolean;
  png?: string;
  width: number;
  height: number;
  rootType?: string;
  elements: HostElement[];
  diagnostics: HostDiagnostic[];
  types: Record<string, HostProp[]>;
}

export interface HostReady {
  ready: true;
  version: string;
  platform: string;
  supported: string[];
}

/** Project flavour: Microsoft WPF, Reactive Presentation Foundation, or no project found. */
export type ProjectKind = 'wpf' | 'rpf' | 'unknown';
