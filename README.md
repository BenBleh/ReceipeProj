# ReceipeProj
Vehicle to practice API creation and Agular/Typescript sites!

The approved Nibbles redesign, assets, ingredient-group schema, and deployment
notes are in [Design](Design/README.md).

## Repeating timer alarms and shared sheets (1.12.0 private builds)

Completed timers ring until **Stop alarm**, rather than playing a single chime.
Android uses an alarm-audio foreground service with native Stop actions;
Windows includes a small private alarm helper that continues after the main app
closes. Stopping one alarm leaves other timers running or ringing.
Sound volume, Do Not Disturb and platform force-stop/shutdown restrictions apply.

Timer creation and management now reuse the app's shared bottom sheets, with
outside-tap, Back and Escape dismissal and no Close button. Dismissal never
stops a timer or acknowledges an alarm. With no timers, the entire timer tray
is hidden, including in cooking. Paused timers remain accessible, and cook-mode
screen-awake behaviour is retained.

iOS explicitly offers a background notification chime or foreground-only mode;
continuous ringing is supported while the app is foreground, not promised in
the background on this build. Mac Catalyst remains foreground-only.

Private packages are in `artifacts\Nibbles\1.12.0`:
`Nibbles-1.12.0-Windows-x64-Setup.exe` and `Nibbles-1.12.0-Android.apk`
(Android version code 18, ARM64/x64, unchanged signing identity).
They contain private credentials and must not be uploaded publicly.

## Compact search and details (1.10.1 private builds)

Searching keeps the browsing grid's card widths and title sizes, including two
columns on phones. Classification switches show a check only on the current
selection. Details keep Source, cooking, Scale and classification on one compact
row; narrow widths or enlarged text can scroll the row instead of wrapping.

Private installers: `artifacts\Nibbles\1.10.1\Nibbles-1.10.1-Windows-x64-Setup.exe`
and `Nibbles-1.10.1-Android.apk` (version code 16, ARM64/x64).
These contain private credentials and must not be uploaded publicly.

## Recipe classifications and yellow icon (1.10.0 private builds)

Each recipe now requires **Mains**, **Sides**, **Sweets** or **Other**.
The coloured bubbles below Search filter the library; text search further
narrows that selection. Tapping the active bubble clears only the category.
Details show the classification beside Scale, and the editor requires an
explicit choice without guessing a default. Source fetching and pasting preserve
that choice. The library no longer displays recipe counts.

All 79 existing recipes received their approved classifications in
`BenBleh/rfiles` commit `21d7adc5a0938fd166d8aef8a6c687713277cce9`
(56 Mains, 11 Sides, 8 Sweets, 4 Other), preserving all other recipe content.
The app icon restores its original pastel-yellow background, `#FFF6AB`;
the chef-cat artwork and splash screen are unchanged.

Private installers are under `artifacts\Nibbles\1.10.0`:
`Nibbles-1.10.0-Windows-x64-Setup.exe` and `Nibbles-1.10.0-Android.apk`
(Android version code 15, ARM64/x64, existing signing identity).
These outputs contain private credentials and must not be uploaded publicly.
`SHA256SUMS.txt` records their integrity hashes.

## UI polish and social covers (1.9.0 private builds)

Page 14's approved UI is implemented: bundled Lucide action icons, centred
button contents, compact library/footer controls, and filled bottom-sheet
buttons with separated danger-red removal actions. The routine connection label
and library tagline are removed; actionable failures remain visible. Details
retain their centred photo crop and use one source/cooking/scale row. Tabs
replace redundant Method navigation. Editor previews show the full image and
offer a local full-photo view. The original paw checkboxes are unchanged.

The private Windows x64 installer and Android APK (version code 14, ARM64/x64)
are under `artifacts\Nibbles\1.9.0`. They include the Apify-backed Instagram and
TikTok importer below, with the existing Android signing identity retained.
These outputs contain private credentials and must not be uploaded publicly.
Older installer versions are retained.

## Ingredient selection (1.8.0 test builds)

The Ingredients editor now supports selecting one or many existing rows and
moving them to an existing or new group, with one Cancel action and no success
confirmation. Moves remain in the draft until normal Save. Included in the
private 1.8.0 Android and Windows installers, together with source-photo fetching.

## Nibbles direct GitHub storage (1.3.0)

Nibbles now downloads and saves recipes directly to the private
`BenBleh/rfiles` repository, branch `main`. It does not contact the home API or
file server and has no connection/setup screen. Downloaded recipes, photos,
search, cooking and scaling work offline, but adding, editing and saving do not.
An interrupted editor retains its in-memory draft until reconnection or discard;
there is no offline upload queue.

