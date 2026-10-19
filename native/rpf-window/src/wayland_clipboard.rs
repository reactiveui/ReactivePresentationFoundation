//! Core Wayland `wl_data_device` clipboard transport.
//!
//! GUI clients cannot rely on the optional data-control protocols used by
//! command-line clipboard tools. This service shares winit's connection so
//! the compositor can associate selection ownership with the focused RPF
//! surface and with genuine keyboard/pointer serials.

use super::LocalWindow;
use crate::clipboard::{encode, records};
use rustix::fs::{OFlags, fcntl_getfl, fcntl_setfl};
use smithay_client_toolkit::{
    data_device_manager::{
        DataDeviceManagerState,
        data_device::{DataDevice, DataDeviceHandler},
        data_offer::{DataOfferHandler, DragOffer, SelectionOffer},
        data_source::{CopyPasteSource, DataSourceHandler},
    },
    delegate_registry,
    registry::{ProvidesRegistryState, RegistryState},
    registry_handlers,
    seat::{Capability, SeatHandler, SeatState},
};
use std::{
    collections::{HashMap, HashSet},
    fs::File,
    io::{Read, Write},
    os::fd::OwnedFd,
    sync::Arc,
    thread,
    time::{Duration, Instant},
};
use wayland_client::{
    Connection, Dispatch, EventQueue, Proxy, QueueHandle, WEnum,
    backend::Backend,
    globals::registry_queue_init,
    protocol::{
        wl_data_device::WlDataDevice,
        wl_data_device_manager::DndAction,
        wl_data_source::WlDataSource,
        wl_keyboard::{self, WlKeyboard},
        wl_pointer::{self, WlPointer},
        wl_seat::WlSeat,
        wl_surface::WlSurface,
    },
};

const PRIVATE_PACKET_MIME: &str = "application/x-rpf-data-object;version=1";
const MAX_TRANSFER_BYTES: usize = 128 * 1024 * 1024;
const MAX_FORMATS: usize = 1024;
const TRANSFER_TIMEOUT: Duration = Duration::from_secs(3);
const IDLE_PUMP_INTERVAL: Duration = Duration::from_millis(10);

pub(super) const fn idle_pump_interval() -> Duration {
    IDLE_PUMP_INTERVAL
}

pub(super) struct Manager {
    display: usize,
    connection: Connection,
    queue: EventQueue<State>,
    state: State,
}

struct State {
    registry: RegistryState,
    seats: SeatState,
    data_devices: DataDeviceManagerState,
    seat_objects: Vec<SeatObject>,
    published: Option<Published>,
    pending_writes: Vec<PendingWrite>,
    next_activity: u64,
}

struct SeatObject {
    seat: WlSeat,
    data_device: DataDevice,
    keyboard: Option<WlKeyboard>,
    pointer: Option<WlPointer>,
    keyboard_focus: bool,
    pointer_focus: bool,
    serial: Option<u32>,
    activity: u64,
    selection_activity: u64,
}

struct Published {
    source: CopyPasteSource,
    records: Vec<(String, Vec<u8>)>,
    payloads: HashMap<String, Arc<[u8]>>,
}

struct PendingWrite {
    source: WlDataSource,
    file: File,
    bytes: Arc<[u8]>,
    offset: usize,
    deadline: Instant,
}

impl Manager {
    pub(super) fn new(display: usize) -> Result<Self, String> {
        if display == 0 {
            return Err("missing Wayland display".to_owned());
        }
        let backend =
            unsafe { Backend::from_foreign_display((display as *mut std::ffi::c_void).cast()) };
        let connection = Connection::from_backend(backend);
        let (globals, queue) =
            registry_queue_init(&connection).map_err(|error| error.to_string())?;
        let qh = queue.handle();
        let state = State {
            registry: RegistryState::new(&globals),
            seats: SeatState::new(&globals, &qh),
            data_devices: DataDeviceManagerState::bind(&globals, &qh)
                .map_err(|error| error.to_string())?,
            seat_objects: Vec::new(),
            published: None,
            pending_writes: Vec::new(),
            next_activity: 1,
        };
        let mut manager = Self {
            display,
            connection,
            queue,
            state,
        };
        manager
            .queue
            .roundtrip(&mut manager.state)
            .map_err(|error| error.to_string())?;
        Ok(manager)
    }

