# Working on this repository

Jellyfin plugin (C#, `Jellyfin.Plugin.Wizarr/`) that proxies Wizarr's invite sign-up at `/invite` and manages invites from the Jellyfin dashboard. Targets Jellyfin 10.11 / .NET 9. See README.md for setup and behaviour.

## Test builds before pull requests

The maintainer installs and tests every plugin change on their own Jellyfin server **before** a pull request is opened:

1. Commit the change and push the working branch. **Don't open a PR yet.**
2. Wait for the `Build` workflow run for that push to finish green.
3. Give the maintainer:
   - the link to that workflow run (`https://github.com/<owner>/<repo>/actions/runs/<run id>`), where the build is under **Artifacts** as `wizarr-invites_<version>`
   - the version number it was built as (shown in the run's "Work out version" step)
   - what changed and what to test
4. Open the PR only after the maintainer confirms the build works. If they report a problem, fix it on the same branch and repeat.

Changes that can't affect the DLL (docs only, for example) don't need a test build. Say so and open the PR directly.

Test builds are numbered `<latest release>.<run number>` (e.g. `1.0.3.27`). That's newer than the installed release, so Jellyfin loads the test build, and older than the next release, which replaces it automatically.

To install a test build by hand: stop Jellyfin, unzip the artifact so `Jellyfin.Plugin.Wizarr.dll` sits in `plugins/Wizarr Invites_<version>/`, start Jellyfin, and check Dashboard → Plugins shows that version.

## Building and checking locally

- The cloud environment may only have the .NET 8 SDK and can't download CI artifacts. To compile-check, copy the project to a scratch folder, change `net9.0` to `net8.0` and `10.11.*` to `10.10.*` in the copy, and build there. Never commit those changes.
- CI (`.github/workflows/build.yml`) is the real .NET 9 / Jellyfin 10.11 build.
- For behaviour changes in the proxy, a small ASP.NET host with the plugin's controllers and a fake upstream (as in the sign-up form fix) catches problems that a compile doesn't.

## Releases

- Releases are made by the maintainer from GitHub, after the PR is merged: a new tag `vX.Y.Z` targeting the latest `main`.
- The release job refuses tags that aren't the latest commit on `main`, checks the uploaded zip, then commits the new version to `manifest.json` on `main`. Never edit `manifest.json` by hand except to remove a broken entry.
- A release's version can't be reused. If a release goes wrong, release the next version.
