# Nibbles redesign

`Nibbles-redesign.fig` is the editable OpenPencil design, containing the approved
1.2.0 screens and the approved revisions below, including the page 16 timer
adjustments implemented in 1.12.0. Open it in OpenPencil to
continue designing. `Nibbles-overview.png`, the screen overviews,
and `previews` provide quick references; `assets` contains the approved mascot,
recipe-photo references, app icon, and launch artwork.

The implementation is in `..\Nibbles` and `..\RecipeAPI`. It uses the warm
cream/forest palette, matching dark theme, chef-cat branding, paw ingredient
checks, a responsive recipe library, cooking tabs, and a three-section editor.
Wide Windows windows also show an editing rail and live cooking preview.
The bundled Open Sans fonts keep body text consistent across platforms; headings
use the platform's serif font (Georgia on Windows and Apple platforms).

There are **no source filters or source labels on recipe tiles**. Original-source
links are available on recipe details. The original pink paws are retained in
dark mode, with berry-coloured versions in light mode.
Cooking time is no longer displayed or editable. Existing `TimeToComplete`
metadata is retained only for lossless compatibility with stored recipes.

## Timer alarm and bottom-sheet adjustments - page 16, implemented in 1.12.0

The revised page 16 and [overview](previews/recipe-timers-overview.png) show
the three approved adjustments implemented in 1.12.0. Canvas review-status notes
record the design at approval; they do not describe the current app release.

- At expiry, enter **Alarm ringing** and repeat the alarm sound until the user
  presses **Stop alarm** in the tray, timer sheet or native alarm. Dismissing a
  sheet or notification does not acknowledge or silence it. Stop alarm is
  immediate and only affects that alarm; other timers remain independent.
- Hide the entire timer section when no timers exist, including in cook mode.
  Running, paused and ringing timers retain access; remove the tray after the
  final timer is stopped or acknowledged. Duration actions still create timers.
- Reuse the existing `AppDialogs` bottom-sheet component for creation,
  management and permission prompts, without a Close/X button. Outside tap,
  Back or Escape dismisses the sheet without stopping timers. Dismissing
  creation discards the unstarted draft. Preserve the shared responsive layout,
  safe areas, keyboard handling and accessibility.

Example **08 - Ringing alarm management** and its
[preview](previews/recipe-timers-ringing.png) show the explicit Stop alarm
action alongside another paused timer. Existing awake behaviour is unchanged.
Android uses looping alarm audio in a media-playback foreground service with
native Stop actions. Windows bundles a dedicated, self-contained alarm helper;
it observes the locally saved timer state and continues after the main app
closes. Atomic timer-file replacement remains safe while the helper reads it.
iOS explicitly offers a single background chime or foreground-only alarms;
its foreground audio loops until Stop. Mac Catalyst remains foreground-only.
Android/Windows native alarm behaviour was exercised; Apple changes were
type-checked, not device-tested.

## Recipe timers and screen awake - original behaviour shipped in 1.11.0

Page **16 - Recipe timers and screen awake** specifies multiple local timers
labelled by recipe, step and action, with completion notifications when the app
is in the background. The original approved design was implemented in 1.11.0;
the current overview includes the approved revisions above. The following records
the shipped behaviour, not those revisions. Timers are local to the device and
do not change recipe data.

Example **07 - Leave the recipe** shows the library with a running timer in a
fixed tray above Add recipe, labelled by its originating recipe and step.
The [away-from-recipe preview](previews/recipe-timers-away.png) shows the
countdown continuing, with Pause and Timers controls. Filters and searching
never hide the tray. Opening Timers manages timers without navigating away;
selecting a timer's recipe/step heading returns to that cooking step.
Viewing another recipe does not stop or relabel existing timers, and its details
also retain a compact Timers entry. Normal screen timeout resumes outside cook
mode. Completion here uses the finished tray and audible alert; background
completion uses the OS notification, subject to permissions and sound settings.

Compact clock-labelled buttons beneath timed steps preserve the original method
text and existing ingredient links. Exact durations prefill an editable value;
ranges require an explicit endpoint or custom value before starting. The range
mockup shows the state after choosing 10 minutes. Seconds, minutes, hours and
combined durations are supported; vague wording is never guessed. Repeated
instructions such as "5 minutes each side" use a timer that can be restarted for
the next repetition. Ingredient scaling never alters timer durations.

Timers run independently. The fixed tray on Ingredients and Method shows the
next timer due and opens the timer list. Pause freezes remaining time; Resume
continues it; Stop requires confirmation. Completion stays visible until Done
or Restart, without blocking cooking. A duration already running opens its
timer rather than creating a duplicate. Add timer offers an editable label and
duration, rejecting zero or invalid values.

Leaving cook mode does not stop timers; a library Timers entry remains available
while timers exist. Timer state persists locally, reconciling elapsed time on
return and schedule background alerts through the operating system. Request
notification permission when first starting a timer, not on app launch. Denial
or scheduling failure must show an actionable limitation, with settings,
explicitly starting without alerts, or Cancel. OS sound/Do Not Disturb settings,
force-stop, device shutdown and platform restrictions still apply.

Keep the screen awake automatically while cook mode is visible and foreground,
including both tabs and its timer sheets. Restore normal timeout on exit or
background, and re-enable on returning to cook mode. A running timer outside
cooking never keeps the screen awake. Existing source already contains awake
lifecycle logic; this design specifies the intended behaviour, not a claim of
new functionality. Foreground cooking, timer sheets, exit and background awake
flags were checked on the Android emulator.

Android uses exact alarms and a sound-enabled notification channel; notification
permission and Alarms & reminders access are requested through explicit settings
flows. Windows uses native scheduled toasts with the Windows notification
compatibility toolkit for unpackaged registration. Its transitive Drawing
dependency is pinned to a patched version. Native Android/Windows alert delivery,
timer controls, persistence and notification opening were exercised. iOS uses
local notification requests and retains its notification delegate; its backend
and shared UI were type-checked against the installed iOS reference pack, but
device behaviour and an iOS installer require a Mac. iOS permits at most 64
pending alerts; further requests show an explicit error. Mac Catalyst currently
offers explicitly labelled foreground-only timers.

## Compact search and details - page 15, implemented in 1.10.1

The two-column phone search example is the canonical layout: searching keeps
the same responsive column count, photo widths and title styling as browsing
(two columns on phones, three/four on wider windows). Match context remains
below the title. Only the active classification displays a check; switching
removes the previous check immediately, and clearing the library filter removes
all checks. Native button targets and centred label/check groups are retained.

