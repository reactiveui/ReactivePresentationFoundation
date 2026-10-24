#!/usr/bin/env bash
# Provision an already imported Fedora 45 WSL distribution. Does not import,
# unregister, change the default distro, install a .NET SDK, or start a desktop.
set -euo pipefail
full_codecs=false
for option in "$@"; do
  case "$option" in
    --full-codecs) full_codecs=true ;;
    --help|-h)
      echo 'Usage: bash validation/SetupWsl2.sh [--full-codecs]'
      echo '--full-codecs explicitly enables RPM Fusion free and its codec-complete FFmpeg.'
      exit 0
      ;;
    *) echo "Unknown option: $option" >&2; exit 2 ;;
  esac
done
source /etc/os-release
if [[ ${ID:-} != fedora || ${VERSION_ID:-} != 45 ]]; then
  echo 'This helper requires Fedora 45.' >&2
  exit 2
fi
if [[ $EUID -ne 0 ]]; then
  echo 'Run as root inside the intended Fedora 45 WSL distribution.' >&2
  exit 2
fi

# DNF5 environment IDs are independent of localized display names.
dnf environment install -y kde-desktop-environment
media_package=ffmpeg-free
if rpm -q ffmpeg >/dev/null 2>&1; then media_package=ffmpeg; fi
dnf install -y \
  git curl tar gzip unzip zstd file ripgrep iproute strace clang gcc gcc-c++ make cmake pkgconf-pkg-config openssl-devel zlib-devel \
  libicu krb5-libs libstdc++ libunwind lttng-ust \
  rust cargo dbus-daemon dbus-tools \
  weston wayland-utils libxkbcommon \
  xorg-x11-server-Xvfb xdpyinfo xprop xwininfo libXtst \
  vulkan-loader vulkan-tools mesa-vulkan-drivers mesa-dri-drivers \
  "$media_package" pipewire-pulseaudio pulseaudio-utils pulseaudio-libs alsa-lib alsa-utils \
  gtk3 fontconfig freetype dejavu-sans-fonts dejavu-serif-fonts \
  liberation-fonts google-noto-sans-cjk-fonts google-noto-color-emoji-fonts

# Opt-in only: callers authorize the additional RPM Fusion free repository.
if [[ $full_codecs == true ]]; then
  if ! rpm -q rpmfusion-free-release >/dev/null 2>&1; then
    dnf install -y "https://mirrors.rpmfusion.org/free/fedora/rpmfusion-free-release-$(rpm -E %fedora).noarch.rpm"
  fi
  if rpm -q ffmpeg-free >/dev/null 2>&1; then
    # This reviewed replacement exchanges only FFmpeg components and codec dependencies.
    dnf swap -y ffmpeg-free ffmpeg --allowerasing
  else
    dnf install -y ffmpeg
  fi
  ffmpeg -hide_banner -encoders 2>/dev/null | grep 'libx264' >/dev/null
fi

# WSL host-localhost forwarding can precede Linux's local route.
# Keep only IPv4 localhost destinations local; do not expose ports or relax firewalld.
if [[ -e /sys/class/net/loopback0 ]]; then
  install -d /usr/local/sbin
  cat > /usr/local/sbin/rpf-wsl-localhost-route <<'ROUTE'
#!/usr/bin/env bash
set -euo pipefail
present() {
  ip -4 rule show | grep -Eq '^0:[[:space:]]+from all to 127\.0\.0\.0/8 lookup local([[:space:]]|$)'
}
case ${1:-add} in
  add) if ! present; then ip -4 rule add priority 0 to 127.0.0.0/8 lookup local; fi ;;
  remove) if present; then ip -4 rule del priority 0 to 127.0.0.0/8 lookup local; fi ;;
  *) exit 2 ;;
esac
ROUTE
  chmod 755 /usr/local/sbin/rpf-wsl-localhost-route
  cat > /etc/systemd/system/rpf-wsl-localhost-route.service <<'UNIT'
[Unit]
Description=Keep Linux IPv4 localhost local under WSL localhost forwarding
After=network-online.target
Wants=network-online.target
ConditionPathExists=/sys/class/net/loopback0

[Service]
Type=oneshot
RemainAfterExit=yes
ExecStart=/usr/local/sbin/rpf-wsl-localhost-route add
# WSL distributions can share networking. Stopping one distro must not remove
# the local route used by another; VM shutdown clears it naturally.

[Install]
WantedBy=multi-user.target
UNIT
  systemctl daemon-reload
  systemctl enable --now rpf-wsl-localhost-route.service
fi
fc-cache -f
if ! id rpf >/dev/null 2>&1; then
  useradd --create-home --shell /bin/bash rpf
fi
printf '\nProvisioning finished. Verify actual compositor, media, runtime and test results separately.\n'
