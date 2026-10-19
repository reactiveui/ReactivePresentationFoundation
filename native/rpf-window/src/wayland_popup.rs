//! Genuine xdg-shell popups sharing winit's Wayland connection.
//! All objects stay on the Linux window worker that owns the winit event loop.

use super::LocalWindow;
use crate::{
    PointerEvent, WheelEvent,
    events::{EventQueue as InputQueue, WindowEvent},
    popup::{PopupConfiguration, validate},
    wheel::{WheelUnit, normalize_wheel_delta},
};
use smithay_client_toolkit::reexports::protocols::xdg::decoration::zv1::client::zxdg_decoration_manager_v1;
use smithay_client_toolkit::reexports::protocols::xdg::shell::client::{
    xdg_positioner::{Anchor, ConstraintAdjustment, Gravity},
    xdg_surface, xdg_toplevel,
};
use smithay_client_toolkit::{
    compositor::{CompositorHandler, CompositorState},
    delegate_registry,
    globals::GlobalData,
    output::{OutputHandler, OutputState},
    registry::{ProvidesRegistryState, RegistryState},
    registry_handlers,
    seat::{
        Capability, SeatHandler, SeatState,
        pointer::{
            BTN_LEFT, BTN_MIDDLE, BTN_RIGHT, PointerEvent as WaylandPointerEvent, PointerEventKind,
            PointerHandler,
        },
    },
    shell::xdg::{
        XdgPositioner, XdgShell, XdgSurface,
        popup::{Popup as XdgPopup, PopupConfigure, PopupHandler},
        window::Window as XdgWindow,
    },
    shm::{
        Shm, ShmHandler,
        slot::{Buffer, SlotPool},
    },
};
use std::{
    cmp::Reverse,
    collections::{HashMap, HashSet},
};
use wayland_client::{
    Connection, Dispatch, EventQueue, Proxy, QueueHandle,
    backend::{Backend, ObjectId},
    globals::registry_queue_init,
    protocol::{wl_output, wl_pointer, wl_seat, wl_shm, wl_surface},
};

pub(super) struct Manager {
    display: usize,
    connection: Connection,
    queue: EventQueue<State>,
    state: State,
}

struct State {
    registry: RegistryState,
    compositor: CompositorState,
    output: OutputState,
    seat: SeatState,
    shell: XdgShell,
    shm: Shm,
    pointer: Option<wl_pointer::WlPointer>,
    popups: HashMap<u64, Popup>,
    next_creation_order: u64,
    next_reposition_token: u32,
}

struct Popup {
    surface: XdgPopup,
    owner: Owner,
    parent_surface: xdg_surface::XdgSurface,
    owner_size: (u32, u32),
    configuration: PopupConfiguration,
    pool: SlotPool,
    buffer: Option<Buffer>,
    width: u32,
    height: u32,
    surface_width: u32,
    surface_height: u32,
    scale: i32,
    mouse: (f32, f32),
    buttons: [bool; 3],
    wheel: (f64, f64),
    input: PopupInput,
    pixels: Vec<u32>,
    creation_order: u64,
    configured: bool,
    open: bool,
}

impl Popup {
    fn update_buffer_dimensions(&mut self) {
        let width = self.surface_width.saturating_mul(self.scale as u32);
        let height = self.surface_height.saturating_mul(self.scale as u32);
        if (self.width, self.height) != (width, height) {
            self.width = width;
            self.height = height;
            self.buffer = None;
            self.pixels.clear();
        }
    }
}

// Wayland positions are surface-local logical coordinates. Keep them that way
// until export: callbacks can span several scale epochs before or during a
// managed drain. Only poll advances the export scale, together with the client
// geometry snapshot used by that drain. Compositor/buffer scale stays independent.
struct PopupInput {
    queue: InputQueue,
    sampled_scale: i32,
}

impl PopupInput {
    fn new(scale: i32) -> Self {
        Self {
            queue: InputQueue::default(),
            sampled_scale: scale,
        }
    }

    fn sample_scale(&mut self, scale: i32) {
        self.sampled_scale = scale;
    }

    fn position(&self, position: (f32, f32)) -> (f32, f32) {
        (
            position.0 * self.sampled_scale as f32,
            position.1 * self.sampled_scale as f32,
        )
    }

    fn push(&mut self, packet: WindowEvent) {
        self.queue.push(packet);
    }

    fn next(&mut self, category: u32) -> Result<Option<WindowEvent>, i32> {
        self.queue.next(category).map(|packet| {
            packet.map(|mut packet| {
                // Leave is a sentinel, not a position; wheel deltas are independent
                // of the coordinate units and must not be scaled.
                if packet.category == 3 || (packet.category == 2 && packet.kind != 6) {
                    (packet.x, packet.y) = self.position((packet.x, packet.y));
                }
                packet
            })
        })
    }
}

