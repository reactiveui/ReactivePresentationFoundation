//! Deterministic callback contract checks using live compositor-created objects.
//! Run this test alone in a fresh process: winit permits one event loop per process.
//! This exercises production callbacks, not physical pointer input delivery.
use super::*;
use smithay_client_toolkit::seat::pointer::AxisScroll;
use smithay_client_toolkit::shell::WaylandSurface;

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

fn scale(manager: &mut Manager, surface: &wl_surface::WlSurface, value: i32) {
    manager.state.scale_factor_changed(
        &manager.connection,
        &manager.queue.handle(),
        surface,
        value,
    );
}

fn pointer(manager: &mut Manager, surface: &wl_surface::WlSurface, kind: PointerEventKind) {
    let pointer = manager
        .state
        .pointer
        .clone()
        .expect("live callback fixture requires a compositor with pointer capability");
    manager.state.pointer_frame(
        &manager.connection,
        &manager.queue.handle(),
        &pointer,
        &[WaylandPointerEvent {
            surface: surface.clone(),
            position: (20.0, 7.5),
            kind,
        }],
    );
}

fn next(manager: &mut Manager, id: u64) -> WindowEvent {
    manager
        .next_event(id, 0)
        .unwrap()
        .unwrap()
        .expect("queued callback packet")
}

fn axis(horizontal: (f64, i32), vertical: (f64, i32)) -> PointerEventKind {
    PointerEventKind::Axis {
        time: 1,
        horizontal: AxisScroll {
            absolute: horizontal.0,
            discrete: horizontal.1,
            stop: false,
            ..AxisScroll::default()
        },
        vertical: AxisScroll {
            absolute: vertical.0,
            discrete: vertical.1,
            stop: false,
            ..AxisScroll::default()
        },
        source: None,
    }
}

#[test]
fn axis_fixture_initializes_the_sctk_021_high_resolution_fields() {
    let event = axis((1.5, 2), (-2.5, -3));
    assert_eq!(
        format!("{event:?}"),
        "Axis { time: 1, horizontal: AxisScroll { absolute: 1.5, discrete: 2, value120: 0, relative_direction: None, stop: false }, vertical: AxisScroll { absolute: -2.5, discrete: -3, value120: 0, relative_direction: None, stop: false }, source: None }"
    );
}

fn consecutive_framebuffers(manager: &mut Manager, id: u64) {
    // Map first and settle output-enter before choosing physical dimensions.
    let popup = &manager.state.popups[&id];
    let (width, height) = (popup.width, popup.height);
    manager
        .present_configured(
            id,
            &vec![0xff102030; width as usize * height as usize],
            width,
            height,
        )
        .unwrap();
    manager.queue.roundtrip(&mut manager.state).unwrap();
    let popup = &manager.state.popups[&id];
    let (width, height) = (popup.width, popup.height);
    let first = vec![0xff345678; width as usize * height as usize];
    let second = vec![0xffabcdef; first.len()];
    manager
        .present_configured(id, &first, width, height)
        .unwrap();
    let old_buffer = manager.state.popups[&id]
        .buffer
        .as_ref()
        .unwrap()
        .wl_buffer()
        .clone();
    {
        let popup = manager.state.popups.get_mut(&id).unwrap();
        assert!(popup.pool.canvas(popup.buffer.as_ref().unwrap()).is_none());
    }
    // No dispatch between submissions: the attached slot remains active, so
    // the second frame must allocate a writable replacement.
    manager
        .present_configured(id, &second, width, height)
        .unwrap();
    let replacement = manager.state.popups[&id]
        .buffer
        .as_ref()
        .unwrap()
        .wl_buffer()
        .clone();
    assert_ne!(replacement, old_buffer);
    assert_eq!(manager.state.popups[&id].pixels, second);
    {
        let popup = manager.state.popups.get_mut(&id).unwrap();
        let slot = popup.buffer.as_ref().unwrap().slot();
        // Inspect without modifying the active slot's bytes.
        assert!(
            popup
                .pool
                .raw_data_mut(&slot)
                .chunks_exact(4)
                .all(|bytes| bytes == 0xffabcdefu32.to_le_bytes())
        );
    }
    for (pixels, bad_width, bad_height) in [
        (second.as_slice(), width + 1, height),
        (second.as_slice(), width, height + 1),
        (&second[..second.len() - 1], width, height),
    ] {
        assert!(
            manager
                .present_configured(id, pixels, bad_width, bad_height)
                .is_err()
        );
        assert_eq!(manager.state.popups[&id].pixels, second);
        assert_eq!(
            manager.state.popups[&id]
                .buffer
                .as_ref()
                .unwrap()
                .wl_buffer(),
            &replacement
        );
    }
}

