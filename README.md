# Wizarr Invites for Jellyfin

Invite people to your Jellyfin with a link. You create the link in the Dashboard, and the person makes their own account through Wizarr's sign-up pages, shown on your Jellyfin address. **Wizarr itself never has to be exposed to the internet.**

```
Internet ──► Jellyfin (/invite/...) ──► private Docker network ──► Wizarr
```

- **Invite links:** `https://jellyfin.example.com/invite/j/ABC123`
- **Code entry page:** `https://jellyfin.example.com/invite`
- **Dashboard page:** **Wizarr Invites** in the dashboard's left-hand menu (also under Dashboard → Plugins), where you can create, list, copy and delete invites.

<p align="center">
  <img src="docs/screenshots/create-and-list-invites.png" width="720" alt="The Wizarr Invites dashboard page: the Invites tab with the form to create an invite, a newly created link to send, and the list of invites with Copy and Delete buttons">
<br><sub>Jellyfin 12.4, with example values</sub>
</p>

What people see when they open an invite link (Wizarr 2026.12.2):

<p align="center">
  <img src="docs/screenshots/invite-page.png" width="220" alt="The invite page: You've been invited, with the server's name, its libraries and an Accept Invitation button">
  <img src="docs/screenshots/create-account.png" width="185" alt="The sign-up form: username, email, password and invite code">
  <img src="docs/screenshots/setup-steps.png" width="220" alt="Wizarr's setup steps after joining, with a Next button">
</p>