    pub(super) fn matches_display(&self, display: usize) -> bool {
        self.display == display
    }

    pub(super) fn pump(&mut self) -> Result<(), String> {
        LocalWindow::pump_runtime();
        self.queue
            .dispatch_pending(&mut self.state)
            .map_err(|error| error.to_string())?;
        self.state.process_writes();
        self.connection.flush().map_err(|error| error.to_string())
    }

    pub(super) fn set(&mut self, values: Vec<(String, Vec<u8>)>) -> Result<(), String> {
        if values.len() > MAX_FORMATS
            || values
                .iter()
                .try_fold(0_usize, |total, (_, bytes)| total.checked_add(bytes.len()))
                .is_none_or(|total| total > MAX_TRANSFER_BYTES)
        {
            return Err("clipboard payload exceeds the supported bounds".to_owned());
        }
        self.pump()?;
        let (seat_index, serial) = self.state.focused_seat().ok_or_else(|| {
            "core Wayland clipboard publication requires focused input".to_owned()
        })?;
        let payloads = published_payloads(&values)?;
        let mime_types = payloads.keys().cloned().collect::<Vec<_>>();
        let qh = self.queue.handle();
        let source = self
            .state
            .data_devices
            .create_copy_paste_source(&qh, mime_types);
        source.set_selection(&self.state.seat_objects[seat_index].data_device, serial);
        self.state.published = Some(Published {
            source,
            records: values,
            payloads,
        });
        self.connection.flush().map_err(|error| error.to_string())
    }

    pub(super) fn get(&mut self) -> Result<Vec<(String, Vec<u8>)>, String> {
        self.pump()?;
        if let Some(published) = &self.state.published {
            return Ok(published.records.clone());
        }
        let offer = self
            .state
            .selection_offer()
            .ok_or_else(|| "core Wayland clipboard has no selection offer".to_owned())?;
        let mime_types = offer.with_mime_types(<[String]>::to_vec);
        if mime_types.len() > MAX_FORMATS {
            return Err("clipboard offer exposes too many formats".to_owned());
        }
        let deadline = Instant::now() + TRANSFER_TIMEOUT;
        if mime_types.iter().any(|mime| mime == PRIVATE_PACKET_MIME) {
            let packet = self.receive(&offer, PRIVATE_PACKET_MIME, deadline)?;
            return records(&packet).map_err(|()| "invalid RPF clipboard packet".to_owned());
        }

        let mut values = Vec::new();
        let mut canonical = HashSet::new();
        let mut total = 0_usize;
        for mime in ordered_external_mimes(&mime_types) {
            let Some(name) = canonical_name(&mime) else {
                continue;
            };
            if !canonical.insert(name.clone()) {
                continue;
            }
            let bytes = self.receive(&offer, &mime, deadline)?;
            total = total
                .checked_add(bytes.len())
                .filter(|value| *value <= MAX_TRANSFER_BYTES)
                .ok_or_else(|| "clipboard selection exceeds the supported bounds".to_owned())?;
            values.push((name, bytes));
        }
        if values.is_empty() {
            Err("clipboard selection has no supported representations".to_owned())
        } else {
            Ok(values)
        }
    }

    pub(super) fn clear(&mut self) -> Result<(), String> {
        self.pump()?;
        let (seat_index, serial) = self
            .state
            .focused_seat()
            .ok_or_else(|| "core Wayland clipboard clearing requires focused input".to_owned())?;
        self.state.seat_objects[seat_index]
            .data_device
            .unset_selection(serial);
        self.state.published = None;
        self.connection.flush().map_err(|error| error.to_string())
    }

