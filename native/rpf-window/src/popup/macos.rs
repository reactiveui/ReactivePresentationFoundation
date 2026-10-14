//! Dedicated Cocoa popup surfaces, authored against the public AppKit APIs.
//! Coordinates use screen points with the primary screen's upper left as origin;
//! framebuffers and pointer packets use backing pixels, as the ordinary host does.
//! References: <https://developer.apple.com/documentation/appkit/nswindow>,
//! <https://developer.apple.com/documentation/appkit/nspanel>,
//! <https://developer.apple.com/documentation/appkit/nsscreen>,
//! <https://developer.apple.com/documentation/appkit/nstextinputclient>,
//! <https://developer.apple.com/documentation/appkit/nsevent> and
//! <https://developer.apple.com/documentation/quartzcore/calayer>.

use super::{
    PopupConfiguration, UNSUPPORTED, WINDOWS, WindowEvent, WindowGeometry, WindowState, validate,
};
use crate::{NEXT_HANDLE, events::EventQueue};
use raw_window_handle::{HasWindowHandle, RawWindowHandle};
use std::{
    cell::RefCell,
    collections::{HashMap, HashSet},
    ffi::{CStr, c_char, c_void},
    ptr,
    sync::{OnceLock, atomic::Ordering},
};

type Id = *mut c_void;
type Sel = *const c_void;
type Bool = i8;

#[repr(C)]
#[derive(Clone, Copy, Default)]
struct Point {
    x: f64,
    y: f64,
}
#[repr(C)]
#[derive(Clone, Copy, Default)]
struct Size {
    width: f64,
    height: f64,
}
#[repr(C)]
#[derive(Clone, Copy, Default)]
struct Rect {
    origin: Point,
    size: Size,
}
#[repr(C)]
#[derive(Clone, Copy)]
struct Range {
    location: usize,
    length: usize,
}
const NO_RANGE: Range = Range {
    location: usize::MAX,
    length: 0,
};

#[link(name = "objc")]
unsafe extern "C" {
    fn objc_getClass(name: *const c_char) -> Id;
    fn objc_allocateClassPair(base: Id, name: *const c_char, extra: usize) -> Id;
    fn objc_registerClassPair(class: Id);
    fn class_addIvar(
        class: Id,
        name: *const c_char,
        size: usize,
        alignment: u8,
        types: *const c_char,
    ) -> Bool;
    fn class_addMethod(
        class: Id,
        selector: Sel,
        implementation: *const c_void,
        types: *const c_char,
    ) -> Bool;
    fn class_addProtocol(class: Id, protocol: Id) -> Bool;
    fn objc_getProtocol(name: *const c_char) -> Id;
    fn object_setInstanceVariable(object: Id, name: *const c_char, value: Id) -> Id;
    fn object_getInstanceVariable(object: Id, name: *const c_char, value: *mut Id) -> Id;
    fn sel_registerName(name: *const c_char) -> Sel;
    fn objc_msgSend();
    #[cfg(target_arch = "x86_64")]
    fn objc_msgSend_stret();
}
#[link(name = "AppKit", kind = "framework")]
unsafe extern "C" {}
#[link(name = "QuartzCore", kind = "framework")]
unsafe extern "C" {}
#[link(name = "CoreGraphics", kind = "framework")]
unsafe extern "C" {
    fn CGColorSpaceCreateDeviceRGB() -> Id;
    fn CGColorSpaceRelease(space: Id);
    fn CGDataProviderCreateWithCFData(data: Id) -> Id;
    fn CGDataProviderRelease(provider: Id);
    fn CGImageCreate(
        width: usize,
        height: usize,
        bits: usize,
        pixel_bits: usize,
        stride: usize,
        space: Id,
        bitmap: u32,
        provider: Id,
        decode: *const f64,
        interpolate: Bool,
        intent: u32,
    ) -> Id;
    fn CGImageRelease(image: Id);
}
#[link(name = "CoreFoundation", kind = "framework")]
unsafe extern "C" {
    fn CFDataCreate(allocator: Id, bytes: *const u8, length: isize) -> Id;
    fn CFRelease(value: Id);
}

fn class(name: &CStr) -> Id {
    unsafe { objc_getClass(name.as_ptr()) }
}
fn selector(name: &CStr) -> Sel {
    unsafe { sel_registerName(name.as_ptr()) }
}

// Each invocation declares the exact Objective-C method signature. In particular,
// BOOL, NSUInteger, CGFloat and by-value aggregate arguments are not Rust bool/u32.
macro_rules! send {
    ($object:expr, $name:expr => $return:ty $(, $argument:expr => $type:ty)*) => {{
        let receiver = $object;
        let method = selector($name);
        let function = unsafe { std::mem::transmute::<unsafe extern "C" fn(),
            unsafe extern "C" fn(Id, Sel $(, $type)*) -> $return>(objc_msgSend) };
        unsafe { function(receiver, method $(, $argument)*) }
    }};
}
macro_rules! rect {
    ($object:expr, $name:expr $(, $argument:expr => $type:ty)*) => {{
        #[cfg(target_arch = "x86_64")]
        let result = {
            let receiver = $object;
            let method = selector($name);
            let mut result = Rect::default();
            let function = unsafe { std::mem::transmute::<unsafe extern "C" fn(),
                unsafe extern "C" fn(*mut Rect, Id, Sel $(, $type)*)>(objc_msgSend_stret) };
            unsafe { function(&mut result, receiver, method $(, $argument)*) };
            result
        };
        #[cfg(not(target_arch = "x86_64"))]
        let result = send!($object, $name => Rect $(, $argument => $type)*);
        result
    }};
}

