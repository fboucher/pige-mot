# Deploy behind Traefik and Cloudflare

`compose.deploy.yaml` connects the app to a Traefik that already runs on the server. Only the app joins Traefik's network. Data API Builder and PostgreSQL stay on their internal network, and no port is published.

## 1. Settings

In `.env` on the server, on top of the settings of [.env.example](../.env.example):

```dotenv
APP_HOST=pige-mot.example.com
TRAEFIK_NETWORK=traefik
# Traefik's HTTPS entry point (default: websecure).
TRAEFIK_ENTRYPOINT=websecure
TRUSTED_PROXIES=172.18.0.0/16,<Cloudflare's networks>
```

`TRUSTED_PROXIES` tells the app which addresses are proxies, so that it finds the player's real address behind them. List:

- the network of Traefik: `docker network inspect traefik --format '{{range .IPAM.Config}}{{.Subnet}} {{end}}'`
- the networks of Cloudflare, from <https://www.cloudflare.com/ips/>, IPv4 and IPv6

Without it, everyone seems to come from Traefik's address. One attacker could then block sign-in for the player, and Google sign-in fails because the app does not know it is on HTTPS.

## 2. Traefik

Traefik removes the forwarded headers of senders it does not trust. Give its HTTPS entry point the same Cloudflare networks, in its static configuration:

```yaml
entryPoints:
  websecure:
    address: ":443"
    forwardedHeaders:
      trustedIPs:
        - <Cloudflare's networks>
```

With a Cloudflare Tunnel, `cloudflared` connects to Traefik instead of Cloudflare's servers. Trust the address or network of `cloudflared` in both places.

If Traefik gets its certificates from a resolver, add the label `traefik.http.routers.pige-mot.tls.certresolver` to `compose.deploy.yaml`.

## 3. Cloudflare

- Point the host name to the server or tunnel, with the proxy on.
- Set the SSL/TLS mode to **Full (strict)**, or Full when Traefik uses its own certificate.
- Leave **WebSockets** on, under Network. The game needs them.

## 4. Start and update

Set up [backups](backup.md) first. Then choose a [release](https://github.com/fboucher/pige-mot/releases) and set its number in `.env`, without the "v":

```dotenv
PIGE_MOT_VERSION=0.2.0
```

Get the files of the same release. The Compose files and the database scripts come from there:

```bash
git fetch --tags
```

```bash
git checkout v0.2.0
```

Download the images from Docker Hub, then start everything:

```bash
docker compose -f compose.yaml -f compose.backup.yaml -f compose.deploy.yaml pull
```

```bash
docker compose -f compose.yaml -f compose.backup.yaml -f compose.deploy.yaml up -d --no-build
```

The same steps install an update. The version at the bottom of the app shows which release is running.

To run code that is not released yet, replace the last two commands with `up -d --build`.

New database scripts run by themselves. Sessions and progress survive an update.

## 5. Check

- The app opens over HTTPS from a phone that is not on the home network.
- A word can be played, which shows that WebSockets work.
- After a few minutes in another app, the game reconnects when you come back.
- After five wrong passwords from that phone, a computer on another network can still sign in. This shows that `TRUSTED_PROXIES` is right.
