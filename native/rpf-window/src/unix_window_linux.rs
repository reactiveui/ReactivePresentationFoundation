//! One Linux OS dispatch thread satisfies winit's process-wide EventLoop limit.
//! Public handles and managed queues remain on their original caller threads.
use super::LocalWindow;
#[path = "wayland_clipboard.rs"]
mod wayland_clipboard;
#[path = "wayland_popup.rs"]
mod wayland_popup;
use crate::{
    events::{EventQueueRef, WindowEvent},
    popup::PopupConfiguration,
};
use minifb::{MouseButton, MouseMode, WindowOptions};
use raw_window_handle::{
    DisplayHandle, HandleError, HasDisplayHandle, HasWindowHandle, RawDisplayHandle,
    RawWindowHandle, WaylandDisplayHandle, WaylandWindowHandle, WindowHandle, XlibDisplayHandle,
    XlibWindowHandle,
};
use std::{
    collections::HashMap,
    marker::PhantomData,
    ptr::NonNull,
    rc::Rc,
    sync::{
        OnceLock,
        mpsc::{self, RecvTimeoutError, SyncSender},
    },
};

// The worker owns the actual handles until a synchronous Close acknowledges
// destruction. Pointer-sized integers cross the channel, never borrowed handles.
#[derive(Clone, Copy)]
enum Handles {
    Xlib {
        display: usize,
        screen: i32,
        window: u64,
        visual: u64,
    },
    Wayland {
        display: usize,
        surface: usize,
    },
}

impl Handles {
    fn read(window: &LocalWindow) -> Result<Self, String> {
        let display = window
            .display_handle()
            .map_err(|error| error.to_string())?
            .as_raw();
        let handle = window
            .window_handle()
            .map_err(|error| error.to_string())?
            .as_raw();
        match (display, handle) {
            (RawDisplayHandle::Xlib(display), RawWindowHandle::Xlib(window)) => Ok(Self::Xlib {
                display: display.display.ok_or("missing Xlib display")?.as_ptr() as usize,
                screen: display.screen,
                window: window.window,
                visual: window.visual_id,
            }),
            (RawDisplayHandle::Wayland(display), RawWindowHandle::Wayland(window)) => {
                Ok(Self::Wayland {
                    display: display.display.as_ptr() as usize,
                    surface: window.surface.as_ptr() as usize,
                })
            }
            _ => Err("unsupported Linux window handle".to_owned()),
        }
    }
}

struct Snapshot {
    size: (usize, usize),
    scale: f64,
    mouse: Option<(f32, f32)>,
    buttons: [bool; 3],
    open: bool,
    active: bool,
}

struct Presented {
    result: Result<Snapshot, String>,
    pixels: Vec<u32>,
}

struct PopupPresented {
    result: Result<(), String>,
    pixels: Vec<u32>,
}

type ClipboardRecords = Vec<(String, Vec<u8>)>;

struct AbortWorkerPanic;
impl Drop for AbortWorkerPanic {
    fn drop(&mut self) {
        if std::thread::panicking() {
            std::process::abort();
        }
    }
}

enum Command {
    SystemScale {
        reply: SyncSender<Result<f64, String>>,
    },
    #[cfg(test)]
    Ping {
        reply: SyncSender<Result<(), String>>,
    },
    #[cfg(test)]
    Count {
        reply: SyncSender<Result<usize, String>>,
    },
    Create {
        title: String,
        width: usize,
        height: usize,
        resize: bool,
        reply: SyncSender<Result<(u64, Handles), String>>,
    },
    Poll {
        id: u64,
        reply: SyncSender<Result<Snapshot, String>>,
    },
    BindEvents {
        id: u64,
        queue: EventQueueRef,
        reply: SyncSender<Result<(), String>>,
    },
    Present {
        id: u64,
        pixels: Vec<u32>,
        width: usize,
        height: usize,
        reply: SyncSender<Result<Presented, String>>,
    },
    Topmost {
        id: u64,
        value: bool,
        reply: SyncSender<Result<(), String>>,
    },
    Close {
        id: u64,
        reply: SyncSender<Result<(), String>>,
    },
    WaylandClipboardSet {
        values: ClipboardRecords,
        reply: SyncSender<Result<(), String>>,
    },
    WaylandClipboardGet {
        reply: SyncSender<Result<ClipboardRecords, String>>,
    },
    WaylandClipboardClear {
        reply: SyncSender<Result<(), String>>,
    },
    WaylandPopupCreateWindow {
        id: u64,
        owner: u64,
        configuration: PopupConfiguration,
        reply: SyncSender<Result<(), String>>,
    },
    WaylandPopupCreatePopup {
        id: u64,
        owner: u64,
        configuration: PopupConfiguration,
        reply: SyncSender<Result<(), String>>,
    },
    WaylandPopupConfigure {
        id: u64,
        configuration: PopupConfiguration,
        reply: SyncSender<Result<(), String>>,
    },
    WaylandPopupPoll {
        id: u64,
        reply: SyncSender<Result<(crate::WindowState, i32), String>>,
    },
    WaylandPopupActive {
        id: u64,
        reply: SyncSender<Result<bool, String>>,
    },
    WaylandPopupNextEvent {
        id: u64,
        category: u32,
        reply: SyncSender<Result<Result<Option<WindowEvent>, i32>, String>>,
    },
    WaylandPopupPresent {
        id: u64,
        pixels: Vec<u32>,
        width: u32,
        height: u32,
        reply: SyncSender<Result<PopupPresented, String>>,
    },
    WaylandPopupClose {
        id: u64,
        reply: SyncSender<Result<Vec<u64>, String>>,
    },
    WaylandPopupCloseOwner {
        owner: u64,
        reply: SyncSender<Result<Vec<u64>, String>>,
    },
}