thread_local! { static POPUPS: RefCell<HashMap<u64, Popup>> = RefCell::new(HashMap::new()); }

#[derive(Default)]
struct Input {
    queue: EventQueue,
    mouse: (f32, f32),
    left: bool,
    held: HashSet<u16>,
    modifiers: u32,
    activate: bool,
    scale: f64,
    marked: usize,
    wheel: (f64, f64),
}
struct Popup {
    window: Id,
    view: Id,
    owner: u64,
    input: Box<RefCell<Input>>,
    width: u32,
    height: u32,
    open: bool,
}

impl Drop for Popup {
    fn drop(&mut self) {
        // Clear callbacks before releasing Cocoa's owned content view and window.
        unsafe {
            object_setInstanceVariable(self.view, c"rpfInput".as_ptr(), ptr::null_mut());
            object_setInstanceVariable(self.window, c"rpfInput".as_ptr(), ptr::null_mut());
        }
        let parent = send!(self.window, c"parentWindow" => Id);
        if !parent.is_null() {
            send!(parent, c"removeChildWindow:" => (), self.window => Id);
        }
        send!(self.window, c"orderOut:" => (), ptr::null_mut() => Id);
        send!(self.window, c"close" => ());
        send!(self.window, c"release" => ());
    }
}

fn input(object: Id) -> Option<&'static RefCell<Input>> {
    let mut value = ptr::null_mut();
    unsafe {
        object_getInstanceVariable(object, c"rpfInput".as_ptr(), &mut value);
    }
    // The pointer is a stable Box, only used synchronously on the main thread;
    // Drop disconnects both Cocoa objects before destroying that Box.
    unsafe { value.cast::<RefCell<Input>>().as_ref() }
}

extern "C" fn yes(_object: Id, _selector: Sel) -> Bool {
    1
}
extern "C" fn first_mouse(_object: Id, _selector: Sel, _event: Id) -> Bool {
    1
}
extern "C" fn can_key(object: Id, _selector: Sel) -> Bool {
    input(object).is_some_and(|input| input.borrow().activate) as Bool
}
extern "C" fn never(_object: Id, _selector: Sel) -> Bool {
    0
}
extern "C" fn constrain(_object: Id, _selector: Sel, proposed: Rect, _screen: Id) -> Rect {
    // Popup placement allows negative coordinates and rectangles crossing screens.
    // AppKit's normal title-bar constraint must not move the requested rectangle.
    proposed
}
extern "C" fn resign(object: Id, _selector: Sel) -> Bool {
    if let Some(input) = input(object) {
        let mut state = input.borrow_mut();
        let held: Vec<_> = state.held.drain().collect();
        state.modifiers = 0;
        state.marked = 0;
        for key in held {
            let key = key_identity(key);
            if key != 0 {
                state.queue.push(
                    crate::InputEvent {
                        version: 1,
                        kind: 2,
                        key,
                        scalar: 0,
                        modifiers: 0,
                        repeat: 0,
                    }
                    .into(),
                );
            }
        }
    }
    1
}

fn modifiers(flags: usize) -> u32 {
    (if flags & (1 << 19) != 0 { 1 } else { 0 })
        | (if flags & (1 << 18) != 0 { 2 } else { 0 })
        | (if flags & (1 << 17) != 0 { 4 } else { 0 })
        | (if flags & (1 << 20) != 0 { 8 } else { 0 })
}

// Public Carbon virtual key identities (kVK_*), converted to the stable RPF ABI.
fn key_identity(key: u16) -> u32 {
    match key {
        51 => 1,
        48 => 2,
        36 | 76 => 3,
        53 => 4,
        49 => 5,
        117 => 6,
        123 => 7,
        124 => 8,
        126 => 9,
        125 => 10,
        115 => 11,
        119 => 12,
        0 => 13,
        11 => 14,
        8 => 15,
        2 => 16,
        14 => 17,
        3 => 18,
        5 => 19,
        4 => 20,
        34 => 21,
        38 => 22,
        40 => 23,
        37 => 24,
        46 => 25,
        45 => 26,
        31 => 27,
        35 => 28,
        12 => 29,
        15 => 30,
        1 => 31,
        17 => 32,
        32 => 33,
        9 => 34,
        13 => 35,
        7 => 36,
        16 => 37,
        6 => 38,
        29 => 39,
        18 => 40,
        19 => 41,
        20 => 42,
        21 => 43,
        23 => 44,
        22 => 45,
        26 => 46,
        28 => 47,
        25 => 48,
        56 => 49,
        60 => 50,
        59 => 51,
        62 => 52,
        58 => 53,
        61 => 54,
        55 => 55,
        54 => 56,
        _ => 0,
    }
}