    fn receive(
        &mut self,
        offer: &SelectionOffer,
        mime: &str,
        deadline: Instant,
    ) -> Result<Vec<u8>, String> {
        let pipe = offer
            .receive(mime.to_owned())
            .map_err(|error| error.to_string())?;
        let fd: OwnedFd = pipe.into();
        make_nonblocking(&fd)?;
        let mut file = File::from(fd);
        self.connection.flush().map_err(|error| error.to_string())?;
        let mut bytes = Vec::new();
        let mut chunk = [0_u8; 16 * 1024];
        loop {
            match file.read(&mut chunk) {
                Ok(0) => return Ok(bytes),
                Ok(read) => {
                    if bytes.len().saturating_add(read) > MAX_TRANSFER_BYTES {
                        return Err(
                            "clipboard representation exceeds the supported bounds".to_owned()
                        );
                    }
                    bytes.extend_from_slice(&chunk[..read]);
                }
                Err(error) if error.kind() == std::io::ErrorKind::Interrupted => {}
                Err(error) if error.kind() == std::io::ErrorKind::WouldBlock => {
                    if Instant::now() >= deadline {
                        return Err(format!("clipboard transfer for {mime} timed out"));
                    }
                    self.pump()?;
                    thread::sleep(Duration::from_millis(1));
                }
                Err(error) => return Err(error.to_string()),
            }
        }
    }
}

impl State {
    fn ensure_seat(&mut self, qh: &QueueHandle<Self>, seat: WlSeat) -> usize {
        if let Some(index) = self
            .seat_objects
            .iter()
            .position(|object| object.seat == seat)
        {
            return index;
        }
        let data_device = self.data_devices.get_data_device(qh, &seat);
        self.seat_objects.push(SeatObject {
            seat,
            data_device,
            keyboard: None,
            pointer: None,
            keyboard_focus: false,
            pointer_focus: false,
            serial: None,
            activity: 0,
            selection_activity: 0,
        });
        self.seat_objects.len() - 1
    }

    fn bump_activity(&mut self) -> u64 {
        let value = self.next_activity;
        self.next_activity = self.next_activity.wrapping_add(1).max(1);
        value
    }

    fn focused_seat(&self) -> Option<(usize, u32)> {
        self.seat_objects
            .iter()
            .enumerate()
            .filter(|(_, seat)| seat.keyboard_focus || seat.pointer_focus)
            .filter_map(|(index, seat)| seat.serial.map(|serial| (index, serial, seat.activity)))
            .max_by_key(|(_, _, activity)| *activity)
            .map(|(index, serial, _)| (index, serial))
    }

    fn selection_offer(&self) -> Option<SelectionOffer> {
        self.seat_objects
            .iter()
            .filter_map(|seat| {
                seat.data_device
                    .data()
                    .selection_offer()
                    .map(|offer| (offer, seat.selection_activity))
            })
            .max_by_key(|(_, activity)| *activity)
            .map(|(offer, _)| offer)
    }

    fn record_keyboard_serial(&mut self, keyboard: &WlKeyboard, serial: u32) {
        let activity = self.bump_activity();
        if let Some(seat) = self
            .seat_objects
            .iter_mut()
            .find(|seat| seat.keyboard.as_ref() == Some(keyboard) && seat.keyboard_focus)
        {
            seat.serial = Some(serial);
            seat.activity = activity;
        }
    }

    fn record_pointer_serial(&mut self, pointer: &WlPointer, serial: u32) {
        let activity = self.bump_activity();
        if let Some(seat) = self
            .seat_objects
            .iter_mut()
            .find(|seat| seat.pointer.as_ref() == Some(pointer) && seat.pointer_focus)
        {
            seat.serial = Some(serial);
            seat.activity = activity;
        }
    }

