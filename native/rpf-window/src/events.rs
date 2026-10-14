use super::{InputEvent, PointerEvent, WheelEvent};
use std::collections::VecDeque;

#[cfg(not(target_os = "linux"))]
pub(crate) type EventQueueRef = std::rc::Rc<std::cell::RefCell<EventQueue>>;

#[cfg(target_os = "linux")]
#[derive(Clone)]
pub(crate) struct EventQueueRef(std::sync::Arc<std::sync::Mutex<EventQueue>>);

#[cfg(target_os = "linux")]
impl EventQueueRef {
    pub(crate) fn borrow_mut(&self) -> std::sync::MutexGuard<'_, EventQueue> {
        // Native callbacks cannot safely continue after a panic while mutating
        // an input queue. Match the production library's panic=abort policy.
        self.0.lock().unwrap_or_else(|_| std::process::abort())
    }
}

pub(crate) fn new_event_queue() -> EventQueueRef {
    #[cfg(target_os = "linux")]
    {
        EventQueueRef(std::sync::Arc::new(std::sync::Mutex::new(
            EventQueue::default(),
        )))
    }
    #[cfg(not(target_os = "linux"))]
    {
        std::rc::Rc::new(std::cell::RefCell::new(EventQueue::default()))
    }
}

/// Ordered input ABI v1: twelve four-byte fields, with unused payload fields zero.
#[repr(C)]
#[derive(Clone, Copy, Default)]
pub struct WindowEvent {
    pub version: u32,
    pub category: u32,
    pub kind: u32,
    pub key: u32,
    pub scalar: u32,
    pub modifiers: u32,
    pub repeat: u32,
    pub x: f32,
    pub y: f32,
    pub button: u32,
    pub horizontal: i32,
    pub vertical: i32,
}

impl From<InputEvent> for WindowEvent {
    fn from(packet: InputEvent) -> Self {
        Self {
            version: 1,
            category: 1,
            kind: packet.kind,
            key: packet.key,
            scalar: packet.scalar,
            modifiers: packet.modifiers,
            repeat: packet.repeat,
            ..Self::default()
        }
    }
}

impl From<PointerEvent> for WindowEvent {
    fn from(packet: PointerEvent) -> Self {
        Self {
            version: 1,
            category: 2,
            kind: packet.kind as u32,
            x: packet.x,
            y: packet.y,
            button: packet.button,
            ..Self::default()
        }
    }
}

impl From<WheelEvent> for WindowEvent {
    fn from(packet: WheelEvent) -> Self {
        Self {
            version: 1,
            category: 3,
            x: packet.x,
            y: packet.y,
            horizontal: packet.horizontal,
            vertical: packet.vertical,
            modifiers: packet.modifiers,
            ..Self::default()
        }
    }
}

#[derive(Default)]
pub(crate) struct EventQueue {
    packets: VecDeque<WindowEvent>,
    overflow: bool,
}

impl EventQueue {
    pub(crate) fn push(&mut self, packet: WindowEvent) {
        if self.overflow {
            return;
        }
        if packet.category == 3
            && let Some(previous) = self.packets.back_mut()
            && previous.category == 3
            && previous.x == packet.x
            && previous.y == packet.y
            && previous.modifiers == packet.modifiers
        {
            previous.horizontal = previous.horizontal.saturating_add(packet.horizontal);
            previous.vertical = previous.vertical.saturating_add(packet.vertical);
            return;
        }
        if self.packets.len() == 4096 {
            self.invalidate();
            return;
        }
        self.packets.push_back(packet);
    }

    pub(crate) fn invalidate(&mut self) {
        self.packets.clear();
        self.overflow = true;
    }

    // Category zero consumes the head; legacy consumers remove one matching packet.
    pub(crate) fn next(&mut self, category: u32) -> Result<Option<WindowEvent>, i32> {
        if self.overflow {
            self.overflow = false;
            return Err(-3);
        }
        if category == 0 {
            return Ok(self.packets.pop_front());
        }
        Ok(self
            .packets
            .iter()
            .position(|packet| packet.category == category)
            .and_then(|index| self.packets.remove(index)))
    }
}