extern "C" fn keyboard(object: Id, _selector: Sel, event: Id) {
    let Some(input) = input(object) else {
        return;
    };
    let kind = send!(event, c"type" => usize);
    let key = send!(event, c"keyCode" => u16);
    let flags = send!(event, c"modifierFlags" => usize);
    let modifier = modifiers(flags);
    let pressed = if kind == 12 {
        // Device-dependent left/right modifier bits distinguish releasing one
        // Shift while the other remains down (flagsChanged has no key-up bit).
        let mask = match key {
            56 => 0x2,
            60 => 0x4,
            59 => 0x1,
            62 => 0x2000,
            58 => 0x20,
            61 => 0x40,
            55 => 0x8,
            54 => 0x10,
            _ => 0,
        };
        flags & mask != 0
    } else {
        kind == 10
    };
    {
        let mut state = input.borrow_mut();
        state.modifiers = modifier;
        let repeat = if pressed {
            !state.held.insert(key)
        } else {
            state.held.remove(&key);
            false
        };
        let identity = key_identity(key);
        if identity != 0 {
            state.queue.push(
                crate::InputEvent {
                    version: 1,
                    kind: if pressed { 1 } else { 2 },
                    key: identity,
                    scalar: 0,
                    modifiers: modifier,
                    repeat: u32::from(repeat),
                }
                .into(),
            );
        }
    }
    if kind == 10 {
        // AppKit text interpretation commits UTF-8 through NSTextInputClient;
        // key characters alone would lose dead keys and input method composition.
        let events = send!(class(c"NSArray"), c"arrayWithObject:" => Id, event => Id);
        send!(object, c"interpretKeyEvents:" => (), events => Id);
    }
}

extern "C" fn pointer(object: Id, _selector: Sel, event: Id) {
    let Some(input) = input(object) else {
        return;
    };
    let point = send!(event, c"locationInWindow" => Point);
    let point =
        send!(object, c"convertPoint:fromView:" => Point, point => Point, ptr::null_mut() => Id);
    let kind = send!(event, c"type" => usize);
    let mut state = input.borrow_mut();
    let x = (point.x * state.scale) as f32;
    let y = (point.y * state.scale) as f32;
    state.mouse = (x, y);
    if kind == 22 {
        state.modifiers = modifiers(send!(event, c"modifierFlags" => usize));
        // Precise scrolling deltas are screen points; discrete deltas are lines.
        // Forty points are one conventional 120-unit wheel step. Keep fractions.
        let factor = if send!(event, c"hasPreciseScrollingDeltas" => Bool) != 0 {
            3.0
        } else {
            120.0
        };
        state.wheel.0 -= send!(event, c"scrollingDeltaX" => f64) * factor;
        state.wheel.1 += send!(event, c"scrollingDeltaY" => f64) * factor;
        let horizontal = state.wheel.0 as i32;
        let vertical = state.wheel.1 as i32;
        state.wheel.0 -= f64::from(horizontal);
        state.wheel.1 -= f64::from(vertical);
        let modifiers = state.modifiers;
        if horizontal != 0 || vertical != 0 {
            state.queue.push(
                crate::WheelEvent {
                    version: 1,
                    x,
                    y,
                    horizontal,
                    vertical,
                    modifiers,
                }
                .into(),
            );
        }
        return;
    }
    let (packet_kind, button) = match kind {
        1 => (4, 1),
        2 => (5, 1),
        3 => (4, 2),
        4 => (5, 2),
        25 | 26 => (
            if kind == 25 { 4 } else { 5 },
            if send!(event, c"buttonNumber" => usize) == 2 {
                3
            } else {
                0
            },
        ),
        9 => (6, 0),
        _ => (3, 0),
    };
    if button == 1 {
        state.left = packet_kind == 4;
    }
    if packet_kind == 6 {
        state.mouse = (-1.0, -1.0);
    }
    state.queue.push(
        crate::PointerEvent {
            kind: packet_kind,
            x,
            y,
            button,
        }
        .into(),
    );
}

fn string_value(value: Id) -> Id {
    if send!(value, c"isKindOfClass:" => Bool, class(c"NSAttributedString") => Id) != 0 {
        send!(value, c"string" => Id)
    } else {
        value
    }
}
extern "C" fn insert_text(object: Id, _selector: Sel, value: Id, _replacement: Range) {
    let Some(input) = input(object) else {
        return;
    };
    let value = string_value(value);
    let bytes = send!(value, c"UTF8String" => *const c_char);
    if bytes.is_null() {
        return;
    }
    let text = unsafe { CStr::from_ptr(bytes) }.to_string_lossy();
    let mut state = input.borrow_mut();
    state.marked = 0;
    let modifiers = state.modifiers;
    for scalar in text.chars().filter(|scalar| !scalar.is_control()) {
        state.queue.push(
            crate::InputEvent {
                version: 1,
                kind: 3,
                key: 0,
                scalar: scalar as u32,
                modifiers,
                repeat: 0,
            }
            .into(),
        );
    }
}
extern "C" fn mark_text(
    object: Id,
    _selector: Sel,
    value: Id,
    _selection: Range,
    _replacement: Range,
) {
    if let Some(input) = input(object) {
        input.borrow_mut().marked = send!(string_value(value), c"length" => usize);
    }
}
extern "C" fn unmark(object: Id, _selector: Sel) {
    if let Some(input) = input(object) {
        input.borrow_mut().marked = 0;
    }
}
extern "C" fn has_mark(object: Id, _selector: Sel) -> Bool {
    input(object).is_some_and(|state| state.borrow().marked != 0) as Bool
}
extern "C" fn mark_range(object: Id, _selector: Sel) -> Range {
    let length = input(object).map_or(0, |state| state.borrow().marked);
    if length == 0 {
        NO_RANGE
    } else {
        Range {
            location: 0,
            length,
        }
    }
}
extern "C" fn selected_range(_object: Id, _selector: Sel) -> Range {
    NO_RANGE
}
extern "C" fn attributes(_object: Id, _selector: Sel) -> Id {
    send!(class(c"NSArray"), c"array" => Id)
}
extern "C" fn substring(_object: Id, _selector: Sel, _range: Range, actual: *mut Range) -> Id {
    if !actual.is_null() {
        unsafe {
            actual.write(NO_RANGE);
        }
    }
    ptr::null_mut()
}
extern "C" fn character_index(_object: Id, _selector: Sel, _point: Point) -> usize {
    usize::MAX
}
extern "C" fn candidate_rect(object: Id, _selector: Sel, range: Range, actual: *mut Range) -> Rect {
    if !actual.is_null() {
        unsafe {
            actual.write(range);
        }
    }
    let window = send!(object, c"window" => Id);
    let bounds = rect!(object, c"bounds");
    let rect = rect!(object, c"convertRect:toView:", bounds => Rect, ptr::null_mut() => Id);
    rect!(window, c"convertRectToScreen:", rect => Rect)
}
extern "C" fn command(_object: Id, _selector: Sel, _command: Sel) {}