    fn process_writes(&mut self) {
        let now = Instant::now();
        self.pending_writes.retain_mut(|pending| {
            if now >= pending.deadline {
                return false;
            }
            let limit = pending
                .offset
                .saturating_add(64 * 1024)
                .min(pending.bytes.len());
            while pending.offset < limit {
                match pending.file.write(&pending.bytes[pending.offset..limit]) {
                    Ok(0) => return false,
                    Ok(written) => pending.offset += written,
                    Err(error) if error.kind() == std::io::ErrorKind::Interrupted => {}
                    Err(error) if error.kind() == std::io::ErrorKind::WouldBlock => return true,
                    Err(_) => return false,
                }
            }
            pending.offset < pending.bytes.len()
        });
    }
}

fn make_nonblocking(fd: &OwnedFd) -> Result<(), String> {
    let flags = fcntl_getfl(fd).map_err(|error| error.to_string())?;
    fcntl_setfl(fd, flags | OFlags::NONBLOCK).map_err(|error| error.to_string())
}

fn published_payloads(values: &[(String, Vec<u8>)]) -> Result<HashMap<String, Arc<[u8]>>, String> {
    let mut payloads = HashMap::new();
    payloads.insert(
        PRIVATE_PACKET_MIME.to_owned(),
        Arc::from(encode(values.to_vec())),
    );
    for (name, bytes) in values {
        let bytes: Arc<[u8]> = Arc::from(bytes.clone());
        for mime in external_mimes(name, bytes.as_ref()) {
            payloads.entry(mime).or_insert_with(|| bytes.clone());
        }
    }
    if payloads.len() > MAX_FORMATS {
        return Err("clipboard payload exposes too many formats".to_owned());
    }
    Ok(payloads)
}

fn external_mimes(name: &str, bytes: &[u8]) -> Vec<String> {
    match name {
        "UnicodeText" => vec![
            "text/plain;charset=utf-8".to_owned(),
            "text/plain".to_owned(),
        ],
        "Text" => vec!["text/plain".to_owned()],
        "Rich Text Format" => vec!["text/rtf".to_owned()],
        "HTML Format" => vec!["text/html".to_owned()],
        "Csv" => vec!["text/csv".to_owned()],
        "Xaml" => vec!["application/xaml+xml".to_owned()],
        "XamlPackage" => vec!["application/vnd.ms-wpf.xaml.package".to_owned()],
        "Bitmap" => {
            let mut result = vec!["application/x-rpf-bitmap-encoded".to_owned()];
            if let Some(mime) = encoded_image_mime(bytes) {
                result.push(mime.to_owned());
            }
            result
        }
        custom if custom.contains('/') && !custom.contains('\0') => vec![custom.to_owned()],
        _ => Vec::new(),
    }
}

fn encoded_image_mime(bytes: &[u8]) -> Option<&'static str> {
    if bytes.starts_with(b"\x89PNG\r\n\x1a\n") {
        Some("image/png")
    } else if bytes.starts_with(b"BM") {
        Some("image/bmp")
    } else if bytes.starts_with(b"\xff\xd8\xff") {
        Some("image/jpeg")
    } else if bytes.starts_with(b"GIF87a") || bytes.starts_with(b"GIF89a") {
        Some("image/gif")
    } else if bytes.len() >= 12 && &bytes[..4] == b"RIFF" && &bytes[8..12] == b"WEBP" {
        Some("image/webp")
    } else {
        None
    }
}

fn canonical_name(mime: &str) -> Option<String> {
    let lower = mime.to_ascii_lowercase();
    let name = match lower.as_str() {
        "text/plain;charset=utf-8" | "text/plain;charset=utf8" => "UnicodeText",
        "text/plain" | "utf8_string" | "string" => "UnicodeText",
        "text/rtf" | "application/rtf" => "Rich Text Format",
        "text/html" => "HTML Format",
        "text/csv" => "Csv",
        "application/xaml+xml" => "Xaml",
        "application/vnd.ms-wpf.xaml.package" => "XamlPackage",
        "application/x-rpf-bitmap-encoded" => "Bitmap",
        value if value.starts_with("image/") => "Bitmap",
        _ if mime == PRIVATE_PACKET_MIME => return None,
        _ => mime,
    };
    Some(name.to_owned())
}

