#!/usr/bin/env bash
# Seal only a clean installer-created image immediately before reference export.
set -euo pipefail
[[ $EUID -eq 0 && -f /etc/rpf-wsl-profile.json ]] || { echo 'Expected a newly configured RPF image.' >&2; exit 2; }
[[ ! -e /home/rpf/.git-credentials && ! -e /root/.git-credentials ]] || {
  echo 'Refusing to seal an image containing personal credentials.' >&2; exit 2;
}
# Fedora's official base image contains an empty root .ssh directory.
# Preserve that directory, but reject any contents (including hidden entries).
for ssh_dir in /home/rpf/.ssh /root/.ssh; do
  if [[ -e $ssh_dir ]] && { [[ ! -d $ssh_dir || -L $ssh_dir ]] || [[ -n $(find "$ssh_dir" -mindepth 1 -print -quit) ]]; }; then
    echo 'Refusing to seal an image containing personal credentials.' >&2; exit 2
  fi
done
# Export does not include a checkout or external engine payloads. Regenerate host identities on import.
rm -f /etc/ssh/ssh_host_* /root/.bash_history /home/rpf/.bash_history
truncate -s 0 /etc/machine-id
if [[ -f /var/lib/dbus/machine-id && ! -L /var/lib/dbus/machine-id ]]; then truncate -s 0 /var/lib/dbus/machine-id; fi