fn classes() -> Result<(Id, Id), i32> {
    // Runtime class registration happens on the main thread once per process.
    static CLASSES: OnceLock<Option<(usize, usize)>> = OnceLock::new();
    CLASSES
        .get_or_init(|| {
            let view = unsafe {
                objc_allocateClassPair(class(c"NSView"), c"RpfPopupContentV1".as_ptr(), 0)
            };
            let panel = unsafe {
                objc_allocateClassPair(class(c"NSPanel"), c"RpfPopupPanelV1".as_ptr(), 0)
            };
            if view.is_null() || panel.is_null() {
                return None;
            }
            for object in [view, panel] {
                if unsafe {
                    class_addIvar(
                        object,
                        c"rpfInput".as_ptr(),
                        std::mem::size_of::<Id>(),
                        std::mem::align_of::<Id>().trailing_zeros() as u8,
                        c"^v".as_ptr(),
                    )
                } == 0
                {
                    return None;
                }
            }
            let mut okay = true;
            let mut add = |object, name: &CStr, callback, encoding: &CStr| {
                okay &=
                    unsafe { class_addMethod(object, selector(name), callback, encoding.as_ptr()) }
                        != 0;
            };
            add(
                panel,
                c"canBecomeKeyWindow",
                can_key as *const c_void,
                c"c@:",
            );
            add(
                panel,
                c"canBecomeMainWindow",
                never as *const c_void,
                c"c@:",
            );
            add(
                panel,
                c"constrainFrameRect:toScreen:",
                constrain as *const c_void,
                c"{CGRect={CGPoint=dd}{CGSize=dd}}@:{CGRect={CGPoint=dd}{CGSize=dd}}@",
            );
            add(view, c"isFlipped", yes as *const c_void, c"c@:");
            add(view, c"acceptsFirstResponder", yes as *const c_void, c"c@:");
            add(
                view,
                c"acceptsFirstMouse:",
                first_mouse as *const c_void,
                c"c@:@",
            );
            add(
                view,
                c"resignFirstResponder",
                resign as *const c_void,
                c"c@:",
            );
            for name in [c"keyDown:", c"keyUp:", c"flagsChanged:"] {
                add(view, name, keyboard as *const c_void, c"v@:@");
            }
            for name in [
                c"mouseDown:",
                c"mouseUp:",
                c"rightMouseDown:",
                c"rightMouseUp:",
                c"otherMouseDown:",
                c"otherMouseUp:",
                c"mouseMoved:",
                c"mouseDragged:",
                c"rightMouseDragged:",
                c"otherMouseDragged:",
                c"mouseEntered:",
                c"mouseExited:",
                c"scrollWheel:",
            ] {
                add(view, name, pointer as *const c_void, c"v@:@");
            }
            add(
                view,
                c"insertText:replacementRange:",
                insert_text as *const c_void,
                c"v@:@{_NSRange=QQ}",
            );
            add(
                view,
                c"setMarkedText:selectedRange:replacementRange:",
                mark_text as *const c_void,
                c"v@:@{_NSRange=QQ}{_NSRange=QQ}",
            );
            add(view, c"unmarkText", unmark as *const c_void, c"v@:");
            add(view, c"hasMarkedText", has_mark as *const c_void, c"c@:");
            add(
                view,
                c"markedRange",
                mark_range as *const c_void,
                c"{_NSRange=QQ}@:",
            );
            add(
                view,
                c"selectedRange",
                selected_range as *const c_void,
                c"{_NSRange=QQ}@:",
            );
            add(
                view,
                c"validAttributesForMarkedText",
                attributes as *const c_void,
                c"@@:",
            );
            add(
                view,
                c"attributedSubstringForProposedRange:actualRange:",
                substring as *const c_void,
                c"@@:{_NSRange=QQ}^{_NSRange=QQ}",
            );
            add(
                view,
                c"characterIndexForPoint:",
                character_index as *const c_void,
                c"Q@:{CGPoint=dd}",
            );
            add(
                view,
                c"firstRectForCharacterRange:actualRange:",
                candidate_rect as *const c_void,
                c"{CGRect={CGPoint=dd}{CGSize=dd}}@:{_NSRange=QQ}^{_NSRange=QQ}",
            );
            add(
                view,
                c"doCommandBySelector:",
                command as *const c_void,
                c"v@::",
            );
            let protocol = unsafe { objc_getProtocol(c"NSTextInputClient".as_ptr()) };
            if protocol.is_null() || unsafe { class_addProtocol(view, protocol) } == 0 || !okay {
                return None;
            }
            unsafe {
                objc_registerClassPair(view);
                objc_registerClassPair(panel);
            }
            Some((view as usize, panel as usize))
        })
        .map(|(view, panel)| (view as Id, panel as Id))
        .ok_or(UNSUPPORTED)
}

