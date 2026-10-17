# Controlled Wayland wire fixture V1519

This test-only Rust executable uses `libwayland-server.so.0` through the cached
`wayland-sys` FFI. It is a deliberately narrow protocol peer, not a desktop
compositor. Registry, sync replies, object-ID validation, SHM pools, and FD
handling belong to the real Wayland server library. Generated client interface
descriptors provide wire metadata to Rust server resource dispatchers; no fake
client proxy, C source, or new `wayland-server` dependency is used.

Exact direct dependencies:

- `wayland-sys = 0.31.11`, features `server`, `dlopen`
- `wayland-client = 0.31.15`, feature `system`
- `wayland-protocols = 0.32.13`, feature `client`

The runtime must have `libwayland-server.so.0` and `libwayland-client.so.0`.
The crate is standalone and does not alter the product dependency graph.
`Cargo.lock` pins the resolved graph. Dependencies were prepared in the Cargo
cache (`memoffset` was fetched transitively); offline replay requires that cache.

The native fixture is `native/rpf-window/src/wayland_popup_controlled_tests.rs`.
It must be included from `wayland_popup.rs` as a test-only child module:

```rust
#[cfg(test)]
#[path = "wayland_popup_controlled_tests.rs"]
mod controlled_tests;
```

It connects to the actual socket and maps an actual SHM-backed root
`xdg_toplevel`. `Manager::new` receives that connection's real display pointer.
The fixture calls production `Manager::create`, `create_for_popup`, `configure`,
and presentation methods. The root owner is not a winit window; no winit owner
integration or physical input delivery is claimed by these scenarios.

## Scenarios

Every scenario advertises shell version 2. Invoke a fresh server and a fresh
native test process for each scenario.

| Name | Controlled behavior and assertion |
| --- | --- |
| `attach-destroy-before-commit` | Destroy a real pending SHM buffer before commit; verify survival, subsequent live-buffer release, replacement/null attachment, and surface teardown. |
| `shell-v2` | Production `configure` selects subtree recreation by the negotiated version. Root and child get new wire surfaces, stored pixels survive, and both become configured. |
| `done-before-sync` | Send popup configure and `popup_done` before answering the creation sync. Creation fails and removes its popup entry. |
| `delay-configure` | Defer popup configure by 250ms while normal sync replies continue. Creation fails as unconfigured. Destruction cancels pending configure safely. |
| `zero-width` | Send width 0 and height 40 through the real wire. Callback keeps requested positive dimensions. |
| `zero-height` | Send width 100 and height 0 through the real wire. Callback keeps requested positive dimensions. |
| `negative-width` | Send width -1 and height 40 through the real wire. Callback keeps requested positive dimensions. |
| `negative-height` | Send width 100 and height -1 through the real wire. Callback keeps requested positive dimensions. |
| `rollback-disconnect` | Destroy the real client connection at the third popup request: original root and child exist, first replacement has begun. Both rebuild and restoration fail, and the returned error explicitly reports restoration failure. |

Nonpositive configure dimensions are deliberately adversarial values, not
normal compositor behavior. The server logs each injected configure and each
controlled fault to stderr. Delay and disconnect cases test failure handling,
not desktop interoperability. The server accepts commits and releases real SHM
buffers; it does not render their contents to a physical display.

## Retained validation and server ownership

The final nine scenarios each passed one actual test against a fresh server and
client process in recovery V1530. These are the final wire results; earlier
controlled runs, including V1526 runs retained with managed evidence, are history.
The final server was built in the fifth V1519 build and independently reviewed
in V1533; that review was not a build. The root orchestrator performed the build
and test runs. Production popup sources have not changed since the accepted
FULL27 native coverage gate. See the [evidence index](../../docs/validation/native-popup-scale-2026-10-17/README.md)
for retained logs, source snapshots, and gate boundaries.

The server uses raw, heap-stable destroy-listener storage while libwayland owns
the listener link. It unlinks listeners before releasing their storage, and a
buffer-destruction callback clears the pending attachment. Replacement, null
attachment, and surface destruction also unlink safely. The lifetime scenario
exercises this fixture behavior over the real wire; it does not establish
physical rendering or pointer delivery.

## Build and run

From the repository root (use the installed Rust toolchain and existing Cargo
cache):

```sh
cargo build --offline --manifest-path validation/WaylandControlledCompositorV1519/Cargo.toml
cargo test --offline --manifest-path native/rpf-window/Cargo.toml --features test-support --no-run
```

Example isolated run; use the same instrumentation environment as the existing
native coverage run when collecting profiles. Do not change the coverage scope.

```sh
runtime=$(mktemp -d /tmp/rpf-controlled-v1519.XXXXXX)
chmod 700 "$runtime"
scenario=shell-v2
XDG_RUNTIME_DIR="$runtime" validation/WaylandControlledCompositorV1519/target/debug/rpf-wayland-controlled-compositor-v1519 "$scenario" rpf-controlled 30 >"$runtime/server.out" 2>"$runtime/server.log" &
server_pid=$!
trap 'kill "$server_pid" 2>/dev/null || true' EXIT
for attempt in $(seq 1 100); do
    test -S "$runtime/rpf-controlled" && break
    sleep 0.05
done
test -S "$runtime/rpf-controlled"
XDG_RUNTIME_DIR="$runtime" WAYLAND_DISPLAY=rpf-controlled RPF_CONTROLLED_WAYLAND_SCENARIO="$scenario" timeout 20s cargo test --offline --manifest-path native/rpf-window/Cargo.toml --features test-support controlled_wire_popup_scenario -- --ignored --nocapture --test-threads=1
```

Set `scenario` to each row above and repeat with a new server. The server exits
after its specified lifetime (1–120 seconds; default 30), and `timeout` bounds
the client process independently. Retain stderr alongside test output as wire
scenario evidence. No build, test, or coverage result is implied by these run
instructions.