Details keep Source, Start/Resume cooking, Scale and classification on one
horizontal row at Pixel 6 width. Source is a 48 px icon button; cooking and
Scale use compact horizontal padding, with 8 px gaps. Buttons retain 48 px
minimum heights. Unusually narrow widths, long scale values or enlarged text
can scroll horizontally rather than wrapping or shrinking touch targets.

## App icon background - page 04, implemented in 1.10.0

Restore the app icon's original **pastel yellow `#FFF6AB`**, sampled from the
pre-redesign icon in commit `a997404`, instead of peach/apricot `#F1C6A5`.
Keep the existing chef-cat artwork, scale, placement and mask-safe area.
Page **04 - Brand - Icon and launch** updates the opaque 1024 px master,
iOS rounded preview, Android circular preview and adaptive background, and
Windows small-icon preview. The icon colour is the same in light and dark mode.

The design icon master and Android background exports in `assets` are updated;
the [icon preview](previews/app-icon-1024.png) and
[brand colour review](previews/app-icon-yellow-background.png) show the change.
The app icon resource and generated Windows/Android icons now use this master;
the Android adaptive background explicitly uses the same yellow.
Splash/launch screens and the wider UI palette are unchanged.

## Recipe classifications - page 15, implemented in 1.10.0

Page **15 - Recipe classifications and filtering** designs one required
classification per recipe: **Mains**, **Sides**, **Sweets** or **Other**.
The approved design is implemented in the app and all existing recipes have
their reviewed assignments.

The library has four coloured pill bubbles directly below Search, in one row:
forest green for Mains, cornflower blue for Sides, berry pink for Sweets and
lavender for Other. Other includes drinks, standalone sauces, condiments and
preparation bases that do not fit the meal categories. A stronger
fill and check mark indicate the active filter, not colour alone. No selection
shows all recipes; selecting another bubble switches the single active filter,
and tapping the active bubble again clears it. The search query remains intact
and searches only the selected classification. Clearing search retains the
classification; returning from details retains both. No recipe or result counts
are shown. Empty results use the generic **No results** heading and Clear search
action. The gap below the classification row is 12 px before the recipe-section
header row, on phone and Windows. Search includes a Lucide Search icon;
Refresh uses a filled secondary-button surface with a centred Lucide RefreshCw
icon and label, retaining a 48 px target and 12 px spacing before the cards.
Routine instructional/helper text is removed from the library and editor
screens; the reclaimed space moves recipes and editor fields upward. Behaviour
notes outside the screen mockups are design handoff, not app UI.
Sides replaces the earlier brown/amber treatment: pale blue `#E0EDFF` with
`#4068AD` text when unselected, and `#4068AD` with white text when selected.
Dark mode uses `#253955` / `#BBD4FF` unselected and `#9CBFFA` / `#172F51`
selected.
Other uses pale lavender `#EAE4F5` / `#68508E` when unselected and `#68508E`
with white text when selected. Dark mode uses `#342B46` / `#D2C3EA`
unselected and `#C9B7E6` / `#302340` selected. Phone bubbles are compact
85 px-wide, 48 px-high targets with 8 px gaps in the 364 px content row;
the four labels remain centred. There is still no separate All bubble.
The Mains + "chicken" example includes a **Title match** on Creamy chicken and
an **Ingredient match** on Crispy bao buns, with "400g chicken thigh" as its
matched excerpt. Match context remains useful result content, not general
instructions or a result count.

Recipe details show a non-interactive classification badge immediately beside
Scale, using the same category tint. The compact source/cooking/scale row
remains; in 1.10.1 it no longer wraps, keeping all actions and the badge in one row. The details
photo crop and original paw controls are unchanged.

In the editor's Details section, **Classification \*** follows Recipe title,
before Source. New recipes have no default selection. Choose exactly one;
tapping the selected editor choice does not deselect it. Save requires a valid
classification as well as the existing required fields. Missing-value validation
opens Details, focuses the choice row and announces "Choose Mains, Sides, Sweets
or Other." Other is an explicit choice, not a default for missing selections.
Fetching/pasting source text preserves the chosen classification.
Changes remain draft-only until normal Save.
Source actions use an icon-labelled primary **Fetch** button (`Download`) and
a filled secondary **Paste source text** button (`ClipboardPaste`), side by
side with a 12 px gap. Both centre their icon-label pair and retain 48 px
minimum targets in light and dark themes.

The user confirmed that **all existing recipes must be classified before this
feature is released**, rather than leaving an unclassified backlog. Reviewed
assignments were applied to all 79 recipes in `BenBleh/rfiles` commit
`21d7adc5a0938fd166d8aef8a6c687713277cce9`: 56 Mains, 11 Sides,
8 Sweets and 4 Other. All other content and non-recipe files are preserved.
The [recipe classification review](Recipe-classification-review.md) retains
the approved two-column assignments. Mockup examples remain illustrative;
missing classifications in older caches remain readable, never silently
defaulted, and require an explicit choice before saving.

Light/dark phone states, an empty filtered search, Details, required/selected
editor states, validation, a Windows filter strip and behaviour handoff are
included, with an Other-selected dark library, an Other-selected Windows strip
and an Other badge variant beside Scale. Targets remain at least 48 px; labels
and icon-label pairs are centred.
On unusually narrow screens or enlarged text, allow horizontal scrolling of the
single filter row rather than wrapping it. Windows uses compact bubbles rather
than stretching them across the window. The boards are static, not interactive.
Existing Lucide navigation/actions, cooking and paw checkboxes remain unchanged.

Review previews:

- [Classification overview](previews/recipe-classifications-overview.png)
- [Library filtering and search](previews/recipe-classifications-library.png)
- [Classification beside Scale](previews/recipe-classifications-details.png)
- [Required editor choice and validation](previews/recipe-classifications-editor.png)

## UI polish - approved and implemented in 1.9.0

Page **14 - UI polish - Icons and image presentation** records the approved UI
changes, included in the private Windows/Android 1.9.0 packages. Earlier pages
remain historical references. These are editable static
states, not a clickable prototype; recipe counts and preview wording are
illustrative. Final decisions below supersede earlier alternatives on the boards.

**Review update (sections 01-04):** Lucide is approved. The library tagline is
removed, details keep their current centred crop, and the editor keeps its
uncropped preview without the Apify/draft informational labels. Cooking omits
the overall ingredient/group count. Sections 05-07 now annotate the final crop
decision; the contained-details comparison is a rejected alternative, not a
future implementation requirement.
Section 04 also removes the bottom Back to method button: the existing tabs
handle navigation, and the checklist viewport uses the recovered footer space.

