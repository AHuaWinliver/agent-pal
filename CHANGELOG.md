# Changelog

[简体中文](CHANGELOG.zh-CN.md)

## 1.0.10 — 2026-11-29

- Run folder quick tasks and scheduled native CLI sessions in independent Windows Terminal windows, with exact session resume and per-companion configuration.
- Customize the default task preset and send it with a single line break before the command.
- View tool progress and navigate quick-task and scheduled-task transcripts, with grouped companion conversations and explicit errors.
- Stop an owned reply, retain partial output, and keep unrelated Claude processes running.
- Apply settings without closing; use caption pin controls beside Minimize.
- Show startup version, real progress and concise feature slides; improve task management and installer presentation.

## 1.0.9 — 2026-11-27

- Visible scheduled tasks now open in an independent Windows Terminal window, including existing PowerShell-mode tasks.
- New scheduled tasks default to native Claude CLI interaction. Background creation and attach use Windows Terminal too.
- Preserve native console input/output, Unicode working folders, per-companion configuration, task history and desktop targeting.

## 1.0.8 — Trial

- Stop the current managed response from the conversation window or compact preview.
- Keep partial replies, drafts and a local cancellation notice; resume the same conversation afterward.
- Cancellation is limited to the owned CLI process and its tools, without ending unrelated sessions.

## 1.0.7 — Trial

- Separate activity conversations by companion, with portraits, unread counts and per-conversation draft restoration.
- Keep unassigned external CLI sessions in their own group.
- Show the installer version beside the brand and in the window title.

## 1.0.6 — Trial

- Quick commands open in view mode; choose Edit before making changes.
- Added per-run folder, companion and native CLI session history, live process updates and exact-session reopening.
- Quick and scheduled run details share CLI-style rendering, a conversation navigation rail and jump-to-latest controls.
- View activity preserves docked or edge-aligned companion positions.

## 1.0.5 — Trial

- Move Folder quick tasks to the companion/tray menu directly below event planning.

## 1.0.4 — Trial

- Faster startup through active-character validation and on-demand animation caches.
- Responsive startup artwork shows actual loading stages without an artificial delay.

## 1.0.3 — Trial

- Narrower scheduled-task window with reflowed controls and companion portraits instead of full-body artwork.

## 1.0.2 — Trial

- Folder tasks send the visible, editable instructions and task directly to Claude as plain text.
- Profile summaries use filenames without EXE/JSON prefixes.
- Opening or dragging a conversation leaves docked companions in place.

## 1.0.1 — Trial

- Folder task bindings show executable and settings filenames.
- Topmost task input includes local skill/command completion and composition-safe mixed-language input.
- Agents receive task-overview instructions before executing quick tasks.
- Apply saves default settings without closing; OK and Cancel retain distinct behavior.
- Native BG keeps conversations in Claude Code and synchronizes status only.
- Added bilingual companion user manuals.

## 1.0.0

[Release notes](docs/releases/1.0.0.md)

### Highlights

- **Right-click quick start:** assign work from the desktop or current folder using the selected companion's Claude executable and settings.
- **More companions and customization:** adds Wukong and Bailong, with character-pack and collection import, an image-based creation wizard and companion management.
- **Flexible scheduling:** choose weekdays, repeat at intervals and edit existing tasks or reminders.
- **Clearer conversations:** chat bubbles show structured replies, execution progress and errors, with history grouped by companion.
- **A unified AgentPal experience:** refreshed branding, installation, tray controls and everyday window interactions.

### Improvements and fixes

- More natural, consistent companion animation and more reliable display behavior.
- Improved task execution, status reporting, error feedback and history consistency.
- Installation, upgrades and uninstall preserve existing Claude configuration.
- Updated English/Chinese documentation and character-authoring guides.

### Agent collaboration (experimental)

Team tasks support dependencies, parallel execution and failure handoffs. This feature is still being refined; use it with supervision.


## Unreleased · Linux candidate

- Native X11 desktop for x64 and ARM64, with a separate glibc 2.17 compatibility candidate.
- Shared scheduling, owned terminal and native Background runs, Unicode chat, workshop handoffs, tray restoration and user installation.
- Shared route and travel timing, expressive motion, optional AI route batches, trails and external-character performances are under native validation.
- Linux target-kernel, TurboVNC, display scaling and real-CLI acceptance remain required before release. See docs/LINUX.en.md for evidence and limitations.