On launch and pull-to-refresh, the app checks GitHub's current commit. An unchanged
commit requires only the branch-reference request, with no recipe/photo downloads.
The first download uses a pinned repository archive. Subsequent refreshes compare
file revisions, copy unchanged verified files from the local cache, and download
only added or changed recipe JSON, photos and the master list when it changes.
Removed recipes/photos are omitted from the new local snapshot. All files are
validated before the snapshot replaces the previous cache; a failed refresh
retains the previous downloaded recipes in read-only mode.

Before saving, the app checks the recipe, its master-list entry and replaced
photos against the editor's original revision. Unrelated changes are preserved.
Recipe JSON, the latest merged `MasterList.csv` and changed JPEGs publish in one
non-force commit. Conflicts keep edits and offer explicit discard/reload.
An uncertain publication keeps a durable commit record and requires checking
the save outcome before resubmission. Local-cache failure after a confirmed
publication is reported as **Saved to GitHub**, not a failed save.
Successful additions and edits open the saved recipe's details, including after
checking an interrupted save. Editing returns to the existing details page;
adding replaces the editor with details, so Back returns to the recipe library.
If the post-save cache refresh fails, the saved in-memory recipe is still shown
with the existing cache-refresh warning; reconnect and refresh before going offline.
These refresh/navigation improvements and outside-tap sheet dismissal are
included in the 1.6.0 installer/APK.

### Private build input

Before any build or publish, set a local environment variable:

```powershell
$env:NIBBLES_GITHUB_TOKEN_FILE = 'C:\private\NibblesAccessToken.txt'
$env:NIBBLES_APIFY_TOKEN_FILE = 'C:\private\ApifyAccessToken.txt'
```

The GitHub file must contain only a fine-grained personal access token: resource owner
`BenBleh`, selected repository `rfiles`, **Contents: Read and write**, and
**No expiration**. Never commit this file. The build embeds it directly from
the external input and rejects missing or malformed credentials without
printing them; `-p:NibblesGitHubTokenFile=...` is also supported.
Use private build machines and avoid publishing build outputs/logs.

The Apify input must contain exactly one distinct `apify_api_...` token (a label
is allowed); `-p:NibblesApifyTokenFile=...` is also supported. Both inputs are
required for new builds and remain outside the repository. Apify access is sent
only in Authorization headers to `api.apify.com`, never to source websites,
CDNs or actor inputs. Replacing either embedded key requires rebuilding.

**The tokens can be extracted from the app. Keep APKs, Windows installers and
publish folders private.** Non-expiring tokens can still be revoked or removed
by GitHub; replacing one requires rebuilding and installing the app.
Do not upload these installers as public release assets.

The legacy API and its backup worker were reconciled with GitHub and paused
with the owner's approval during cutover, with automatic startup disabled.
IIS configuration, old recipe files and API source are retained. The old local
`C:\rfiles` checkout is no longer the live store: new saves update GitHub, not
that directory. Do not restart legacy writers against that stale checkout.
To roll back, first stop GitHub-backed clients, reconcile all JSON/index/photos
and the old outbox with the current GitHub branch, and only then re-enable the
API site/application pool. Do not reset or force-push over app changes.

iOS uses the same storage implementation and its native image encoder; building
and signing iOS still requires a Mac.

## On-device source fetching (1.9.0 private builds)

Instagram/TikTok now use the Apify-backed flow below. The older 1.8.0
installers retain the previous direct-social implementation.

In the existing recipe editor, enter a public HTTPS recipe website or
Instagram/TikTok post URL in **Source**, then press **Fetch**. Fetching and
deterministic parsing run inside the app. Websites are fetched directly;
Instagram/TikTok links are sent to Apify using the private build credential.
No backend we operate, Python installation, source-account login or paid AI is
required. Website Recipe JSON-LD and public
post captions are supported, not video/audio transcription.
Manual source text is still valid and does not trigger a request.

Results become editable title, ingredients/groups and method. Existing recipe
text requires explicit replacement confirmation; notes, any existing cover photo, source,
identity and edit baseline are preserved. Cancel, failure and **Keep editing**
leave the recipe unchanged. **Paste source text** offers the same local parsing
when automatic access is unavailable. Only normal **Save** writes to GitHub,
with existing required-field and conflict handling; there is no review checkbox
or fetched-text viewer.