**Library:** remove the routine GitHub connection label and its footer row,
and remove "Your recipes, ready to cook." Move Search and the recipe section
up rather than leaving a gap; give the reclaimed space to the recipe viewport.
Keep Refresh and Add recipe.
Phone and Windows use a content-sized Add recipe button with a 48 px minimum
target and 12 px footer spacing; the reclaimed space goes to the recipe viewport.
Do not hide actionable offline/read-only, refresh or search-index failures:
show conditional feedback below Search, with an appropriate retry action and
the actual failure message. Remove that feedback after recovery, reserving no
space in the healthy state. Retain transient search-indexing feedback.

**Icons:** use the already bundled **Lucide** font, approved in section 01,
rather than adding Material Symbols. The comparison board retains real vectors
from both families; Material is not selected.
Use the existing `IconFont` constants consistently instead of Unicode arrows,
plus signs and ellipses; do not mix families. Use 24 px navigation icons,
20 px inline icons, an 8 px label gap and at least 48 px touch targets.
Keep text on important, ambiguous and destructive actions, including Refresh,
Choose photo, Copy and Delete. Original recipe, Back, Close and More need
accessible names, keyboard focus and desktop tooltips; decorative glyphs must
not duplicate the spoken action label. Save uses the Lucide Save icon alongside
its text label on phone and Windows. Cancel and tabs need no added icon.
All buttons, including bottom-sheet actions, centre their contents horizontally
and vertically: centre an icon-and-label pair as a single unit with an 8 px gap,
not the label alone. Icon-only and text-only buttons are centred too. Search
fields, recipe text and choice lists are not buttons and retain their alignment.

**Section 03 controls:** make Original recipe an icon-only action beside
Start cooking and a compact Scale control, all on one row at normal text sizes.
Keep its 48 px target, accessible name and desktop tooltip. Move the tabs and
ingredients up, remove the redundant bottom Method button, and retain a compact
Copy ingredients footer with reduced padding. Method remains available through
the existing tabs. Preserve conditional Clear checked and dynamic Copy wording;
let actions reflow on narrow screens or with enlarged text instead of clipping.

**The paw checkbox is excluded from all icon changes.** The cooking mockup
copies the original checked/unchecked paw groups without redrawing or changing
their geometry, colours or contents. Preserve the existing light/dark paw
assets, interaction and accessibility semantics unchanged.

| Image location | Recommendation |
| --- | --- |
| Library cards | Keep `AspectFill` for quick scanning, with responsive 4:3 photo slots instead of idiom-specific fixed heights; retain two-line recipe titles and search matches/excerpts. |
| Recipe details | Retain the current centred `AspectFill` and existing heights: 220 px phone / 300 px tablet / 340 px desktop. Do not introduce the taller contained hero or the details full-photo viewer. |
| Editor photo | Use `AspectFit` within the existing 200 px bound, Choose photo and an editor-only local full-photo view. Remove the Apify and draft-change informational labels; draft-only persistence is unchanged. |
| Windows live preview | Use `AspectFit` within the existing 180 px image bound. |
| Cooking mode | Keep image-free and remove the overall "11 ingredients in 3 groups" summary. Individual group progress and the original paws remain unchanged. The editor's existing live preview is separate from the actual cooking page. |

Social covers often contain text near the edges. The review decision favours
the current compact, centred crop on details, while showing the whole image
in the editor. Website photos have no guaranteed ratio. The
section 05 crop comparison uses an existing approved portrait reference; the
separate 9:16 and 16:9 diagrams illustrate geometry, not additional imported assets.

Library cards retain stable slots and readable titles, with a neutral image
glyph behind the photo rather than a stretched mascot. The explicit loading/
failure copy in section 07 is illustrative; no new native decoder-state
tracking or provider retries were introduced. Preserve normalization, caching, import choices,
replacement confirmation, Save-only publishing and cooking/grouping behaviour.
Layouts must reflow for enlarged text, safe areas and keyboard navigation;
mockup coordinates are not fixed implementation constraints.

Review previews:

- [Lucide and Material Symbols comparison](previews/ui-polish-icons.png)
- [Library, light and dark](previews/ui-polish-library.png)
- [Details: retained centred crop](previews/ui-polish-details.png)
- [Editor, original paw checklist and crop comparison](previews/ui-polish-editor-images.png)
- [Windows library and editor](previews/ui-polish-windows.png)
- [Conditional feedback, image states and handoff](previews/ui-polish-handoff.png)

### Bottom-sheet actions - section 08, approved and implemented

The current `AppDialogs` sheets offer ingredient, group and method-step menus,
ingredient destinations and method-to-ingredient references. Section 08 adds
labelled Lucide examples without changing their actions or ordering:

| Action | Icon |
| --- | --- |
| Move up / Move down | `ArrowUp` / `ArrowDown` |
| Rename / Save name | `Pencil` / `Save` |
| Move to group / Move N ingredients / Create & move | `Move` |
| New group | `FolderPlus`, replacing the textual plus |
| Remove ingredient / Remove step / Remove heading | `Trash2`, with the existing explicit destructive label and confirmation behaviour |
| Show in ingredients (including both/all variants) | `List` |
| Back to method within the reference sheet | `ArrowLeft`; this dismisses the overlay and is not the redundant page-level button removed from section 04 |

Keep Cancel, OK, group/radio choices and ambiguous-reference choices text-only.
Scaling is a separate modal page, not an action sheet; its Half/Original/Double
presets need no decorative icons. Use 20 px glyphs, centred icon-and-label pairs,
an 8 px gap and at least 48 px rows. Retain labels, dynamic counts, unavailable
action filtering, keyboard/focus behaviour, scrolling,
safe areas and centred Windows presentation. Group-removal wording must remain
clear that ingredients are retained. The destination example illustrates icon
treatment only, not a replacement for the approved page 13 flow. No new ticks,
selection controls, duplicate Cancel buttons or paw changes are proposed.
Action rows have filled, 14 px rounded secondary-button surfaces (white in
light mode, dark canvas in dark mode), rather than bare label styling.
Remove actions use danger-red fills (`#A43632` light / `#723A35` dark) and white
icons and labels, separated from ordinary actions. Keep explicit wording:
Remove heading removes the heading, not its ingredients.
Use 12 px vertical gaps between related buttons, increasing to 20 px before
Remove and between Remove and Cancel. Keep 24 px side/bottom insets plus device
safe-area space; size sheets to content rather than leaving an oversized footer.
Reference and destination actions use the same 12 px related-action spacing.

[Bottom-sheet examples and action map](previews/ui-polish-bottom-sheets.png)

## Select and group ingredients - 1.8.0 test builds