struct Pool(Id);
impl Pool {
    fn new() -> Self {
        Self(send!(send!(class(c"NSAutoreleasePool"), c"alloc" => Id), c"init" => Id))
    }
}
impl Drop for Pool {
    fn drop(&mut self) {
        send!(self.0, c"drain" => ());
    }
}

fn pump() {
    if crate::rpf_window_is_main_thread() == 0 {
        return;
    }
    let _pool = Pool::new();
    let app = send!(class(c"NSApplication"), c"sharedApplication" => Id);
    let date = send!(class(c"NSDate"), c"distantPast" => Id);
    let mode = send!(class(c"NSString"), c"stringWithUTF8String:" => Id, c"kCFRunLoopDefaultMode".as_ptr() => *const c_char);
    // Dispatch globally, outside any registry borrow. Ordinary minifb windows
    // retain their delegates and receive their events through NSApplication.
    for _ in 0..4096 {
        let event = send!(app, c"nextEventMatchingMask:untilDate:inMode:dequeue:" => Id,
            usize::MAX => usize, date => Id, mode => Id, 1 => Bool);
        if event.is_null() {
            break;
        }
        send!(app, c"sendEvent:" => (), event => Id);
    }
    send!(app, c"updateWindows" => ());
}

fn regular_view(window: &minifb::Window) -> Option<Id> {
    match window.window_handle().ok()?.as_raw() {
        RawWindowHandle::AppKit(handle) => Some(handle.ns_view.as_ptr()),
        _ => None,
    }
}
fn handles(id: u64) -> Result<Id, i32> {
    if let Some((open, window, owner)) = POPUPS.with(|popups| {
        popups
            .borrow()
            .get(&id)
            .map(|popup| (popup.open, popup.window, popup.owner))
    }) {
        if !open {
            return Err(-1);
        }
        // Owners form a creation-time tree. Validate the whole chain so nested
        // popups cannot outlive an ordinary ancestor that closed before a poll.
        handles(owner)?;
        return Ok(window);
    }
    WINDOWS.with(|windows| {
        let windows = windows.borrow();
        let host = windows.get(&id).ok_or(-1)?;
        if !host.window.is_open() {
            return Err(-1);
        }
        let view = regular_view(&host.window).ok_or(UNSUPPORTED)?;
        let window = send!(view, c"window" => Id);
        if window.is_null() {
            Err(-1)
        } else {
            Ok(window)
        }
    })
}
fn desktop_top() -> Result<f64, i32> {
    let screens = send!(class(c"NSScreen"), c"screens" => Id);
    if screens.is_null() || send!(screens, c"count" => usize) == 0 {
        return Err(UNSUPPORTED);
    }
    let first = send!(screens, c"objectAtIndex:" => Id, 0 => usize);
    let frame = rect!(first, c"frame");
    Ok(frame.origin.y + frame.size.height)
}
fn target_screen(configuration: PopupConfiguration, owner: Id) -> Result<Id, i32> {
    let top = desktop_top()?;
    let point = Point {
        x: configuration.x + configuration.width / 2.0,
        y: top - configuration.y - configuration.height / 2.0,
    };
    let screens = send!(class(c"NSScreen"), c"screens" => Id);
    for index in 0..send!(screens, c"count" => usize) {
        let screen = send!(screens, c"objectAtIndex:" => Id, index => usize);
        let frame = rect!(screen, c"frame");
        if point.x >= frame.origin.x
            && point.y >= frame.origin.y
            && point.x < frame.origin.x + frame.size.width
            && point.y < frame.origin.y + frame.size.height
        {
            return Ok(screen);
        }
    }
    let screen = send!(owner, c"screen" => Id);
    if screen.is_null() {
        Err(UNSUPPORTED)
    } else {
        Ok(screen)
    }
}
fn frame(configuration: PopupConfiguration, scale: f64) -> Result<(Rect, u32, u32), i32> {
    let (x, y, width, height) = validate(configuration, scale)?;
    let top = desktop_top()?;
    Ok((
        Rect {
            origin: Point {
                x: f64::from(x) / scale,
                y: top - (f64::from(y) + f64::from(height)) / scale,
            },
            size: Size {
                width: f64::from(width) / scale,
                height: f64::from(height) / scale,
            },
        },
        width,
        height,
    ))
}

