//! Production Manager integration against the Rust controlled wire peer.
//! The owner is a real mapped xdg_toplevel, not a winit LocalWindow; this fixture
//! makes no claim about physical input, desktop placement, or compositor policy.
use super::*;

struct RootEvents {
    configured: bool,
}
impl Dispatch<xdg_surface::XdgSurface, ()> for RootEvents {
    fn event(
        state: &mut Self,
        surface: &xdg_surface::XdgSurface,
        event: xdg_surface::Event,
        _: &(),
        _: &Connection,
        _: &QueueHandle<Self>,
    ) {
        if let xdg_surface::Event::Configure { serial } = event {
            surface.ack_configure(serial);
            state.configured = true;
        }
    }
}
impl Dispatch<xdg_toplevel::XdgToplevel, ()> for RootEvents {
    fn event(
        _: &mut Self,
        _: &xdg_toplevel::XdgToplevel,
        _: xdg_toplevel::Event,
        _: &(),
        _: &Connection,
        _: &QueueHandle<Self>,
    ) {
    }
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

fn exercise_buffer_destruction(manager: &mut Manager, surface: &wl_surface::WlSurface) {
    let mut pool = SlotPool::new(320 * 240 * 4 * 2, &manager.state.shm).unwrap();
    let (doomed, _) = pool
        .create_buffer(320, 240, 320 * 4, wl_shm::Format::Xrgb8888)
        .unwrap();
    // Bypass SlotPool's active-buffer retention: dropping an inactive buffer
    // sends wl_buffer.destroy immediately. These requests go over the socket
    // in order: attach -> buffer.destroy -> surface.commit -> display.sync.
    surface.attach(Some(doomed.wl_buffer()), 0, 0);
    drop(doomed);
    surface.commit();
    manager
        .queue
        .roundtrip(&mut manager.state)
        .expect("server survives destroyed pending buffer");

    let (valid, canvas) = pool
        .create_buffer(320, 240, 320 * 4, wl_shm::Format::Xrgb8888)
        .unwrap();
    canvas.fill(0);
    valid.attach_to(surface).unwrap();
    assert!(
        valid.canvas(&mut pool).is_none(),
        "attached slot awaits release"
    );
    surface.commit();
    manager.queue.roundtrip(&mut manager.state).unwrap();
    assert!(
        valid.canvas(&mut pool).is_some(),
        "subsequent live buffer received wl_buffer.release"
    );

    // A replacement/null attachment must remove the old listener before its
    // storage is freed; destroying that old buffer must still be harmless.
    let (replaced, _) = pool
        .create_buffer(320, 240, 320 * 4, wl_shm::Format::Xrgb8888)
        .unwrap();
    surface.attach(Some(replaced.wl_buffer()), 0, 0);
    surface.attach(Some(valid.wl_buffer()), 0, 0);
    surface.attach(None, 0, 0);
    drop(replaced);
    manager.queue.roundtrip(&mut manager.state).unwrap();

    let temporary = manager
        .state
        .compositor
        .create_surface(&manager.queue.handle());
    temporary.attach(Some(valid.wl_buffer()), 0, 0);
    temporary.destroy();
    drop(valid);
    manager
        .queue
        .roundtrip(&mut manager.state)
        .expect("surface destruction unlinks pending listener");
    eprintln!(
        "CONTROLLED destroyed pending buffer survived; subsequent live buffer released; replacement and surface teardown survived"
    );
}

#[test]
#[ignore = "requires isolated WaylandControlledCompositorV1519 socket and RPF_CONTROLLED_WAYLAND_SCENARIO"]
fn controlled_wire_popup_scenario() {
    let scenario = std::env::var("RPF_CONTROLLED_WAYLAND_SCENARIO")
        .expect("explicit controlled compositor scenario required");
    assert!(matches!(
        scenario.as_str(),
        "shell-v2"
            | "done-before-sync"
            | "delay-configure"
            | "zero-width"
            | "zero-height"
            | "negative-width"
            | "negative-height"
            | "rollback-disconnect"
            | "attach-destroy-before-commit"
    ));
    // Keep this owning connection alive until after Manager's foreign backend.
    // All proxies below are created by the real connection, never fabricated.
    let connection = Connection::connect_to_env().expect("controlled socket connection");
    let mut manager = Manager::new(connection.backend().display_ptr() as usize).unwrap();
    assert_eq!(manager.state.shell.xdg_wm_base().version(), 2);
    let mut root_queue = manager.connection.new_event_queue::<RootEvents>();
    let root_qh = root_queue.handle();
    let root_surface = manager
        .state
        .compositor
        .create_surface(&manager.queue.handle());
    let root_xdg = manager
        .state
        .shell
        .xdg_wm_base()
        .get_xdg_surface(&root_surface, &root_qh, ());
    let root_toplevel = root_xdg.get_toplevel(&root_qh, ());
    root_toplevel.set_title("RPF controlled protocol owner".into());
    root_surface.commit();
    let mut root_events = RootEvents { configured: false };
    root_queue.roundtrip(&mut root_events).unwrap();
    assert!(
        root_events.configured,
        "real owner configure received and acknowledged"
    );
    let mut root_pool = SlotPool::new(320 * 240 * 4, &manager.state.shm).unwrap();
    let (root_buffer, canvas) = root_pool
        .create_buffer(320, 240, 320 * 4, wl_shm::Format::Xrgb8888)
        .unwrap();
    canvas.fill(0);
    root_buffer.attach_to(&root_surface).unwrap();
    root_surface.commit();
    root_queue.roundtrip(&mut root_events).unwrap();
    manager.queue.roundtrip(&mut manager.state).unwrap();

    if scenario == "attach-destroy-before-commit" {
        exercise_buffer_destruction(&mut manager, &root_surface);
    }

    let created = manager.create(
        1,
        Owner::Window(10),
        &root_xdg,
        (320, 240),
        1,
        configuration(),
    );
    if matches!(scenario.as_str(), "done-before-sync" | "delay-configure") {
        assert_eq!(
            created.unwrap_err(),
            "Wayland compositor did not configure the popup"
        );
        assert!(
            !manager.state.popups.contains_key(&1),
            "failed creation removes popup"
        );
        // Flush destruction through an actual sync. A delayed configure is
        // cancelled by server resource destruction rather than sent to a stale ID.
        manager.queue.roundtrip(&mut manager.state).unwrap();
    } else {
        created.unwrap();
        let root = manager.state.popups[&1].surface.clone();
        assert_eq!(root.xdg_popup().version(), 2);
        assert!(manager.state.popups[&1].configured);
        assert_eq!(
            (
                manager.state.popups[&1].surface_width,
                manager.state.popups[&1].surface_height
            ),
            (100, 40)
        );
        if matches!(
            scenario.as_str(),
            "shell-v2" | "rollback-disconnect" | "attach-destroy-before-commit"
        ) {
            manager.create_for_popup(2, 1, configuration()).unwrap();
            let child = manager.state.popups[&2].surface.clone();
            let pixels = vec![0xff345678; 100 * 40];
            manager.present(1, &pixels, 100, 40).unwrap();
            manager.queue.roundtrip(&mut manager.state).unwrap();
            let mut moved = configuration();
            moved.x += 7.0;
            moved.y += 5.0;
            // Exercise version-based production dispatch, not direct invocation
            // of recreate_subtree and not mutation of the negotiated version.
            let changed = manager.configure(1, moved, Some(((320, 240), 1)));
            if scenario == "rollback-disconnect" {
                let error = changed.unwrap_err();
                assert!(
                    error.contains("restoring the previous popup subtree failed"),
                    "{error}"
                );
                // Both replacement and rollback failed over the disconnected
                // socket. No success or transactional recovery is claimed.
                eprintln!("CONTROLLED rollback failure observed: {error}");
                return;
            }
            changed.unwrap();
            assert_ne!(
                manager.state.popups[&1].surface.wl_surface(),
                root.wl_surface()
            );
            assert_ne!(
                manager.state.popups[&2].surface.wl_surface(),
                child.wl_surface()
            );
            assert_eq!(manager.state.popups[&1].configuration.x, moved.x);
            assert_eq!(manager.state.popups[&1].pixels, pixels);
            assert!(manager.state.popups[&2].configured);
            assert!(manager.state.popups[&2].owner == Owner::Popup(1));
        } else {
            // Nonpositive dimensions are explicit adversarial protocol values.
            // The production callback retains the requested positive dimensions.
            assert_eq!(
                (
                    manager.state.popups[&1].width,
                    manager.state.popups[&1].height
                ),
                (100, 40)
            );
            manager
                .present(1, &vec![0xff123456; 100 * 40], 100, 40)
                .unwrap();
            manager.queue.roundtrip(&mut manager.state).unwrap();
        }
        manager.close(1);
        manager.queue.roundtrip(&mut manager.state).unwrap();
    }
    root_toplevel.destroy();
    root_xdg.destroy();
    root_surface.destroy();
    root_queue.roundtrip(&mut root_events).unwrap();
    eprintln!("CONTROLLED scenario={scenario} passed production manager assertions");
}