// Exercise the legacy-shell fallback with genuine compositor objects. Calling
// the fallback directly keeps this check usable on newer xdg-shell versions,
// where configure normally selects the reposition request instead.
fn recreate_live_subtree(manager: &mut Manager, owner: &LocalWindow) {
    assert!(manager.recreate_subtree(999, configuration()).is_err());
    manager
        .create_for_window(20, 10, owner, configuration())
        .unwrap();
    manager.create_for_popup(21, 20, configuration()).unwrap();
    manager
        .create_for_window(30, 11, owner, configuration())
        .unwrap();
    let root = manager.state.popups[&20].surface.clone();
    let child = manager.state.popups[&21].surface.clone();
    let unrelated = manager.state.popups[&30].surface.clone();

    // Retain an exported input epoch that differs from current buffer scale.
    // Rebuilding preserves that epoch and stored pixels, but the old surface's
    // queued input and pointer state are retired with that surface.
    scale(manager, root.wl_surface(), 2);
    manager.poll(20).unwrap();
    scale(manager, root.wl_surface(), 1);
    scale(manager, child.wl_surface(), 3);
    manager.poll(21).unwrap();
    scale(manager, child.wl_surface(), 1);
    scale(manager, unrelated.wl_surface(), 2);
    manager.poll(30).unwrap();
    scale(manager, unrelated.wl_surface(), 1);
    let initial_pixels = vec![0xff345678; 100 * 40];
    manager.present(20, &initial_pixels, 100, 40).unwrap();
    // Mapping can deliver output-enter and change the buffer scale. Drain it
    // before testing preservation, then submit pixels at the actual size.
    manager.queue.roundtrip(&mut manager.state).unwrap();
    let (width, height) = (
        manager.state.popups[&20].width,
        manager.state.popups[&20].height,
    );
    let pixels = vec![0xff345678; width as usize * height as usize];
    manager.present(20, &pixels, width, height).unwrap();
    pointer(
        manager,
        root.wl_surface(),
        PointerEventKind::Motion { time: 10 },
    );
    pointer(
        manager,
        child.wl_surface(),
        PointerEventKind::Motion { time: 10 },
    );
    pointer(
        manager,
        unrelated.wl_surface(),
        PointerEventKind::Motion { time: 10 },
    );

    let mut moved = configuration();
    moved.x += 5.0;
    moved.y += 4.0;
    manager.recreate_subtree(20, moved).unwrap();
    assert_ne!(
        manager.state.popups[&20].surface.wl_surface(),
        root.wl_surface()
    );
    assert_ne!(
        manager.state.popups[&21].surface.wl_surface(),
        child.wl_surface()
    );
    assert_eq!(
        manager.state.popups[&30].surface.wl_surface(),
        unrelated.wl_surface()
    );
    assert_eq!(manager.state.popups[&20].configuration.x, moved.x);
    assert_eq!(manager.state.popups[&21].configuration.x, configuration().x);
    assert_eq!(manager.state.popups[&20].pixels, pixels);
    assert!(manager.state.popups[&21].pixels.is_empty());
    assert_eq!(manager.state.popups[&20].input.sampled_scale, 2);
    assert_eq!(manager.state.popups[&21].input.sampled_scale, 3);
    assert!(manager.next_event(20, 0).unwrap().unwrap().is_none());
    assert!(manager.next_event(21, 0).unwrap().unwrap().is_none());
    assert_eq!(manager.state.popups[&30].input.sampled_scale, 2);
    assert_eq!(next(manager, 30).x, 40.0);
    let new_root = manager.state.popups[&20].surface.clone();
    let new_child = manager.state.popups[&21].surface.clone();
    pointer(
        manager,
        new_root.wl_surface(),
        PointerEventKind::Motion { time: 11 },
    );
    pointer(
        manager,
        new_child.wl_surface(),
        PointerEventKind::Motion { time: 11 },
    );
    assert_eq!(next(manager, 20).x, 40.0);
    assert_eq!(next(manager, 21).x, 60.0);

    // Invalid caller geometry is rejected before a protocol request. The
    // fallback restores the old subtree, including the saved framebuffer.
    let mut invalid = moved;
    invalid.width = 0.0;
    assert_eq!(
        manager.recreate_subtree(20, invalid).unwrap_err(),
        logical_geometry(invalid).unwrap_err(),
        "invalid geometry must restore the subtree without a secondary restoration error"
    );
    assert_eq!(manager.state.popups[&20].configuration.x, moved.x);
    assert_eq!(manager.state.popups[&20].pixels, pixels);
    assert_eq!(manager.state.popups[&20].input.sampled_scale, 2);
    assert_eq!(manager.state.popups[&21].input.sampled_scale, 3);
    assert!(manager.active(20).unwrap());
    assert!(manager.active(21).unwrap());

    // A scale change invalidates both the attached buffer and its CPU copy.
    // Invalid recreation must restore the complete subtree without trying to
    // attach the discarded image using the new dimensions.
    let restored = manager.state.popups[&20].surface.clone();
    let changed_scale = if manager.state.popups[&20].scale == 2 {
        3
    } else {
        2
    };
    scale(manager, restored.wl_surface(), changed_scale);
    assert!(manager.state.popups[&20].buffer.is_none());
    assert!(manager.state.popups[&20].pixels.is_empty());
    assert_eq!(
        manager.recreate_subtree(20, invalid).unwrap_err(),
        logical_geometry(invalid).unwrap_err()
    );
    assert!(manager.state.popups[&20].pixels.is_empty());
    assert!(manager.active(20).unwrap());
    assert!(manager.active(21).unwrap());

    // A configure that retains dimensions must preserve the valid framebuffer;
    // a same-area shape change must discard it (length alone is insufficient).
    // Map the restored surface and drain output-enter before capturing the
    // framebuffer dimensions, since mapping can change its buffer scale.
    let (width, height) = (
        manager.state.popups[&20].width,
        manager.state.popups[&20].height,
    );
    manager
        .present(
            20,
            &vec![0xff123456; width as usize * height as usize],
            width,
            height,
        )
        .unwrap();
    manager.queue.roundtrip(&mut manager.state).unwrap();
    let (width, height) = (
        manager.state.popups[&20].width,
        manager.state.popups[&20].height,
    );
    let current_pixels = vec![0xff123456; width as usize * height as usize];
    manager.present(20, &current_pixels, width, height).unwrap();
    for (logical_width, logical_height, preserved) in [(100, 40, true), (80, 50, false)] {
        let mut requested = moved;
        requested.x += 1.0;
        requested.width = logical_width as f64;
        requested.height = logical_height as f64;
        manager.state.popups.get_mut(&20).unwrap().configured = false;
        manager.configure(20, requested, None).unwrap();
        manager.queue.roundtrip(&mut manager.state).unwrap();
        let popup = &manager.state.popups[&20];
        assert!(
            popup.configured,
            "compositor must deliver PopupHandler::configure"
        );
        assert_eq!(
            (popup.surface_width, popup.surface_height),
            (logical_width, logical_height)
        );
        if preserved {
            assert_eq!(manager.state.popups[&20].pixels, current_pixels);
            assert!(manager.state.popups[&20].buffer.is_some());
        } else {
            assert!(manager.state.popups[&20].pixels.is_empty());
            assert!(manager.state.popups[&20].buffer.is_none());
        }
    }
    assert_eq!(
        manager.recreate_subtree(20, invalid).unwrap_err(),
        logical_geometry(invalid).unwrap_err()
    );
    assert!(manager.state.popups[&20].pixels.is_empty());
    assert!(manager.active(21).unwrap());

    // Owner metric updates use the same invalidation rule, even if the caller's
    // following configuration request is rejected.
    let (width, height) = (
        manager.state.popups[&20].width,
        manager.state.popups[&20].height,
    );
    manager
        .present(
            20,
            &vec![0xffabcdef; width as usize * height as usize],
            width,
            height,
        )
        .unwrap();
    let mut activating = moved;
    activating.activate = 1;
    let owner_size = manager.state.popups[&20].owner_size;
    let changed_scale = if manager.state.popups[&20].scale == 2 {
        3
    } else {
        2
    };
    assert_eq!(
        manager
            .configure(20, activating, Some((owner_size, changed_scale)))
            .unwrap_err(),
        "Wayland popup activation is unavailable"
    );
    assert!(manager.state.popups[&20].pixels.is_empty());
    assert!(manager.state.popups[&20].buffer.is_none());

    // Valid old pixels also become inapplicable when recreation itself changes
    // geometry; discard them and still recreate every descendant successfully.
    manager.queue.roundtrip(&mut manager.state).unwrap();
    let (width, height) = (
        manager.state.popups[&20].width,
        manager.state.popups[&20].height,
    );
    manager
        .present(
            20,
            &vec![0xffabcdef; width as usize * height as usize],
            width,
            height,
        )
        .unwrap();
    let mut resized = moved;
    resized.width = 80.0;
    manager.recreate_subtree(20, resized).unwrap();
    assert_eq!(manager.state.popups[&20].configuration.width, 80.0);
    assert!(manager.state.popups[&20].pixels.is_empty());
    assert!(manager.active(20).unwrap());
    assert!(manager.active(21).unwrap());

    // Recreate a popup-owned root without replacing its window-owned parent.
    let restored_root = manager.state.popups[&20].surface.clone();
    manager.recreate_subtree(21, moved).unwrap();
    assert_eq!(
        manager.state.popups[&20].surface.wl_surface(),
        restored_root.wl_surface()
    );
    assert_eq!(manager.state.popups[&21].configuration.x, moved.x);
    assert_eq!(manager.state.popups[&21].input.sampled_scale, 3);
    assert_eq!(manager.close_owned_windows(10), vec![21, 20]);
    assert!(manager.active(30).unwrap());
    assert_eq!(manager.close_owned_windows(11), vec![30]);
}

