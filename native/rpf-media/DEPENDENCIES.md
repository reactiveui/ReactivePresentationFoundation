# Native media dependencies and licenses

The RPF-authored engine declares MIT. The current Cargo.lock is authoritative for
the upgraded dependency resolution. The historical declaration inventory covers
119 package entries: the engine and 118 registry packages, including build and
target-specific packages. The [machine-readable inventory](dependency-inventory.json) preserves each historical
version/checksum and the declared license from available package Cargo.toml files.
Forty-five registry manifests were inspected; seventy-three were unavailable locally
and are explicitly unverified. Package implementation source was not inspected.
This is a declaration inventory, not a completed license audit or a list of everything
linked into a particular native binary.

| Dependency | Locked version | Inspected declaration | Scope |
| --- | --- | --- | --- |
| ffmpeg-sys-next | 9.0.0 | WTFPL | Rust FFI bindings; does not license FFmpeg itself |
| cpal | 0.18.2 | Apache-2.0 | Actual platform audio-device interface |
| alsa | 0.11.0 | Apache-2.0/MIT | Linux Rust binding declaration |
| alsa-sys | 0.4.0 | MIT | Linux FFI binding declaration |

Other inspected declarations include MIT/Apache alternatives, BSD-3-Clause, ISC,
Unlicense alternatives and Unicode-3.0. Exact original expressions remain in the
inventory. Missing manifests have no inferred license. The crate now declares Rust 1.85,
correcting the earlier 1.82 declaration to match inspected locked build-dependency
requirements. Rust 1.85 has not been exercised; a minimum-toolchain result has not
been established. Rust 1.99.0 is the tested toolchain.

FFmpeg shared libraries are external dependencies. Most FFmpeg is LGPL-2.1-or-later;
optional GPL components and external libraries change the applicable configuration.
The Debian FFmpeg 7.1.5 system libraries used for local validation enable GPL and
link a larger dependency closure. They are not covered by this engine's MIT license
or the bindings' WTFPL declaration. No FFmpeg binary is included in this source
publication. Redistributable native RID bundles require a separate, exact
configuration/linked-dependency inventory, notices and license review before shipping.

The performance generator uses libx264 only to create independent test inputs.
That encoder choice does not establish the playback bundle's license configuration.
The existing public FFmpeg license reference is pinned in publication-manifest.json;
it supplies license context, not provenance for the local runtime build.
