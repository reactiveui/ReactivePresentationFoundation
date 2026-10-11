#!/usr/bin/env bash
# Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
# Licensed under the MIT license; see LICENSE in the repository root.
# Fresh-image provisioning, invoked by tools/Wsl2/SetupWsl2.cs after importing pinned media.
set -euo pipefail
script_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
profile=$script_dir/wsl2/profile.json
while [[ $# -gt 0 ]]; do
  case "$1" in
    --profile) [[ $# -ge 2 ]] || { echo '--profile requires a path.' >&2; exit 2; }; profile=$2; shift 2 ;;
    --help|-h) echo 'Usage: ConfigureWsl2.sh [--profile /absolute/profile.json] (root, fresh imported Fedora only)'; exit 0 ;;
    *) echo "Unknown option: $1" >&2; exit 2 ;;
  esac
done
[[ $EUID -eq 0 ]] || { echo 'Provision a fresh imported distribution as root.' >&2; exit 2; }
source /etc/os-release
[[ ${ID:-} == fedora && ${VERSION_ID:-} == 45 && $(uname -m) == x86_64 ]] || {
  echo 'This profile requires Fedora 45 x86_64.' >&2; exit 2;
}
[[ $profile == /* && -f $profile && -f $script_dir/SetupWsl2.sh ]] || {
  echo 'An absolute profile path and sibling SetupWsl2.sh are required.' >&2; exit 2;
}
# Refuse a second provisioning attempt or a pre-existing developer environment.
# A failed first attempt is retained for inspection; create a new named distro.
[[ ! -e /etc/rpf-wsl-profile.json && ! -e /opt/rpf/dotnet && ! -e /home/rpf/rpf-env.sh ]] || {
  echo 'Existing RPF environment detected. Configure only a fresh distribution.' >&2; exit 2;
}
if getent passwd 1000 >/dev/null || getent passwd rpf >/dev/null || getent group 1000 >/dev/null || getent group rpf >/dev/null; then
  echo 'Fresh profile requires an unused rpf account and UID/GID 1000.' >&2; exit 2
fi
dnf install -y python3 curl tar gzip
# Restrict the supported profile contract before it controls downloads or paths.
python3 - "$profile" <<'PY'
import json, re, sys
from urllib.parse import urlparse
p = json.load(open(sys.argv[1]))
assert p['schemaVersion'] == 1 and p['architecture'] == 'x86_64'
assert p['fedora']['version'] == '45'
assert p['user'] == {'name': 'rpf', 'uid': 1000, 'gid': 1000, 'home': '/home/rpf'}
assert p['dotnet']['root'] == '/opt/rpf/dotnet'
assert p['environment'] == {'processorCount': 2, 'nativeFileDialogs': True, 'compositor': 'kwin'}
assert re.fullmatch(r'[a-z0-9-]+', p['id'])
assert p['dotnet']['sdk']['version'] == '11.0.100-rc.3.26522.148'
assert {(r['framework'], r['version']) for r in p['dotnet']['runtimes']} == {
    ('Microsoft.NETCore.App', '10.0.13'), ('Microsoft.AspNetCore.App', '10.0.13')}
for item in [*p['dotnet']['runtimes'], p['dotnet']['sdk']]:
    u = urlparse(item['url'])
    assert u.scheme == 'https' and u.netloc == 'builds.dotnet.microsoft.com'
    assert u.path.endswith('-linux-x64.tar.gz')
    assert re.fullmatch(r'[a-f0-9]{128}', item['sha512'])
PY
groupadd --gid 1000 rpf
useradd --uid 1000 --gid 1000 --create-home --shell /bin/bash rpf
bash "$script_dir/SetupWsl2.sh" --full-codecs
install -d -m 755 /opt/rpf/dotnet
download_dir=$(mktemp -d /var/tmp/rpf-dotnet-XXXXXX)
trap 'rm -f -- "$download_dir"/*.tar.gz; rmdir -- "$download_dir"' EXIT
# Verify every archive before extraction. Install SDK last to retain its newer host.
python3 - "$profile" "$download_dir" <<'PY'
import hashlib, json, pathlib, subprocess, sys
p = json.load(open(sys.argv[1]))
for i, item in enumerate([*p['dotnet']['runtimes'], p['dotnet']['sdk']]):
    archive = pathlib.Path(sys.argv[2]) / f'{i}.tar.gz'
    subprocess.run(['curl', '--fail', '--location', '--retry', '3', '--proto', '=https',
                    '--output', str(archive), item['url']], check=True)
    with archive.open('rb') as stream:
        digest = hashlib.file_digest(stream, 'sha512').hexdigest()
    if digest != item['sha512']:
        raise SystemExit(f'SHA512 mismatch: {item["url"]}')
    subprocess.run(['tar', '--extract', '--gzip', '--no-same-owner', '--file', str(archive),
                    '--directory', p['dotnet']['root']], check=True)
    archive.unlink()
PY
install -d -o rpf -g rpf -m 700 /home/rpf/.dotnet /home/rpf/.nuget /home/rpf/.nuget/packages \
  /home/rpf/.cache /home/rpf/.cache/rpf-tmp /home/rpf/rpf-setup /home/rpf/rpf-session-logs
cat > /etc/profile.d/rpf-test-env.sh <<'ENV'
# RPF reproducible validation profile. Deliberately contains no external engine.
if [ "$(id -u)" = 1000 ] && [ "$(id -un)" = rpf ]; then
  export DOTNET_ROOT=/opt/rpf/dotnet
  export DOTNET_ROOT_X64=/opt/rpf/dotnet
  export PATH="$DOTNET_ROOT:$PATH"
  export DOTNET_CLI_HOME=/home/rpf/.dotnet
  export NUGET_PACKAGES=/home/rpf/.nuget/packages
  export TMPDIR=/home/rpf/.cache/rpf-tmp
  export DOTNET_PROCESSOR_COUNT=2
  export DOTNET_CLI_TELEMETRY_OPTOUT=1
  export DOTNET_NOLOGO=1
  export DOTNET_GENERATE_ASPNET_CERTIFICATE=false
  export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
  export RPF_FILE_DIALOG_NATIVE_TESTS=1
  export RPF_TEST_COMPOSITOR=kwin
  export RPF_TEST_LOG_ROOT=/home/rpf/rpf-session-logs
  export GALLIUM_DRIVER=llvmpipe
  export LIBGL_ALWAYS_SOFTWARE=1
  export VK_DRIVER_FILES=/usr/share/vulkan/icd.d/lvp_icd.x86_64.json
fi
ENV
chmod 644 /etc/profile.d/rpf-test-env.sh
printf '%s\n' '#!/usr/bin/env bash' 'source /etc/profile.d/rpf-test-env.sh' > /home/rpf/rpf-env.sh
chown rpf:rpf /home/rpf/rpf-env.sh
chmod 644 /home/rpf/rpf-env.sh
[[ -f /usr/share/vulkan/icd.d/lvp_icd.x86_64.json ]] || { echo 'Mesa Lavapipe ICD missing.' >&2; exit 1; }
# Preserve unrelated image settings, changing only this distribution's boot/user.
python3 - <<'PY'
import configparser, pathlib
path = pathlib.Path('/etc/wsl.conf')
c = configparser.ConfigParser(interpolation=None, strict=False)
if path.exists():
    c.read(path)
for section in ['boot', 'user']:
    if not c.has_section(section): c.add_section(section)
c.set('boot', 'systemd', 'true')
c.set('user', 'default', 'rpf')
with path.open('w') as f: c.write(f)
PY
dnf check
python3 - "$profile" <<'PY'
import datetime, hashlib, json, pathlib, sys
data = pathlib.Path(sys.argv[1]).read_bytes()
marker = {'schemaVersion': 1, 'profileId': json.loads(data)['id'],
          'profileSha256': hashlib.sha256(data).hexdigest(),
          'configuredUtc': datetime.datetime.now(datetime.timezone.utc).isoformat()}
pathlib.Path('/etc/rpf-wsl-profile.json').write_text(json.dumps(marker, indent=2) + '\n')
PY
chmod 644 /etc/rpf-wsl-profile.json
echo 'Fresh Fedora profile configured. Restart this named distro, then verify as rpf.'