Page **13 - Select and group ingredients** is the approved design for moving one
or many already-added ingredients into a new or existing group. The interaction
is implemented and included in the private 1.8.0 Android and Windows installers.
Focused regression tests and actual Windows/Android editor checks cover the
selection and move workflow. No stored recipes were changed during these checks.
Earlier editor boards remain historical references; this page extends their
ingredient-editing interaction. The editable boards are static states, not a
clickable prototype.

**Select** enters a temporary selection mode in Ingredients. Tap ingredient
rows across any groups; tap a selected row again to deselect it. **Cancel**
clears the selection and returns to normal editing. There are no separate
Clear or Select all controls. A count and a pinned **Move to group** action
support both one and multiple ingredients. Selection
does not edit ingredient wording or quantities; ordinary editing, menus,
adding/pasting, editor tabs and Save resume when selection ends.

Choose an existing group (or **Ingredients (no group)**), then explicitly move.
Alternatively, **+ New group** opens a name prompt and **Create & move** performs
both actions together. Blank and duplicate names have inline validation.
Cancel/back from the picker preserves selection without moving anything;
cancel/back from selection returns to normal editing. The name prompt's Back
returns to the picker without creating an empty group.

Existing destination rows keep their order; incoming rows append in their
current displayed order. Already-present rows stay put without duplication.
Empty source groups are retained, and only ordinary recipe **Save** persists
the draft. Updated groups are the only success feedback: no success banner,
toast or additional confirmation is shown after moving. Selection is temporary
and unrelated to cooking checks.
Phone light/dark, keyboard-safe name entry, a centered Windows picker,
empty-selection and duplicate-name states are included, with accessibility and
preservation rules on the handoff board.

Review previews:

- [Normal editing, single and multiple selection](previews/ingredient-selection-entry.png)
- [Existing destination, new group and result](previews/ingredient-selection-move.png)
- [Dark mobile and Windows](previews/ingredient-selection-platforms.png)
- [Interaction handoff and edge states](previews/ingredient-selection-handoff.png)

## Source fetching - 1.8.0 test builds

Page **12 - Source fetch** contains the approved design for the importer now
implemented in the app source and packaged for private testing in 1.7.0.
The 1.8.0 extension fills an empty cover-photo slot during the same Fetch action:
matched Recipe JSON-LD image then Open Graph preview for websites, matched
post/Reel preview for Instagram (first carousel item), and video cover for
TikTok. Existing photos stay unchanged. Image downloads retain address,
redirect, access-policy, size and cancellation limits; unsupported or blocked
images add a photo warning without discarding the recipe text. Native decoding
limits imported images to 16 megapixels and the resulting JPEG to a 1600-pixel
long edge. Only normal Save publishes the staged image.
Website photo imports were exercised on Windows and Android. The sampled social
image hosts restricted live downloads; those imports retained their caption text.
It uses the existing **Source field + Fetch
button**, then the existing Details / Ingredients / Method editor. The nine screen
states include phone light/dark layouts, Windows, partial results, pasted-text
fallback and replacement confirmation. An editable
handoff board records the interaction and preservation rules. These are static
state designs, not a functioning clickable prototype.

The lemon chicken recipe and example.com URL are illustrative design content,
not a claimed extraction result or a change to any saved recipe. Existing
released pages remain as references; this page proposes the new source-field
interaction without changing the 1.6.0 behaviour described below.

- Fetch happens only when pressed, never on typing or pasting. Source remains
  optional free text for manual recipes. Enable Fetch only for supported HTTPS
  URLs; website, Instagram and TikTok extraction is best-effort.
- Stage fetched or pasted content in memory. An empty new draft can be populated
  directly; any existing title, ingredient/group or method content requires
  **Replace recipe text?** after extraction succeeds. **Keep editing** preserves
  everything. Replacement explicitly covers those text fields, including missing
  fields; disclose any gaps before accepting a partial replacement. Preserve
  notes, photos, identity, edit baseline and hidden compatibility metadata.
- Loading offers cancellation and prevents conflicting input. Failure or
  cancellation never clears the draft; ignore late responses after cancellation.
  Restricted/unavailable sources offer pasted captions or recipe text, without
  login import, challenge bypass or automatic retries of blocked/rate-limited
  sources. Missing ingredients or instructions are not invented.
- Optional review stays in the normal editor with existing paste, add/group and photo
  controls. There is no fetched-text viewer, reference sheet or source-text pane.
  Pasted-text fallback is still an editable input when fetching fails.
  Replacement confirmation requires an explicit action.
- Imported content can be saved immediately when required fields are present.
  There is no review checkbox, acknowledgement or mandatory review step.
  Editing is optional; missing required title, ingredients or method still prevents Save.
  Only ordinary **Save** writes to GitHub. Keep existing conflict, uncertain-save
  and post-save navigation behaviour. A fetch-service failure alone must not
  disable ordinary manual editing/saving when GitHub is available.

Fetching and deterministic parsing run entirely inside the app in native C#.
No NAS/helper service, Python runtime, source-account login or paid provider is
required. Supported websites use Recipe JSON-LD; public Instagram/TikTok
captions are best-effort. Pasted source text uses the same local caption parser.
Access restrictions and unsupported formats fall back visibly to paste; caption
parsing and grouping are not a semantic-accuracy guarantee.
This implementation does not introduce AI, OCR, video
transcription, a share target or a cooking-time
control. The local research prototype remains separate from the app.

Preview references:

- [Full proposal overview](source-fetch-overview.png)
- [Source entry and fetching](previews/source-fetch-entry.png)
- [Details and ingredient review](previews/source-fetch-review.png)
- [Partial result / missing method](previews/source-fetch-partial.png)
- [Paste fallback, safe replacement and dark review](previews/source-fetch-fallback-replace.png)
- [Windows editor](previews/source-fetch-windows.png)
- [Interaction and implementation handoff](previews/source-fetch-handoff.png)

## Released 1.6.0 behaviour updates

The editable document now reflects incremental refresh, post-save navigation
and outside-tap sheet dismissal. Page **10 - Direct GitHub storage** includes
**13 / Nibbles 1.6.0 - Refresh, save & return**, an editable flow-diagram handoff.
See `previews/github-release-160-handoff.png`. These diagrams and annotations
describe behaviour; they are not extra instructional text in the app.

- Launch and pull-to-refresh check the branch commit. Unchanged content needs
  only that reference request; the first download uses a pinned archive.
  Later refreshes reuse verified unchanged local files, download added/changed
  content, omit removals and promote only a fully validated snapshot.
- Confirmed creates open the new recipe details and replace the editor.
  Confirmed edits return to the existing details page with saved content.
  Back returns to the library without duplicate pages. The same applies after
  **Check save** confirms an interrupted save; failures retain the editor.
