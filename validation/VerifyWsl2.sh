#!/usr/bin/env bash
# Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
# Licensed under the MIT license; see LICENSE in the repository root.
# Inventory and actual native probes; never treats provisioned packages as test passes.
set -euo pipefail
script_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
profile=$script_dir/wsl2/profile.json
output=
session_runner=
while [[ $# -gt 0 ]]; do
  case "$1" in
    --profile|--output|--session-runner)
      [[ $# -ge 2 ]] || { echo "$1 requires a path." >&2; exit 2; }
      case "$1" in --profile) profile=$2 ;; --output) output=$2 ;; --session-runner) session_runner=$2 ;; esac
      shift 2 ;;
    --help|-h)
      echo 'Usage: VerifyWsl2.sh --profile /absolute/profile.json --output /absolute/inventory.json [--session-runner /absolute/RunLinuxSession.sh]'
      exit 0 ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done
[[ $EUID -ne 0 ]] || { echo 'Verify as the normal rpf user, never root.' >&2; exit 2; }
[[ $profile == /* && -f $profile && $output == /* ]] || {
  echo 'An existing absolute profile and absolute --output path are required.' >&2; exit 2;
}
[[ -z $session_runner || ( $session_runner == /* && -f $session_runner && -x $session_runner ) ]] || {
  echo '--session-runner must identify an absolute executable script.' >&2; exit 2;
}
[[ -f /home/rpf/rpf-env.sh ]] || { echo '/home/rpf/rpf-env.sh is missing.' >&2; exit 1; }
source /home/rpf/rpf-env.sh
python3 - "$profile" "$output" "$session_runner" <<'PY'
import configparser, ctypes, datetime, hashlib, json, os, pathlib, pwd, re, subprocess, sys, tempfile

profile_path, output_path = map(pathlib.Path, sys.argv[1:3])
runner = sys.argv[3]
p = json.loads(profile_path.read_text())
report = {'schemaVersion': 1, 'profileId': p['id'],
          'profileSha256': hashlib.sha256(profile_path.read_bytes()).hexdigest(),
          'verifiedUtc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
          'checks': [], 'nativeSessionRequested': bool(runner),
          'scope': 'Environment and software native probes only; no repository suite, external Servo, physical GPU or audio playback certification.'}

def check(name, passed, detail):
    report['checks'].append({'name': name, 'passed': bool(passed), 'detail': detail})
    print(f'{"PASS" if passed else "FAIL"} {name}: {detail}', flush=True)

def run(args, timeout=60):
    try:
        r = subprocess.run(args, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=timeout)
        return r.returncode, r.stdout.strip()
    except (OSError, subprocess.TimeoutExpired) as e:
        return 1, str(e)

try:
    user = pwd.getpwuid(os.getuid())
    check('normal-user', user.pw_name == p['user']['name'] and os.getuid() == p['user']['uid']
          and os.getgid() == p['user']['gid'] and os.environ.get('HOME') == p['user']['home'],
          f'{user.pw_name} uid={os.getuid()} gid={os.getgid()} HOME={os.environ.get("HOME")}')
    os_release = dict(line.split('=', 1) for line in pathlib.Path('/etc/os-release').read_text().splitlines()
                      if '=' in line and not line.startswith('#'))
    check('fedora', os_release.get('ID', '').strip('"') == 'fedora'
          and os_release.get('VERSION_ID', '').strip('"') == p['fedora']['version']
          and os.uname().machine == p['architecture'], os_release.get('PRETTY_NAME', 'unknown'))
    marker_path = pathlib.Path('/etc/rpf-wsl-profile.json')
    marker = json.loads(marker_path.read_text()) if marker_path.exists() else {}
    check('profile-marker', marker.get('profileSha256') == report['profileSha256']
          and marker.get('profileId') == p['id'] and marker_path.stat().st_uid == 0,
          marker or 'missing /etc/rpf-wsl-profile.json')
    c = configparser.ConfigParser(interpolation=None)
    c.read('/etc/wsl.conf')
    check('wsl-configuration', c.getboolean('boot', 'systemd', fallback=False)
          and c.get('user', 'default', fallback='') == p['user']['name'],
          {section: dict(c.items(section)) for section in c.sections()})
    expected_env = {'DOTNET_ROOT': p['dotnet']['root'], 'DOTNET_ROOT_X64': p['dotnet']['root'],
                    'DOTNET_PROCESSOR_COUNT': str(p['environment']['processorCount']),
                    'DOTNET_CLI_HOME': '/home/rpf/.dotnet', 'NUGET_PACKAGES': '/home/rpf/.nuget/packages',
                    'TMPDIR': '/home/rpf/.cache/rpf-tmp', 'RPF_FILE_DIALOG_NATIVE_TESTS': '1',
                    'RPF_TEST_COMPOSITOR': 'kwin', 'DOTNET_GENERATE_ASPNET_CERTIFICATE': 'false',
                    'DOTNET_CLI_TELEMETRY_OPTOUT': '1', 'DOTNET_NOLOGO': '1',
                    'VK_DRIVER_FILES': '/usr/share/vulkan/icd.d/lvp_icd.x86_64.json'}
    actual_env = {key: os.environ.get(key) for key in expected_env}
    check('persistent-environment', actual_env == expected_env, actual_env)
    for variable in ['DOTNET_CLI_HOME', 'NUGET_PACKAGES', 'TMPDIR']:
        directory = pathlib.Path(os.environ.get(variable, '/nonexistent'))
        writable = directory.is_dir() and directory.stat().st_uid == os.getuid()
        if writable:
            try:
                with tempfile.TemporaryFile(dir=directory) as f: f.write(b'rpf-permission-probe')
            except OSError: writable = False
        check(f'owned-{variable.lower()}', writable, str(directory))
    dotnet = str(pathlib.Path(p['dotnet']['root']) / 'dotnet')
    rc, sdks = run([dotnet, '--list-sdks'])
    report['sdks'] = sdks.splitlines()
    check('dotnet-sdk', rc == 0 and any(line.startswith(p['dotnet']['sdk']['version'] + ' ') for line in sdks.splitlines()), sdks)
    rc, runtimes = run([dotnet, '--list-runtimes'])
    report['runtimes'] = runtimes.splitlines()
    expected_runtimes = {(r['framework'], r['version']) for r in p['dotnet']['runtimes']}
    sdk_runtime = p['dotnet']['sdk']['version'].replace('11.0.100-', '11.0.0-')
    expected_runtimes.update({('Microsoft.NETCore.App', sdk_runtime), ('Microsoft.AspNetCore.App', sdk_runtime)})
    actual_runtimes = {tuple(line.split()[:2]) for line in runtimes.splitlines() if len(line.split()) >= 2}
    check('dotnet-runtimes', rc == 0 and expected_runtimes <= actual_runtimes, runtimes)
    # Resolve via this environment's PATH, independently of the absolute SDK check.
    rc, version = run(['dotnet', '--version'])
    check('dotnet-path', rc == 0 and version == p['dotnet']['sdk']['version'], version)
    rc, packages = run(['rpm', '-qa', '--qf', '%{NAME}-%{EPOCHNUM}:%{VERSION}-%{RELEASE}.%{ARCH}\n'])
    report['packages'] = sorted(packages.splitlines()) if rc == 0 else []
    report['rpmInventorySha256'] = hashlib.sha256(('\n'.join(report['packages']) + '\n').encode()).hexdigest() if rc == 0 else None
    required = ['kwin', 'plasma-workspace', 'ffmpeg', 'ffmpeg-libs', 'rpmfusion-free-release',
                'gtk3', 'xorg-x11-server-Xvfb', 'dbus-daemon', 'wayland-utils', 'vulkan-tools',
                'mesa-vulkan-drivers', 'mesa-dri-drivers', 'clang', 'gcc', 'rust', 'cargo',
                'openssl-devel', 'zlib-devel', 'libicu', 'fontconfig', 'pulseaudio-utils']
    # Fedora may satisfy logical build dependencies with a compatibility provider
    # (for example zlib-ng-compat-devel provides zlib-devel).
    rc, detail = run(['rpm', '-q', '--whatprovides', *required])
    check('desktop-media-toolchain-packages', rc == 0, detail)
    rc, detail = run(['dnf', '--cacheonly', 'check'], timeout=120)
    check('dnf-dependencies', rc == 0, detail or 'dnf check exited zero')
    rc, encoders = run(['ffmpeg', '-hide_banner', '-encoders'])
    check('full-codecs', rc == 0 and re.search(r'\blibx264\b', encoders) and re.search(r'\baac\b', encoders),
          'libx264 and AAC encoder availability' if rc == 0 else encoders)
    for library in ['libgtk-3.so.0', 'libvulkan.so.1', 'libX11.so.6', 'libasound.so.2', 'libpulse.so.0']:
        try:
            ctypes.CDLL(library)
            check('library-' + library, True, 'dynamic loader succeeded')
        except OSError as e:
            check('library-' + library, False, str(e))
    for pattern in ['sans-serif', ':lang=ja', 'emoji']:
        rc, detail = run(['fc-match', pattern])
        check('font-' + pattern, rc == 0 and bool(detail), detail)
    # The named distro is restarted by the Windows launcher before verification.
    rc, detail = run(['systemctl', 'is-system-running'])
    check('systemd', rc == 0 or detail == 'degraded', detail)
    if pathlib.Path('/sys/class/net/loopback0').exists():
        rc, detail = run(['ip', '-4', 'rule', 'show'])
        check('wsl-localhost-route', rc == 0 and re.search(r'^0:\s+from all to 127\.0\.0\.0/8 lookup local(?:\s|$)', detail, re.M), detail)
    # Independent normal-user localhost control verifies the workaround's behavior.
    import socket
    with socket.socket() as server:
        server.bind(('127.0.0.1', 0)); server.listen(1); server.settimeout(5)
        with socket.create_connection(server.getsockname(), timeout=5) as client:
            with server.accept()[0] as accepted:
                client.sendall(b'rpf'); accepted.settimeout(5)
                check('ipv4-localhost', accepted.recv(3) == b'rpf', 'normal-user TCP bind/connect/receive')
    if runner:
        native_code = '''import os, pathlib, subprocess, tempfile
def run(args):
    r = subprocess.run(args, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=60)
    print(r.stdout, flush=True)
    if r.returncode: raise SystemExit(r.returncode)
    return r.stdout
assert pathlib.Path(os.environ['XDG_RUNTIME_DIR'], os.environ['WAYLAND_DISPLAY']).is_socket()
run(['wayland-info'])
run(['xdpyinfo'])
run(['dbus-send', '--session', '--print-reply', '--dest=org.freedesktop.DBus', '/', 'org.freedesktop.DBus.ListNames'])
assert 'llvmpipe' in run(['vulkaninfo', '--summary']).lower(), 'Mesa software Vulkan is required'
with tempfile.TemporaryDirectory(prefix='rpf-media-') as tmp:
    media = str(pathlib.Path(tmp) / 'h264-aac.mkv')
    run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-f', 'lavfi', '-i', 'testsrc2=size=64x64:rate=10', '-f', 'lavfi', '-i', 'sine=frequency=440:sample_rate=48000', '-t', '0.5', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-c:a', 'aac', media])
    run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-i', media, '-map', '0:v:0', '-map', '0:a:0', '-f', 'null', '-'])
print('RPF_NATIVE_PROBES_OK')
'''
        rc, detail = run([runner, 'python3', '-c', native_code], timeout=180)
        report['nativeSessionLog'] = detail
        check('private-kwin-x11-dbus-mesa-media', rc == 0 and 'RPF_NATIVE_PROBES_OK' in detail,
              'private KWin/Wayland, Xvfb, D-Bus, llvmpipe Vulkan, H.264/AAC encode/decode succeeded' if rc == 0 else detail[-12000:])
except Exception as e:
    check('verification-exception', False, f'{type(e).__name__}: {e}')
finally:
    report['passed'] = bool(report['checks']) and all(c['passed'] for c in report['checks'])
    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(json.dumps(report, indent=2) + '\n')
    print(f'Inventory: {output_path}', flush=True)
sys.exit(0 if report['passed'] else 1)
PY