fn ordered_external_mimes(mime_types: &[String]) -> Vec<String> {
    let mut values = mime_types.to_vec();
    values.sort_by_key(|mime| match mime.to_ascii_lowercase().as_str() {
        "application/x-rpf-bitmap-encoded" => 0,
        "text/plain;charset=utf-8" | "text/plain;charset=utf8" => 1,
        "text/rtf" | "application/rtf" => 2,
        "text/html" => 3,
        "text/csv" => 4,
        "application/xaml+xml" => 5,
        "application/vnd.ms-wpf.xaml.package" => 6,
        value if value.starts_with("image/") => 7,
        "text/plain" | "utf8_string" | "string" => 8,
        _ => 9,
    });
    values
}

impl SeatHandler for State {
    fn seat_state(&mut self) -> &mut SeatState {
        &mut self.seats
    }

    fn new_seat(&mut self, _: &Connection, qh: &QueueHandle<Self>, seat: WlSeat) {
        self.ensure_seat(qh, seat);
    }

    fn new_capability(
        &mut self,
        _: &Connection,
        qh: &QueueHandle<Self>,
        seat: WlSeat,
        capability: Capability,
    ) {
        // SeatState binds globals that already existed before this event queue
        // without invoking new_seat. Capabilities are therefore also the
        // initialization path for the common startup case.
        let index = self.ensure_seat(qh, seat.clone());
        let object = &mut self.seat_objects[index];
        match capability {
            Capability::Keyboard if object.keyboard.is_none() => {
                object.keyboard = Some(seat.get_keyboard(qh, ()));
            }
            Capability::Pointer if object.pointer.is_none() => {
                object.pointer = Some(seat.get_pointer(qh, ()));
            }
            _ => {}
        }
    }

    fn remove_capability(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        seat: WlSeat,
        capability: Capability,
    ) {
        let Some(object) = self
            .seat_objects
            .iter_mut()
            .find(|value| value.seat == seat)
        else {
            return;
        };
        match capability {
            Capability::Keyboard => {
                if let Some(keyboard) = object.keyboard.take()
                    && keyboard.version() >= 3
                {
                    keyboard.release();
                }
                object.keyboard_focus = false;
            }
            Capability::Pointer => {
                if let Some(pointer) = object.pointer.take()
                    && pointer.version() >= 3
                {
                    pointer.release();
                }
                object.pointer_focus = false;
            }
            _ => {}
        }
    }

    fn remove_seat(&mut self, _: &Connection, _: &QueueHandle<Self>, seat: WlSeat) {
        self.seat_objects.retain(|value| value.seat != seat);
    }
}

impl Dispatch<WlKeyboard, ()> for State {
    fn event(
        state: &mut Self,
        keyboard: &WlKeyboard,
        event: wl_keyboard::Event,
        _: &(),
        _: &Connection,
        _: &QueueHandle<Self>,
    ) {
        match event {
            wl_keyboard::Event::Enter { serial, .. } => {
                let activity = state.bump_activity();
                if let Some(seat) = state
                    .seat_objects
                    .iter_mut()
                    .find(|seat| seat.keyboard.as_ref() == Some(keyboard))
                {
                    seat.keyboard_focus = true;
                    seat.serial = Some(serial);
                    seat.activity = activity;
                }
            }
            wl_keyboard::Event::Leave { serial, .. } => {
                if let Some(seat) = state
                    .seat_objects
                    .iter_mut()
                    .find(|seat| seat.keyboard.as_ref() == Some(keyboard))
                {
                    seat.keyboard_focus = false;
                    seat.serial = Some(serial);
                }
            }
            wl_keyboard::Event::Key { serial, .. }
            | wl_keyboard::Event::Modifiers { serial, .. } => {
                state.record_keyboard_serial(keyboard, serial);
            }
            _ => {}
        }
    }
}