- A confirmed save with failed cache refresh keeps the **Saved to GitHub**
  warning, then shows the saved in-memory details with refresh guidance.
- Tapping outside action, ingredient and whole-group sheets cancels them,
  including their centered Windows equivalents. Inside taps, blank sheet
  padding and scrolling do not dismiss. Confirmations and text-entry prompts
  continue to ignore outside taps; paste and scaling screens are unchanged.

Pages **09 - App-styled dialogs and menus** and **11 - Method ingredient links**
have matching dismissal notes. Their overviews and relevant handoff previews
have been refreshed. Earlier historical API/server boards remain superseded
by the direct-GitHub handoff.

## Method ingredient links

**Approved and implemented in 1.4.0.** Page **11 - Method ingredient links** contains
nine approved ingredient-link boards: cooking links, a single-ingredient sheet, ambiguous stock matches,
scaled amounts, single/multiple highlighted jumps, recipe-details links, a
wide-screen interaction illustration, and an implementation handoff.
See `ingredient-links-overview.png` and `previews/ingredient-links-*.png`.
The previews retain the approved design; annotation text is not app UI.

The example is **Creamy Chicken and bacon pasta soup**,
`a06fb70b-34da-4ed2-88ec-c1f2b592d2ea`. Its method mentions cream while the
ingredient line says thickened cream; chicken stock and chicken stock powder
make a useful ambiguity example. Existing ingredient spelling and units remain
unchanged in the mockups. Method excerpts illustrate the existing scrolling
layout, not reordered, rewritten or renumbered recipe data.

- Make confidently matched ingredient references underlined and tappable in
  both recipe details and cooking mode. On mobile, open an app-styled sheet
  showing the full ingredient line and its group heading when present.
  Keep the method visible behind it; dismissing restores the exact step/scroll.
- Match on-device using conservative whole-word/phrase rules, favouring longer
  names. Support controlled food-name variants such as flour / unbleached
  all-purpose flour, sugar / granulated sugar, butter / unsalted butter and
  cream / thickened cream. Broad flour references can offer both plain and
  self-raising flour. Do not match
  garlic separately inside garlic powder. When more than one line is plausible,
  display all candidates instead of guessing. Leave uncertain/unmatched text
  plain. Typos and aliases such as chicken vegeta require deliberate resolution,
  not unrestricted fuzzy matching or a cloud AI service.
- Interpret common quantity/unit variants without changing pasted text:
  tablespoon / tablespoons / tbsp / tbs, c / cup, gm / g and mls / ml.
  Handle recognised preparation words before or after food names, garlic
  cloves, and parenthetical weight conversions without losing the food name.
  Share leading-quantity interpretation with scaling while retaining its
  existing ambiguity checks and original unit display. Never automatically
  convert tablespoons into millilitres or silently rewrite recipe JSON.
- Show the current **displayed scaled amount**, labelled with its multiplier,
  and the original ingredient line. Preserve review/approximation markers and
  unchanged ambiguous ranges. Ingredient-list quantities are not necessarily
  the portion used in that step; never infer divided amounts or rewrite
  quantities already in the method. This is a behaviour rule, not explanatory
  text shown beneath the ingredients. Keep the sheets compact, with their
  actions directly below the ingredient card or matching lines.
- **Show in ingredients** switches the existing tab, reveals the first match
  and temporarily highlights all related rows. Do not filter, reorder, hide
  other ingredients or modify paw checks. **Back to step N** restores the
  originating method position. The multiple-match board compresses intervening
  rows for illustration only; implementation retains the complete list.
- Wide PC/tablet views keep both existing panes. A reference can reveal and
  highlight its matches in the visible ingredient pane without navigating away.
  Underlines, keyboard focus, accessible action labels and usable touch targets
  must distinguish links beyond colour; large-text sheets scroll while actions
  remain reachable.
- Everything works from the loaded recipe offline. No upload, recipe migration,
  automatic ingredient tagging, alias-management screen or new service is
  introduced by this design. Preserve cooking progress, checks, scaling,
  foreground keep-awake and existing numbered method layout.

The broader matching rules were released in 1.5.0. Page 11's handoff
and previews describe this behaviour; the screens and compact sheets are
unchanged apart from the 1.6.0 outside-tap dismissal behaviour. No alias-editing
UI or guessed connections are introduced. Ingredient/method corrections remain appropriate for unsupported
typos, brand substitutions and genuinely unclear references.

## Method ingredient group links

**Approved and released in 1.5.0.** Page **11 - Method ingredient links** also
contains panels **10-13** and the **14 / Group references** behaviour handoff.
See `previews/ingredient-group-links-review.png` for the four states and
`previews/ingredient-group-links-handoff.png` for the rules.
The existing approved ingredient-link designs remain in place.

The example is **Low Calorie KFC Popcorn Chicken**. Its method stays exactly
`Mix seasonings with flour`. Its 11 spice/herb
ingredient rows belong to a group named **Seasonings**, leaving
flour, baking powder, chicken, oil spray and egg outside that group.
This grouping was applied after separate recipe review.

- Match complete, explicitly named, non-empty groups locally, alongside existing
  ingredient references. Prefer longer whole-name matches; do not infer groups,
  invent synonyms or match automatically generated section headings.
- Tapping **seasonings** opens a sheet titled **Seasonings**, labelled
  **Ingredient group** with its member count. Its rows are all members of one
  collection, not alternative ingredient candidates. **flour** retains its
  normal ingredient lookup.
- Long member lists scroll with both actions kept visible. Panel 11 shows the
  first four members; panel 12 shows the last four at double scale, each with
  its displayed and original quantity. Keep pasted wording/units, review flags,
  approximation markers and cooking checks unchanged.
- **Show in ingredients** reveals the group heading and highlights the entire
  group, without filtering the full list. **Back to step 3** restores the method
  scroll. Panel 13 compresses rows to illustrate the complete highlighted group;
  implementation retains existing row spacing, paw controls and touch targets.
  Wide layouts reveal the group in the existing ingredients pane.
- If a phrase names both an ingredient and a group, or multiple groups, show
  clearly labelled choices rather than guessing or merging distinct references.
  Reuse existing group IDs/membership, accessibility and offline behaviour.

The approved group-reference behaviour is released alongside individual
ingredient links. Separately approved recipe grouping and method corrections
have been applied; unresolved report decisions remain separate from this
design. Matching itself never changes stored recipes or paste controls.

## Direct GitHub storage