Fetch also attempts a cover photo when none has been chosen. Websites prefer
the matched Recipe JSON-LD image, with an Open Graph preview fallback.
Instagram uses the exact matched post/Reel preview;
TikTok uses the exact matched video's cover. Social metadata is obtained through
platform-specific Apify actors; both use the same zero-retry stored-image
downloader. The app retrieves authenticated Apify storage bytes and checks the
manifest's source association, attempt count, size and SHA-256, never following
its arbitrary storage/CDN URL. Short TikTok links additionally require the actor
to echo the submitted link and return a consistent canonical video ID.
Public access is best-effort: blocked,
missing or unsupported images leave the recipe text usable and show a photo
warning. Existing photos are never replaced automatically. Images are downloaded,
decoded and converted locally to a bounded JPEG, staged in the editor and only
stored by normal Save; no expiring source-image URL is needed for offline use.

Social lookups require a verified non-paying Apify **Free** account and enough
remaining credit for their caps: up to $0.03 for one post's metadata, plus up to
$0.05 for an optional stored cover. Normal sampled costs are much smaller;
these caps are maximum run charges, not the expected cost. No paid-plan fallback,
video downloads, transcripts, related-video crawl, automatic submission retries
or provider rotation is enabled. Access/rate refusals stop Apify requests until
restart. Cancellation attempts to abort a known active run; already-started
work can still consume credit and remains bounded by its timeout and charge cap.
An interrupted submission is never automatically repeated. Apify's Free storage
is temporary (seven days on the tested account), so chosen images are copied into
recipe storage only through normal Save. Sending a public link to a provider
does not grant rights to the creator's image; respect source/creator permissions.

Social access and caption interpretation remain best-effort. Missing fields
are not invented, and apparently complete results can still need corrections.
Private/local addresses, oversized responses and excessive requests are refused;
restricted hosts are not automatically retried. iOS device validation requires
a Mac. Private 1.9.0 installers include the Apify integration, photo fetching,
ingredient selection and approved UI polish. Earlier bounded
Apify trials retrieved and visually verified two Instagram and two TikTok recipe
covers, recorded in `Design/AutoAddResearch/instagram-caption-research.md`.
Those samples do not guarantee availability for every post.

## Method ingredient links (1.4.0)

In recipe details and cooking mode, underlined ingredient references show the
full ingredient line without leaving your method. Mobile opens a compact themed
sheet; **Show in ingredients** highlights matching rows in the complete list,
with **Back to step N** returning to the original method scroll. Wide cooking
keeps both panes visible and reveals the related ingredient directly.

Matching works on-device and offline, preferring complete phrases and controlled
food-name variants such as flour / unbleached all-purpose flour, sugar /
granulated sugar and cream / thickened cream. Preparation before or after a
name, common quantity/unit abbreviations and parenthetical weight conversions
are interpreted without changing pasted text. Leading numeric quantity parsing
is shared with scaling, which still preserves original units and flags ambiguous
amounts. Broad references show every plausible candidate, while specific phrases
retain their distinctions. Chicken never means chicken stock, garlic never
means garlic powder, and butter never means peanut butter. Unknown brand aliases,
typos and uncertain matches remain plain text.
No manual linking, fuzzy AI matching or recipe migration is required. Improve
the recipe wording when a reference does not match.

Named, non-empty ingredient groups also link by their complete name. A group
sheet shows every member as one collection, with a scrollable list and scaled
and original quantities. **Show in ingredients** highlights the heading and
all members; wide cooking reveals them in the existing pane. If a phrase names
both an ingredient and a group, or several groups, labelled choices keep those
targets distinct. Group names are literal, not guessed synonyms or inferred
collections. The broader ingredient matching and group-reference extension are
included in 1.5.0. Matching itself never changes stored recipes.

The sheet uses current displayed scaled amounts, including review/approximation
markers, and shows the original line when scaled. These are ingredient-list
amounts, not inferred portions for a particular step. Method wording, quantities,
paw checks and saved JSON remain unchanged. Design annotations and the removed
instructional quantity disclaimers are not app UI.

## App dependency baseline (2 November 2026)

The app's direct NuGet dependencies use the latest stable versions reviewed:

| Package | Version |
| --- | --- |
| Microsoft.Maui.Controls / Essentials / Controls.Compatibility | 10.0.120 |
| CommunityToolkit.Maui | 15.0.1 |
| CommunityToolkit.Maui.Markup | 8.0.0 |
| CommunityToolkit.Mvvm | 8.4.2 (already current) |
| Microsoft.Extensions.Logging.Debug | 10.0.14 |
| AngleSharp (source importer) | 1.10.2 |