impl Dispatch<WlPointer, ()> for State {
    fn event(
        state: &mut Self,
        pointer: &WlPointer,
        event: wl_pointer::Event,
        _: &(),
        _: &Connection,
        _: &QueueHandle<Self>,
    ) {
        match event {
            wl_pointer::Event::Enter { serial, .. } => {
                let activity = state.bump_activity();
                if let Some(seat) = state
                    .seat_objects
                    .iter_mut()
                    .find(|seat| seat.pointer.as_ref() == Some(pointer))
                {
                    seat.pointer_focus = true;
                    seat.serial = Some(serial);
                    seat.activity = activity;
                }
            }
            wl_pointer::Event::Leave { serial, .. } => {
                if let Some(seat) = state
                    .seat_objects
                    .iter_mut()
                    .find(|seat| seat.pointer.as_ref() == Some(pointer))
                {
                    seat.pointer_focus = false;
                    seat.serial = Some(serial);
                }
            }
            wl_pointer::Event::Button {
                serial,
                state: WEnum::Value(wl_pointer::ButtonState::Pressed),
                ..
            } => {
                state.record_pointer_serial(pointer, serial);
            }
            _ => {}
        }
    }
}

impl DataDeviceHandler for State {
    fn enter(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &WlDataDevice,
        _: f64,
        _: f64,
        _: &WlSurface,
    ) {
    }

    fn leave(&mut self, _: &Connection, _: &QueueHandle<Self>, _: &WlDataDevice) {}

    fn motion(&mut self, _: &Connection, _: &QueueHandle<Self>, _: &WlDataDevice, _: f64, _: f64) {}

    fn selection(&mut self, _: &Connection, _: &QueueHandle<Self>, device: &WlDataDevice) {
        let activity = self.bump_activity();
        if let Some(seat) = self
            .seat_objects
            .iter_mut()
            .find(|seat| seat.data_device.inner() == device)
        {
            seat.selection_activity = activity;
        }
    }

    fn drop_performed(&mut self, _: &Connection, _: &QueueHandle<Self>, _: &WlDataDevice) {}
}

impl DataOfferHandler for State {
    fn source_actions(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &mut DragOffer,
        _: DndAction,
    ) {
    }

    fn selected_action(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &mut DragOffer,
        _: DndAction,
    ) {
    }
}

impl DataSourceHandler for State {
    fn accept_mime(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &WlDataSource,
        _: Option<String>,
    ) {
    }

    fn send_request(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        source: &WlDataSource,
        mime: String,
        pipe: smithay_client_toolkit::data_device_manager::WritePipe,
    ) {
        let Some(bytes) = self.published.as_ref().and_then(|published| {
            (published.source.inner() == source)
                .then(|| published.payloads.get(&mime).cloned())
                .flatten()
        }) else {
            return;
        };
        let fd: OwnedFd = pipe.into();
        if make_nonblocking(&fd).is_err() {
            return;
        }
        self.pending_writes.push(PendingWrite {
            source: source.clone(),
            file: File::from(fd),
            bytes,
            offset: 0,
            deadline: Instant::now() + TRANSFER_TIMEOUT,
        });
    }

    fn cancelled(&mut self, _: &Connection, _: &QueueHandle<Self>, source: &WlDataSource) {
        self.pending_writes
            .retain(|pending| &pending.source != source);
        if self
            .published
            .as_ref()
            .is_some_and(|published| published.source.inner() == source)
        {
            self.published = None;
        }
    }

    fn dnd_dropped(&mut self, _: &Connection, _: &QueueHandle<Self>, _: &WlDataSource) {}
    fn dnd_finished(&mut self, _: &Connection, _: &QueueHandle<Self>, _: &WlDataSource) {}
    fn action(&mut self, _: &Connection, _: &QueueHandle<Self>, _: &WlDataSource, _: DndAction) {}
}

impl ProvidesRegistryState for State {
    fn registry(&mut self) -> &mut RegistryState {
        &mut self.registry
    }
    registry_handlers![SeatState];
}

