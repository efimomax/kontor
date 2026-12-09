# Releasing

Packages are published to nuget.org by `.github/workflows/release.yml` when a tag `v*` is pushed.
Publishing uses NuGet Trusted Publishing, so no API key is stored anywhere.

## One-time setup

1. nuget.org → sign in → your account menu → **Trusted Publishing** → **Create policy**:
   - Package owner: your nuget.org account
   - Repository owner: `efimomax`
   - Repository: `kontor`
   - Workflow file: `release.yml`
   - Environment: `nuget`
2. GitHub → repository **Settings → Environments** → create environment `nuget`
   (optionally add yourself as required reviewer, so every release waits for your approval).
3. GitHub → **Settings → Secrets and variables → Actions → Variables** → add `NUGET_USER`
   with your nuget.org user name (the name, not an API key).

## Every release

1. Update `CHANGELOG.md`.
2. Tag and push:

   ```bash
   git tag v0.1.0-preview.1
   git push origin v0.1.0-preview.1
   ```

A tag with a hyphen (`-preview.1`, `-rc.1`) becomes a NuGet prerelease and a GitHub pre-release.

Published versions cannot be deleted from nuget.org, only unlisted. Use preview versions until the
client has been checked against a live Lexware Office account.