Test tooling uses Microsoft.NET.Test.Sdk 18.11.0, coverlet.collector 10.1.0,
xunit.runner.visualstudio 4.0.1 and xunit 2.9.3 (already current).
Framework-managed transitive packages retain MAUI's supported dependency graph;
in particular, do not independently upgrade Windows App SDK to 2.x for MAUI 10.
NuGet reports no known vulnerable packages in the app's resolved graph.
The retired API and historical web projects are not app dependencies and were
not upgraded as part of this change.

The .NET 10 target, installed SDK/workloads and minimum OS versions are unchanged.
Windows and Android builds and runtime regressions were checked with SDK 10.0.302;
iOS/MacCatalyst package restore is covered, but building and testing those targets
still requires a Mac.

## Legacy API setup (not required by Nibbles 1.3.0)

1.Install IIS
2. set up to host ASP sites
	https://learn.microsoft.com/en-us/aspnet/core/tutorials/publish-to-iis?view=aspnetcore-9.0&tabs=visual-studio
3.Add 2 websites
	1. I called it recipeAPI, must be http, and on port 8080
	2. I called it rfiles, must be port 8081
	
4.open ports
5.may need to add user permissions
6.Publish api to recipeAPI site
	I didn't need to do anything else for this to work this time
7.Copy over rfiles if you have them
	I enabled directory browsing, may not be nessicary
8. if end point url has changed, you may need to update the app

## Nibbles Android development

Open the `Nibbles` folder in VS Code with Microsoft's .NET MAUI extension enabled.
Select an Android emulator or device using `.NET MAUI: Select Android Device`, then
select the `.NET MAUI Android` launch configuration and press F5.
If prompted for a startup project, select `Nibbles`. The launch profile uses the
loaded startup project rather than a `${workspaceFolder}` project path, which the
MAUI extension tries to resolve before VS Code expands the variable.
The project uses Mono for Android; Meteor 10 requires .NET 11+ / CoreCLR and is not
compatible with this .NET 10 Mono debugging setup.

To build from PowerShell:

```powershell
Set-Location C:\Dev\ReceipeProj\Nibbles
dotnet build Nibbles.csproj -f net10.0-android -c Debug
```

If Android resource extraction fails with `XARLP7000`, stop active builds/debugging
and regenerate the intermediate resources:

```powershell
dotnet build Nibbles.csproj -f net10.0-android -c Debug -t:Rebuild
```

## Nibbles Windows debugging

Open the `Nibbles` folder in VS Code, select `.NET MAUI Windows` in Run and Debug,
and press F5. This builds and debugs the unpackaged Windows app in Debug mode.
If prompted, select `Nibbles` as the startup project and the Windows target.
The existing Android launch configuration is unchanged.

## Nibbles installable builds

Run these commands from the repository root with the private token-file
environment variable set. The current test build is 1.8.0, Android version code 13;
increment those values in `Nibbles.csproj` for future releases.

### Android APK

```powershell
dotnet publish .\Nibbles\Nibbles.csproj -f net10.0-android -p:TargetFrameworks=net10.0-android -c Release -p:AndroidPackageFormats=apk -p:EmbedAssembliesIntoApk=true -p:AndroidUseSharedRuntime=false -p:AndroidKeyStore=false -o .\artifacts\Nibbles\1.8.0\android
Copy-Item .\artifacts\Nibbles\1.8.0\android\com.companyname.nibbles-Signed.apk .\artifacts\Nibbles\1.8.0\Nibbles-1.8.0-Android.apk
```

This produces a standalone APK for ARM64 phones and x64 emulators, signed with
the existing .NET Android development key in
`%LOCALAPPDATA%\Xamarin\Mono for Android\debug.keystore`. Keep this key backed up:
Android updates must use the same signing certificate. This signing setup is for
personal sideloading, not Play Store distribution. Open the APK on the phone and
allow installation from that source if Android prompts.

### Windows setup EXE

Install the Inno Setup 6 compiler, then run (adjust the compiler path for a
per-user or portable installation):

```powershell
dotnet publish .\Nibbles\Nibbles.csproj -f net10.0-windows10.0.19041.0 -p:TargetFrameworks=net10.0-windows10.0.19041.0 -c Release -r win-x64 --self-contained true -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true
& 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe' /DAppVersion=1.8.0 .\Nibbles\Packaging\Nibbles.iss
```

The private installer is `artifacts\Nibbles\1.8.0\Nibbles-1.8.0-Windows-x64-Setup.exe`.
It supports 64-bit Windows 10 version 1809 or later, bundles .NET and the Windows
App SDK, and installs into `%LOCALAPPDATA%\Programs\Nibbles` without elevation.
It adds a Start menu shortcut, an optional desktop shortcut, and an uninstaller;
uninstalling does not delete cached recipes or settings. The installer is not
code-signed, so Windows may show an unknown-publisher warning.
The Windows publish command scopes restore to the Windows framework to avoid
applying its `win-x64` runtime identifier to the Android/iOS targets.