struct Owned {
    window: LocalWindow,
}

impl Owned {
    fn snapshot(&self) -> Snapshot {
        Snapshot {
            size: self.window.get_size(),
            scale: self.window.scale_factor(),
            mouse: self.window.get_mouse_pos(MouseMode::Pass),
            buttons: [MouseButton::Left, MouseButton::Right, MouseButton::Middle]
                .map(|button| self.window.get_mouse_down(button)),
            open: self.window.is_open(),
            active: self.window.is_active(),
        }
    }
}

fn worker() -> Result<&'static SyncSender<Command>, String> {
    static WORKER: OnceLock<Result<SyncSender<Command>, String>> = OnceLock::new();
    WORKER
        .get_or_init(|| {
            // Xlib handles also serve caller-side geometry and popup APIs. Initialize
            // Xlib locking before winit opens its first connection on this worker.
            let xlib = if std::env::var_os("DISPLAY").is_some_and(|value| !value.is_empty()) {
                let xlib = x11_dl::xlib::Xlib::open().map_err(|error| error.to_string())?;
                if unsafe { (xlib.XInitThreads)() } == 0 {
                    return Err("Xlib thread initialization failed".to_owned());
                }
                Some(xlib)
            } else {
                // A pure Wayland host must not acquire an Xlib runtime dependency.
                None
            };
            // Calls are synchronous, with at most one outstanding request per caller.
            // A bounded mailbox also backpressures bursts from many UI threads.
            let (send, receive) = mpsc::sync_channel(64);
            std::thread::Builder::new()
                .name("rpf-linux-window".to_owned())
                .spawn(move || {
                    // Keep the Xlib function library alive for the dispatch lifetime.
                    let _xlib = xlib;
                    let mut windows: HashMap<u64, Owned> = HashMap::new();
                    let mut wayland_popups: Option<wayland_popup::Manager> = None;
                    let mut wayland_clipboard: Option<wayland_clipboard::Manager> = None;
                    // Drop before window resources during unwind, so borrowed
                    // handles on callers cannot race destruction after a panic.
                    let _abort_panic = AbortWorkerPanic;
                    let mut next_id = 1_u64;
                    loop {
                        let command = if wayland_clipboard.is_some() {
                            match receive.recv_timeout(wayland_clipboard::idle_pump_interval()) {
                                Ok(command) => command,
                                Err(RecvTimeoutError::Timeout) => {
                                    let failed = wayland_clipboard
                                        .as_mut()
                                        .and_then(|manager| manager.pump().err());
                                    if let Some(error) = failed {
                                        eprintln!("Core Wayland clipboard event pump failed: {error}");
                                        wayland_clipboard = None;
                                    }
                                    continue;
                                }
                                Err(RecvTimeoutError::Disconnected) => break,
                            }
                        } else {
                            let Ok(command) = receive.recv() else {
                                break;
                            };
                            command
                        };
                        match command {
                            Command::SystemScale { reply } => {
                                let _ = reply.send(LocalWindow::system_scale());
                            }
                            #[cfg(test)]
                            Command::Ping { reply } => {
                                let _ = reply.send(Ok(()));
                            }
                            #[cfg(test)]
                            Command::Count { reply } => {
                                let _ = reply.send(Ok(windows.len()));
                            }
                            Command::Create {
                                title,
                                width,
                                height,
                                resize,
                                reply,
                            } => {
                                let dimensions = width != 0
                                    && height != 0
                                    && width <= 8192
                                    && height <= 8192
                                    && width
                                        .checked_mul(height)
                                        .is_some_and(|count| count <= 16_777_216);
                                let result = if !dimensions {
                                    Err("invalid window dimensions".to_owned())
                                } else {
                                    LocalWindow::new(
                                        &title,
                                        width,
                                        height,
                                        WindowOptions {
                                            resize,
                                            ..WindowOptions::default()
                                        },
                                    )
                                }
                                .and_then(|window| {
                                    let handles = Handles::read(&window)?;
                                    if let Handles::Wayland { display, .. } = handles {
                                        let replace = wayland_clipboard
                                            .as_ref()
                                            .is_none_or(|manager| !manager.matches_display(display));
                                        if replace {
                                            match wayland_clipboard::Manager::new(display) {
                                                Ok(manager) => wayland_clipboard = Some(manager),
                                                Err(error) => eprintln!(
                                                    "Core Wayland clipboard initialization failed: {error}"
                                                ),
                                            }
                                        }
                                    }
                                    let id = next_id;
                                    next_id =
                                        next_id.checked_add(1).ok_or("window id exhausted")?;
                                    windows.insert(id, Owned { window });
                                    Ok((id, handles))
                                });
                                // A caller dropping its reply receiver must not leak a
                                // successfully created OS window on the persistent worker.
                                if let Err(error) = reply.send(result)
                                    && let Ok((id, _)) = error.0
                                {
                                    windows.remove(&id);
                                }
                            }
                            Command::Poll { id, reply } => {
                                let result = windows
                                    .get_mut(&id)
                                    .ok_or_else(|| "invalid OS window".to_owned())
                                    .map(|owned| {
                                        owned.window.update();
                                        owned.snapshot()
                                    });
                                let _ = reply.send(result);
                            }
                            Command::BindEvents { id, queue, reply } => {
                                let result = windows
                                    .get_mut(&id)
                                    .ok_or_else(|| "invalid OS window".to_owned())
                                    .map(|owned| owned.window.bind_events(queue));
                                let _ = reply.send(result);
                            }
                            Command::Present {
                                id,
                                pixels,
                                width,
                                height,
                                reply,
                            } => {
                                let (result, pixels) = if let Some(owned) = windows.get_mut(&id) {
                                    let (result, pixels) = owned
                                        .window
                                        .update_with_owned_buffer(pixels, width, height);
                                    (result.map(|()| owned.snapshot()), pixels)
                                } else {
                                    (Err("invalid OS window".to_owned()), pixels)
                                };
                                let _ = reply.send(Ok(Presented { result, pixels }));
                            }
                            Command::Topmost { id, value, reply } => {
                                let result = windows
                                    .get(&id)
                                    .ok_or_else(|| "invalid OS window".to_owned())
                                    .map(|owned| owned.window.topmost(value));
                                let _ = reply.send(result);
                            }
                            Command::Close { id, reply } => {
                                if let Some(manager) = wayland_popups.as_mut() {
                                    manager.close_owned_windows(id);
                                }
                                let result = windows
                                    .remove(&id)
                                    .map(drop)
                                    .ok_or_else(|| "invalid OS window".to_owned());
                                let _ = reply.send(result);
                            }
                            Command::WaylandClipboardSet { values, reply } => {
                                let result = wayland_clipboard
                                    .as_mut()
                                    .ok_or_else(|| "core Wayland clipboard is unavailable".to_owned())
                                    .and_then(|manager| manager.set(values));
                                let _ = reply.send(result);
                            }
                            Command::WaylandClipboardGet { reply } => {
                                let result = wayland_clipboard
                                    .as_mut()
                                    .ok_or_else(|| "core Wayland clipboard is unavailable".to_owned())
                                    .and_then(wayland_clipboard::Manager::get);
                                let _ = reply.send(result);
                            }
                            Command::WaylandClipboardClear { reply } => {
                                let result = wayland_clipboard
                                    .as_mut()
                                    .ok_or_else(|| "core Wayland clipboard is unavailable".to_owned())
                                    .and_then(wayland_clipboard::Manager::clear);
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupCreateWindow {
                                id,
                                owner,
                                configuration,
                                reply,
                            } => {
                                let result = windows
                                    .get_mut(&owner)
                                    .ok_or_else(|| "invalid popup owner".to_owned())
                                    .and_then(|owned| {
                                        owned.window.update();
                                        let (display, _, _, _) = owned
                                            .window
                                            .wayland_display_toplevel_and_metrics()
                                            .ok_or_else(|| {
                                                "popup owner is not a Wayland window".to_owned()
                                            })?;
                                        if wayland_popups.is_none() {
                                            wayland_popups =
                                                Some(wayland_popup::Manager::new(display)?);
                                        }
                                        let manager = wayland_popups.as_mut().ok_or_else(|| {
                                            "missing Wayland popup manager".to_owned()
                                        })?;
                                        if !manager.matches_display(display) {
                                            return Err(
                                                "Wayland popup owner uses a different display"
                                                    .to_owned(),
                                            );
                                        }
                                        manager.create_for_window(
                                            id,
                                            owner,
                                            &owned.window,
                                            configuration,
                                        )
                                    });
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupCreatePopup {
                                id,
                                owner,
                                configuration,
                                reply,
                            } => {
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .and_then(|manager| {
                                        manager.create_for_popup(id, owner, configuration)
                                    });
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupConfigure {
                                id,
                                configuration,
                                reply,
                            } => {
                                let owner_metrics = wayland_popups
                                    .as_ref()
                                    .and_then(|manager| manager.window_owner(id))
                                    .and_then(|owner| windows.get(&owner))
                                    .and_then(|owned| {
                                        owned
                                            .window
                                            .wayland_display_toplevel_and_metrics()
                                            .map(|(_, _, size, scale)| (size, scale))
                                    });
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .and_then(|manager| {
                                        manager.configure(id, configuration, owner_metrics)
                                    });
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupPoll { id, reply } => {
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .and_then(|manager| manager.poll(id));
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupActive { id, reply } => {
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .and_then(|manager| manager.active(id));
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupNextEvent {
                                id,
                                category,
                                reply,
                            } => {
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .and_then(|manager| manager.next_event(id, category));
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupPresent {
                                id,
                                pixels,
                                width,
                                height,
                                reply,
                            } => {
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .map(|manager| PopupPresented {
                                        result: manager.present(id, &pixels, width, height),
                                        pixels,
                                    });
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupClose { id, reply } => {
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .map(|manager| manager.close(id));
                                let _ = reply.send(result);
                            }
                            Command::WaylandPopupCloseOwner { owner, reply } => {
                                let result = wayland_popups
                                    .as_mut()
                                    .ok_or_else(|| "missing Wayland popup manager".to_owned())
                                    .map(|manager| manager.close_owned_windows(owner));
                                let _ = reply.send(result);
                            }
                        }
                    }
                })
                .map_err(|error| error.to_string())?;
            Ok(send)
        })
        .as_ref()
        .map_err(Clone::clone)
}

pub(crate) fn create_wayland_popup(
    owner: &Window,
    id: u64,
    configuration: PopupConfiguration,
) -> Result<(), String> {
    request(|reply| Command::WaylandPopupCreateWindow {
        id,
        owner: owner.id,
        configuration,
        reply,
    })
}

pub(crate) fn create_nested_wayland_popup(
    owner: u64,
    id: u64,
    configuration: PopupConfiguration,
) -> Result<(), String> {
    request(|reply| Command::WaylandPopupCreatePopup {
        id,
        owner,
        configuration,
        reply,
    })
}

pub(crate) fn configure_wayland_popup(
    id: u64,
    configuration: PopupConfiguration,
) -> Result<(), String> {
    request(|reply| Command::WaylandPopupConfigure {
        id,
        configuration,
        reply,
    })
}

pub(crate) fn poll_wayland_popup(id: u64) -> Result<(crate::WindowState, i32), String> {
    request(|reply| Command::WaylandPopupPoll { id, reply })
}

pub(crate) fn active_wayland_popup(id: u64) -> Result<bool, String> {
    request(|reply| Command::WaylandPopupActive { id, reply })
}

pub(crate) fn next_wayland_popup_event(
    id: u64,
    category: u32,
) -> Result<Result<Option<WindowEvent>, i32>, String> {
    request(|reply| Command::WaylandPopupNextEvent {
        id,
        category,
        reply,
    })
}

pub(crate) fn present_wayland_popup(
    id: u64,
    pixels: Vec<u32>,
    width: u32,
    height: u32,
) -> (Result<(), String>, Vec<u32>) {
    let (send, receive) = mpsc::sync_channel(1);
    let command = Command::WaylandPopupPresent {
        id,
        pixels,
        width,
        height,
        reply: send,
    };
    let Ok(worker) = worker() else {
        if let Command::WaylandPopupPresent { pixels, .. } = command {
            return (Err("Linux window worker is unavailable".to_owned()), pixels);
        }
        unreachable!();
    };
    if let Err(error) = worker.send(command) {
        if let Command::WaylandPopupPresent { pixels, .. } = error.0 {
            return (Err("Linux window worker disconnected".to_owned()), pixels);
        }
        unreachable!();
    }
    match receive.recv() {
        Ok(Ok(presented)) => (presented.result, presented.pixels),
        Ok(Err(error)) => (Err(error), Vec::new()),
        Err(_) => (
            Err("Linux window worker disconnected".to_owned()),
            Vec::new(),
        ),
    }
}

pub(crate) fn close_wayland_popup(id: u64) -> Result<Vec<u64>, String> {
    request(|reply| Command::WaylandPopupClose { id, reply })
}

pub(crate) fn close_wayland_popup_owner(owner: u64) -> Result<Vec<u64>, String> {
    request(|reply| Command::WaylandPopupCloseOwner { owner, reply })
}

pub(crate) fn set_wayland_clipboard(values: ClipboardRecords) -> Result<(), String> {
    request(|reply| Command::WaylandClipboardSet { values, reply })
}

pub(crate) fn get_wayland_clipboard() -> Result<ClipboardRecords, String> {
    request(|reply| Command::WaylandClipboardGet { reply })
}

pub(crate) fn clear_wayland_clipboard() -> Result<(), String> {
    request(|reply| Command::WaylandClipboardClear { reply })
}

fn request<T>(command: impl FnOnce(SyncSender<Result<T, String>>) -> Command) -> Result<T, String> {
    let (send, receive) = mpsc::sync_channel(1);
    worker()?
        .send(command(send))
        .map_err(|_| "Linux window worker disconnected".to_owned())?;
    receive
        .recv()
        .map_err(|_| "Linux window worker disconnected".to_owned())?
}

pub(crate) fn system_scale() -> Result<f64, String> {
    request(|reply| Command::SystemScale { reply })
}

pub(crate) struct Window {
    id: u64,
    handles: Handles,
    size: (usize, usize),
    scale: Option<f64>,
    mouse: Option<(f32, f32)>,
    buttons: [bool; 3],
    open: bool,
    active: bool,
    // PhantomData<Rc> keeps this proxy non-Send; crate::WINDOWS continues to
    // reject every foreign-thread public handle before any command is submitted.
    events: Option<EventQueueRef>,
    pixels: Vec<u32>,
    _caller: PhantomData<Rc<()>>,
}

impl Window {
    pub(crate) fn new(
        title: &str,
        width: usize,
        height: usize,
        options: WindowOptions,
    ) -> Result<Self, String> {
        let (id, handles) = request(|reply| Command::Create {
            title: title.to_owned(),
            width,
            height,
            resize: options.resize,
            reply,
        })?;
        Ok(Self {
            id,
            handles,
            size: (width, height),
            scale: None,
            mouse: None,
            buttons: [false; 3],
            open: true,
            active: false,
            events: None,
            pixels: Vec::new(),
            _caller: PhantomData,
        })
    }
    pub(crate) fn set_target_fps(&mut self, _: usize) {}
    pub(crate) fn bind_events(&mut self, queue: EventQueueRef) {
        self.events = Some(queue.clone());
        if request(|reply| Command::BindEvents {
            id: self.id,
            queue,
            reply,
        })
        .is_err()
        {
            self.fail();
        }
    }
    fn apply(&mut self, snapshot: Snapshot) {
        self.size = snapshot.size;
        self.scale = Some(snapshot.scale);
        self.mouse = snapshot.mouse;
        self.buttons = snapshot.buttons;
        self.open = snapshot.open;
        self.active = snapshot.active;
    }
    fn fail(&mut self) {
        self.open = false;
        self.active = false;
        self.buttons = [false; 3];
        if let Some(events) = &self.events {
            events.borrow_mut().invalidate();
        }
    }
    pub(crate) fn update(&mut self) {
        match request(|reply| Command::Poll { id: self.id, reply }) {
            Ok(snapshot) => self.apply(snapshot),
            Err(_) => self.fail(),
        }
    }
    pub(crate) fn update_with_buffer(
        &mut self,
        pixels: &[u32],
        width: usize,
        height: usize,
    ) -> Result<(), String> {
        self.pixels.resize(pixels.len(), 0);
        self.pixels.copy_from_slice(pixels);
        let (send, receive) = mpsc::sync_channel(1);
        let sender = match worker() {
            Ok(sender) => sender,
            Err(error) => {
                self.fail();
                return Err(error);
            }
        };
        let command = Command::Present {
            id: self.id,
            pixels: std::mem::take(&mut self.pixels),
            width,
            height,
            reply: send,
        };
        if let Err(error) = sender.send(command) {
            if let Command::Present { pixels, .. } = error.0 {
                self.pixels = pixels;
            }
            self.fail();
            return Err("Linux window worker disconnected".to_owned());
        }
        let presented = match receive.recv() {
            Ok(Ok(presented)) => presented,
            Ok(Err(error)) => {
                self.fail();
                return Err(error);
            }
            Err(_) => {
                self.fail();
                return Err("Linux window worker disconnected".to_owned());
            }
        };
        self.pixels = presented.pixels;
        match presented.result {
            Ok(snapshot) => {
                self.apply(snapshot);
                Ok(())
            }
            Err(error) => {
                self.fail();
                Err(error)
            }
        }
    }
    pub(crate) fn scale_factor(&self) -> Option<f64> {
        self.scale
    }

    pub(crate) fn get_size(&self) -> (usize, usize) {
        self.size
    }
    pub(crate) fn get_mouse_pos(&self, _: MouseMode) -> Option<(f32, f32)> {
        self.mouse
    }
    pub(crate) fn get_mouse_down(&self, button: MouseButton) -> bool {
        match button {
            MouseButton::Left => self.buttons[0],
            MouseButton::Right => self.buttons[1],
            MouseButton::Middle => self.buttons[2],
            MouseButton::Back | MouseButton::Forward => false,
        }
    }
    pub(crate) fn is_open(&self) -> bool {
        self.open
    }
    pub(crate) fn is_active(&self) -> bool {
        self.active
    }
    pub(crate) fn topmost(&self, value: bool) {
        let _ = request(|reply| Command::Topmost {
            id: self.id,
            value,
            reply,
        });
    }
}

impl Drop for Window {
    fn drop(&mut self) {
        let _ = request(|reply| Command::Close { id: self.id, reply });
    }
}

impl HasWindowHandle for Window {
    fn window_handle(&self) -> Result<WindowHandle<'_>, HandleError> {
        if !self.open {
            return Err(HandleError::Unavailable);
        }
        let handle = match self.handles {
            Handles::Xlib { window, visual, .. } => {
                let mut handle = XlibWindowHandle::new(window);
                handle.visual_id = visual;
                RawWindowHandle::Xlib(handle)
            }
            Handles::Wayland { surface, .. } => RawWindowHandle::Wayland(WaylandWindowHandle::new(
                NonNull::new(surface as *mut _).ok_or(HandleError::Unavailable)?,
            )),
        };
        // The worker strongly owns the OS window until this non-Send proxy drops.
        Ok(unsafe { WindowHandle::borrow_raw(handle) })
    }
}
impl HasDisplayHandle for Window {
    fn display_handle(&self) -> Result<DisplayHandle<'_>, HandleError> {
        if !self.open {
            return Err(HandleError::Unavailable);
        }
        let handle = match self.handles {
            Handles::Xlib {
                display, screen, ..
            } => RawDisplayHandle::Xlib(XlibDisplayHandle::new(
                NonNull::new(display as *mut _),
                screen,
            )),
            Handles::Wayland { display, .. } => {
                RawDisplayHandle::Wayland(WaylandDisplayHandle::new(
                    NonNull::new(display as *mut _).ok_or(HandleError::Unavailable)?,
                ))
            }
        };
        // The same lifetime and synchronous-close guarantee applies to displays.
        Ok(unsafe { DisplayHandle::borrow_raw(handle) })
    }
}

#[cfg(test)]
mod tests {
    use std::sync::{
        Arc, Barrier,
        atomic::{AtomicU64, Ordering},
        mpsc,
    };

    fn create() -> u64 {
        let title = b"Linux caller thread ownership regression";
        let id = unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 160, 100) };
        assert_ne!(id, 0);
        id
    }
    fn verify_owner(id: u64) {
        let mut state: crate::WindowState = unsafe { std::mem::zeroed() };
        assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, 0);
        assert_eq!((state.width, state.height, state.open), (160, 100, 1));
        let pixels = vec![0x00123456_u32; 160 * 100];
        assert_eq!(
            unsafe {
                crate::rpf_window_present(id, pixels.as_ptr(), pixels.len() as u64, 160, 100)
            },
            0
        );
    }
    fn verify_foreign(id: u64) {
        let mut state: crate::WindowState = unsafe { std::mem::zeroed() };
        state.width = 0x12345678;
        assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, -1);
        assert_eq!(state.width, 0x12345678);
        let mut event = crate::events::WindowEvent {
            version: 0x12345678,
            ..Default::default()
        };
        assert_eq!(
            unsafe { crate::rpf_window_next_event(id, 1, 48, &mut event) },
            -1
        );
        assert_eq!(event.version, 0x12345678);
        let pixels = [0x00123456_u32; 160 * 100];
        assert_eq!(
            unsafe {
                crate::rpf_window_present(id, pixels.as_ptr(), pixels.len() as u64, 160, 100)
            },
            -1
        );
        assert_eq!(crate::rpf_window_is_active(id), -1);
        assert_eq!(crate::rpf_window_topmost(id, 1), -1);
        assert_eq!(crate::rpf_window_close(id), -1);
    }
    #[test]
    fn sequential_different_owner_threads_keep_caller_affinity() {
        if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
            return;
        }
        for _ in 0..3 {
            let (send, receive) = mpsc::sync_channel(1);
            let barrier = Arc::new(Barrier::new(2));
            let owner_barrier = barrier.clone();
            let owner = std::thread::spawn(move || {
                let id = create();
                verify_owner(id);
                send.send(id).expect("owner id");
                owner_barrier.wait();
                verify_owner(id);
                assert_eq!(crate::rpf_window_close(id), 0);
            });
            verify_foreign(receive.recv().expect("owner id"));
            barrier.wait();
            owner.join().expect("owner thread");
        }
    }
    #[test]
    fn two_concurrent_owner_threads_keep_caller_affinity() {
        if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
            return;
        }
        let ready = Arc::new(Barrier::new(3));
        let finish = Arc::new(Barrier::new(3));
        let (send, receive) = mpsc::sync_channel(2);
        let ids = Arc::new([AtomicU64::new(0), AtomicU64::new(0)]);
        let owners: Vec<_> = (0..2)
            .map(|index| {
                let ready = ready.clone();
                let finish = finish.clone();
                let send = send.clone();
                let ids = ids.clone();
                std::thread::spawn(move || {
                    let id = create();
                    verify_owner(id);
                    ids[index].store(id, Ordering::SeqCst);
                    send.send(id).expect("owner id");
                    ready.wait();
                    verify_foreign(ids[1 - index].load(Ordering::SeqCst));
                    for _ in 0..8 {
                        verify_owner(id);
                    }
                    finish.wait();
                    assert_eq!(crate::rpf_window_close(id), 0);
                })
            })
            .collect();
        for _ in 0..2 {
            verify_foreign(receive.recv().expect("owner id"));
        }
        ready.wait();
        finish.wait();
        for owner in owners {
            owner.join().expect("owner thread");
        }
    }

    #[test]
    fn stable_frames_reuse_returned_scratch_allocation_even_on_error() {
        if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
            return;
        }
        let id = create();
        let frame = vec![0x00123456_u32; 160 * 100];
        crate::WINDOWS.with(|windows| {
            let mut windows = windows.borrow_mut();
            let window = &mut windows.get_mut(&id).expect("owner").window;
            // The first presentation retains the first allocation for redraw;
            // the second supplies the second circulating scratch allocation.
            window
                .update_with_buffer(&frame, 160, 100)
                .expect("first frame");
            window
                .update_with_buffer(&frame, 160, 100)
                .expect("second frame");
            let capacity = window.pixels.capacity();
            let first = window.pixels.as_ptr();
            window
                .update_with_buffer(&frame, 160, 100)
                .expect("third frame");
            let second = window.pixels.as_ptr();
            assert_ne!(first, second);
            for _ in 0..16 {
                window
                    .update_with_buffer(&frame, 160, 100)
                    .expect("steady frame");
                assert_eq!(window.pixels.capacity(), capacity);
                assert!([first, second].contains(&window.pixels.as_ptr()));
            }
            let owned = window.id;
            let allocation = window.pixels.as_ptr();
            window.id = u64::MAX;
            assert!(window.update_with_buffer(&frame, 160, 100).is_err());
            assert_eq!(window.pixels.capacity(), capacity);
            assert_eq!(window.pixels.as_ptr(), allocation);
            window.id = owned;
        });
        assert_eq!(crate::rpf_window_close(id), 0);
    }

    #[test]
    fn real_x11_overflow_latch_survives_worker_polls_until_valid_dequeue() {
        if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
            return;
        }
        let id = create();
        let (display, window) = crate::WINDOWS.with(|windows| {
            match windows.borrow().get(&id).expect("owner").window.handles {
                super::Handles::Xlib {
                    display, window, ..
                } => (display as *mut x11_dl::xlib::Display, window),
                _ => panic!("X11 owner required"),
            }
        });
        let xlib = x11_dl::xlib::Xlib::open().expect("Xlib");
        let xtest = x11_dl::xtest::Xf86vmode::open().expect("XTest");
        let deadline = std::time::Instant::now() + std::time::Duration::from_secs(2);
        loop {
            let mut attributes: x11_dl::xlib::XWindowAttributes = unsafe { std::mem::zeroed() };
            assert_ne!(
                unsafe { (xlib.XGetWindowAttributes)(display, window, &mut attributes) },
                0
            );
            if attributes.map_state == x11_dl::xlib::IsViewable {
                break;
            }
            assert!(
                std::time::Instant::now() < deadline,
                "owner becomes viewable before focus"
            );
            std::thread::sleep(std::time::Duration::from_millis(10));
        }
        let root = unsafe { (xlib.XDefaultRootWindow)(display) };
        let (mut x, mut y, mut child) = (0, 0, 0);
        unsafe {
            assert_ne!(
                (xlib.XTranslateCoordinates)(
                    display, window, root, 10, 10, &mut x, &mut y, &mut child
                ),
                0
            );
            (xlib.XSetInputFocus)(
                display,
                window,
                x11_dl::xlib::RevertToParent,
                x11_dl::xlib::CurrentTime,
            );
            assert_ne!((xtest.XTestFakeMotionEvent)(display, -1, x, y, 0), 0);
            (xlib.XSync)(display, x11_dl::xlib::False);
        }
        let mut state: crate::WindowState = unsafe { std::mem::zeroed() };
        assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, 0);
        let mut event = crate::events::WindowEvent::default();
        while unsafe { crate::rpf_window_next_event(id, 1, 48, &mut event) } == 1 {}
        let click = || unsafe {
            assert_ne!((xtest.XTestFakeButtonEvent)(display, 1, 1, 0), 0);
            assert_ne!((xtest.XTestFakeButtonEvent)(display, 1, 0, 0), 0);
        };
        for _ in 0..2200 {
            click();
        }
        unsafe {
            (xlib.XSync)(display, x11_dl::xlib::False);
        }
        for _ in 0..3 {
            assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, 0);
        }
        event.version = 0x12345678;
        assert_eq!(
            unsafe { crate::rpf_window_next_event(id, 2, 48, &mut event) },
            -2
        );
        assert_eq!(event.version, 0x12345678);
        click();
        unsafe {
            (xlib.XSync)(display, x11_dl::xlib::False);
        }
        assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, 0);
        assert_eq!(
            unsafe { crate::rpf_window_next_event(id, 1, 48, &mut event) },
            -3
        );
        assert_eq!(event.version, 0x12345678);
        assert_eq!(
            unsafe { crate::rpf_window_next_event(id, 1, 48, &mut event) },
            0
        );
        click();
        unsafe {
            (xlib.XSync)(display, x11_dl::xlib::False);
        }
        assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, 0);
        let mut kinds = Vec::new();
        while unsafe { crate::rpf_window_next_event(id, 1, 48, &mut event) } == 1 {
            if event.category == 2 {
                kinds.push(event.kind);
            }
        }
        assert_eq!(kinds, [4, 5]);
        assert_eq!(state.left_button, 0);
        assert_eq!(crate::rpf_window_close(id), 0);
    }

    #[test]
    fn dropped_creation_reply_and_failed_create_do_not_leak_or_block_close() {
        if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
            return;
        }
        let id = create();
        let before = super::request(|reply| super::Command::Count { reply }).expect("count");
        let (send, receive) = mpsc::sync_channel(1);
        drop(receive);
        super::worker()
            .expect("worker")
            .send(super::Command::Create {
                title: "abandoned owner".to_owned(),
                width: 160,
                height: 100,
                resize: true,
                reply: send,
            })
            .expect("send abandoned creation");
        assert_eq!(
            super::request(|reply| super::Command::Count { reply }).expect("count"),
            before
        );
        verify_owner(id);
        let owned =
            crate::WINDOWS.with(|windows| windows.borrow().get(&id).expect("owner").window.id);
        let (create_send, create_receive) = mpsc::sync_channel(1);
        let (close_send, close_receive) = mpsc::sync_channel(1);
        super::worker()
            .expect("worker")
            .send(super::Command::Create {
                title: "invalid owner".to_owned(),
                width: 0,
                height: 100,
                resize: true,
                reply: create_send,
            })
            .expect("send invalid creation");
        super::worker()
            .expect("worker")
            .send(super::Command::Close {
                id: owned,
                reply: close_send,
            })
            .expect("queue close");
        assert!(create_receive.recv().expect("creation reply").is_err());
        close_receive
            .recv()
            .expect("close reply")
            .expect("close after failed create");
        let mut state: crate::WindowState = unsafe { std::mem::zeroed() };
        assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, 0);
        assert_eq!(state.open, 0, "disconnected owner fails closed");
        assert_eq!(
            super::request(|reply| super::Command::Count { reply }).expect("count"),
            before - 1
        );
        assert_eq!(crate::rpf_window_close(id), 0);
    }

    #[test]
    #[ignore = "explicit local timing run"]
    fn linux_worker_serialization_poll_and_present_microbenchmark() {
        assert_eq!(
            std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref(),
            Ok("1")
        );
        fn measure(name: &str, count: usize, mut operation: impl FnMut()) {
            for _ in 0..16 {
                operation();
            }
            let started = std::time::Instant::now();
            for _ in 0..count {
                operation();
            }
            let elapsed = started.elapsed();
            println!(
                "{name}: iterations={count}, total_ns={}, mean_ns={:.1}",
                elapsed.as_nanos(),
                elapsed.as_nanos() as f64 / count as f64
            );
        }
        let id = create();
        measure("caller_worker_roundtrip", 2000, || {
            super::request(|reply| super::Command::Ping { reply }).expect("ping")
        });
        let mut state: crate::WindowState = unsafe { std::mem::zeroed() };
        measure("native_poll_160x100", 1000, || {
            assert_eq!(unsafe { crate::rpf_window_poll(id, &mut state) }, 0)
        });
        let pixels = vec![0x00123456_u32; 160 * 100];
        measure("native_present_160x100", 500, || {
            assert_eq!(
                unsafe {
                    crate::rpf_window_present(id, pixels.as_ptr(), pixels.len() as u64, 160, 100)
                },
                0
            )
        });
        assert_eq!(crate::rpf_window_close(id), 0);
        let title = b"1080p scratch and present timing";
        let id =
            unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 1920, 1080) };
        assert_ne!(id, 0);
        let pixels = vec![0x00123456_u32; 1920 * 1080];
        measure("native_present_1920x1080", 100, || {
            assert_eq!(
                unsafe {
                    crate::rpf_window_present(id, pixels.as_ptr(), pixels.len() as u64, 1920, 1080)
                },
                0
            )
        });
        assert_eq!(crate::rpf_window_close(id), 0);
    }
}
