# Deploying to a VPS

The production site runs on one small Linux server: Caddy serves the built React site and forwards `/api`, `/media` and `/health` to the API on `127.0.0.1:5000`, with automatic HTTPS from Let's Encrypt. The database is one SQLite file and the photos are files on the same disk. Every push to `main` that passes CI is deployed by `.github/workflows/deploy.yml`.

```
browser ── https ──> Caddy (:443) ──┬── /            static files  /srv/racheli/current/site
                                    └── /api /media  reverse proxy 127.0.0.1:5000 (racheli-api.service)

/srv/racheli/releases/<id>/   api/ site/ seed/ efbundle   (last 5 kept)
/srv/racheli/current       -> the active release
/srv/racheli/data/app.db      database (+ a copy before each deploy's migrations)
/srv/racheli/media/           WebP variants: seed photos and uploads
/srv/racheli/logs/            API logs (14 days)
/etc/racheli/api.env          secrets and settings (mode 600)
```

## Files

| File                    | Role                                                                                                      |
| ----------------------- | --------------------------------------------------------------------------------------------------------- |
| `setup-server.sh`       | One-time server setup, run as root: Caddy, user `racheli`, folders, systemd unit, env file, firewall      |
| `set-admin-password.sh` | Asks for the first admin password and writes it to the env file until the first deploy seeds the database |
| `Caddyfile`             | HTTPS, static site with SPA fallback and cache headers, reverse proxy, `www` redirect                     |
| `racheli-api.service`   | systemd unit for the self-contained API, sandboxed to the data, media and log folders                     |
| `activate-release.sh`   | Run by the workflow on the server: migrate, switch, restart, health check, roll back on failure           |

## First deployment

### 1. Create the server

At Hetzner Cloud (or any provider): Ubuntu 24.04, a small shared plan (2 vCPU, 4 GB), a location in Europe. Production uses a CAX11 (Arm64); the workflow's `TARGET_RUNTIME` must match the server's CPU: `linux-arm64` for Arm (CAX), `linux-x64` for Intel/AMD (CX, CPX). Add your personal SSH public key when creating it, so you can log in as `root` without a password. Note the server's IPv4 address.

### 2. Point the domain at it

At the domain registrar, create two DNS records and wait until they resolve (`nslookup example.com`):

| Type | Name  | Value         |
| ---- | ----- | ------------- |
| A    | `@`   | the server IP |
| A    | `www` | the server IP |

Caddy requests the certificate on the first visit after DNS resolves. To use a subdomain instead (for example `racheli.example.com`), create that one A record and answer the setup prompt with the subdomain; the `www.` redirect block is then harmless but unused.

### 3. Run the setup

From the repository root on your computer:

```bash
scp -r deploy root@<server-ip>:/tmp/racheli-deploy
ssh root@<server-ip> 'bash /tmp/racheli-deploy/setup-server.sh <domain> <admin-email>'
ssh -t root@<server-ip> 'bash /tmp/racheli-deploy/set-admin-password.sh'
```

The setup takes the domain (for example `example.com` or `site.example.com`) and the admin email, and generates the JWT secret on the server. An apex domain also gets a `www` redirect; a subdomain does not. The last command asks for the first admin password, typed on the server and never stored in the repository or in GitHub; the first deploy refuses to run until it is set.

### 4. Create the deploy key

On your computer, create a key used only by GitHub Actions and allow it on the server:

```bash
ssh-keygen -t ed25519 -f racheli-deploy -N "" -C "github-actions-deploy"
ssh root@<server-ip> 'cat >> /home/racheli/.ssh/authorized_keys' < racheli-deploy.pub
ssh-keyscan -t ed25519 <server-ip>     # output is the DEPLOY_KNOWN_HOSTS secret
```

### 5. Configure GitHub

In the repository: Settings, Environments, New environment `production`. In it add:

| Kind     | Name                 | Value                                                      |
| -------- | -------------------- | ---------------------------------------------------------- |
| Secret   | `DEPLOY_HOST`        | the server IP                                              |
| Secret   | `DEPLOY_SSH_KEY`     | the whole content of the private key file `racheli-deploy` |
| Secret   | `DEPLOY_KNOWN_HOSTS` | the `ssh-keyscan` output line                              |
| Variable | `SITE_DOMAIN`        | the domain without `https://`, for example `example.com`   |

Then delete the local `racheli-deploy` files. Optionally add yourself as a required reviewer on the environment, so each deploy waits for one click.

### 6. Deploy

Push to `main`, or run the Deploy workflow by hand (Actions, Deploy, Run workflow). The first deploy creates the database, seeds it (85 unpublished photos, categories, packages, texts and the admin user), and then `activate-release.sh` sets `Seed__Enabled=false` and deletes the seed password from `/etc/racheli/api.env`. Log in at `https://<domain>/admin` with the email and password from step 3 and publish photos.

## Every later deployment

Push to `main`. CI runs; when it passes, Deploy builds the release, uploads it, applies migrations with the bundle (after copying the database to `app.db.before-<id>`), switches `current`, restarts the API and waits for `/health`. If the new release is not healthy within 60 seconds, the previous release is restored and the workflow fails.

## Operations

```bash
ssh root@<server-ip>
systemctl status racheli-api            # API state
journalctl -u racheli-api -n 200        # recent API output
tail -f /srv/racheli/logs/app-*.log     # structured API log; search a traceId from an error response
systemctl reload caddy                  # after editing /etc/caddy/Caddyfile
```

**Roll back by hand:** `ln -sfn /srv/racheli/releases/<older-id> /srv/racheli/current && systemctl restart racheli-api`. If the newer release changed the schema, also restore the matching `app.db.before-<id>` while the API is stopped.

**Backups:** turn on the provider's automatic server backups (Hetzner: 20% of the server price), or copy `/srv/racheli/data` and `/srv/racheli/media` elsewhere regularly. Use `sqlite3 /srv/racheli/data/app.db ".backup /root/app-backup.db"` for a consistent copy of a running database.

**Admin password:** there is no password change or reset yet. Keep the password from step 3 in a password manager.