delegate_registry!(State);
smithay_client_toolkit::delegate_dispatch2!(State);

#[cfg(test)]
mod tests {
    use super::{
        PRIVATE_PACKET_MIME, canonical_name, encoded_image_mime, external_mimes,
        ordered_external_mimes, published_payloads,
    };
    use crate::clipboard::records;

    #[test]
    fn delegated_and_direct_dispatch_share_the_clipboard_state_queue() {
        fn assert_dispatch<I, U>()
        where
            I: wayland_client::Proxy,
            super::State: wayland_client::Dispatch<I, U>,
        {
        }

        use smithay_client_toolkit::{
            data_device_manager::{
                data_device::DataDeviceData, data_offer::DataOfferData, data_source::DataSourceData,
            },
            globals::GlobalData,
            seat::SeatData,
        };
        use wayland_client::protocol::{
            wl_data_device::WlDataDevice, wl_data_device_manager::WlDataDeviceManager,
            wl_data_offer::WlDataOffer, wl_data_source::WlDataSource, wl_keyboard::WlKeyboard,
            wl_pointer::WlPointer, wl_seat::WlSeat,
        };

        assert_dispatch::<WlDataDeviceManager, GlobalData>();
        assert_dispatch::<WlDataDevice, DataDeviceData>();
        assert_dispatch::<WlDataOffer, DataOfferData>();
        assert_dispatch::<WlDataSource, DataSourceData<()>>();
        assert_dispatch::<WlSeat, SeatData>();
        assert_dispatch::<WlKeyboard, ()>();
        assert_dispatch::<WlPointer, ()>();
    }

    #[test]
    fn private_packet_preserves_distinct_and_binary_representations() {
        let values = vec![
            ("Text".to_owned(), b"ansi".to_vec()),
            ("UnicodeText".to_owned(), "café λ".as_bytes().to_vec()),
            ("CustomBinary".to_owned(), vec![0, 1, 0xff]),
        ];
        let payloads = published_payloads(&values).expect("valid payloads");
        assert_eq!(records(&payloads[PRIVATE_PACKET_MIME]), Ok(values));
    }

    #[test]
    fn known_formats_offer_interoperable_mimes() {
        assert_eq!(
            external_mimes("UnicodeText", b"text"),
            ["text/plain;charset=utf-8", "text/plain"]
        );
        assert_eq!(external_mimes("Rich Text Format", b"rtf"), ["text/rtf"]);
        assert_eq!(external_mimes("HTML Format", b"html"), ["text/html"]);
        assert_eq!(external_mimes("Csv", b"csv"), ["text/csv"]);
        assert_eq!(external_mimes("Xaml", b"xaml"), ["application/xaml+xml"]);
        assert_eq!(
            external_mimes("XamlPackage", b"package"),
            ["application/vnd.ms-wpf.xaml.package"]
        );
    }

    #[test]
    fn image_detection_never_mislabels_unknown_bytes() {
        assert_eq!(
            encoded_image_mime(b"\x89PNG\r\n\x1a\nrest"),
            Some("image/png")
        );
        assert_eq!(encoded_image_mime(b"BMrest"), Some("image/bmp"));
        assert_eq!(encoded_image_mime(b"not an image"), None);
    }

    #[test]
    fn external_mimes_map_to_canonical_wpf_names_with_stable_priority() {
        let ordered = ordered_external_mimes(&[
            "text/plain".to_owned(),
            "image/png".to_owned(),
            "application/x-rpf-bitmap-encoded".to_owned(),
            "text/plain;charset=utf-8".to_owned(),
        ]);
        assert_eq!(ordered[0], "application/x-rpf-bitmap-encoded");
        assert_eq!(ordered[1], "text/plain;charset=utf-8");
        assert_eq!(canonical_name("text/html").as_deref(), Some("HTML Format"));
        assert_eq!(canonical_name("image/png").as_deref(), Some("Bitmap"));
    }
}
