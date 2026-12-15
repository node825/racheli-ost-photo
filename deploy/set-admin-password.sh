#!/usr/bin/env bash
# Sets the password of the first admin user, which the first deploy creates while seeding. Run as root in
# a terminal, after setup-server.sh and before the first deploy:
#
#   ssh -t root@<server-ip> 'bash /tmp/racheli-deploy/set-admin-password.sh'
#
# The password is typed here, never stored in the repository or in GitHub; activate-release.sh removes it
# from the environment file once the database is seeded.
set -euo pipefail

ENV_FILE=/etc/racheli/api.env

[[ $EUID -eq 0 ]] || { echo "Run as root." >&2; exit 1; }
[[ -f "$ENV_FILE" ]] || { echo "$ENV_FILE not found; run setup-server.sh first." >&2; exit 1; }
if ! grep -q '^Seed__Enabled=true' "$ENV_FILE"; then
  echo "The database is already seeded; the admin password can no longer be set here." >&2
  exit 1
fi

while true; do
  read -rsp "First admin password (at least 12 characters, not shown): " password; echo
  read -rsp "Repeat: " again; echo
  [[ "$password" == "$again" && ${#password} -ge 12 ]] && break
  echo "Passwords differ or are shorter than 12 characters; try again."
done

tmp="$(mktemp)"
grep -v '^Seed__AdminPassword=' "$ENV_FILE" > "$tmp"
printf 'Seed__AdminPassword=%s\n' "$password" >> "$tmp"
unset password again
install -o racheli -g racheli -m 600 "$tmp" "$ENV_FILE"
rm -f "$tmp"
echo "Admin password set. The first deploy creates the admin user with it."
