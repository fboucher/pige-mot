# Deploy behind Traefik and Cloudflare

A server needs two files in one directory: `compose.yaml` and `.env`. Everything else comes from Docker Hub.

[`deploy/compose.yaml`](../deploy/compose.yaml) runs the game and its [backups](backup.md), and connects the app to a Traefik that already runs on the server. Only the app joins Traefik's network. Data API Builder and PostgreSQL stay on their internal network, and no port is published.

## 1. Files and settings

On the server, create the directory and download the two files of the [release](https://github.com/fboucher/pige-mot/releases) to run:

```bash
mkdir pige-mot && cd pige-mot
```

```bash
curl -fsSL -o compose.yaml https://raw.githubusercontent.com/fboucher/pige-mot/v0.3.0/deploy/compose.yaml
```

```bash
curl -fsSL -o .env https://raw.githubusercontent.com/fboucher/pige-mot/v0.3.0/.env.example
```

In `.env`, change the passwords, then set these values:

```dotenv
PIGE_MOT_VERSION=0.3.0
APP_HOST=pige-mot.example.com
TRAEFIK_NETWORK=traefik
TRUSTED_PROXIES=172.18.0.0/16,<Cloudflare's networks>
# On a different disk than Docker. Create the directory first.
BACKUP_DIR=/mnt/backups/pige-mot
```

If they differ from the defaults, also set `TRAEFIK_ENTRYPOINT`, the HTTPS entry point of Traefik (`websecure`), and `TRAEFIK_CERTRESOLVER`, its certificate resolver (none).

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

## 3. Cloudflare

- Point the host name to the server or tunnel, with the proxy on.
- Set the SSL/TLS mode to **Full (strict)**, or Full when Traefik uses its own certificate.
- Leave **WebSockets** on, under Network. The game needs them.

## 4. Start and update

```bash
docker compose pull
```

```bash
docker compose up -d
```

To install an update, set the new number in `PIGE_MOT_VERSION`, download `compose.yaml` again from that release, then run the same two commands. Keep `.env`. All settings are there, so `compose.yaml` never needs an edit.

New database scripts run by themselves. Sessions and progress survive an update. The version at the bottom of the app shows which release is running.

## 5. Check

- The app opens over HTTPS from a phone that is not on the home network.
- A word can be played, which shows that WebSockets work.
- After a few minutes in another app, the game reconnects when you come back.
- After five wrong passwords from that phone, a computer on another network can still sign in. This shows that `TRUSTED_PROXIES` is right.