#[test]
#[ignore = "requires explicit opt-in, live Wayland compositor with pointer seat, and isolated process"]
fn live_wayland_callbacks_preserve_poll_scale_epochs_and_manager_boundaries() {
    assert_eq!(
        std::env::var("RPF_NATIVE_WAYLAND_CALLBACK_INTEGRATION").as_deref(),
        Ok("1")
    );
    assert!(Manager::new(0).is_err());
    let mut owner =
        LocalWindow::new("callback owner", 320, 240, minifb::WindowOptions::default()).unwrap();
    owner
        .update_with_owned_buffer(vec![0xff223344; 320 * 240], 320, 240)
        .0
        .unwrap();
    let (display, toplevel, _, _) = owner
        .wayland_display_toplevel_and_metrics()
        .expect("Wayland owner");
    let mut manager = Manager::new(display).unwrap();
    assert!(manager.matches_display(display));
    assert!(!manager.matches_display(0));
    manager
        .create_for_window(1, 10, &owner, configuration())
        .unwrap();
    manager.create_for_popup(2, 1, configuration()).unwrap();
    consecutive_framebuffers(&mut manager, 1);
    let mut nested_configuration = configuration();
    nested_configuration.width = 70.0;
    nested_configuration.height = 25.0;
    manager.state.popups.get_mut(&2).unwrap().configured = false;
    manager.configure(2, nested_configuration, None).unwrap();
    manager.queue.roundtrip(&mut manager.state).unwrap();
    let nested = &manager.state.popups[&2];
    assert!(nested.configured);
    assert_eq!((nested.surface_width, nested.surface_height), (70, 25));
    // Read real protocol proxies from successfully constructed production objects.
    let popup = manager.state.popups[&1].surface.clone();
    let child = manager.state.popups[&2].surface.clone();
    let surface = popup.wl_surface();
    let object = unsafe {
        ObjectId::from_ptr(
            xdg_toplevel::XdgToplevel::interface(),
            (toplevel as *mut std::ffi::c_void).cast(),
        )
    }
    .unwrap();
    let toplevel = xdg_toplevel::XdgToplevel::from_id(&manager.connection, object).unwrap();
    let owner_surface = XdgWindow::from_xdg_toplevel(&toplevel)
        .unwrap()
        .wl_surface()
        .clone();
    assert_eq!(manager.window_owner(1), Some(10));
    assert_eq!(manager.window_owner(2), None);
    assert!(manager.create_for_popup(3, 999, configuration()).is_err());
    let mut invalid = configuration();
    invalid.activate = 1;
    assert!(manager.create_for_window(3, 10, &owner, invalid).is_err());
    invalid = configuration();
    invalid.width = 0.0;
    assert!(manager.create_for_window(3, 10, &owner, invalid).is_err());
    assert!(manager.poll(999).is_err());
    assert!(manager.next_event(999, 0).is_err());

    // The owner's surface must not alter popup metrics or input.
    let before = manager.poll(1).unwrap();
    scale(&mut manager, &owner_surface, 3);
    pointer(
        &mut manager,
        &owner_surface,
        PointerEventKind::Enter { serial: 1 },
    );
    let after = manager.poll(1).unwrap();
    assert_eq!((before.0.width, before.1), (after.0.width, after.1));
    assert!(manager.next_event(1, 0).unwrap().unwrap().is_none());
    assert_eq!((after.0.mouse_x, after.0.mouse_y), (-1.0, -1.0));

    for (initial, changed) in [(2, 3), (3, 2)] {
        scale(&mut manager, surface, initial);
        manager.poll(1).unwrap();
        pointer(&mut manager, surface, PointerEventKind::Enter { serial: 2 });
        scale(&mut manager, surface, changed);
        pointer(&mut manager, surface, PointerEventKind::Motion { time: 2 });
        // next_event dispatches callbacks but cannot advance the export epoch.
        let first = next(&mut manager, 1);
        assert_eq!(
            (first.kind, first.x, first.y),
            (3, 20.0 * initial as f32, 7.5 * initial as f32)
        );
        let (state, sampled) = manager.poll(1).unwrap();
        assert_eq!(sampled, changed);
        assert_eq!(
            (state.width, state.height),
            (100 * changed as u32, 40 * changed as u32)
        );
        assert_eq!(
            (state.mouse_x, state.mouse_y),
            (20.0 * changed as f32, 7.5 * changed as f32)
        );
        let second = next(&mut manager, 1);
        assert_eq!((second.x, second.y), (state.mouse_x, state.mouse_y));
        scale(&mut manager, surface, initial);
        pointer(&mut manager, surface, PointerEventKind::Motion { time: 3 });
        assert!(manager.active(1).unwrap());
        assert_eq!(next(&mut manager, 1).x, 20.0 * changed as f32);
        pointer(&mut manager, surface, PointerEventKind::Motion { time: 4 });
        manager.poll(1).unwrap();
        assert_eq!(next(&mut manager, 1).x, 20.0 * initial as f32);
    }

    scale(&mut manager, surface, 2);
    manager.poll(1).unwrap();
    for (button, identity) in [(BTN_LEFT, 1), (BTN_RIGHT, 2), (BTN_MIDDLE, 3)] {
        pointer(
            &mut manager,
            surface,
            PointerEventKind::Press {
                time: 5,
                button,
                serial: 3,
            },
        );
        let pressed = next(&mut manager, 1);
        assert_eq!(
            (pressed.kind, pressed.button, pressed.x),
            (4, identity, 40.0)
        );
        assert_eq!(
            manager.poll(1).unwrap().0.left_button,
            u32::from(button == BTN_LEFT)
        );
        pointer(
            &mut manager,
            surface,
            PointerEventKind::Release {
                time: 6,
                button,
                serial: 4,
            },
        );
        let released = next(&mut manager, 1);
        assert_eq!(
            (released.kind, released.button, released.y),
            (5, identity, 15.0)
        );
        assert_eq!(manager.poll(1).unwrap().0.left_button, 0);
    }
    pointer(
        &mut manager,
        surface,
        PointerEventKind::Press {
            time: 7,
            button: 0xffff,
            serial: 5,
        },
    );
    assert!(manager.next_event(1, 0).unwrap().unwrap().is_none());

    // Independent axes, line units, pixel remainders, and zero-motion frames.
    for (horizontal, vertical, expected) in [
        ((0.0, 1), (0.0, -2), (120, 240)),
        ((0.0, 0), (0.0, 1), (0, -120)),
        ((2.0, 0), (0.0, 0), (2, 0)),
        ((0.0, 0), (3.0, 0), (0, -3)),
    ] {
        pointer(&mut manager, surface, axis(horizontal, vertical));
        let wheel = manager.next_event(1, 3).unwrap().unwrap().unwrap();
        assert_eq!((wheel.category, wheel.x, wheel.y), (3, 40.0, 15.0));
        assert_eq!((wheel.horizontal, wheel.vertical), expected);
    }
    pointer(&mut manager, surface, axis((0.25, 0), (0.25, 0)));
    assert!(manager.next_event(1, 0).unwrap().unwrap().is_none());
    pointer(&mut manager, surface, axis((0.75, 0), (0.75, 0)));
    let wheel = next(&mut manager, 1);
    assert_eq!((wheel.horizontal, wheel.vertical), (1, -1));
    pointer(&mut manager, surface, PointerEventKind::Leave { serial: 6 });
    let leave = next(&mut manager, 1);
    assert_eq!((leave.kind, leave.x, leave.y), (6, -1.0, -1.0));
    let state = manager.poll(1).unwrap().0;
    assert_eq!((state.mouse_x, state.mouse_y), (-1.0, -1.0));

    // Queue overflow is observable at the manager boundary and recovery uses
    // the subsequently sampled epoch, rather than the callback's old epoch.
    for _ in 0..4097 {
        pointer(&mut manager, surface, PointerEventKind::Motion { time: 8 });
    }
    scale(&mut manager, surface, 3);
    manager.poll(1).unwrap();
    assert!(matches!(manager.next_event(1, 0).unwrap(), Err(-3)));
    assert!(manager.next_event(1, 0).unwrap().unwrap().is_none());
    pointer(&mut manager, surface, PointerEventKind::Motion { time: 9 });
    assert_eq!(next(&mut manager, 1).x, 60.0);

    // A second live popup is routed independently despite map iteration order.
    pointer(
        &mut manager,
        child.wl_surface(),
        PointerEventKind::Enter { serial: 7 },
    );
    assert!(manager.next_event(1, 0).unwrap().unwrap().is_none());
    assert_eq!(next(&mut manager, 2).kind, 3);
    pointer(
        &mut manager,
        surface,
        PointerEventKind::Press {
            time: 8,
            button: BTN_LEFT,
            serial: 8,
        },
    );
    assert_eq!(next(&mut manager, 1).kind, 4);
    manager
        .state
        .done(&manager.connection, &manager.queue.handle(), &popup);
    let closed = &manager.state.popups[&1];
    let (width, height) = (closed.width, closed.height);
    let saved_pixels = closed.pixels.clone();
    let saved_buffer = closed
        .buffer
        .as_ref()
        .map(|buffer| buffer.wl_buffer().clone());
    assert!(
        manager
            .present_configured(
                1,
                &vec![0xff765432; width as usize * height as usize],
                width,
                height
            )
            .is_err()
    );
    assert_eq!(manager.state.popups[&1].pixels, saved_pixels);
    assert_eq!(
        manager.state.popups[&1]
            .buffer
            .as_ref()
            .map(|buffer| buffer.wl_buffer().clone()),
        saved_buffer
    );
    assert!(!manager.active(1).unwrap());
    assert_eq!(manager.poll(1).unwrap().0.left_button, 0);
    assert_eq!(next(&mut manager, 1).kind, 7);
    assert!(manager.active(2).unwrap());
    assert_eq!(manager.close(1), vec![2, 1]);
    // Late callbacks on retired but still valid proxies must be ignored.
    manager
        .state
        .done(&manager.connection, &manager.queue.handle(), &popup);
    scale(&mut manager, surface, 2);
    pointer(&mut manager, surface, PointerEventKind::Motion { time: 9 });
    assert!(manager.poll(1).is_err());
    assert!(manager.next_event(2, 0).is_err());
    assert!(manager.create_for_popup(3, 1, configuration()).is_err());
    assert!(manager.close_owned_windows(10).is_empty());
    recreate_live_subtree(&mut manager, &owner);
    drop(child);
    drop(popup);
    drop(manager);
    drop(owner);
}