**Approved and implemented in 1.3.0.** Page **10 - Direct GitHub storage** has
13 boards: eight phone states, two Windows examples, and three implementation
handoffs explicitly marked **design notes, not app UI**.
`github-storage-overview.png` and `previews/github-*.png` provide previews.
The design artifacts contain no credentials.

The app reads and writes **BenBleh/rfiles**, branch **main**, through
GitHub's HTTPS API instead of the home recipe API and file server. The user
chose a **personal build with no setup UI**: fix the endpoint, repository and
branch in the app, and inject a repository-scoped, fine-grained personal access
token **during packaging from a private build input**, never committed source.
The token needs **Contents: Read and write**, with access only to `rfiles`;
do not reuse the server deploy key or grant admin/workflow permissions.
Set its expiration to **No expiration**, as requested. If a GitHub policy blocks
that choice, report it rather than silently substituting an expiring token.
Non-expiring access can still be revoked or removed by GitHub, including after
a year of inactivity, so screen 06 remains an exceptional access-failure fallback.
There are no connection settings, account menu, token-entry or disconnect
screens. Launch opens the recipe box automatically.

**Accepted tradeoff:** a packaged token can be extracted from an APK or EXE,
even if the source repository is private or the app also uses secure storage.
The user explicitly selected this approach after that warning. Treat installers
as private, sensitive artifacts. Never put tokens in Git, recipe files, logs,
command output, URLs or design exports; no real token is used in this design.
Missing build credentials must fail packaging rather than produce a broken
installer or silently restore the home-API connection.

### UI and offline behaviour

- No setup steps or new header controls. On first launch, show the normal
  recipe-box loading state while downloading automatically. Existing cached
  recipes remain browsable whenever GitHub cannot be reached. If there is no
  usable cache, show the actual error and Retry, not a connection wizard.
- Offline remains **read only**: disable Add, hide Edit and prevent saves.
  Local search, cooking, same-day progress, checks, temporary scaling and
  copying displayed scaled ingredients continue to work. If connectivity is
  lost inside the editor, retain its current in-memory input, lock editing and
  saving, and allow reconnect or explicit discard. No offline write queue or
  automatic background upload is added.
- Rejected/expired/revoked credentials show **GitHub access needs updating**,
  keep cached recipes read only, and advise installing an updated Nibbles
  build. Rotating the token requires a new build/install, not an in-app form.
  Revoke a compromised token on GitHub, then privately rebuild with its
  replacement. Missing write permission, protected branches, rate limits and
  connectivity failures need accurate, distinct messages; not every denied
  request is an expired token. Never use a write probe during automatic launch.
- A conflict keeps edits in place. **Keep editing** is the safe default;
  **Discard edits & reload** explicitly abandons the draft and reloads the
  latest recipe. If the recipe was deleted, return to the refreshed library
  rather than silently recreate it. There is no force-overwrite action.
- An interrupted save with an unknown outcome uses **Check save** instead of
  blindly resending. A confirmed remote save followed by local-cache failure
  says **Saved to GitHub**, with refresh guidance, not "Could not save".
- Successful creates and edits open the saved recipe details, including after
  **Check save** confirms publication. Avoid duplicate details/editor pages on
  Back; refresh the library's saved title when returning.
- Existing app-themed dialogs, native photo/permission pickers and the
  no-backup-status-UI rule remain. No repository-switching, cache-mixing or
  account-management workflow is introduced.

### Conflict and publication contract

Keep the recipe's edit baseline: commit ID, recipe blob ID, current master-list
entry and relevant image blob IDs. Before **each** publication attempt, read
the latest branch and check both the recipe and **MasterList.csv**, plus any
photo being replaced. Additions must still have an unused UUID and no existing
index entry; do not overwrite an unrelated file on a create retry.

If the recipe or relevant image changed, block publication. If the index blob
changed only because another recipe was added/edited, rebuild from that latest
valid index and update only this recipe's entry, preserving everything else.
A changed/deleted/conflicting entry for this recipe is a visible conflict.
Malformed or duplicate index entries fail explicitly, not by dropping data.

Create the recipe JSON, index and changed photos in **one commit** based on the
latest tree. Publish with a **non-force, fast-forward-only branch update**.
This final check is essential: another device can commit after the precheck.
On a rejected race, re-read and revalidate with bounded retries; never force
push, erase unrelated changes or keep retrying indefinitely.

Keep the assigned UUID and minimal save-outcome metadata so a timed-out branch
update can be checked, including whether the intended commit appears in later
branch ancestry. This is outcome verification, not an offline upload queue.
Do not resend until the prior outcome is resolved; a previously accepted save
must not become a duplicate create or overwrite newer edits.

### API behaviour that must move into the app

The review covered the API controllers, file storage and validation, together
with app refresh/cache/search, editor saves and online-only editing.

| Existing behaviour | Direct-GitHub requirement |
| --- | --- |
| UUID JSON, `MasterList.csv`, photos and thumbnails | Preserve paths and schema; no recipe migration. Split index lines at the first comma so titles can contain commas. |
| Required title, ingredients and steps | Move normalization/validation into reusable client-side code before publication. Preserve title cleanup, legacy amount/unit fallback and zero-based step numbering. |
| Group IDs, order and references | Keep stable IDs, trimmed names, valid references and protection against erasing existing group metadata. |
| JPEG conversion and 120 x 120 thumbnail | Process on Windows, Android and iOS without Windows-only `System.Drawing`; retain cover/thumbnail paths and supported legacy step-image handling. |
| Original source, notes and legacy fields | Retain them, including hidden `TimeToComplete`; no new cooking-time UI. |
| Device-only checks/scaling/paths | Never serialize temporary amounts, paw checks or device paths into recipe JSON; do not leave image-upload base64 in persisted recipes. |
| Local cache, optional photos and search | Check the branch commit; reuse unchanged verified local files and fetch only added/changed content after the first archive. Omit removals, stage/validate at a pinned commit before promotion, retain the prior cache on failure and rebuild search. Missing photos use the chef-cat fallback. |
| Retry-safe saves and cache warnings | Preserve edits on failure, confirm remote publication before success, prevent duplicate UUID creates and distinguish remote success from cache failure. |

Before cutover, drain/reconcile the existing backup queue and verify GitHub
contains the latest local JSON, index and photos. Stop legacy API writes and
the backup worker during cutover to avoid competing writers. Do not remove
IIS sites, API source or support for other clients without separate approval.
Acceptance must verify real GitHub additions, edits and photo changes,
multi-device conflicts/races, uncertain-save recovery, read-only offline
behaviour and existing cooking/search/scaling/grouping/paste regressions.

This page supersedes home-server connection/save wording in 1.3.0.
The earlier approved/released pages below remain as historical handoffs.

