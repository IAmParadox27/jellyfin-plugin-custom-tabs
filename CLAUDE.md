# Working on this repository

Jellyfin plugin (C#, `src/Jellyfin.Plugin.CustomTabs/`) that adds custom tabs to the Jellyfin web client. This fork releases **Jellyfin 12** builds; 10.x users use the original author's catalog. See README.md for setup and behaviour.

## Test builds before pull requests

The maintainer installs and tests every plugin change on their own Jellyfin server **before** a pull request is opened:

1. Commit the change and push the working branch. **Don't open a PR yet.**
2. Build a test zip (below) and send it to the maintainer as a file. Say:
   - the version number
   - what changed and what to test
   - how to install it
3. If sending a file isn't possible, give them the link to the branch's `Build` workflow run instead. The same build is under **Artifacts** there as `custom-tabs_<version>`.
4. Open the PR only after the maintainer confirms the build works. If they report a problem, fix it on the same branch and repeat.

Changes that can't affect the DLL (docs only, for example) don't need a test build. Say so and open the PR directly.

### Version numbers

Test builds are numbered `<latest release>.<100 + commit count>`, e.g. `1.0.3.123`. CI uses the same rule, so a commit gets the same number wherever it's built.
- It's newer than the installed release, so Jellyfin loads the test build.
- It's older than the next release, which replaces it automatically.

### Building the test zip

The plugin targets .NET 10. Install the SDK with `apt-get install -y dotnet-sdk-10.0` if `dotnet --list-sdks` doesn't show 10.x.

```sh
latest=$(git describe --tags --abbrev=0 --match 'v[0-9]*' 2>/dev/null); latest=${latest#v}; latest=${latest:-0.3.0}
IFS=. read -r a b c _ <<< "$latest"
V="$a.$b.$c.$((100 + $(git rev-list --count HEAD)))"
dotnet publish src/Jellyfin.Plugin.CustomTabs/Jellyfin.Plugin.CustomTabs.csproj -c Release -o <scratch>/dist -p:JellyfinVersion=12.0.0 \
  -p:Version=$V -p:AssemblyVersion=$V -p:FileVersion=$V
(cd <scratch>/dist && zip -X <scratch>/custom-tabs_$V-test.zip Jellyfin.Plugin.CustomTabs.dll Newtonsoft.Json.dll)
```

Build into a scratch folder, not the repository, and send the zip from a folder the maintainer can open.

To install a test build by hand:
1. Stop Jellyfin.
2. Unzip it so `Jellyfin.Plugin.CustomTabs.dll` sits in `plugins/Custom Tabs_<version>/`.
3. Start Jellyfin and check that Dashboard → Plugins shows that version.

## Checking compatibility

- CI (`.github/workflows/build.yml`) builds the released .NET 10 / Jellyfin 12 DLL. The manifest's `targetAbi` is `12.0.0.0`, so only Jellyfin 12+ servers are offered it.
- To check a newer Jellyfin 12.x, build against its `Jellyfin.Controller` package, or load the built DLL with that package's assemblies and force-compile every method (`RuntimeHelpers.PrepareMethod`) to surface missing types or members.
- The project also builds for 10.11 and 10.10.7 (`-p:JellyfinVersion=10.11.0` or `10.10.7`); keep those compiling so changes can go back to the original repository.

## Releases

- Releases are made by the maintainer from GitHub, after the PR is merged: a new tag `vX.Y.Z` targeting the latest `main`.
- Don't delete or recreate a release after the workflow has run: the zip is attached to the original release, so a recreated one has no download and Jellyfin fails to install it.
- The release job refuses tags that aren't the latest commit on `main`, checks the uploaded zip, then commits the new version to `manifest.json` on `main`. Never edit `manifest.json` by hand except to remove a broken entry.
- A release's version can't be reused. If a release goes wrong, release the next version.
