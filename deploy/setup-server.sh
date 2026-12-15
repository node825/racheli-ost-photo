#!/usr/bin/env bash
# One-time setup of a fresh Ubuntu 24.04 VPS for RacheliOstPhoto. Run as root:
#
#   scp -r deploy root@<server-ip>:/tmp/racheli-deploy
#   ssh root@<server-ip> 'bash /tmp/racheli-deploy/setup-server.sh <domain> <admin-email>'
#   ssh -t root@<server-ip> 'bash /tmp/racheli-deploy/set-admin-password.sh'
#
# Installs Caddy, creates the `racheli` user (runs the API and receives deploys from GitHub Actions), the
# folders, the systemd unit, the environment file with a generated JWT secret, and the firewall. The first
# admin password is set separately by set-admin-password.sh, typed by a person. Safe to run again:
# existing secrets and data are kept.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT=/srv/racheli
ENV_FILE=/etc/racheli/api.env

if [[ $EUID -ne 0 ]]; then
  echo "Run as root." >&2
  exit 1
fi

SITE_DOMAIN="${1:-}"
ADMIN_EMAIL="${2:-}"
[[ -n "$SITE_DOMAIN" ]] || read -rp "Site domain (without www, e.g. example.com): " SITE_DOMAIN
[[ -n "$ADMIN_EMAIL" ]] || read -rp "Admin email for the admin area: " ADMIN_EMAIL

echo "==> Packages"
apt-get update -y
apt-get install -y debian-keyring debian-archive-keyring apt-transport-https curl gnupg ufw rsync sqlite3 libfontconfig1
if ! command -v caddy >/dev/null; then
  curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' | gpg --dearmor -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
  curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' > /etc/apt/sources.list.d/caddy-stable.list
  apt-get update -y
  apt-get install -y caddy
fi

echo "==> User and folders"
id racheli >/dev/null 2>&1 || useradd --create-home --shell /bin/bash racheli
install -d -o racheli -g racheli -m 755 "$ROOT" "$ROOT/releases" "$ROOT/data" "$ROOT/media" "$ROOT/logs"
install -d -o racheli -g racheli -m 700 /home/racheli/.ssh
touch /home/racheli/.ssh/authorized_keys
chown racheli:racheli /home/racheli/.ssh/authorized_keys
chmod 600 /home/racheli/.ssh/authorized_keys

# The deploy step restarts the service and nothing else.
cat > /etc/sudoers.d/racheli <<'EOF'
racheli ALL=(root) NOPASSWD: /usr/bin/systemctl restart racheli-api, /usr/bin/systemctl is-active racheli-api
EOF
chmod 440 /etc/sudoers.d/racheli
visudo -cf /etc/sudoers.d/racheli

echo "==> Environment file"
install -d -m 755 /etc/racheli
if [[ ! -f "$ENV_FILE" ]]; then
  umask 077
  cat > "$ENV_FILE" <<EOF
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5000
ConnectionStrings__Default=Data Source=$ROOT/data/app.db
Jwt__Secret=$(openssl rand -base64 48 | tr -d '\n')
Cors__AllowedOrigins__0=https://$SITE_DOMAIN
Media__RootPath=$ROOT/media
Serilog__WriteTo__1__Args__path=$ROOT/logs/app-.log
Seed__Folder=$ROOT/current/seed
Seed__AdminEmail=$ADMIN_EMAIL
# The first deploy seeds the empty database, then activate-release.sh turns seeding off and removes the password.
# Seed__AdminPassword is added by set-admin-password.sh.
Seed__Enabled=true
EOF
  chown racheli:racheli "$ENV_FILE"
  chmod 600 "$ENV_FILE"
else
  echo "    $ENV_FILE exists; kept as is."
fi

echo "==> systemd and Caddy"
install -m 644 "$HERE/racheli-api.service" /etc/systemd/system/racheli-api.service
systemctl daemon-reload
systemctl enable racheli-api

install -m 644 "$HERE/Caddyfile" /etc/caddy/Caddyfile
# An apex domain (example.com) also answers on www and redirects; a subdomain does not.
if [[ "$SITE_DOMAIN" != *.*.* ]]; then
  cat >> /etc/caddy/Caddyfile <<'EOF'

www.{$SITE_DOMAIN} {
	redir https://{$SITE_DOMAIN}{uri} permanent
}
EOF
fi
echo "SITE_DOMAIN=$SITE_DOMAIN" > /etc/caddy/site.env
install -d /etc/systemd/system/caddy.service.d
cat > /etc/systemd/system/caddy.service.d/site.conf <<'EOF'
[Service]
EnvironmentFile=/etc/caddy/site.env
EOF
install -d -o caddy -g caddy /var/log/caddy
systemctl daemon-reload
systemctl enable caddy
systemctl restart caddy

echo "==> Firewall"
ufw allow OpenSSH
ufw allow 80/tcp
ufw allow 443/tcp
ufw --force enable

cat <<EOF

Done. Next steps (deploy/README.md has the details):
  1. Set the first admin password: bash $HERE/set-admin-password.sh (needs a terminal: ssh -t).
  2. Add the GitHub Actions public key to /home/racheli/.ssh/authorized_keys.
  3. Point the DNS A record of $SITE_DOMAIN at this server.
  4. Configure GitHub and run the Deploy workflow; the first deploy seeds the database.
EOF
