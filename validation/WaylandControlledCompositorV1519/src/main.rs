//! Test-only, deliberately controlled Wayland wire peer. This is not a desktop compositor.
//! libwayland-server owns decoding, object IDs, registry/sync, and SHM FD handling.
#![allow(unsafe_op_in_unsafe_fn)]
use std::{
    collections::HashMap,
    ffi::{c_void, CStr, CString},
    ptr,
    time::{Duration, Instant},
};
use wayland_client::{
    protocol::{
        wl_callback::WlCallback, wl_compositor::WlCompositor, wl_region::WlRegion,
        wl_surface::WlSurface,
    },
    Proxy,
};
use wayland_protocols::xdg::shell::client::{
    xdg_popup::XdgPopup, xdg_positioner::XdgPositioner, xdg_surface::XdgSurface,
    xdg_toplevel::XdgToplevel, xdg_wm_base::XdgWmBase,
};
use wayland_sys::{
    common::{wl_argument as Arg, wl_array, wl_interface, wl_list, wl_message},
    server::*,
};

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Kind {
    Compositor,
    Surface,
    Region,
    Shell,
    Positioner,
    XdgSurface,
    Toplevel,
    Popup,
    Callback,
}
fn interface(kind: Kind) -> &'static wl_interface {
    let description = match kind {
        Kind::Compositor => WlCompositor::interface(),
        Kind::Surface => WlSurface::interface(),
        Kind::Region => WlRegion::interface(),
        Kind::Shell => XdgWmBase::interface(),
        Kind::Positioner => XdgPositioner::interface(),
        Kind::XdgSurface => XdgSurface::interface(),
        Kind::Toplevel => XdgToplevel::interface(),
        Kind::Popup => XdgPopup::interface(),
        Kind::Callback => WlCallback::interface(),
    };
    description
        .c_ptr
        .expect("system-backed generated interface metadata")
}
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Scenario {
    ShellV2,
    DoneBeforeSync,
    DelayConfigure,
    ZeroWidth,
    ZeroHeight,
    NegativeWidth,
    NegativeHeight,
    RollbackDisconnect,
    AttachDestroyBeforeCommit,
}
impl Scenario {
    fn parse(value: &str) -> Self {
        match value {
            "shell-v2" => Self::ShellV2,
            "done-before-sync" => Self::DoneBeforeSync,
            "delay-configure" => Self::DelayConfigure,
            "zero-width" => Self::ZeroWidth,
            "zero-height" => Self::ZeroHeight,
            "negative-width" => Self::NegativeWidth,
            "negative-height" => Self::NegativeHeight,
            "rollback-disconnect" => Self::RollbackDisconnect,
            "attach-destroy-before-commit" => Self::AttachDestroyBeforeCommit,
            _ => panic!("unknown controlled scenario: {value}"),
        }
    }
}
#[derive(Clone)]
struct Resource {
    kind: Kind,
    surface: usize,
    xdg: usize,
    role: usize,
    geometry: (i32, i32, i32, i32),
    configured: bool,
    due: Option<Instant>,
    callbacks: Vec<usize>,
}
impl Resource {
    fn new(kind: Kind) -> Self {
        Self {
            kind,
            surface: 0,
            xdg: 0,
            role: 0,
            geometry: (20, 30, 100, 40),
            configured: false,
            due: None,
            callbacks: Vec::new(),
        }
    }
}
// The listener is the first field for the C callback's container cast. Each
// registration owns a raw allocation independently of Resource snapshots/map moves.
#[repr(C)]
struct AttachedBuffer {
    listener: wl_listener,
    buffer: usize,
    linked: bool,
}
impl AttachedBuffer {
    unsafe fn new(buffer: usize) -> AttachedBufferOwner {
        // Transfer ownership before exposing any pointer to C. Moving the owner
        // below only moves a raw pointer, never retagging the registered allocation.
        let attached = Box::into_raw(Box::new(Self {
            listener: wl_listener {
                link: wl_list {
                    prev: ptr::null_mut(),
                    next: ptr::null_mut(),
                },
                notify: buffer_destroyed,
            },
            buffer,
            linked: true,
        }));
        (api().wl_resource_add_destroy_listener)(
            buffer as *mut wl_resource,
            ptr::addr_of_mut!((*attached).listener),
        );
        AttachedBufferOwner(attached)
    }
    unsafe fn unlink(attached: *mut Self) {
        if ptr::addr_of!((*attached).linked).read() {
            (api().wl_list_remove)(ptr::addr_of_mut!((*attached).listener.link));
            ptr::addr_of_mut!((*attached).linked).write(false);
        }
    }
}
// Sole owner; deliberately neither Copy nor Clone. No reference to the allocation
// is created while libwayland can access its listener.
struct AttachedBufferOwner(*mut AttachedBuffer);
impl AttachedBufferOwner {
    unsafe fn buffer(&self) -> usize {
        ptr::addr_of!((*self.0).buffer).read()
    }
}
impl Drop for AttachedBufferOwner {
    fn drop(&mut self) {
        unsafe {
            AttachedBuffer::unlink(self.0);
            // Reconstitute the box only after C has relinquished the listener.
            drop(Box::from_raw(self.0));
        }
    }
}
unsafe extern "C" fn buffer_destroyed(listener: *mut wl_listener, _: *mut c_void) {
    let attached = listener.cast::<AttachedBuffer>();
    // Unlink while the resource's signal still exists. The callback never looks
    // up State or a surface, and its box is retained until commit/replacement.
    AttachedBuffer::unlink(attached);
    ptr::addr_of_mut!((*attached).buffer).write(0);
}
struct State {
    display: *mut wl_display,
    resources: HashMap<usize, Resource>,
    attachments: HashMap<usize, AttachedBufferOwner>,
    scenario: Scenario,
    popup_count: u32,
    disconnect: Option<*mut wl_client>,
}
struct Global {
    state: *mut State,
    kind: Kind,
}
fn api() -> &'static WaylandServer {
    wayland_server_handle()
}
unsafe fn event(resource: usize, opcode: u32, args: &mut [Arg]) {
    (api().wl_resource_post_event_array)(resource as *mut wl_resource, opcode, args.as_mut_ptr());
}
unsafe fn make(
    state: *mut State,
    client: *mut wl_client,
    kind: Kind,
    version: i32,
    id: u32,
) -> usize {
    let resource = (api().wl_resource_create)(client, interface(kind), version, id);
    if resource.is_null() {
        (api().wl_client_post_no_memory)(client);
        return 0;
    }
    (&mut (*state).resources).insert(resource as usize, Resource::new(kind));
    (api().wl_resource_set_dispatcher)(
        resource,
        dispatch,
        ptr::null(),
        state.cast(),
        Some(destroyed),
    );
    resource as usize
}
unsafe extern "C" fn destroyed(resource: *mut wl_resource) {
    let state = (api().wl_resource_get_user_data)(resource) as *mut State;
    // No Rust borrow of State is held across a resource/client destruction call.
    // Detach the listener before its box is freed, even if the buffer outlives
    // the surface (or client destruction visits the surface first).
    (&mut (*state).attachments).remove(&(resource as usize));
    if let Some(retired) = (&mut (*state).resources).remove(&(resource as usize)) {
        if retired.due.is_some() {
            eprintln!("CONTROLLED delayed configure cancelled when client destroyed its surface");
        }
    }
}
unsafe extern "C" fn bind(client: *mut wl_client, data: *mut c_void, version: u32, id: u32) {
    let global = &*(data as *const Global);
    make(global.state, client, global.kind, version as i32, id);
}
unsafe fn configure(state: *mut State, surface: usize) {
    let Some(s) = (&(*state).resources).get(&surface).cloned() else {
        return;
    };
    let Some(x) = (&(*state).resources).get(&s.xdg).cloned() else {
        return;
    };
    let Some(role) = (&(*state).resources).get(&x.role).cloned() else {
        return;
    };
    let serial = (api().wl_display_next_serial)((*state).display);
    if role.kind == Kind::Toplevel {
        let empty = wl_array {
            size: 0,
            alloc: 0,
            data: ptr::null_mut(),
        };
        event(
            x.role,
            0,
            &mut [Arg { i: 320 }, Arg { i: 240 }, Arg { a: &empty }],
        );
    } else {
        let (x_pos, y_pos, mut width, mut height) = role.geometry;
        match (*state).scenario {
            Scenario::ZeroWidth => width = 0,
            Scenario::ZeroHeight => height = 0,
            Scenario::NegativeWidth => width = -1,
            Scenario::NegativeHeight => height = -1,
            _ => (),
        }
        eprintln!("WIRE popup.configure x={x_pos} y={y_pos} width={width} height={height}");
        event(
            x.role,
            0,
            &mut [
                Arg { i: x_pos },
                Arg { i: y_pos },
                Arg { i: width },
                Arg { i: height },
            ],
        );
    }
    event(s.xdg, 0, &mut [Arg { u: serial }]);
    (&mut (*state).resources)
        .get_mut(&surface)
        .unwrap()
        .configured = true;
    if role.kind == Kind::Popup && (*state).scenario == Scenario::DoneBeforeSync {
        eprintln!("CONTROLLED popup_done before creation sync response");
        event(x.role, 1, &mut []);
    }
}
unsafe extern "C" fn dispatch(
    _: *const c_void,
    object: *mut c_void,
    opcode: u32,
    _: *const wl_message,
    args: *const Arg,
) -> i32 {
    // libwayland validates message signatures and object arguments before dispatch.
    let resource = object as *mut wl_resource;
    let state = (api().wl_resource_get_user_data)(resource) as *mut State;
    let key = resource as usize;
    let Some(current) = (&(*state).resources).get(&key).cloned() else {
        return -1;
    };
    let client = (api().wl_resource_get_client)(resource);
    let version = (api().wl_resource_get_version)(resource);
    let arg = |index: usize| &*args.add(index);
    let destroy = match current.kind {
        Kind::Compositor | Kind::Callback => false,
        Kind::Surface
        | Kind::Region
        | Kind::Shell
        | Kind::Positioner
        | Kind::XdgSurface
        | Kind::Toplevel
        | Kind::Popup => opcode == 0,
    };
    if destroy {
        (api().wl_resource_destroy)(resource);
        return 0;
    }
    match (current.kind, opcode) {
        (Kind::Compositor, 0) => {
            make(state, client, Kind::Surface, version, arg(0).n);
        }
        (Kind::Compositor, 1) => {
            make(state, client, Kind::Region, 1, arg(0).n);
        }
        (Kind::Shell, 1) => {
            make(state, client, Kind::Positioner, version, arg(0).n);
        }
        (Kind::Shell, 2) => {
            let xdg = make(state, client, Kind::XdgSurface, version, arg(0).n);
            let surface = arg(1).o as usize;
            if xdg == 0 {
                return 0;
            }
            (&mut (*state).resources).get_mut(&xdg).unwrap().surface = surface;
            (&mut (*state).resources).get_mut(&surface).unwrap().xdg = xdg;
        }
        (Kind::Positioner, 1) => {
            let data = (&mut (*state).resources).get_mut(&key).unwrap();
            data.geometry.2 = arg(0).i;
            data.geometry.3 = arg(1).i;
        }
        (Kind::Positioner, 2) => {
            let data = (&mut (*state).resources).get_mut(&key).unwrap();
            data.geometry.0 = arg(0).i;
            data.geometry.1 = arg(1).i;
        }
        (Kind::Positioner, 6) => {
            let data = (&mut (*state).resources).get_mut(&key).unwrap();
            data.geometry.0 += arg(0).i;
            data.geometry.1 += arg(1).i;
        }
        (Kind::XdgSurface, 1) => {
            let role = make(state, client, Kind::Toplevel, version, arg(0).n);
            (&mut (*state).resources).get_mut(&key).unwrap().role = role;
        }
        (Kind::XdgSurface, 2) => {
            let role = make(state, client, Kind::Popup, version, arg(0).n);
            if role == 0 {
                return 0;
            }
            let geometry = (&(*state).resources)
                .get(&(arg(2).o as usize))
                .unwrap()
                .geometry;
            (&mut (*state).resources).get_mut(&role).unwrap().geometry = geometry;
            (&mut (*state).resources).get_mut(&key).unwrap().role = role;
            (*state).popup_count += 1;
            eprintln!(
                "WIRE get_popup sequence={} shell_version={version}",
                (*state).popup_count
            );
            if (*state).scenario == Scenario::RollbackDisconnect && (*state).popup_count == 3 {
                eprintln!("CONTROLLED disconnect at first replacement popup (original root + child existed)");
                (*state).disconnect = Some(client);
            }
        }
        (Kind::Surface, 1) => {
            (&mut (*state).attachments).remove(&key);
            let buffer = arg(0).o as usize;
            if buffer != 0 {
                (&mut (*state).attachments).insert(key, AttachedBuffer::new(buffer));
            }
        }
        (Kind::Surface, 3) => {
            let callback = make(state, client, Kind::Callback, 1, arg(0).n);
            (&mut (*state).resources)
                .get_mut(&key)
                .unwrap()
                .callbacks
                .push(callback);
        }
        (Kind::Surface, 6) => {
            let popup = (&(*state).resources)
                .get(&current.xdg)
                .and_then(|xdg| (&(*state).resources).get(&xdg.role))
                .is_some_and(|role| role.kind == Kind::Popup);
            if !current.configured && current.xdg != 0 {
                if popup && (*state).scenario == Scenario::DelayConfigure {
                    eprintln!("CONTROLLED defer popup configure 250ms beyond creation sync");
                    (&mut (*state).resources).get_mut(&key).unwrap().due =
                        Some(Instant::now() + Duration::from_millis(250));
                } else if (*state).disconnect.is_none() {
                    configure(state, key);
                }
            }
            let callbacks =
                std::mem::take(&mut (&mut (*state).resources).get_mut(&key).unwrap().callbacks);
            for callback in callbacks {
                if (&(*state).resources).contains_key(&callback) {
                    event(callback, 0, &mut [Arg { u: 1 }]);
                    (api().wl_resource_destroy)(callback as *mut wl_resource);
                }
            }
            // Real SHM resources and mappings are managed by libwayland-server.
            // Buffer release is sent after accepting the commit; no pixel rendering is claimed.
            if let Some(attached) = (&mut (*state).attachments).remove(&key) {
                let buffer = attached.buffer();
                if buffer != 0 {
                    event(buffer, 0, &mut []);
                }
            }
        }
        // Geometry, ack_configure, region operations, damage, scaling and toplevel
        // metadata require no additional behavior in these explicitly scoped fixtures.
        _ => (),
    }
    0
}
fn main() {
    let mut args = std::env::args().skip(1);
    let scenario_name = args
        .next()
        .expect("usage: compositor SCENARIO SOCKET [LIFETIME_SECONDS]");
    let scenario = Scenario::parse(&scenario_name);
    let socket = CString::new(args.next().expect("socket name required")).unwrap();
    let lifetime: u64 = args
        .next()
        .map(|v| v.parse().expect("integer lifetime"))
        .unwrap_or(30);
    assert!(
        (1..=120).contains(&lifetime),
        "lifetime must be 1..120 seconds"
    );
    unsafe {
        let display = (api().wl_display_create)();
        assert!(!display.is_null(), "wl_display_create");
        let mut state = Box::new(State {
            display,
            resources: HashMap::new(),
            attachments: HashMap::new(),
            scenario,
            popup_count: 0,
            disconnect: None,
        });
        let state_ptr: *mut State = &mut *state;
        // Stable boxes outlive every global/resource and all callbacks.
        let globals = [
            Box::new(Global {
                state: state_ptr,
                kind: Kind::Compositor,
            }),
            Box::new(Global {
                state: state_ptr,
                kind: Kind::Shell,
            }),
        ];
        for global in &globals {
            let version = if global.kind == Kind::Compositor {
                4
            } else {
                2
            };
            assert!(!(api().wl_global_create)(
                display,
                interface(global.kind),
                version,
                (&**global as *const Global).cast_mut().cast(),
                bind
            )
            .is_null());
        }
        assert_eq!(
            (api().wl_display_init_shm)(display),
            0,
            "initialize real SHM global"
        );
        assert_eq!(
            (api().wl_display_add_socket)(display, socket.as_ptr()),
            0,
            "bind controlled socket"
        );
        println!(
            "READY scenario={scenario_name} socket={}",
            CStr::from_ptr(socket.as_ptr()).to_string_lossy()
        );
        let until = Instant::now() + Duration::from_secs(lifetime);
        let event_loop = (api().wl_display_get_event_loop)(display);
        while Instant::now() < until {
            assert_eq!(
                (api().wl_event_loop_dispatch)(event_loop, 10),
                0,
                "dispatch"
            );
            if let Some(client) = state.disconnect.take() {
                (api().wl_client_destroy)(client);
            }
            let due = state
                .resources
                .iter()
                .filter_map(|(id, r)| r.due.filter(|at| *at <= Instant::now()).map(|_| *id))
                .collect::<Vec<_>>();
            for surface in due {
                state.resources.get_mut(&surface).unwrap().due = None;
                configure(state_ptr, surface);
            }
            (api().wl_display_flush_clients)(display);
        }
        (api().wl_display_destroy_clients)(display);
        (api().wl_display_destroy)(display);
        eprintln!(
            "STOP controlled compositor lifetime complete; popup_requests={}",
            state.popup_count
        );
    }
}