pub fn geometry(id: u64) -> Result<WindowGeometry, i32> {
    if crate::rpf_window_is_main_thread() == 0 {
        return Err(-1);
    }
    let _pool = Pool::new();
    let window = handles(id)?;
    let screen = send!(window, c"screen" => Id);
    if screen.is_null() {
        return Err(UNSUPPORTED);
    }
    let view = send!(window, c"contentView" => Id);
    let bounds = rect!(view, c"bounds");
    let local = rect!(view, c"convertRect:toView:", bounds => Rect, ptr::null_mut() => Id);
    let client = rect!(window, c"convertRectToScreen:", local => Rect);
    let work = rect!(screen, c"visibleFrame");
    let top = desktop_top()?;
    let scale = send!(window, c"backingScaleFactor" => f64);
    if !scale.is_finite() || scale <= 0.0 {
        return Err(UNSUPPORTED);
    }
    Ok(WindowGeometry {
        version: 1,
        reserved: 0,
        client_x: client.origin.x,
        client_y: top - client.origin.y - client.size.height,
        client_width: client.size.width,
        client_height: client.size.height,
        work_x: work.origin.x,
        work_y: top - work.origin.y - work.size.height,
        work_width: work.size.width,
        work_height: work.size.height,
        scale,
    })
}

pub fn create(owner: u64, title: &str, configuration: PopupConfiguration) -> Result<u64, i32> {
    if crate::rpf_window_is_main_thread() == 0 {
        return Err(-1);
    }
    let _pool = Pool::new();
    let parent = handles(owner)?;
    let (view_class, panel_class) = classes()?;
    let screen = target_screen(configuration, parent)?;
    let scale = send!(screen, c"backingScaleFactor" => f64);
    let (frame, width, height) = frame(configuration, scale)?;
    let style = if configuration.activate == 0 {
        1 << 7
    } else {
        0
    };
    let window = send!(send!(panel_class, c"alloc" => Id),
        c"initWithContentRect:styleMask:backing:defer:" => Id, frame => Rect,
        style => usize, 2 => usize, 0 => Bool);
    if window.is_null() {
        return Err(-1);
    }
    send!(window, c"setReleasedWhenClosed:" => (), 0 => Bool);
    let view = send!(send!(view_class, c"alloc" => Id), c"initWithFrame:" => Id,
        Rect { origin: Point::default(), size: frame.size } => Rect);
    if view.is_null() {
        send!(window, c"release" => ());
        return Err(-1);
    }
    let mut input = Box::new(RefCell::new(Input {
        activate: configuration.activate == 1,
        scale,
        mouse: (-1.0, -1.0),
        ..Input::default()
    }));
    let input_pointer = ptr::from_mut(input.as_mut()).cast();
    unsafe {
        object_setInstanceVariable(window, c"rpfInput".as_ptr(), input_pointer);
        object_setInstanceVariable(view, c"rpfInput".as_ptr(), input_pointer);
    }
    let popup = Popup {
        window,
        view,
        owner,
        input,
        width,
        height,
        open: true,
    };
    send!(window, c"setContentView:" => (), view => Id);
    send!(view, c"release" => ()); // NSWindow now owns the content view.
    send!(view, c"setWantsLayer:" => (), 1 => Bool);
    let layer = send!(view, c"layer" => Id);
    if layer.is_null() {
        return Err(UNSUPPORTED);
    }
    send!(layer, c"setContentsScale:" => (), scale => f64);
    let title = send!(send!(class(c"NSString"), c"alloc" => Id), c"initWithBytes:length:encoding:" => Id,
        title.as_ptr().cast::<c_void>() => *const c_void, title.len() => usize, 4 => usize);
    if title.is_null() {
        return Err(-1);
    }
    send!(window, c"setTitle:" => (), title => Id);
    send!(title, c"release" => ());
    send!(window, c"setOpaque:" => (), 1 => Bool);
    send!(window, c"setHasShadow:" => (), 0 => Bool);
    send!(window, c"setHidesOnDeactivate:" => (), 0 => Bool);
    send!(window, c"setAcceptsMouseMovedEvents:" => (), 1 => Bool);
    send!(window, c"setBecomesKeyOnlyIfNeeded:" => (), 1 => Bool);
    let tracking = send!(send!(class(c"NSTrackingArea"), c"alloc" => Id),
        c"initWithRect:options:owner:userInfo:" => Id, Rect::default() => Rect,
        1 | 2 | 128 | 512 | 1024 => usize, view => Id, ptr::null_mut() => Id);
    if tracking.is_null() {
        return Err(-1);
    }
    send!(view, c"addTrackingArea:" => (), tracking => Id);
    send!(tracking, c"release" => ());
    send!(window, c"setFrame:display:" => (), frame => Rect, 0 => Bool);
    send!(parent, c"addChildWindow:ordered:" => (), window => Id, 1 => isize);
    send!(window, c"orderFront:" => (), ptr::null_mut() => Id);
    if configuration.activate == 1 {
        let app = send!(class(c"NSApplication"), c"sharedApplication" => Id);
        send!(app, c"activateIgnoringOtherApps:" => (), 1 => Bool);
        send!(window, c"makeKeyWindow" => ());
        send!(window, c"makeFirstResponder:" => Bool, view => Id);
    }
    let id = NEXT_HANDLE.fetch_add(1, Ordering::Relaxed);
    POPUPS.with(|popups| popups.borrow_mut().insert(id, popup));
    Ok(id)
}