**On this page:** [Run Wizarr privately](#1-run-wizarr-on-a-private-network-with-jellyfin) · [Install](#2-install-the-plugin) · [Configure](#3-configure) · [Create an invite](#create-an-invite) · [Sign-in page link](#4-optional-link-it-from-the-jellyfin-login-screen) · [App guide](#optional-show-your-app-guide-after-someone-joins) · [Restyle](#5-optional-restyle-the-invite-pages) · [Security](#security-what-this-adds-to-your-attack-surface) · [Troubleshooting](#troubleshooting)

Jellyfin only passes through Wizarr's invitee pages: the code page, the `/j/` links, the sign-up wizard, password reset and static files. Wizarr's admin panel, login, setup, settings and API are **not** reachable through `/invite`. Every other path returns 404. The dashboard page uses Wizarr's API from inside Jellyfin, and only Jellyfin admins can use it.

## 1. Run Wizarr on a private network with Jellyfin

```yaml
services:
  wizarr:
    container_name: wizarr
    image: ghcr.io/wizarrrr/wizarr:latest
    environment:
      - TRUST_PROXY_HEADERS=true   # lets Wizarr build its links under /invite
    volumes:
      - ./wizarr/database:/data/database
    networks: [media]
    restart: unless-stopped
    # No public port. To reach Wizarr's own admin UI from your LAN only, bind it to localhost or a LAN IP:
    # ports:
    #   - "127.0.0.1:5690:5690"

  jellyfin:
    # ...your existing jellyfin service...
    networks: [media]
    # Optional: supply the Wizarr key here instead of saving it in the plugin settings
    # environment:
    #   - WIZARR_API_KEY=${WIZARR_API_KEY}

networks:
  media:
```

Remove any reverse-proxy entry or router port-forward you had for Wizarr.

In Wizarr's admin UI (reached from your LAN, or temporarily through an SSH tunnel):
1. Add your Jellyfin server with URL `http://jellyfin:8096` and a Jellyfin API key.
2. Set that server's **External URL** to your public Jellyfin address, so the sign-up wizard shows new users the right address.
3. Create an API key under **Settings → API Keys**.

## 2. Install the plugin

### Recommended: from the plugin repository

1. In Jellyfin, open **Dashboard → Plugins → Repositories** (on older versions: **Plugins → Repositories** tab), click **+**, and add:
   - Name: `KyleRobi`
   - URL: `https://raw.githubusercontent.com/kylerobi/jellyfin-plugin-repo/main/manifest.json`
2. Open the plugin **Catalog**, find **Wizarr Invites** (under *General*), and install it.
3. Restart Jellyfin.

Updates then show up in the catalog like any other plugin's, and Jellyfin can install them automatically. Jellyfin checks each download against the checksum in the manifest before installing it.

This one repository lists all of my Jellyfin plugins, so you only add it once. If you already added this plugin's own repository (`https://raw.githubusercontent.com/kylerobi/jellyfin-plugin-wizarr/main/manifest.json`), it still works, but remove it after adding the shared one so the plugin isn't listed twice.

If you installed the plugin by hand before, delete the old `WizarrInvites_*` folder from Jellyfin's `plugins` folder first, so there's only one copy.

### By hand

Download `wizarr-invites_x.y.z.0.zip` from the [Releases](../../releases) page. The zip contains just the DLL, so unzip it into its own folder:

```sh
unzip wizarr-invites_1.0.1.0.zip -d "/path/to/jellyfin/config/plugins/Wizarr Invites_1.0.1.0"
docker restart jellyfin
```

Keep only one copy of the plugin in the `plugins` folder. Delete the old folder when you upgrade.

### Build it yourself

This needs only Docker:

```sh
./build.sh
```

This produces `dist/Jellyfin.Plugin.Wizarr.dll`. Copy it into a new folder under `plugins` (e.g. `Wizarr Invites_1.0.0.0`) and restart Jellyfin. Every push also builds a test zip, which you can find under the **Actions** tab → the run → *Artifacts*. Test builds are numbered `<latest release>.<100 + commit count>` (e.g. `1.0.3.123`), so Jellyfin prefers them over the installed release, and the next release replaces them.

Targets **Jellyfin 12** (.NET 10) only. Older Jellyfin versions (10.11 and earlier) aren't supported, and the plugin repository doesn't offer them a version.

### Publishing a release (maintainers)

Merge your changes into `main` first, and let the merge finish. Then either create a release on GitHub (**Releases → Draft a new release**, a new tag such as `v1.0.3`, target `main`, **Publish release**) or push a tag from the latest `main`:

```sh
git checkout main && git pull
git tag v1.0.3 && git push origin v1.0.3
```

The workflow builds the zip, attaches it to the release, checks the download, then adds the version to `manifest.json` and commits it to `main`. Jellyfin servers using the repository see the update on their next catalog refresh.

- Tags must look like `v1.2.3`, and each release needs a new version number.
- The tag must be the latest commit on `main`. If it isn't (for example, it was created just before a merge), the release job stops without touching the manifest. Delete that release and its tag, then create it again.
- Don't delete and recreate a release after the workflow has run: the zip is attached to the release that existed at the time, and a recreated release has no zip. If that happens, release a new version instead.
- If `main` has branch protection that blocks pushes, allow GitHub Actions to push or the manifest step will fail.

**Tabs and Menus:** Wizarr Invites is meant to run together with [Tabs and Menus](https://github.com/kylerobi/jellyfin-plugin-tabs-and-menus). If that plugin is missing, the settings page offers to install it; if you still have Custom Tabs, it offers to replace it and keeps your tabs and settings. Wizarr Invites works without it too.

## 3. Configure

Open **Wizarr Invites** in the dashboard's left-hand menu (or Dashboard → Plugins → **Wizarr Invites**), then the **Connection** tab:

| Setting | Example |
|---|---|
| Wizarr address | `http://wizarr:5690` |
| Public Jellyfin address (optional) | `https://jellyfin.example.com`, used for share links |
| Separate invite address (recommended) | `https://invite.example.com`, see below |
| API key | from Wizarr → Settings → API Keys. **Recommended:** leave blank and set `WIZARR_API_KEY` on the Jellyfin container, so the key isn't stored in Jellyfin's config files |

<p align="center">
  <img src="docs/screenshots/settings.png" width="800" alt="The plugin's settings page in the Jellyfin 12 dashboard, with Wizarr Invites in the left-hand menu and a successful connection test">
</p>

Press **Save and test**. Then open `https://jellyfin.example.com/invite` from outside your network to check the code page.

### Create an invite

On the **Invites** tab:

1. Choose how long the link works, and optionally how many days the account lasts.
2. Leave **Default libraries** ticked to use the ones set in Wizarr, or untick it to pick libraries for this invite.
3. Press **Create invite**, then **Copy**, and send the link. The person chooses their own username and password.

Unused invites are listed below the form, where you can copy a link again or delete it. Someone who has only the code can type it in at `/invite`:

<p align="center">
  <img src="docs/screenshots/enter-code.png" width="220" alt="The code page: Enter Code to Continue, with a box for the invitation code">
</p>

### Recommended: a separate invite address

By default Wizarr's pages are served on your Jellyfin address, so they share a browser origin with the Jellyfin web app, which keeps users' logins in browser storage. A bug in Wizarr's public pages could then reach those logins.

To isolate them, point a second hostname (e.g. `invite.example.com`) at the same Jellyfin server and enter it as **Separate invite address**. The plugin then serves `/invite` only on that hostname (other hosts get a 404 that names the right address), share links use it, and Wizarr builds its links from it.

- Your reverse proxy must pass the original `Host` header to Jellyfin (nginx: `proxy_set_header Host $host;`; Caddy and Traefik do this by default).
- Don't sign in to Jellyfin on the invite address. The isolation comes from no Jellyfin logins being stored for that origin.

The invite hostname must be reachable from the internet, just like your Jellyfin address, because invitees open it from outside. It only adds a second name for the same Jellyfin server: Wizarr still has no public port, and if ports 80/443 already reach your reverse proxy you don't need a new port-forward. You do need a DNS record and an HTTPS certificate for the new name.

Leave your existing Jellyfin proxy entry unchanged. Once the setting is saved, the plugin returns 404 for `/invite` on the main address. For the invite hostname, it's best to pass only `/invite` through and return 404 for everything else, so nobody can open the Jellyfin login page there. The examples below assume Jellyfin has no base URL. If it uses one (e.g. `/jellyfin`), use `/jellyfin/invite` instead of `/invite`.

#### Nginx Proxy Manager

Add a **new Proxy Host** for the invite hostname:

1. **Details:** Domain Names `invite.example.com`, Scheme `http`, Forward Hostname/IP the same as your Jellyfin proxy host (e.g. `jellyfin`), Forward Port `8096`. Turn on **Block Common Exploits**. Websockets Support isn't needed.
2. **SSL:** request a new Let's Encrypt certificate and turn on **Force SSL**.
3. **Advanced:** paste the following, which returns 404 for anything outside `/invite`:
   ```nginx
   location ~ ^/(?!invite(/|$)) {
       return 404;
   }
   ```
   Don't add a `location / { ... }` block here. Nginx Proxy Manager already generates one, and a second one stops nginx loading the config. With a base URL, use `^/(?!jellyfin/invite(/|$))`.

Nginx Proxy Manager already passes the original `Host` header, so there's nothing else to set.

#### Plain nginx

```nginx
server {
    listen 443 ssl;
    server_name invite.example.com;
    # ssl_certificate / ssl_certificate_key ...

    location /invite {
        proxy_pass http://jellyfin:8096;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }

    location / {
        return 404;
    }
}
```

`proxy_set_header Host $host;` is required. Without it the plugin can't recognise the invite hostname and returns 404.

#### Check it

- `https://invite.example.com/invite` shows Wizarr's "enter invite code" page.
- `https://invite.example.com/` returns 404.
- `https://jellyfin.example.com/invite` returns 404 and names the invite address.

## 4. (Optional) Link it from the Jellyfin login screen

On the plugin's **Sign-in and setup** tab, tick **Show an invite link on the sign-in page** and press **Save**. You can change the link text; it defaults to "Have an invite code? Join here".

<p align="center">
  <img src="docs/screenshots/login-screen.png" width="480" alt="The Jellyfin login screen with a &quot;Have an invite code? Join here&quot; link below the sign-in buttons">
</p>

The plugin adds the link to Dashboard → General → Branding → **Login disclaimer**, between two markers:

```html
<!-- wizarr-invites:start (managed by the Wizarr Invites plugin) -->
<a href="/invite" style="color:#00a4dc">Have an invite code? Join here</a>
<!-- wizarr-invites:end -->
```

- Anything else in the login disclaimer is left alone. Edit your own text outside the markers.
- The link points at the separate invite address when one is set, otherwise at `/invite` on whatever address the login page is opened on. It includes Jellyfin's base URL (e.g. `/jellyfin/invite`) automatically.
- The link is refreshed whenever you save the plugin settings and each time Jellyfin starts. If you delete it by hand while the box is ticked, it comes back on the next restart. Untick the box to remove it for good.
- **Before uninstalling the plugin**, untick the box and save. Otherwise the link stays on the login screen, pointing at a page that no longer exists.

To add the link by hand instead, leave the box unticked and paste the `<a ...>` line above into the login disclaimer yourself.

## (Optional) Show your app guide after someone joins

With the [Jellyfin App Guide](https://github.com/kylerobi/jellyfin-plugin-app-guide) plugin installed, **Sign-in and setup → After someone joins** can use its page, which has steps for each device:

- **Wizarr's steps, with app downloads opening the guide:** links to Jellyfin's download page open the guide.
- **The guide instead of Wizarr's steps:** people go straight to the guide once their account is made. Steps you show before joining stay. Invites to more than one server keep Wizarr's steps and last page.

<p align="center">
  <img src="docs/screenshots/sign-in-and-setup.png" width="800" alt="The Sign-in and setup tab: the sign-in page link, and After someone joins with The guide instead of Wizarr&#39;s steps chosen">
</p>

The choice is greyed out until App Guide is installed. If you remove App Guide later, invites go back to Wizarr's own steps.

## 5. (Optional) Restyle the invite pages

Jellyfin's own Custom CSS (Dashboard → General → Branding) doesn't reach the invite pages, because Wizarr draws them. Put CSS for them on the plugin's **Appearance** tab and press **Save and open the invite page**.

- The plugin serves it at `/invite/jellyfin-custom.css` and links it at the end of each invite page's `<head>`, after Wizarr's own styles, so your rules win.
- The quickest way to restyle everything is to set Wizarr's variables in an `html:root { }` block. The table below lists them; the Appearance tab has the same list, plus selectors for single parts such as the logo, the posters behind the box and the line under it.
- Wizarr has a light and a dark mode, picked from the visitor's device. A value set on `html:root` is used in both. For different colours in each, use `html:root:not(.dark)` and `html:root.dark`.
- `url(...)` paths are relative to `/invite/`, so `url('../Branding/Splashscreen?format=jpg')` shows Jellyfin's splash screen as the background. If invites have their own address that only passes on `/invite`, use your Jellyfin server's full address instead.
- Anyone who opens the invite page downloads this CSS, so don't put anything private in it.

| Variable | What it changes |
| --- | --- |
| `--c-canvas`, `--c-surface`, `--c-surface-2`, `--c-surface-3`, `--c-line` | page, box, inner panel, library tag and divider colours |
| `--c-fg`, `--c-fg-muted`, `--c-fg-subtle` | text, explanations and the hints in empty text boxes |
| `--c-accent-fill`, `--c-accent-fill-hover`, `--c-accent-text` | main buttons and finished steps, buttons under the mouse, links in the setup guide |
| `--c-field`, `--c-field-line`, `--c-ring` | text box background, border and the border while typing |
| `--c-danger` | error messages |
| `--radius-sheet`, `--radius-card`, `--radius-control` | corners of the box, the panels inside it, and buttons and text boxes |
| `--s-overlay`, `--font-sans` | shadow around the box, and the font |

These need Wizarr 2026.12.2 or newer, which redesigned the invite pages. On older versions only `--color-primary` and `--color-primary_hover` work, for the main colours. [examples/invite-pages.css](examples/invite-pages.css) is a complete example theme (dark, green pill buttons, Jellyfin's splash screen behind the box): paste it in and press **Save and open the invite page**.

## Custom CSS examples

The "Join here" link on the login screen sits in Jellyfin's login disclaimer, so Jellyfin's Custom CSS (Dashboard → General → Branding) styles it along with the rest of the sign-in box. [Jellyfin-CSS](https://github.com/kylerobi/Jellyfin-CSS) has an example theme, and [docs/account-requests-and-wizarr.md](https://github.com/kylerobi/Jellyfin-CSS/blob/main/docs/account-requests-and-wizarr.md) describes which parts Jellyfin's Custom CSS reaches. The `/invite` page is Wizarr's own; restyle it with the plugin's Custom CSS setting (step 5).

## Endpoints

| Path | Access | Purpose |
|---|---|---|
| `/invite` | public | Wizarr's "enter invite code" page |
| `/invite/j/{code}` | public | Invite link, then Wizarr's sign-up wizard |
| `/invite/wizard/…`, `/invite/join`, `/invite/static/…`, `/invite/reset/…` | public | Rest of the invitee flow |
| `/invite/jellyfin-custom.css` | public | The Custom CSS from the plugin settings (served by the plugin, not Wizarr) |
| `/InviteAdmin/Status`, `Servers`, `Libraries` | Jellyfin admin | Dashboard page |
| `GET/POST /InviteAdmin/Invitations`, `DELETE /InviteAdmin/Invitations/{id}` | Jellyfin admin | List / create / delete |

## How it works

Jellyfin forwards each allowed request to Wizarr and adds `X-Forwarded-Host`, `X-Forwarded-Proto`, `X-Forwarded-For` and `X-Forwarded-Prefix: /invite` headers. The host and scheme come from the configured invite or Jellyfin public address when one is set, not from the visitor's `Host` header. With `TRUST_PROXY_HEADERS=true`, Wizarr then builds all its links under `/invite` and rate-limits by the visitor's real IP. As a safety net, the plugin also:
- rewrites any root-relative links Wizarr hard-codes,
- rewrites redirect `Location` headers,
- scopes Wizarr's cookies to `/invite` and renames them with a `wizarr-` prefix; only those cookies are sent back to Wizarr, so cookies set by other apps on your domain never reach it,
- passes only an approved list of Wizarr's response headers (so Wizarr can't set HSTS, CORS or `Clear-Site-Data` on your Jellyfin address), and adds `X-Content-Type-Options: nosniff` and `Referrer-Policy: same-origin` if Wizarr doesn't,
- refuses paths with percent-encoding, `.`/`..` segments or empty segments, and blocks Wizarr's admin-only `/wizard/bundle-preview`.

The saved API key is never sent to the browser; the dashboard only sees whether one is saved.

Jellyfin login tokens are never forwarded to Wizarr.

## Compatibility

- **Required:** Jellyfin 12 or newer, and a running [Wizarr](https://github.com/wizarrrr/wizarr) server that Jellyfin can reach (for example on the same Docker network).
- **Optional plugins:** [Jellyfin App Guide](https://github.com/kylerobi/jellyfin-plugin-app-guide) (show its guide, or links to it, after someone joins). A separate public address for invites is optional but recommended. [Account Requests](https://github.com/kylerobi/jellyfin-plugin-account-requests) can import Wizarr's setup steps from an export file for its welcome guide.
- **Tested with:** Jellyfin 12.4 in Docker and Wizarr 2026.12.2 run from source (invite page, sign-up and the setup steps with Next), alone and together with every other plugin in the KyleRobi catalog at the time (12 plugins) and a test mail server. The invite-page Custom CSS has two variable sets: `--c-*` for Wizarr 2026.12.2 and newer, `--color-primary` for older Wizarr versions. Not tested: Wizarr behind a reverse proxy that rewrites paths, Jellyfin before 12.

## Security: what this adds to your attack surface

**Compared with exposing Wizarr directly, it's smaller.** The usual setup puts all of Wizarr on the internet: its admin login, first-run setup, settings and API. With this plugin none of those are reachable from outside, only the pages an invitee needs.

**Compared with having no public invites at all, it adds a bounded amount:**

- **Wizarr's invitee pages are public.** The code-entry page, invite links, sign-up wizard, password reset, and the poster and image endpoints can be reached by anyone. A bug in those parts of Wizarr is reachable from the internet. Invite codes can be guessed at; Wizarr rate-limits attempts per IP, and the plugin passes the real visitor IP through.
- **Plugin code runs inside Jellyfin.** The proxy's path checks, header and cookie handling and link rewriting run in Jellyfin's process, so a bug there is a bug in Jellyfin's internet-facing surface. The plugin keeps this small: only an allowlist of paths and response headers gets through.
- **Anonymous visitors can make Jellyfin do work.** Each `/invite` request opens a connection to Wizarr. The plugin doesn't cap how many there can be or the size of a sign-up upload; Jellyfin's default 30 MB request limit and a 30-second timeout apply. That's a way to put load on the server, not a way in.
- **Shared browser origin.** By default, invite pages run on the same browser origin as the Jellyfin web app, where users' logins are stored. A [separate invite address](#recommended-a-separate-invite-address) removes this.
- **Jellyfin holds a Wizarr API key.** If Jellyfin is compromised, the attacker can also manage Wizarr: create invites and see invite and user details.

The admin endpoints (`/InviteAdmin/*`) need a Jellyfin admin login. The login-screen link only edits text in Jellyfin's branding settings, so neither adds meaningful exposure.

**In short:** if Wizarr used to be reachable from the internet, this is a clear improvement. If it wasn't, you're adding Wizarr's invitee pages plus a small proxy, which is the minimum any public invite flow needs.

**To keep exposure low:**

- Use a [separate invite address](#recommended-a-separate-invite-address), and let your reverse proxy pass only `/invite` on it.
- Supply the API key with the `WIZARR_API_KEY` environment variable instead of saving it in the plugin, so it isn't stored in Jellyfin's config files.
- Keep Wizarr on a private Docker network with no public port, and keep both Wizarr and this plugin up to date.
- Delete unused invites, and give invite links an expiry.

## Troubleshooting

- **"The invite service is unavailable"**: Jellyfin can't reach Wizarr. Check that both containers share a network: `docker exec jellyfin curl -s http://wizarr:5690/health`.
- **Pages load without styling, or links jump to `/wizard` without `/invite`**: `TRUST_PROXY_HEADERS=true` is missing on the Wizarr container.
- **Clicking "Sign in"/"Admin" on a Wizarr page gives 404**: this is expected. Admin pages are blocked from the internet on purpose.
- **"Wizarr rejected the API key" in the dashboard page**: the API key is wrong or was deleted.
- **Next does nothing on the setup steps**: versions up to 2.1.0 don't work fully with Wizarr 2026.12.2. Update the plugin.
- **`/invite` returns 404 on your Jellyfin address**: a separate invite address is set, so invites only open there. The page names the right address.
- **Plugin doesn't appear in the catalog**: check that `https://raw.githubusercontent.com/kylerobi/jellyfin-plugin-repo/main/manifest.json` is listed in Dashboard → Plugins → Repositories, and that at least one release has been published.
- **Plugin doesn't appear**: check the Jellyfin logs. Usually this means the build doesn't match your Jellyfin version (see [Build it yourself](#build-it-yourself)).