## Approved app-styled dialogs and menus

**Approved and implemented in 1.2.2.** Page **09 - App-styled dialogs and menus**
contains 11 boards: eight phone examples, two Windows examples, and a behaviour
handoff. `dialogs-overview.png` shows the page; `previews/dialog-*.png` contains
the individual views.

Replace app-owned platform alerts, name prompts and action sheets with a shared
visual family: cream/forest palette, white or deep-green surfaces, serif titles,
Open Sans body text, rounded cards, dimmed app context and 48px action targets.
Light/dark examples cover discard changes, start fresh, add/rename group with
inline validation, group actions, destination selection, remove-heading
confirmation, changed-recipe review, and server-saved/cache-refresh warnings.
Ingredient and method-step action menus use the same menu treatment.

Phones use centered confirmations/prompts and bottom action sheets; Windows uses
centered width-limited overlays. Long text and option lists scroll without
hiding the actions. Retain context-dependent options and the existing outcomes.
Destructive actions have explicit labels and danger styling; safe actions remain
easy to find. Escape/Android Back cancels, focus stays inside the overlay and
returns to its invoking control, and outside taps never discard/reset/remove.
In 1.6.0, outside taps cancel action and ingredient sheets; inside taps and
scrolling do not dismiss them. Confirmations and name prompts still ignore
outside taps, preserving input and explicit destructive decisions.
Name fields retain input and show validation inline; keyboard and large-text
layouts must keep fields and actions reachable.

Paste ingredients and scaling retain their existing app-themed custom screens,
previews and workflows. OS photo/file pickers and permission dialogs remain
native. This update changes only the app, not the API or backup behaviour.
Board 11 is explicitly labelled as design notes, not content shown in the app.

## Next features: cooking, search, scaling and GitHub backup

The editable document now includes **13 feature boards** on these pages:

| OpenPencil page | Contents |
| --- | --- |
| 06 - Cooking mode and full-recipe search | Entry from recipe details, paw checklist, current scrolling numbered method in dark mode, resume session, matched search excerpts, no-match state, empty search with placeholder |
| 07 - Temporary recipe scaling | Multiplier and preview, uncertain-amount review, scaled checklist |
| 08 - Windows cooking and feature handoff | Side-by-side Windows cooking workspace, photo search results, and interaction/API design specification |

These pages are the approved reference for the **1.2.0 app/API features**. They
supersede the older browse/cooking interaction examples for these additions;
the existing editor, paste behavior, branding and no-cooking-time rule remain.
All new boards have matching PNGs in `previews`. The `feature-behaviour.png`
board contains the full interaction handoff. `cooking-search-overview.png` and
`scaling-overview.png` show the new Android flows at a glance.

### Approved revision: feedback from Windows 1.2.0

- Keep recipe photos visible in search-result tiles, with the title, matching
  section and excerpt below each photo. Updated **06 / 05** covers phones;
  new **08 / 03 - Windows - search results with photos** shows the desktop
  layout. Preview: `previews/windows-search-photos.png`.
- The user reports that an edited recipe reaches disk but is not committed or
  pushed to GitHub. This is an API/operations defect, not a request for backup
  UI. Investigation found a manual-edit safeguard had paused backups before
  the test recipe's pending edits were reverted. Reviewed obsolete jobs are
  preserved in a private recovery archive, not silently adopted or discarded.
  Acceptance uses a real update through the deployed API and confirms the
  resulting commit and updated recipe on the remote branch; startup or dry-run
  access checks alone are insufficient.

These revisions are approved for implementation. The earlier design pass changed
design artifacts only; backup recovery and a real API-to-GitHub verification are
separate implementation work.

### Dedicated cooking mode

- Start from recipe details. Keep the screen awake only while cooking is in the
  foreground; release the wake request on exit, backgrounding or loss of the
  active Windows cooking window. This happens without a visible
  "Screen stays awake" status label.
- Keep the current app's scrolling numbered method display: wrapping 17sp
  instructions, existing line spacing and step labels. There are no text-size
  controls, focused-step cards, previous/next-step buttons or new Finish action.
  Phones switch between Ingredients and Method without losing scroll position;
  Windows can show the same method list beside ingredients. Keep the original
  paw checks and accessible hit targets. Do not infer which ingredients belong
  to a method step.
- Omit the ingredient/group-count summary from the recipe cooking-entry view.
  Keep **Clear checked** in a fixed bottom action area outside the ingredient
  scroll view, with a minimum 48dp hit target. Show it only when at least one
  ingredient anywhere in the recipe is checked. It clears all recipe checks,
  then disappears; Back to method remains anchored without a layout jump.
  Unchecked ingredients use the original outline paw, never a plus/add icon.
- Save recipe ID/revision, selected tab, scroll positions, checks, multiplier
  and the device-local calendar date on the device, not in the recipe files.
  Offer Resume after leaving/restarting **only on that same local calendar day**,
  not for a rolling 24-hour window. On a return on a later day, discard stale
  cooking progress and use the normal Start cooking view at 1x with cleared
  checks and positions. Do not interrupt an active session at midnight.
  Same-day Start fresh asks before resetting progress. If the recipe changed,
  require review before resuming. Saved recipes remain usable offline.

### Search inside recipes

- Search titles, ingredient descriptions and group names, personal notes, and
  method instructions. Match case/accent-insensitively; every search word must
  occur somewhere in the same recipe.
- Use "Titles, ingredients, notes and method" as the empty search box's
  placeholder only. Once a query is entered, show the query without a separate
  search-scope helper line underneath. Keep a magnifying-glass search icon,
  never a paw. The empty-query view keeps the normal recipe library visible;
  `previews/search-empty.png` shows the full placeholder in the input.
- Rank title matches first, then ingredients, notes and method. Show matching
  excerpts and the relevant section; opening a result reveals that section.
  Keep the available recipe photo visible on each result tile, using the
  normal library's image treatment, with title and match details below it.
  Windows retains a responsive tile grid; photos are not replaced by excerpts.
  Do not show explanatory panels about excerpts/tapping or connecting to the
  home server to refresh. No source-filter chips or source labels are reintroduced.
- Search the recipe JSON available on the device through a local index,
  updated on refresh.
  Show indexing progress and cancel obsolete searches as typing continues.
  Do not infer which recipes are missing, report download-completeness counts,
  or claim the local collection is complete. Do not show an offline/device-search
  status banner: searching on the device is the normal behavior. No-match offers
  Clear search.
  Index errors retain the previous usable index and explain the actual error.

### Temporary recipe scaling

- Offer half, original, double and a custom positive finite multiplier.
  Preview changes before using them. The original recipe is never overwritten
  or saved to the API; selecting 1x restores original amounts.
