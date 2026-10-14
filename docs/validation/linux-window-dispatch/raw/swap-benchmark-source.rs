use std::time::Instant;

#[repr(C)]
#[derive(Default)]
struct WindowState { width: u32, height: u32, mouse_x: f32, mouse_y: f32, left_button: u32, open: u32 }

#[link(name = "rpf_window")]
unsafe extern "C" {
    fn rpf_window_create(title: *const u8, length: u32, width: u32, height: u32) -> u64;
    fn rpf_window_poll(id: u64, state: *mut WindowState) -> i32;
    fn rpf_window_present(id: u64, pixels: *const u32, count: u64, width: u32, height: u32) -> i32;
    fn rpf_window_close(id: u64) -> i32;
}

fn measure(name: &str, count: u32, mut operation: impl FnMut()) {
    for _ in 0..16 { operation(); }
    let started = Instant::now();
    for _ in 0..count { operation(); }
    let elapsed = started.elapsed();
    println!("{name}: iterations={count}, total_ns={}, mean_ns={:.1}", elapsed.as_nanos(), elapsed.as_nanos() as f64 / count as f64);
}

fn main() {
    let title = b"same benchmark source, baseline and candidate Linux window libraries";
    for (width, height, iterations) in [(160, 100, 500), (1920, 1080, 100)] {
        let id = unsafe { rpf_window_create(title.as_ptr(), title.len() as u32, width, height) };
        assert_ne!(id, 0);
        let mut state = WindowState::default();
        measure(&format!("native_poll_{width}x{height}"), 1000, || {
            assert_eq!(unsafe { rpf_window_poll(id, &mut state) }, 0);
            std::hint::black_box(&state);
        });
        let pixels = vec![0x00123456_u32; width as usize * height as usize];
        measure(&format!("native_present_{width}x{height}"), iterations, || {
            assert_eq!(unsafe { rpf_window_present(id, pixels.as_ptr(), pixels.len() as u64, width, height) }, 0);
        });
        assert_eq!(unsafe { rpf_window_close(id) }, 0);
    }
}