#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) enum Owner {
    Window(u64),
    Popup(u64),
}

struct RecreateRecord {
    id: u64,
    owner: Owner,
    parent_surface: xdg_surface::XdgSurface,
    owner_size: (u32, u32),
    configuration: PopupConfiguration,
    pixels: Vec<u32>,
    width: u32,
    height: u32,
    scale: i32,
    sampled_input_scale: i32,
    creation_order: u64,
}

fn logical_geometry(configuration: PopupConfiguration) -> Result<(i32, i32, u32, u32), String> {
    validate(configuration, 1.0).map_err(|status| format!("invalid popup configuration ({status})"))
}

fn physical_dimensions(
    configuration: PopupConfiguration,
    scale: i32,
) -> Result<(u32, u32), String> {
    validate(configuration, f64::from(scale))
        .map(|(_, _, width, height)| (width, height))
        .map_err(|status| format!("invalid popup configuration ({status})"))
}

fn collect_popup_subtree_ids(relations: &[(u64, Owner)], roots: &[u64]) -> Vec<u64> {
    let known = relations.iter().map(|(id, _)| *id).collect::<HashSet<_>>();
    let mut selected = roots
        .iter()
        .copied()
        .filter(|id| known.contains(id))
        .collect::<HashSet<_>>();
    loop {
        let descendants = relations
            .iter()
            .filter_map(|(id, owner)| match owner {
                Owner::Popup(parent) if selected.contains(parent) => Some(*id),
                _ => None,
            })
            .collect::<Vec<_>>();
        let previous_count = selected.len();
        selected.extend(descendants);
        if selected.len() == previous_count {
            return selected.into_iter().collect();
        }
    }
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
        let compositor = CompositorState::bind(&globals, &qh).map_err(|error| error.to_string())?;
        let shell = XdgShell::bind(&globals, &qh).map_err(|error| error.to_string())?;
        let shm = Shm::bind(&globals, &qh).map_err(|error| error.to_string())?;
        let state = State {
            registry: RegistryState::new(&globals),
            compositor,
            output: OutputState::new(&globals, &qh),
            seat: SeatState::new(&globals, &qh),
            shell,
            shm,
            pointer: None,
            popups: HashMap::new(),
            next_creation_order: 1,
            next_reposition_token: 1,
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

    pub(super) fn create_for_window(
        &mut self,
        id: u64,
        owner_id: u64,
        owner: &LocalWindow,
        configuration: PopupConfiguration,
    ) -> Result<(), String> {
        let (_, toplevel, owner_size, scale) = owner
            .wayland_display_toplevel_and_metrics()
            .ok_or_else(|| "popup owner is not a Wayland toplevel".to_owned())?;
        let object = unsafe {
            ObjectId::from_ptr(
                xdg_toplevel::XdgToplevel::interface(),
                (toplevel as *mut std::ffi::c_void).cast(),
            )
        }
        .map_err(|error| error.to_string())?;
        let toplevel = xdg_toplevel::XdgToplevel::from_id(&self.connection, object)
            .map_err(|error| error.to_string())?;
        let owner_surface = XdgWindow::from_xdg_toplevel(&toplevel)
            .ok_or_else(|| "winit Wayland toplevel did not expose its xdg surface".to_owned())?
            .xdg_surface()
            .clone();
        self.create(
            id,
            Owner::Window(owner_id),
            &owner_surface,
            owner_size,
            scale,
            configuration,
        )
    }

    pub(super) fn create_for_popup(
        &mut self,
        id: u64,
        owner_id: u64,
        configuration: PopupConfiguration,
    ) -> Result<(), String> {
        let owner = self
            .state
            .popups
            .get(&owner_id)
            .ok_or_else(|| "invalid Wayland popup owner".to_owned())?;
        let surface = owner.surface.xdg_surface().clone();
        let size = (owner.surface_width, owner.surface_height);
        let scale = owner.scale;
        self.create(
            id,
            Owner::Popup(owner_id),
            &surface,
            size,
            scale,
            configuration,
        )
    }

    fn create(
        &mut self,
        id: u64,
        owner: Owner,
        owner_surface: &xdg_surface::XdgSurface,
        owner_size: (u32, u32),
        scale: i32,
        configuration: PopupConfiguration,
    ) -> Result<(), String> {
        if configuration.activate != 0 {
            return Err("xdg_popup does not support independent activation".to_owned());
        }
        let (_, _, surface_width, surface_height) = logical_geometry(configuration)?;
        let (width, height) = physical_dimensions(configuration, scale)?;
        let qh = self.queue.handle();
        let positioner = self.state.positioner(&qh, configuration, owner_size)?;
        let surface = XdgPopup::new(
            owner_surface,
            &positioner,
            &qh,
            &self.state.compositor,
            &self.state.shell,
        )
        .map_err(|error| error.to_string())?;
        surface.wl_surface().set_buffer_scale(scale);
        let pool = SlotPool::new(
            (width as usize)
                .saturating_mul(height as usize)
                .saturating_mul(8),
            &self.state.shm,
        )
        .map_err(|error| error.to_string())?;
        let creation_order = self.state.next_creation_order;
        self.state.next_creation_order = self.state.next_creation_order.wrapping_add(1).max(1);
        self.state.popups.insert(
            id,
            Popup {
                surface,
                owner,
                parent_surface: owner_surface.clone(),
                owner_size,
                configuration,
                pool,
                buffer: None,
                width,
                height,
                surface_width,
                surface_height,
                scale,
                mouse: (-1.0, -1.0),
                buttons: [false; 3],
                wheel: (0.0, 0.0),
                input: PopupInput::new(scale),
                pixels: Vec::new(),
                creation_order,
                configured: false,
                open: true,
            },
        );
        self.queue
            .roundtrip(&mut self.state)
            .map_err(|error| error.to_string())?;
        let popup = self
            .state
            .popups
            .get(&id)
            .ok_or_else(|| "Wayland popup disappeared during creation".to_owned())?;
        if !popup.open || !popup.configured {
            self.state.popups.remove(&id);
            return Err("Wayland compositor did not configure the popup".to_owned());
        }
        Ok(())
    }

    pub(super) fn configure(
        &mut self,
        id: u64,
        configuration: PopupConfiguration,
        window_metrics: Option<((u32, u32), i32)>,
    ) -> Result<(), String> {
        self.pump()?;
        if let Some((owner_size, scale)) = window_metrics {
            let popup = self
                .state
                .popups
                .get_mut(&id)
                .ok_or_else(|| "invalid Wayland popup".to_owned())?;
            if matches!(popup.owner, Owner::Window(_)) {
                popup.owner_size = owner_size;
                if popup.scale != scale {
                    popup.scale = scale;
                    popup.surface.wl_surface().set_buffer_scale(scale);
                    popup.update_buffer_dimensions();
                }
            }
        }
        let (owner_size, version) = {
            let popup = self
                .state
                .popups
                .get(&id)
                .ok_or_else(|| "invalid Wayland popup".to_owned())?;
            let owner_size = match popup.owner {
                Owner::Popup(owner) => self
                    .state
                    .popups
                    .get(&owner)
                    .map(|value| (value.surface_width, value.surface_height))
                    .unwrap_or(popup.owner_size),
                Owner::Window(_) => popup.owner_size,
            };
            (owner_size, popup.surface.xdg_popup().version())
        };
        if configuration.activate != 0 {
            return Err("Wayland popup activation is unavailable".to_owned());
        }
        if version < 3 {
            return self.recreate_subtree(id, configuration);
        }
        let qh = self.queue.handle();
        let positioner = self.state.positioner(&qh, configuration, owner_size)?;
        let token = self.state.next_reposition_token;
        self.state.next_reposition_token = self.state.next_reposition_token.wrapping_add(1).max(1);
        let popup = self
            .state
            .popups
            .get_mut(&id)
            .ok_or_else(|| "invalid Wayland popup".to_owned())?;
        popup.surface.reposition(&positioner, token);
        popup.configuration = configuration;
        self.connection.flush().map_err(|error| error.to_string())?;
        Ok(())
    }

    fn recreate_subtree(
        &mut self,
        id: u64,
        configuration: PopupConfiguration,
    ) -> Result<(), String> {
        if !self.state.popups.contains_key(&id) {
            return Err("invalid Wayland popup".to_owned());
        }
        let subtree = self.popup_subtree_ids(&[id]);
        let subtree = subtree.into_iter().collect::<HashSet<_>>();
        let mut records = self
            .state
            .popups
            .iter()
            .filter(|(popup_id, _)| subtree.contains(popup_id))
            .map(|(popup_id, popup)| RecreateRecord {
                id: *popup_id,
                owner: popup.owner,
                parent_surface: popup.parent_surface.clone(),
                owner_size: popup.owner_size,
                configuration: popup.configuration,
                pixels: popup.pixels.clone(),
                width: popup.width,
                height: popup.height,
                scale: popup.scale,
                sampled_input_scale: popup.input.sampled_scale,
                creation_order: popup.creation_order,
            })
            .collect::<Vec<_>>();
        records.sort_by_key(|record| record.creation_order);
        let previous = records
            .iter()
            .map(|record| RecreateRecord {
                id: record.id,
                owner: record.owner,
                parent_surface: record.parent_surface.clone(),
                owner_size: record.owner_size,
                configuration: record.configuration,
                pixels: record.pixels.clone(),
                width: record.width,
                height: record.height,
                scale: record.scale,
                sampled_input_scale: record.sampled_input_scale,
                creation_order: record.creation_order,
            })
            .collect::<Vec<_>>();
        records
            .iter_mut()
            .find(|record| record.id == id)
            .ok_or_else(|| "invalid Wayland popup".to_owned())?
            .configuration = configuration;
        self.close(id);
        if let Err(error) = self.rebuild(&records) {
            self.close(id);
            return match self.rebuild(&previous) {
                Ok(()) => Err(error),
                Err(restore) => Err(format!(
                    "{error}; restoring the previous popup subtree failed: {restore}"
                )),
            };
        }
        Ok(())
    }

    fn rebuild(&mut self, records: &[RecreateRecord]) -> Result<(), String> {
        for record in records {
            match record.owner {
                Owner::Window(_) => self.create(
                    record.id,
                    record.owner,
                    &record.parent_surface,
                    record.owner_size,
                    record.scale,
                    record.configuration,
                )?,
                Owner::Popup(owner) => {
                    self.create_for_popup(record.id, owner, record.configuration)?;
                }
            }
            // Successful creation verifies this entry after its roundtrip;
            // no callbacks run before this lookup in our exclusively owned state.
            let popup = self
                .state
                .popups
                .get_mut(&record.id)
                .expect("successful popup creation retains its entry");
            popup.input.sample_scale(record.sampled_input_scale);
            if !record.pixels.is_empty() {
                // Creation and queued callbacks may change the configured size.
                // Only restore pixels that still fit, after dispatching callbacks.
                self.pump()?;
                let popup = self
                    .state
                    .popups
                    .get(&record.id)
                    .ok_or_else(|| "invalid Wayland popup".to_owned())?;
                if (popup.width, popup.height) == (record.width, record.height) {
                    self.present_configured(
                        record.id,
                        &record.pixels,
                        record.width,
                        record.height,
                    )?;
                }
            }
        }
        Ok(())
    }

    pub(super) fn poll(&mut self, id: u64) -> Result<(crate::WindowState, i32), String> {
        self.pump()?;
        let popup = self
            .state
            .popups
            .get_mut(&id)
            .ok_or_else(|| "invalid Wayland popup".to_owned())?;
        popup.input.sample_scale(popup.scale);
        let mouse = if popup.mouse == (-1.0, -1.0) {
            popup.mouse
        } else {
            popup.input.position(popup.mouse)
        };
        Ok((
            crate::WindowState {
                width: popup.width,
                height: popup.height,
                mouse_x: mouse.0,
                mouse_y: mouse.1,
                left_button: u32::from(popup.buttons[0]),
                open: u32::from(popup.open),
            },
            popup.scale,
        ))
    }

    pub(super) fn active(&mut self, id: u64) -> Result<bool, String> {
        self.pump()?;
        self.state
            .popups
            .get(&id)
            .map(|popup| popup.open)
            .ok_or_else(|| "invalid Wayland popup".to_owned())
    }

    pub(super) fn next_event(
        &mut self,
        id: u64,
        category: u32,
    ) -> Result<Result<Option<WindowEvent>, i32>, String> {
        self.pump()?;
        self.state
            .popups
            .get_mut(&id)
            .map(|popup| popup.input.next(category))
            .ok_or_else(|| "invalid Wayland popup".to_owned())
    }

    pub(super) fn present(
        &mut self,
        id: u64,
        pixels: &[u32],
        width: u32,
        height: u32,
    ) -> Result<(), String> {
        self.pump()?;
        self.present_configured(id, pixels, width, height)
    }

    // The caller has dispatched callbacks. Do not pump between choosing a
    // framebuffer for the configured dimensions and validating/attaching it.
    fn present_configured(
        &mut self,
        id: u64,
        pixels: &[u32],
        width: u32,
        height: u32,
    ) -> Result<(), String> {
        let popup = self
            .state
            .popups
            .get_mut(&id)
            .ok_or_else(|| "invalid Wayland popup".to_owned())?;
        if !popup.open
            || popup.width != width
            || popup.height != height
            || pixels.len() != width as usize * height as usize
        {
            return Err(
                "popup framebuffer dimensions do not match the configured surface".to_owned(),
            );
        }
        popup.pixels.clear();
        popup.pixels.extend_from_slice(pixels);
        let stride = i32::try_from(width.saturating_mul(4)).map_err(|error| error.to_string())?;
        if popup.buffer.is_none() {
            popup.buffer = Some(
                popup
                    .pool
                    .create_buffer(
                        width as i32,
                        height as i32,
                        stride,
                        wl_shm::Format::Xrgb8888,
                    )
                    .map_err(|error| error.to_string())?
                    .0,
            );
        }
        let mut attached = false;
        // Allocation either installed a buffer or returned an error above.
        // This exclusive popup borrow spans allocation and use without dispatch.
        let buffer = popup
            .buffer
            .as_ref()
            .expect("popup buffer exists after successful allocation");
        if let Some(canvas) = popup.pool.canvas(buffer) {
            for (destination, source) in canvas.as_chunks_mut::<4>().0.iter_mut().zip(pixels) {
                *destination = source.to_le_bytes();
            }
            buffer
                .attach_to(popup.surface.wl_surface())
                .map_err(|error| error.to_string())?;
            attached = true;
        }
        if !attached {
            let (buffer, canvas) = popup
                .pool
                .create_buffer(
                    width as i32,
                    height as i32,
                    stride,
                    wl_shm::Format::Xrgb8888,
                )
                .map_err(|error| error.to_string())?;
            for (destination, source) in canvas.as_chunks_mut::<4>().0.iter_mut().zip(pixels) {
                *destination = source.to_le_bytes();
            }
            buffer
                .attach_to(popup.surface.wl_surface())
                .map_err(|error| error.to_string())?;
            popup.buffer = Some(buffer);
        }
        popup
            .surface
            .wl_surface()
            .damage_buffer(0, 0, width as i32, height as i32);
        popup.surface.wl_surface().commit();
        self.connection.flush().map_err(|error| error.to_string())
    }

    pub(super) fn close(&mut self, id: u64) -> Vec<u64> {
        let ids = self.popup_subtree_ids(&[id]);
        self.close_in_reverse_creation_order(ids)
    }

    pub(super) fn close_owned_windows(&mut self, owner: u64) -> Vec<u64> {
        let roots: Vec<u64> = self
            .state
            .popups
            .iter()
            .filter_map(|(id, popup)| (popup.owner == Owner::Window(owner)).then_some(*id))
            .collect();
        let ids = self.popup_subtree_ids(&roots);
        self.close_in_reverse_creation_order(ids)
    }

    pub(super) fn window_owner(&self, id: u64) -> Option<u64> {
        self.state
            .popups
            .get(&id)
            .and_then(|popup| match popup.owner {
                Owner::Window(owner) => Some(owner),
                Owner::Popup(_) => None,
            })
    }

    fn close_in_reverse_creation_order(&mut self, mut ids: Vec<u64>) -> Vec<u64> {
        ids.sort_by_key(|id| {
            Reverse(
                self.state
                    .popups
                    .get(id)
                    .map_or(0, |popup| popup.creation_order),
            )
        });
        ids.dedup();
        for id in &ids {
            self.state.popups.remove(id);
        }
        ids
    }

    fn popup_subtree_ids(&self, roots: &[u64]) -> Vec<u64> {
        let relations = self
            .state
            .popups
            .iter()
            .map(|(id, popup)| (*id, popup.owner))
            .collect::<Vec<_>>();
        collect_popup_subtree_ids(&relations, roots)
    }

    fn pump(&mut self) -> Result<(), String> {
        LocalWindow::pump_runtime();
        self.queue
            .dispatch_pending(&mut self.state)
            .map_err(|error| error.to_string())?;
        self.connection.flush().map_err(|error| error.to_string())
    }
}

impl State {
    fn positioner(
        &self,
        qh: &QueueHandle<Self>,
        configuration: PopupConfiguration,
        owner_size: (u32, u32),
    ) -> Result<XdgPositioner, String> {
        let (x, y, width, height) = logical_geometry(configuration)?;
        let positioner = self.stateful_positioner(qh)?;
        positioner.set_size(width as i32, height as i32);
        let anchor_x = x.clamp(
            0,
            owner_size.0.saturating_sub(1).min(i32::MAX as u32) as i32,
        );
        let anchor_y = y.clamp(
            0,
            owner_size.1.saturating_sub(1).min(i32::MAX as u32) as i32,
        );
        positioner.set_anchor_rect(anchor_x, anchor_y, 1, 1);
        positioner.set_anchor(Anchor::TopLeft);
        positioner.set_gravity(Gravity::BottomRight);
        positioner.set_offset(x.saturating_sub(anchor_x), y.saturating_sub(anchor_y));
        positioner.set_constraint_adjustment(
            ConstraintAdjustment::FlipX
                | ConstraintAdjustment::FlipY
                | ConstraintAdjustment::SlideX
                | ConstraintAdjustment::SlideY
                | ConstraintAdjustment::ResizeX
                | ConstraintAdjustment::ResizeY,
        );
        if positioner.version() >= 3 {
            positioner.set_reactive();
            positioner.set_parent_size(
                owner_size.0.min(i32::MAX as u32) as i32,
                owner_size.1.min(i32::MAX as u32) as i32,
            );
        }
        Ok(positioner)
    }

    fn stateful_positioner(&self, _: &QueueHandle<Self>) -> Result<XdgPositioner, String> {
        XdgPositioner::new(&self.shell).map_err(|error| error.to_string())
    }

    fn popup_mut(&mut self, surface: &wl_surface::WlSurface) -> Option<&mut Popup> {
        self.popups
            .values_mut()
            .find(|popup| popup.surface.wl_surface() == surface)
    }
}

impl PopupHandler for State {
    fn configure(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        surface: &XdgPopup,
        configure: PopupConfigure,
    ) {
        if let Some(popup) = self
            .popups
            .values_mut()
            .find(|popup| &popup.surface == surface)
        {
            if configure.width > 0 && configure.height > 0 {
                popup.surface_width = configure.width as u32;
                popup.surface_height = configure.height as u32;
                popup.update_buffer_dimensions();
            }
            popup.surface.xdg_surface().set_window_geometry(
                0,
                0,
                popup.surface_width as i32,
                popup.surface_height as i32,
            );
            popup.configured = true;
        }
    }

    fn done(&mut self, _: &Connection, _: &QueueHandle<Self>, surface: &XdgPopup) {
        if let Some(popup) = self
            .popups
            .values_mut()
            .find(|popup| &popup.surface == surface)
        {
            popup.open = false;
            popup.buttons = [false; 3];
            popup.input.push(
                PointerEvent {
                    kind: 7,
                    x: -1.0,
                    y: -1.0,
                    button: 0,
                }
                .into(),
            );
        }
    }
}

impl CompositorHandler for State {
    fn scale_factor_changed(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        surface: &wl_surface::WlSurface,
        new_factor: i32,
    ) {
        if let Some(popup) = self.popup_mut(surface) {
            let scale = new_factor.clamp(1, 16);
            popup.scale = scale;
            popup.update_buffer_dimensions();
            popup.surface.wl_surface().set_buffer_scale(scale);
        }
    }
    fn transform_changed(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &wl_surface::WlSurface,
        _: wl_output::Transform,
    ) {
    }
    fn frame(&mut self, _: &Connection, _: &QueueHandle<Self>, _: &wl_surface::WlSurface, _: u32) {}
    fn surface_enter(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &wl_surface::WlSurface,
        _: &wl_output::WlOutput,
    ) {
    }
    fn surface_leave(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &wl_surface::WlSurface,
        _: &wl_output::WlOutput,
    ) {
    }
}

impl SeatHandler for State {
    fn seat_state(&mut self) -> &mut SeatState {
        &mut self.seat
    }
    fn new_seat(&mut self, _: &Connection, _: &QueueHandle<Self>, _: wl_seat::WlSeat) {}
    fn new_capability(
        &mut self,
        _: &Connection,
        qh: &QueueHandle<Self>,
        seat: wl_seat::WlSeat,
        capability: Capability,
    ) {
        if capability == Capability::Pointer && self.pointer.is_none() {
            self.pointer = self.seat.get_pointer(qh, &seat).ok();
        }
    }
    fn remove_capability(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: wl_seat::WlSeat,
        capability: Capability,
    ) {
        if capability == Capability::Pointer
            && let Some(pointer) = self.pointer.take()
        {
            pointer.release();
        }
    }
    fn remove_seat(&mut self, _: &Connection, _: &QueueHandle<Self>, _: wl_seat::WlSeat) {}
}

impl PointerHandler for State {
    fn pointer_frame(
        &mut self,
        _: &Connection,
        _: &QueueHandle<Self>,
        _: &wl_pointer::WlPointer,
        events: &[WaylandPointerEvent],
    ) {
        for event in events {
            let Some(popup) = self.popup_mut(&event.surface) else {
                continue;
            };
            popup.mouse = (event.position.0 as f32, event.position.1 as f32);
            match event.kind {
                PointerEventKind::Enter { .. } | PointerEventKind::Motion { .. } => {
                    popup.input.push(
                        PointerEvent {
                            kind: 3,
                            x: popup.mouse.0,
                            y: popup.mouse.1,
                            button: 0,
                        }
                        .into(),
                    )
                }
                PointerEventKind::Leave { .. } => {
                    popup.mouse = (-1.0, -1.0);
                    popup.input.push(
                        PointerEvent {
                            kind: 6,
                            x: -1.0,
                            y: -1.0,
                            button: 0,
                        }
                        .into(),
                    );
                }
                PointerEventKind::Press { button, .. }
                | PointerEventKind::Release { button, .. } => {
                    let pressed = matches!(event.kind, PointerEventKind::Press { .. });
                    let (index, identity) = match button {
                        BTN_LEFT => (0, 1),
                        BTN_RIGHT => (1, 2),
                        BTN_MIDDLE => (2, 3),
                        _ => continue,
                    };
                    popup.buttons[index] = pressed;
                    popup.input.push(
                        PointerEvent {
                            kind: if pressed { 4 } else { 5 },
                            x: popup.mouse.0,
                            y: popup.mouse.1,
                            button: identity,
                        }
                        .into(),
                    );
                }
                PointerEventKind::Axis {
                    horizontal,
                    vertical,
                    ..
                } => {
                    let discrete = horizontal.discrete != 0 || vertical.discrete != 0;
                    let x = if horizontal.discrete != 0 {
                        f64::from(horizontal.discrete)
                    } else {
                        horizontal.absolute
                    };
                    let y = if vertical.discrete != 0 {
                        -f64::from(vertical.discrete)
                    } else {
                        -vertical.absolute
                    };
                    let unit = if discrete {
                        WheelUnit::Lines
                    } else {
                        WheelUnit::Pixels
                    };
                    if let Some(((horizontal, vertical), remainder)) =
                        normalize_wheel_delta(unit, x, y, popup.wheel)
                    {
                        popup.wheel = remainder;
                        if horizontal != 0 || vertical != 0 {
                            popup.input.push(
                                WheelEvent {
                                    version: 1,
                                    x: popup.mouse.0,
                                    y: popup.mouse.1,
                                    horizontal,
                                    vertical,
                                    modifiers: 0,
                                }
                                .into(),
                            );
                        }
                    }
                }
            }
        }
    }
}

impl ShmHandler for State {
    fn shm_state(&mut self) -> &mut Shm {
        &mut self.shm
    }
}

impl OutputHandler for State {
    fn output_state(&mut self) -> &mut OutputState {
        &mut self.output
    }
    fn new_output(&mut self, _: &Connection, _: &QueueHandle<Self>, _: wl_output::WlOutput) {}
    fn update_output(&mut self, _: &Connection, _: &QueueHandle<Self>, _: wl_output::WlOutput) {}
    fn output_destroyed(&mut self, _: &Connection, _: &QueueHandle<Self>, _: wl_output::WlOutput) {}
}

impl ProvidesRegistryState for State {
    fn registry(&mut self) -> &mut RegistryState {
        &mut self.registry
    }
    registry_handlers![OutputState, SeatState];
}

delegate_registry!(State);
smithay_client_toolkit::delegate_dispatch2!(State);

impl Dispatch<zxdg_decoration_manager_v1::ZxdgDecorationManagerV1, GlobalData> for State {
    fn event(
        _: &mut Self,
        _: &zxdg_decoration_manager_v1::ZxdgDecorationManagerV1,
        _: zxdg_decoration_manager_v1::Event,
        _: &GlobalData,
        _: &Connection,
        _: &QueueHandle<Self>,
    ) {
    }
}

#[cfg(test)]
#[path = "wayland_popup_callback_tests.rs"]
mod callback_tests;

#[cfg(test)]
mod tests {
    use super::{
        Owner, PopupConfiguration, PopupInput, collect_popup_subtree_ids, logical_geometry,
        physical_dimensions,
    };
    use crate::{InputEvent, PointerEvent, WheelEvent};

    fn motion(input: &mut PopupInput, x: f32) {
        input.push(
            PointerEvent {
                kind: 3,
                x,
                y: 7.5,
                button: 0,
            }
            .into(),
        );
    }

    #[test]
    fn delegated_and_direct_dispatch_share_the_popup_state_queue() {
        fn assert_dispatch<I, U>()
        where
            I: wayland_client::Proxy,
            super::State: wayland_client::Dispatch<I, U>,
        {
        }

        use smithay_client_toolkit::reexports::protocols::{
            xdg::decoration::zv1::client::zxdg_decoration_manager_v1::ZxdgDecorationManagerV1,
            xdg::shell::client::{
                xdg_popup::XdgPopup, xdg_surface::XdgSurface, xdg_wm_base::XdgWmBase,
            },
        };
        use smithay_client_toolkit::{
            compositor::SurfaceData,
            globals::GlobalData,
            output::OutputData,
            seat::{SeatData, pointer::PointerData},
            shell::xdg::popup::PopupData,
        };
        use wayland_client::protocol::{
            wl_compositor::WlCompositor, wl_output::WlOutput, wl_pointer::WlPointer,
            wl_seat::WlSeat, wl_shm::WlShm, wl_surface::WlSurface,
        };

        assert_dispatch::<WlCompositor, GlobalData>();
        assert_dispatch::<WlSurface, SurfaceData<()>>();
        assert_dispatch::<WlOutput, OutputData>();
        assert_dispatch::<WlSeat, SeatData>();
        assert_dispatch::<WlPointer, PointerData<()>>();
        assert_dispatch::<WlShm, GlobalData>();
        assert_dispatch::<XdgWmBase, GlobalData>();
        assert_dispatch::<XdgSurface, PopupData>();
        assert_dispatch::<XdgPopup, PopupData>();
        assert_dispatch::<ZxdgDecorationManagerV1, GlobalData>();
    }

    #[test]
    fn queued_logical_positions_use_the_poll_epoch_in_both_scale_orders() {
        for (initial, sampled) in [(2, 3), (3, 2)] {
            let mut input = PopupInput::new(initial);
            motion(&mut input, 20.0);
            // A scale callback before this motion changes buffer metrics only.
            motion(&mut input, 21.0);
            input.sample_scale(sampled);
            for expected in [20.0, 21.0] {
                let packet = input.next(0).unwrap().unwrap();
                assert_eq!(packet.x / sampled as f32, expected);
                assert_eq!(packet.y / sampled as f32, 7.5);
            }
            assert!(input.next(0).unwrap().is_none());
        }
    }

    #[test]
    fn drain_keeps_sampled_scale_until_next_poll_and_reencodes_remaining_input() {
        let mut input = PopupInput::new(2);
        input.sample_scale(3);
        motion(&mut input, 20.0);
        assert_eq!(input.next(0).unwrap().unwrap().x, 60.0);
        // Active/next_event/present can dispatch new callbacks after poll. They
        // enqueue logical positions without advancing the exported geometry.
        motion(&mut input, 21.0);
        assert_eq!(input.next(2).unwrap().unwrap().x, 63.0);
        assert!(input.next(0).unwrap().is_none());
        motion(&mut input, 22.0);
        input.sample_scale(2);
        assert_eq!(input.next(0).unwrap().unwrap().x, 44.0);
        assert_eq!(input.position((20.0, 7.5)), (40.0, 15.0));
    }

    #[test]
    fn scale_export_preserves_order_buttons_leave_keyboard_and_wheel_deltas() {
        let mut input = PopupInput::new(3);
        for kind in [4, 5, 6] {
            input.push(
                PointerEvent {
                    kind,
                    x: -1.0,
                    y: -1.0,
                    button: 2,
                }
                .into(),
            );
        }
        input.push(
            WheelEvent {
                version: 1,
                x: 20.0,
                y: 7.5,
                horizontal: -120,
                vertical: 240,
                modifiers: 3,
            }
            .into(),
        );
        input.push(
            InputEvent {
                version: 1,
                kind: 1,
                key: 65,
                scalar: 0,
                modifiers: 2,
                repeat: 0,
            }
            .into(),
        );
        // A legacy filtered read does not consume or mutate the pointer head.
        let wheel = input.next(3).unwrap().unwrap();
        assert_eq!((wheel.x, wheel.y), (60.0, 22.5));
        assert_eq!(
            (wheel.horizontal, wheel.vertical, wheel.modifiers),
            (-120, 240, 3)
        );
        for kind in [4, 5, 6] {
            let packet = input.next(0).unwrap().unwrap();
            assert_eq!((packet.kind, packet.button), (kind, 2));
            let expected = if kind == 6 { -1.0 } else { -3.0 };
            assert_eq!((packet.x, packet.y), (expected, expected));
        }
        let key = input.next(0).unwrap().unwrap();
        assert_eq!((key.category, key.key, key.modifiers), (1, 65, 2));
        assert_eq!((key.x, key.y), (0.0, 0.0));
        assert!(input.next(2).unwrap().is_none());
    }

    #[test]
    fn scale_export_propagates_overflow_and_recovers_in_current_epoch() {
        let mut input = PopupInput::new(2);
        for _ in 0..4097 {
            motion(&mut input, 20.0);
        }
        input.sample_scale(3);
        assert!(matches!(input.next(0), Err(-3)));
        assert!(input.next(0).unwrap().is_none());
        motion(&mut input, 20.0);
        assert_eq!(input.next(0).unwrap().unwrap().x, 60.0);
    }

    fn configuration() -> PopupConfiguration {
        PopupConfiguration {
            version: 1,
            activate: 0,
            x: 20.0,
            y: 30.0,
            width: 100.0,
            height: 40.0,
            reserved: 0,
        }
    }

    #[test]
    fn popup_subtree_excludes_independent_later_roots() {
        let relations = [
            (1, Owner::Window(10)),
            (2, Owner::Popup(1)),
            (3, Owner::Window(20)),
            (4, Owner::Popup(3)),
            (5, Owner::Popup(2)),
        ];

        let mut ids = collect_popup_subtree_ids(&relations, &[1]);
        ids.sort_unstable();

        assert_eq!(ids, [1, 2, 5]);
    }

    #[test]
    fn popup_surface_geometry_remains_logical_while_buffer_dimensions_scale() {
        assert_eq!(logical_geometry(configuration()), Ok((20, 30, 100, 40)));
        assert_eq!(physical_dimensions(configuration(), 2), Ok((200, 80)));
    }
}

#[cfg(test)]
#[path = "wayland_popup_controlled_tests.rs"]
mod controlled_tests;
