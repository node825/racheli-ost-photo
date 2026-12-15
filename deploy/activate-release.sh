#!/usr/bin/env bash
# Runs on the VPS as `racheli` after GitHub Actions uploaded a release to /srv/racheli/releases/<id>:
# applies migrations with the EF bundle, switches the `current` link, restarts the API and checks /health.
# If the new release is not healthy within 60 seconds, the previous release is restored.
set -euo pipefail

RELEASE_ID="$1"
ROOT=/srv/racheli
RELEASE="$ROOT/releases/$RELEASE_ID"
ENV_FILE=/etc/racheli/api.env
KEEP=5

[[ -d "$RELEASE" ]] || { echo "Release $RELEASE not found" >&2; exit 1; }

connection="$(grep '^ConnectionStrings__Default=' "$ENV_FILE" | cut -d= -f2-)"

if grep -q '^Seed__Enabled=true' "$ENV_FILE" && ! grep -q '^Seed__AdminPassword=' "$ENV_FILE"; then
  echo "The first admin password is not set; run set-admin-password.sh on the server first." >&2
  exit 1
fi

echo "==> Migrations"
if [[ -f "$ROOT/data/app.db" ]]; then
  cp "$ROOT/data/app.db" "$ROOT/data/app.db.before-$RELEASE_ID"
fi
chmod +x "$RELEASE/efbundle" "$RELEASE/api/RacheliOstPhoto.Api"
(cd "$RELEASE/api" && "$RELEASE/efbundle" --connection "$connection")

echo "==> Switch to $RELEASE_ID"
previous="$(readlink -f "$ROOT/current" 2>/dev/null || true)"
ln -sfn "$RELEASE" "$ROOT/current.next"
mv -T "$ROOT/current.next" "$ROOT/current"
sudo /usr/bin/systemctl restart racheli-api

healthy=false
for _ in $(seq 1 30); do
  sleep 2
  if curl -fsS http://127.0.0.1:5000/health >/dev/null 2>&1; then
    healthy=true
    break
  fi
done

if [[ "$healthy" != true ]]; then
  echo "!! The new release is not healthy; see: journalctl -u racheli-api -n 100" >&2
  if [[ -n "$previous" && -d "$previous" ]]; then
    echo "!! Restoring $(basename "$previous")" >&2
    ln -sfn "$previous" "$ROOT/current.next"
    mv -T "$ROOT/current.next" "$ROOT/current"
    sudo /usr/bin/systemctl restart racheli-api
  fi
  exit 1
fi
echo "==> Healthy"

# The first healthy start has seeded the database; seeding stays off from now on and the password is removed.
# Rewritten in place: `racheli` owns the file but may not create files in /etc/racheli, so no `sed -i`.
if grep -q '^Seed__Enabled=true' "$ENV_FILE"; then
  updated="$(sed -e 's/^Seed__Enabled=true/Seed__Enabled=false/' -e '/^Seed__AdminPassword=/d' "$ENV_FILE")"
  printf '%s\n' "$updated" > "$ENV_FILE"
  unset updated
  echo "==> Seeding done; Seed__Enabled set to false and the seed password removed from $ENV_FILE"
fi

echo "==> Cleanup"
ls -1dt "$ROOT"/releases/*/ | tail -n +$((KEEP + 1)) | xargs -r rm -rf
ls -1t "$ROOT"/data/app.db.before-* 2>/dev/null | tail -n +$((KEEP + 1)) | xargs -r rm -f