pub fn configure(id: u64, configuration: PopupConfiguration) -> i32 {
    if crate::rpf_window_is_main_thread() == 0 {
        return -1;
    }
    let _pool = Pool::new();
    let Some((window, previous_activate)) = POPUPS.with(|popups| {
        popups
            .borrow()
            .get(&id)
            .filter(|popup| popup.open)
            .map(|popup| (popup.window, popup.input.borrow().activate))
    }) else {
        return -1;
    };
    // AppKit's nonactivating panel behavior is fixed at initialization. Rebuild
    // the panel rather than mutating a style bit whose WindowServer activation
    // tags may remain stale. The exported handle and pending packets stay valid.
    if previous_activate != (configuration.activate == 1) {
        return recreate(id, configuration);
    }
    let screen = match target_screen(configuration, window) {
        Ok(screen) => screen,
        Err(status) => return status,
    };
    let scale = send!(screen, c"backingScaleFactor" => f64);
    let (frame, width, height) = match frame(configuration, scale) {
        Ok(frame) => frame,
        Err(status) => return status,
    };
    send!(window, c"setFrame:display:" => (), frame => Rect, 1 => Bool);
    let view = send!(window, c"contentView" => Id);
    send!(send!(view, c"layer" => Id), c"setContentsScale:" => (), scale => f64);
    POPUPS.with(|popups| {
        let mut popups = popups.borrow_mut();
        if let Some(popup) = popups.get_mut(&id) {
            popup.width = width;
            popup.height = height;
            popup.input.borrow_mut().scale = scale;
        }
    });
    if configuration.activate == 1 {
        send!(window, c"makeKeyWindow" => ());
    }
    0
}

fn recreate(id: u64, configuration: PopupConfiguration) -> i32 {
    let Some((owner, title, level, image)) = POPUPS.with(|popups| {
        let popups = popups.borrow();
        let popup = popups.get(&id)?;
        let title = send!(send!(popup.window, c"title" => Id), c"UTF8String" => *const c_char);
        if title.is_null() {
            return None;
        }
        let title = unsafe { CStr::from_ptr(title) }
            .to_string_lossy()
            .into_owned();
        Some((
            popup.owner,
            title,
            send!(popup.window, c"level" => isize),
            send!(send!(popup.view, c"layer" => Id), c"contents" => Id),
        ))
    }) else {
        return -1;
    };
    let replacement_id = match create(owner, &title, configuration) {
        Ok(handle) => handle,
        Err(status) => return status,
    };
    // Both panels are still alive while their layer contents and child windows
    // are transferred. Objective-C setters retain the image before old Drop.
    let old = POPUPS.with(|popups| {
        let mut popups = popups.borrow_mut();
        let replacement = popups.remove(&replacement_id)?;
        let previous = popups.get(&id)?;
        send!(replacement.window, c"setLevel:" => (), level => isize);
        send!(send!(replacement.view, c"layer" => Id), c"setContents:" => (), image => Id);
        let children = send!(send!(previous.window, c"childWindows" => Id), c"copy" => Id);
        // Keep an immutable snapshot while parent relationships are changed.
        for index in 0..send!(children, c"count" => usize) {
            let child = send!(children, c"objectAtIndex:" => Id, index => usize);
            send!(previous.window, c"removeChildWindow:" => (), child => Id);
            send!(replacement.window, c"addChildWindow:ordered:" => (), child => Id, 1 => isize);
        }
        send!(children, c"release" => ());
        {
            let mut previous_input = previous.input.borrow_mut();
            let mut replacement_input = replacement.input.borrow_mut();
            replacement_input.queue = std::mem::take(&mut previous_input.queue);
            // Native capture/focus do not cross a reconstructed panel. Release
            // held keys/buttons in the queue so managed input cannot get stuck.
            for key in previous_input.held.drain() {
                let key = key_identity(key);
                if key != 0 {
                    replacement_input.queue.push(
                        crate::InputEvent {
                            version: 1,
                            kind: 2,
                            key,
                            scalar: 0,
                            modifiers: 0,
                            repeat: 0,
                        }
                        .into(),
                    );
                }
            }
            if previous_input.left {
                replacement_input.queue.push(
                    crate::PointerEvent {
                        kind: 7,
                        x: previous_input.mouse.0,
                        y: previous_input.mouse.1,
                        button: 0,
                    }
                    .into(),
                );
            }
        }
        popups.insert(id, replacement)
    });
    if old.is_none() {
        return -1;
    }
    drop(old);
    0
}

pub fn active(id: u64) -> Option<bool> {
    POPUPS.with(|popups| {
        popups
            .borrow()
            .get(&id)
            .map(|popup| popup.open && send!(popup.window, c"isKeyWindow" => Bool) != 0)
    })
}
pub fn close(id: u64) -> bool {
    // Dropping outside the registry borrow lets Cocoa deliver synchronous callbacks.
    let removed = POPUPS.with(|popups| popups.borrow_mut().remove(&id));
    removed.is_some()
}
pub fn topmost(id: u64, topmost: bool) -> Option<i32> {
    let window = POPUPS.with(|popups| {
        popups
            .borrow()
            .get(&id)
            .map(|popup| if popup.open { Some(popup.window) } else { None })
    })?;
    let Some(window) = window else {
        return Some(-1);
    };
    send!(window, c"setLevel:" => (), if topmost { 3 } else { 0 } => isize);
    send!(window, c"orderFront:" => (), ptr::null_mut() => Id);
    Some(0)
}