Both apps use GitHub over HTTPS; the home network and VPN are no longer required.

## App-styled dialogs

App-owned confirmations, group-name prompts and action menus share the approved
cream/forest styling in light and dark themes. Prompts validate names inline;
destructive actions remain explicit, and Back/Escape cancels. Tapping outside an
action or ingredient sheet cancels it; tapping inside does not dismiss it.
Confirmations and text-entry prompts still ignore outside taps.
Phone action menus use bottom sheets; Windows dialogs are centered and
width-limited. Long content scrolls separately from the action buttons, including
when the phone keyboard is open. Native photo pickers and permission prompts,
and the existing paste/scaling workflows, are unchanged. No API update is needed
for this release.

## Cooking, search and scaling

Start cooking from recipe details to use the foreground-only keep-awake view.
Windows shows ingredients and the existing numbered method side by side at wide
widths; phones retain separate tabs and scroll positions. Clear checked is fixed
outside the ingredient scroll area and is shown only when something is checked.
Progress is stored only on the device and can be resumed on the same local
calendar day. A later-day return starts fresh; actively cooking across midnight
is not interrupted. Changed recipes require review rather than restoring stale
ingredient indexes.

Search indexes the available recipe JSON after refresh, across titles,
ingredients/group names, notes and method. Every query term must occur in the
same recipe, ignoring case and accents. Results show excerpts and open the
matching section; an empty query keeps the normal library.
Search-result tiles retain the recipe image above the title and matching excerpt;
Windows uses a responsive grid and phones use full-width result cards.

Half, original, double and custom positive scaling are temporary display
changes. Review the original and scaled amounts before applying. Ambiguous,
ranged or unquantified quantities remain unchanged and flagged. The saved recipe
and method text, temperatures and durations are never scaled.

## API-only GitHub backup operations

`GitBackup` is disabled in the checked-in defaults. Enable it in the server's
private production configuration only after configuring the existing recipe
repository and a noninteractive GitHub credential for the IIS identity.
There are no backup endpoints, app indicators or notifications.

```json
"GitBackup": {
  "Enabled": true,
  "QueuePath": "C:\\ProgramData\\Nibbles\\BackupQueue",
  "GitExecutable": "C:\\Program Files\\Git\\cmd\\git.exe",
  "Remote": "origin",
  "Branch": "main"
}
```

Keep the queue and any credentials outside both IIS web roots and `C:\rfiles`.
Grant the API pool identity Modify access to the queue and recipe repository
(including `.git`), and only the credential access it needs. A repository-scoped
write deploy key can be used with server-only `SshCommand` and `UseGitHubSsh: true`;
the latter selects SSH transport for the existing GitHub HTTPS remote without
changing its saved URL. Provision trusted GitHub host keys separately and keep
strict host-key checking enabled. Never commit private keys or tokens.
At startup, a noninteractive dry-run push verifies the IIS identity's transport
without committing or uploading anything; its server-only result is recorded in
`access-check.json` in the private queue.

API writes durably record intended file fingerprints in a private outbox before
atomically persisting the affected JSON, images and CSV index. The worker checks
the completed write under the same lock, commits only verified API-owned paths,
then releases the write lock before pushing. GitHub outages do not block recipe
saves; pending jobs and committed-but-unpushed work survive restarts.

Unrelated unstaged manual files are left alone. Manual staged work, unpushed
manual commits, conflicting changes to owned paths, authentication failures and
non-fast-forward rejections pause backups with server logs and `paused.json` in
the private queue. Review/resolve the underlying condition and delete only that
pause marker to resume. Do not delete job files to retry, or reset/stash/force-push
the repository. Transient push failures use bounded exponential retry delays.
`last-success.json` is written only after a confirmed push; a local commit alone
is not a remote backup. Recovery remains manual through GitHub/Git, including
images and `MasterList.csv`, followed by an app refresh.

An edit that was already uncommitted before an API save is not silently adopted
as API-owned work. Review and commit/push that file before removing its pause
marker. If queued API edits were deliberately reverted instead, an administrator
must reconcile those jobs with the current files; retain reviewed obsolete jobs
and the pause record in a private recovery archive rather than deleting jobs to
force a retry. Never blanket-approve unrelated files or disable ownership checks.

Verify backups with a real update through the deployed API: check the worker's
new `last-success.json`, the matching commit on GitHub, the changed recipe
contents, and the absence of pending jobs. A successful startup/dry-run access
check does not exercise save-to-queue, commit, or completed backup.