## 0.6.13 · Weekly schedules on Windows · 2026-11-14

- Choose a weekday for a weekly reminder and see the repeat day in the reminder list. Existing daily reminders keep their schedule.
- Make the repeat controls easier to find in Claude Code scheduled tasks. Weekly task rows show the weekday and time.

## 0.6.12 · Companion profiles and international setup · 2026-11-08

- Add English/Simplified Chinese UI switching, preserving user text and selections.
- Move infrequent options into a separate settings window with global and per-companion Claude executable/JSON configuration.
- Let scheduled tasks choose their execution companion. Aggregate all tasks with original avatars and preserve owner, directory and prompt snapshots in historical runs.
- Use the recorded companion's configuration when reconnecting to native Background; fail clearly for a missing configured executable.
- Add a selectable installation folder and four original animation previews, retaining current-user integration and upgrade checks.
- Make public documentation and introduction graphics English-first with Chinese navigation, including character authoring and pack guides.
- Expand isolated CLI, Unicode, task ownership, Background lifecycle, installer and locale regression coverage. Tests use fixtures, not paid model calls.

## 0.6.11 · Original character detail in the hall · 2026-11-07

- Render original transparent companion frames proportionally at workshop desks, retaining facial, hair and clothing detail.
- Correct failed-state frame counts so companions remain visible.

## 0.6.10 · Default settings and isolated task history · 2026-11-06

- Group infrequent settings and persist topmost/docked opacity.
- Add global and role-specific Claude JSON settings.
- Keep scheduled output in task run history, separate from regular chat; default new tasks to background execution.

## 0.6.9 · Drag-speed gait · 2026-11-05

- Estimate velocity from adjacent motion samples and advance gait from the animation clock.
- Smooth cadence changes while preserving the 24-phase cross-limb cycle and turn phase.
- Return to stance after a drag pause, with isolated regression tests.

## 0.6.8 · Responsive workshop hall · 2026-11-05

- Reflow workstations with window size and member count, preserving proportions and readable status.
- Add a resizable hall/detail divider and correct resized hit testing and scrolling.

## 0.6.7 · Spirit-artifact travel · 2026-11-04

- Mount character-specific vessels for long accumulated routes, with smooth takeoff/landing and actual sole anchors.
- Reuse local and AI routes without extra model requests; preserve cancellation and reduced-motion behavior.

## 0.6.6 · Anchored conversation placement · 2026-11-04

- Position conversations below their companion before first display, using the current monitor's work area.
- Adjust the pair for limited space and prevent recursive repositioning.

## 0.6.5 · Installed hall background · 2026-11-04

- Deploy, verify and back up scene resources and add an embedded Windows fallback.
- Add real isolated installation/repair checks.

## 0.6.4 · Remove face editing · 2026-11-04

- Remove face-shape editing and parameter application while retaining original characters and existing data.

## 0.6.3 · Linked chat-window dragging · 2026-11-04

- Move the companion with the conversation title area, preserving text selection and monitor bounds.

## 0.6.2 · Left/right conversation bubbles · 2026-11-04

- Add explicit user/assistant turns, avatars and bounded streaming updates with Unicode and selection preservation.

## 0.6.1 · Complementary role presets · 2026-11-04

- Add planning, implementation, independent review and validation presets with shared context and bounded handoffs.
- Include optional native Claude role definitions without automatically enabling Agent Teams.

## 0.6.0 · Workshop preview · 2026-11-04

- Add planned events, editable teams, dependency tasks, visible handoffs and a workshop hall.
- Face editing introduced in this development series was later removed.

## 0.5.0 · Open preview · 2026-10-21

- Introduce four original cultivation companions, transparent animation, file interactions, scheduled CLI work and character-specific reminders.
- Prepare source, artwork provenance, licensing, build tools and isolated tests for community contributions.

Detailed historical Chinese notes remain in the linked translation. Development snapshots are not a guarantee that every listed feature appeared in an already published installer.