pub fn poll(id: u64) -> Option<WindowState> {
    if !POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
        return None;
    }
    pump();
    let owner = POPUPS.with(|popups| popups.borrow().get(&id).map(|popup| popup.owner))?;
    let owner_open = handles(owner).is_ok();
    POPUPS.with(|popups| {
        let mut popups = popups.borrow_mut();
        let popup = popups.get_mut(&id)?;
        if !owner_open {
            popup.open = false;
            send!(popup.window, c"orderOut:" => (), ptr::null_mut() => Id);
        }
        let scale = send!(popup.window, c"backingScaleFactor" => f64);
        let bounds = rect!(popup.view, c"bounds");
        if scale.is_finite() && scale > 0.0 {
            popup.width = (bounds.size.width * scale).round().max(1.0) as u32;
            popup.height = (bounds.size.height * scale).round().max(1.0) as u32;
            popup.input.borrow_mut().scale = scale;
        }
        let input = popup.input.borrow();
        Some(WindowState {
            width: popup.width,
            height: popup.height,
            mouse_x: input.mouse.0,
            mouse_y: input.mouse.1,
            left_button: u32::from(input.left),
            open: u32::from(popup.open),
        })
    })
}
pub fn next_event(id: u64, category: u32) -> Option<Result<Option<WindowEvent>, i32>> {
    POPUPS.with(|popups| {
        popups
            .borrow()
            .get(&id)
            .map(|popup| popup.input.borrow_mut().queue.next(category))
    })
}
pub fn present(id: u64, pixels: &[u32], width: u32, height: u32) -> Option<i32> {
    let view = POPUPS.with(|popups| {
        popups.borrow().get(&id).map(|popup| {
            if popup.open
                && popup.width == width
                && popup.height == height
                && pixels.len() == width as usize * height as usize
            {
                Some(popup.view)
            } else {
                None
            }
        })
    })?;
    let Some(view) = view else {
        return Some(-1);
    };
    let _pool = Pool::new();
    let data = unsafe {
        CFDataCreate(
            ptr::null_mut(),
            pixels.as_ptr().cast(),
            std::mem::size_of_val(pixels) as isize,
        )
    };
    if data.is_null() {
        return Some(-1);
    }
    let provider = unsafe { CGDataProviderCreateWithCFData(data) };
    unsafe {
        CFRelease(data);
    }
    if provider.is_null() {
        return Some(-1);
    }
    let space = unsafe { CGColorSpaceCreateDeviceRGB() };
    if space.is_null() {
        unsafe {
            CGDataProviderRelease(provider);
        }
        return Some(-1);
    }
    let image = unsafe {
        CGImageCreate(
            width as usize,
            height as usize,
            8,
            32,
            width as usize * 4,
            space,
            0x2002,
            provider,
            ptr::null(),
            0,
            0,
        )
    };
    unsafe {
        CGColorSpaceRelease(space);
        CGDataProviderRelease(provider);
    }
    if image.is_null() {
        return Some(UNSUPPORTED);
    }
    let transaction = class(c"CATransaction");
    send!(transaction, c"begin" => ());
    send!(transaction, c"setDisableActions:" => (), 1 => Bool);
    let layer = send!(view, c"layer" => Id);
    let window = send!(view, c"window" => Id);
    let scale = send!(window, c"backingScaleFactor" => f64);
    send!(layer, c"setContentsScale:" => (), scale => f64);
    send!(layer, c"setContents:" => (), image => Id);
    send!(transaction, c"commit" => ());
    unsafe {
        CGImageRelease(image);
    }
    Some(0)
}

pub fn pointer_position(window: &minifb::Window) -> Option<(f32, f32)> {
    let view = regular_view(window)?;
    let native = send!(view, c"window" => Id);
    if native.is_null() {
        return None;
    }
    let point = send!(native, c"mouseLocationOutsideOfEventStream" => Point);
    let point =
        send!(view, c"convertPoint:fromView:" => Point, point => Point, ptr::null_mut() => Id);
    let bounds = rect!(view, c"bounds");
    let flipped = send!(view, c"isFlipped" => Bool) != 0;
    // minifb's public framebuffer size is authoritative, including its Scale option.
    let (width, height) = window.get_size();
    if bounds.size.width <= 0.0 || bounds.size.height <= 0.0 {
        return None;
    }
    let x = (point.x - bounds.origin.x) * width as f64 / bounds.size.width;
    let y = if flipped {
        point.y - bounds.origin.y
    } else {
        bounds.origin.y + bounds.size.height - point.y
    } * height as f64
        / bounds.size.height;
    Some((x as f32, y as f32))
}
pub fn pointer_inside(window: &minifb::Window) -> Option<bool> {
    let (x, y) = pointer_position(window)?;
    let (width, height) = window.get_size();
    Some(x >= 0.0 && y >= 0.0 && x < width as f32 && y < height as f32)
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn public_cocoa_aggregate_abis_and_key_packets() {
        assert_eq!(std::mem::size_of::<Rect>(), 32);
        assert_eq!(std::mem::size_of::<Point>(), 16);
        assert_eq!(std::mem::size_of::<Range>(), 16);
        assert_eq!(key_identity(0), 13);
        assert_eq!(key_identity(117), 6);
        assert_eq!(key_identity(60), 50);
        assert_eq!(modifiers((1 << 17) | (1 << 20)), 12);
    }
}