- Multiply only confidently understood leading numeric amounts, including
  recognised decimals and fractions. Preserve units and wording; do not
  silently convert units. Keep original amounts accessible beside scaled ones.
- Leave unquantified, ambiguous, ranged or alternative amounts unchanged,
  visibly flagged for review. Indicate approximate rounding instead of silently
  reducing tiny amounts to zero.
- Method text, cooking temperatures and durations remain original. Display an
  advisory when cooking at a different multiplier, because instructions can
  contain quantities too. The design includes explicit uncertain-line review.

### API-managed GitHub backups; manual recovery

The user already manages `C:\rfiles` as a Git repository. The API automation
uses that **existing repository, remote and branch**, not a second backup store.
Recovery remains manual through GitHub/Git; there is no in-app history, restore,
repository-reset or undo-delete interface.
Backups are **API-only**: no app screens, navigation, status labels,
notifications or retry controls. Backup failures are operational matters for
the server owner, not messages to the app user.

- After successfully persisting a recipe change, durably queue its backup.
  Saving succeeds independently of GitHub availability. Internal backup jobs
  and server logs track progress. The queue survives API restarts without the app remaining
  open. Track all affected recipe JSON, image and index files; burst edits may
  be coalesced without dropping pending changes.
- A single worker serializes Git operations with API writes. Stage only
  validated API-owned changes. Existing manual edits or staged work must not
  be silently included or overwritten; pause when ownership cannot be verified.
  Do not use blanket `git add .`, force-push, reset, stash or automatic conflict
  resolution. Keep the existing manual Git workflow viable.
- Internally distinguish queued, committing, pushing, successfully pushed and
  action-needed states. Only a confirmed remote push counts as backed up.
  A local commit or queued write alone is not a remote backup.
- Verify the deployed save-to-backup path end to end: an actual API recipe
  update must reach disk, produce a scoped commit and appear on the configured
  GitHub branch under the IIS identity. Check durable jobs and server logs when
  a saved update does not commit or push. Do not treat a successful startup
  credential check or dry-run push as proof that recipe updates are backed up.
- Retry transient network failures with bounded backoff. Auth/permission
  problems, conflicting manual work and non-fast-forward rejections pause for
  server-side resolution. Retry uses existing commits and never resubmits the
  recipe save. Record last successful push, timestamp/timezone, pending jobs and
  failures in server logs or operational tooling; none is exposed in the app.
- Credentials belong to the server's IIS/service identity with scoped repository
  access, outside the app, public web root and recipe repository. Never expose
  credentials or arbitrary Git execution in the app. No new client-facing
  backup status/retry endpoints are needed. Resolve operational issues and
  trigger any manual retry through authorized server-side tooling.
- Recovery through Git must include any affected index and photos, followed by
  refresh in Nibbles. Unpushed changes are not guaranteed recoverable on GitHub.

Automation is disabled in checked-in defaults and enabled through private server
configuration; deployment and credential requirements are in the root README.
The design itself does not change recipe data or commit existing manual edits.

## Ingredient groups and existing data

Recipes retain their flat `Ingredients` array for compatibility. Optional
`IngredientGroups` contains `{ "Id": "...", "Name": "Marinade", "Order": 0 }`;
each ingredient has an optional `GroupId`. IDs remain stable when headings are
renamed or reordered. Free-text `FQIngrediantDescription` is preserved, including
unparsed amounts and units.

Existing JSON needs **no migration**. Recipes with no groups remain a plain list
without an invented heading. Ungrouped ingredients in a grouped recipe appear
under **Other ingredients**. No files in `C:\rfiles` were rewritten as part of
the redesign.

The editor supports adding and renaming groups, moving headings and ingredients
up/down, moving ingredients between groups, and removing headings while moving
all their ingredients to an explicitly selected destination. Per-group paste
accepts one ingredient per line, trims whitespace and leading list markers
(`-`, `*`, bullets, and en/em dashes), and ignores lines left empty. The same
cleaned wording appears in the required preview and is added on confirmation.
Appending keeps filled ingredients and removes empty rows only in the target
group (including the flat list); cancelling leaves everything unchanged.
It never replaces the existing list or guesses headings. Paw checks are local
to the device. Dedicated cooking mode saves same-day progress locally, never in
the recipe JSON.
Copy includes only checked ingredients, in visible group order, with headings
only for groups containing checked items. When a temporary scale is active, copy
the displayed scaled amounts, including any approximation marker. Quantities
flagged for manual review retain their original wording, just as on screen.
Returning to Original copies the original amounts again. Copying never changes
the saved recipe. This behaviour needs no new controls or layout changes.

The API validates titles, ingredient descriptions, method steps, group IDs and
references before writing. An older client can still read grouped recipes, but
attempting to edit one without its group metadata returns HTTP 409 rather than
silently deleting the groups. Flat recipes remain editable by older clients.

## Deploying

1. Back up the recipe storage as usual and publish the updated `RecipeAPI` to
   the existing Windows/IIS API site **before installing the updated app**.
   Keep the existing `RecipeFilePath` and file-server configuration.
2. Build/install Nibbles for the target platform. The existing home-network
   addresses remain `http://192.168.1.110:8080/` for the API and port `8081`
   for recipe files and photos.
3. Refresh the recipe box while connected. Downloaded JSON, photos, and an
   offline index are cached locally. Offline browsing/cooking remains available;
   offline recipes are read-only. Refresh reconnects and re-enables editing.

The app retains edits on save failure and requires an explicit retry. New
recipes supply a UUID so a timed-out create cannot create a second copy on retry.
If a retry reports that the first create reached the server, a further explicit
Save updates that same recipe. A successful server save followed by a cache
failure is reported separately, without asking the user to create another copy.

## Development checks

```powershell
dotnet test ..\RecipeAPI.Tests\RecipeAPI.Tests.csproj
dotnet build ..\Nibbles\Nibbles.csproj -f net10.0-android
dotnet build ..\Nibbles\Nibbles.csproj -f net10.0-windows10.0.19041.0
```

The tests exercise API HTTP responses, JSON round-trips, legacy data, grouping,
checked copying, paste parsing, safe heading removal, retry protection, index
updates, and photo uploads. To additionally read-check existing recipe files
without modifying them:

```powershell
$env:NIBBLES_COMPATIBILITY_RECIPES = 'C:\rfiles'
dotnet test ..\RecipeAPI.Tests\RecipeAPI.Tests.csproj
```

iOS device builds, signing, and launch-screen verification require a Mac/Xcode.
The live API/IIS deployment is not modified by these development checks.
