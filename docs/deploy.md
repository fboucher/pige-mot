# Deploy on a server

A server needs two files in one directory: `compose.yaml` and `.env`. Everything else comes from Docker Hub. There are two versions of the Compose file. Both run the game and its [backups](backup.md):

| File | The game is reached |
| --- | --- |
| [`deploy/compose.yaml`](../deploy/compose.yaml) | On a port of the server, `APP_PORT` |
| [`deploy/compose.traefik.yaml`](../deploy/compose.traefik.yaml) | Through a Traefik that already runs on the server. No port is published |

Data API Builder and PostgreSQL always stay on their internal network.

## 1. Files and settings

On the server, create the directory:

```bash
mkdir pige-mot && cd pige-mot
```

Download **one** of the two Compose files from the [release](https://github.com/fboucher/pige-mot/releases) to run. With Traefik:

```bash
curl -fsSL -o compose.yaml https://raw.githubusercontent.com/fboucher/pige-mot/v0.4.0/deploy/compose.traefik.yaml
```

Without Traefik:

```bash
curl -fsSL -o compose.yaml https://raw.githubusercontent.com/fboucher/pige-mot/v0.4.0/deploy/compose.yaml
```

Then download the example settings:

```bash
curl -fsSL -o .env https://raw.githubusercontent.com/fboucher/pige-mot/v0.4.0/.env.example
```

In `.env`, change the passwords, then set these values:

```dotenv
PIGE_MOT_VERSION=0.4.0
# On a different disk than Docker. Create the directory first.
BACKUP_DIR=/mnt/backups/pige-mot
# With Traefik only:
APP_HOST=pige-mot.example.com
TRUSTED_PROXIES=172.18.0.0/16,<Cloudflare's networks>
```

Behind Traefik, `TRUSTED_PROXIES` tells the app which addresses are proxies, so that it finds the player's real address behind them. List:

- the network of Traefik: `docker network inspect proxy --format '{{range .IPAM.Config}}{{.Subnet}} {{end}}'`
- the networks of Cloudflare, from <https://www.cloudflare.com/ips/>, IPv4 and IPv6

Without it, everyone seems to come from Traefik's address. One attacker could then block sign-in for the player, and Google sign-in fails because the app does not know it is on HTTPS.

## 2. Traefik

`compose.traefik.yaml` expects:

- an external Docker network named `proxy`, which Traefik is on
- two entry points, `web` for HTTP and `websecure` for HTTPS
- TLS turned on for the whole `websecure` entry point, because the router of the game covers both entry points and has no TLS setting of its own

In the static configuration of Traefik, that is `http.tls`. Traefik also removes the forwarded headers of senders it does not trust, so give it the networks of Cloudflare:

```yaml
entryPoints:
  websecure:
    address: ":443"
    http:
      tls: {}
    forwardedHeaders:
      trustedIPs:
        - <Cloudflare's networks>
```

If HTTPS answers "404 page not found" while HTTP works, `http.tls` is missing. If you cannot change Traefik, add these labels to the app instead:

```yaml
      - traefik.http.routers.pige-tls.rule=Host(`${APP_HOST}`)
      - traefik.http.routers.pige-tls.entrypoints=websecure
      - traefik.http.routers.pige-tls.tls=true
```

With a Cloudflare Tunnel, `cloudflared` connects to Traefik instead of Cloudflare's servers. Trust the address or network of `cloudflared` in both places.

## 3. Cloudflare

- Point the host name to the server or tunnel, with the proxy on.
- Set the SSL/TLS mode to **Full (strict)**, or Full when Traefik uses its own certificate.
- Turn on **Always Use HTTPS**, under SSL/TLS, Edge Certificates, so that nobody types a password over plain HTTP.
- Leave **WebSockets** on, under Network. The game needs them.

## 4. Start and update

```bash
docker compose pull
```

```bash
docker compose up -d
```

To install an update, set the new number in `PIGE_MOT_VERSION`, download the same Compose file again from that release, then run the same two commands. Keep `.env`. The settings are there, not in `compose.yaml`.

New database scripts run by themselves. Sessions and progress survive an update. The version at the bottom of the app shows which release is running.

If the app keeps restarting, `docker compose logs app` shows why. "The data service of the game does not answer correctly" means that the app cannot reach its `dab` service, or reaches another container instead.

## Updating from 0.3 to 0.4

Words no longer have a date: each player gets them in their own random order. Solved words, hints and coins are kept, and words that were scheduled for later join the game.

- With `ANTHROPIC_API_KEY`, `ANTHROPIC_MODEL` and `PIXABAY_API_KEY` set, the [robot](generator.md) starts adding words by itself, up to 10 tries a day. It is billed to your API account. `GENERATOR_DAILY_LIMIT=0` turns it off, and needs the new `compose.yaml`.
- For Google registration, [publish the Google app](google.md).
- To bring a set of words from another server, see [moving puzzles](bank.md).

## 5. Check

Behind Traefik and Cloudflare:

- The app opens over HTTPS from a phone that is not on the home network.
- A word can be played, which shows that WebSockets work.
- After a few minutes in another app, the game reconnects when you come back.
- After five wrong passwords from that phone, a computer on another network can still sign in. This shows that `TRUSTED_PROXIES` is right.
