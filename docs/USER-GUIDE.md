# AgentPal User Guide

Complete illustrated guide for AgentPal 1.0.10 on Windows.

[简体中文：完整操作手册](USER-GUIDE.zh-CN.md) · [Overview](../README.md) · [Character customization](CHARACTER-CUSTOMIZATION.md)

AgentPal connects your existing Claude Code installation to animated Windows companions. You supply a working CLI, credentials and a reachable model service. Installation does not bundle a model or modify existing Claude configuration.

## Install and configure

![AgentPal setup version](images/manual-installer-version.en.png)

1. Close the old application. Run `agent-pal-1.0.10-Setup.exe`, choose a language and destination, then install.
2. Open **Default settings** from the companion or tray menu.
3. Under **Agents**, select global defaults or a companion and choose a Claude executable and JSON file.
4. Click **Apply** and test a normal conversation before scheduling tasks.

Use a Windows desktop with .NET Framework 4.x. Intranet deployments need their own CLI dependencies, credentials and model gateway. The optional Windows 11 x64 native menu extension uses the existing project preview signature; see [deployment requirements](NATIVE-MENUS.md). The installer does not have a commercial public code-signing identity.

![Settings](images/manual-default-settings.png)

**Apply** saves without closing. **OK** saves and closes. **Cancel** discards only changes since the last successful Apply. Switching companion profiles retains this window's drafts. Running processes keep their original configuration.

Executable and settings inheritance are independent: blank companion fields inherit global values; a blank global executable enables discovery, and blank global JSON uses Claude defaults. Invalid explicit paths report an error.

General controls language, startup, working directory and external-session monitoring. Agents holds CLI profiles. Appearance controls size, opacity, trails and reduced motion. Behavior holds proactive messages and roaming preferences. Quick tasks holds the editable default task preset.

## Folder quick tasks

### Interactive or native BG

Interactive mode remains the default. For a single companion, enable **Native BG** in the task input window to create a background job owned by that companion's CLI. The CLI must support `--bg` and `agents --json --all`; unsupported versions show an error instead of silently switching modes. The visible preset and command retain their line break.

Use the same CLI/profile with `claude agents --all` to find the job, or choose **Open conversation** in its AgentPal record to attach to the recorded native job. The creation terminal closes after successful dispatch; the native job continues. AgentPal records job/session IDs and lifecycle status while Claude owns the full dialogue. Restarting AgentPal restores monitoring. Profile snapshots stay in AgentPal's private state directory; original Claude settings are not modified.

### Automatic task index

Completed folder tasks receive an AI title and short summary through the **global default** Claude executable and settings, independently of the companion that ran the task. This uses the configured model service. In Run history, search titles, summaries, folder paths, task IDs, native job IDs or session IDs. **AI index** pauses/resumes automatic processing; **Regenerate summary** retries the selected task. Original transcripts remain available through the same record.

The local `quick-task-index` folder under AgentPal's state directory contains per-task summaries, `index.json` and `index.md`. IDs come from AgentPal's original records. The model cannot change IDs. Only completed tasks are summarized; unchanged evidence is cached. Failed summaries retain the original record, retry at bounded intervals, and can be retried manually. The summary worker disables tools, limits turns and uses a separate non-persistent session. It does not execute the historical prompt or modify personal Claude settings.

![Folder quick tasks](images/folder-task.png)

1. Open **Folder quick tasks** from the companion menu, directly below **Events and Agent collaboration**.
2. Add a named command, optionally prefill a prompt, and bind one companion or saved team by default. Enable **Multiple executors** before selecting more than one; existing multi-executor bindings keep this option enabled.
3. Companion rows show the effective executable and JSON **filenames**, including inherited defaults. Long names support scrolling and a tooltip.
4. Enable desktop/folder locations, then save and update the menu.
5. Right-click the target folder or background, choose the entry, verify the directory, and enter a task.

The input stays on top. Review or edit the visible task instructions above your prompt; both fields are sent directly to Claude as plain text, without a model-side JSON file-reading wrapper. Enter inserts a newline; Ctrl+Enter submits. Empty input cannot execute. Cancel launches nothing. Each submission starts an independent process/session with the selected profile.

The agent is instructed to show the goal, scope, directory, steps, deliverables, validation and uncertainties before executing. This is a model instruction, not a separate approval gate.

The Windows 11 native menu directly shows one entry and groups multiple entries. Compatibility entries generally appear under **Show more options**. Native registration requires a compatible system and trusted component.

## Skills, commands and input

![Local completion](images/manual-quick-completion.png)

Type `/` or a prefix. Up/Down selects; Tab or Enter accepts; Esc dismisses. When no candidates are open, Enter remains a newline. Ctrl+Enter submits.

The index reads user `skills/<folder>/SKILL.md`, user `commands/**/*.md`, and ancestor/current-project `.claude/skills` and `.claude/commands`. Skill frontmatter `name` takes precedence; nested `commands/dev/test.md` becomes `/dev:test`. Names are indexed without executing files.

The user root defaults to `%USERPROFILE%\.claude`. Process or selected-profile `env.CLAUDE_CONFIG_DIR` redirects it. Reopen the window after adding definitions.

This is local custom-definition completion, not a replica of all CLI features. Built-ins such as `/config` and `/resume`, plugins and remote sources remain native CLI features. A custom slash request is delegated through the native Skill tool; availability depends on CLI definitions and permissions, and missing skills should be reported.

Input preserves system IME state. Chinese, English, numbers and multiline text are supported. Completion and submit shortcuts leave active IME composition alone; commit the candidate first.

## Conversations and desktop controls

Double-click a companion to open input nearby. Chat uses bubbles and structured execution details, with history grouped by companion. Scheduled output stays separate.

Single-click the tray icon or right-click a companion for common controls. Show/hide is a shared toggle. Size and docked opacity live in Default settings. Editing tasks/settings pauses proactive movement. When docked, opening and dragging conversation windows preserves the companion position; windows are clamped to the monitor independently. External-session monitoring receives existing bridge events without installing global hooks.


### Stop a response

During an active managed reply, the send arrow changes to **■ Stop response**. Click it without entering text, or use the stop button at the top right of the compact preview. The status changes from Stopping to Stopped. Partial replies, unsent drafts and the conversation remain available; send another message to continue.

Cancellation is recorded as an **AgentPal** notice rather than a CLI failure. Stopping a proactive request does not generate a fallback answer. The **×** button only hides the window. Independently launched external CLI sessions must be stopped in their native window. Stopping does not undo file changes or other tool actions already completed.

![Stopped response](images/manual-conversation-stopped.png)

### Activity by companion

Use the portrait and name selector above the conversation to switch companions. Only that companion’s activity appears, with conversation and unread counts. Session rows and assistant bubbles show its portrait. Each conversation retains its draft; each companion remembers the last selected session. Updates from another companion do not switch the active conversation. Unassigned external CLI sessions remain in a separate group.

![Activity by companion](images/manual-activity-companions.png)

Setup displays the package version beneath the wordmark and in the title bar, matching the application version.

## Scheduling and native BG

![Compact scheduling with companion portraits](images/manual-compact-schedules.en.png)

Choose an owner, directory, prompt, recurrence, time, run mode and overlap policy. Recurrence includes daily, weekly, intervals, Monday–Friday, Saturday–Sunday, selected weekdays and intervals within selected weekdays. Tasks and reminders can be edited. Prior history retains the original owner. The task window aggregates all companions with avatars.

**Normal background output** runs under AgentPal and is read in its history. **Claude BG** uses native `--bg`, making the session discoverable by Claude Code. Choose Claude BG for this behavior. A successful dispatch closes its launch terminal but is not task completion.

AgentPal tracks scheduling, status, native IDs and startup failures, without polling the complete conversation. Claude Code owns the transcript. Use the same Windows user, executable and configuration:

```powershell
claude agents --all
claude attach <job-id>
```

For an explicit profile:

```powershell
& 'D:\Tools\Claude\claude.exe' --settings 'D:\Configs\planning.json' agents --all
& 'D:\Tools\Claude\claude.exe' --settings 'D:\Configs\planning.json' attach '<job-id>'
```

Run history also offers **Open native background session**. Input/permission waits stay running. Exiting AgentPal does not terminate detached jobs; restarting reconnects without redispatch. Unsupported CLI versions fail explicitly. See [official agent-view documentation](https://code.claude.com/docs/en/agent-view).

The computer must be awake and AgentPal running for local scheduling. Recovery uses the saved recurrence rules; test critical schedules on the target machine.

## Reminders, characters and collaboration

Create time-based reminders or countdowns, choose recurrence and edit existing items as needed. These do not wake a shut-down machine.

Companion management supports built-ins, pack/collection import, imported-character removal and resource refresh. Built-ins are protected; imports follow them in the list. The image wizard starts from front/left/right views, but natural motion still needs suitable layers or authored frames. Descriptions, trail colors and wing/platform artwork can be customized. See [character customization](CHARACTER-CUSTOMIZATION.md).

Agent collaboration is experimental. Define members, profiles, responsibilities, directories, tasks and dependencies. Independent steps can run concurrently under directory rules. Each submission is a separate batch. Failure handoffs follow configured rules. A total time limit of 0 means unlimited duration, not unlimited permission. Start with read-only tasks and supervise results.

## Troubleshooting and acceptance

| Issue | Check |
| --- | --- |
| Missing menu | Save/update the correct locations; check Show more options or native registration errors |
| No completion | Verify the config root, filenames and skill names; reopen the window; plugins/built-ins are outside this local index |
| IME candidate appears for English | Confirm composition or switch system input mode before completion |
| BG missing from CLI | Choose Claude BG and use the same user/executable/config; inspect dispatch errors and `agents --all` |
| Waiting for input | Attach and handle trust, permissions or questions |
| Task did not run | Check uptime, system clock, enabled state, weekdays and overlaps |
| Cancel did not undo an edit | Already applied settings persist; only later drafts are discarded |
| Connection refused | Test the same CLI/profile independently; inspect gateway, proxy, port and credentials |

Before relying on a deployment, test Apply/OK/Cancel, filename summaries, Unicode/space-containing directories, topmost behavior, completion, mixed IME input, task-overview output, native BG discovery/attach, and editing schedules/reminders.

Automated checks use isolated state and mock executables without model calls. Actual model output, the target IME and the intranet service still require acceptance on the destination machine.

## Startup progress

![Startup slices and actual loading stages](images/manual-startup.png)

Startup shows companion slices and completed initialization stages. Animation frames are cached on demand; no artificial minimum display time is added. CLI helper commands and an already-running instance do not show another startup screen.

## Quick-task and scheduled-run history

Select a command to view its definition; choose **Edit** before changing it. New commands open in edit mode. Use **Run history** for per-execution records, and **All tasks** to include other commands or retained records of deleted definitions.

![Quick-task history](images/manual-quick-history.png)

Screenshots use isolated mock CLI data.

The sidebar switches between runs; details retain the original companion, folder, CLI process and conversation. Tool calls, results, waits and errors use terminal-style formatting. Click the vertical **conversation navigation** ticks to jump to a turn or step; hover for a preview. **Jump to latest / Ctrl+End** resumes following. Scrolling up or clicking a tick preserves reading position during updates. **Ctrl+PageUp / Ctrl+PageDown** switches runs.

**Open conversation** activates the original CLI window while it is running, or resumes the original session ID after exit. It uses the original executable and private session settings. Ambiguous or unavailable running windows report a reason instead of starting a duplicate. Team history aggregates member output; further team interaction remains in Agent run history.

![Scheduled-run history](images/manual-scheduled-history.png)

Scheduled-run details share the same process display, navigation rail and latest control. New quick-task runs are recorded locally; earlier uncaptured runs are not reconstructed. Native CLI retains terminal input and permissions. Event collection uses a per-session overlay without changing original JSON or global hooks. Some tool output is bounded; open the native conversation for full details. Native BG remains status-only.

Opening **View activity** preserves edge-aligned companions and cancels pending roaming; only the conversation window is positioned.


## Windows Terminal scheduled runs

Visible scheduled tasks, native Background creation and Background attach use a separate Windows Terminal window (`wt.exe`). New tasks default to the native CLI interaction mode; it leaves input/output attached to the console. Legacy output modes keep their output semantics but also use Windows Terminal. Existing hidden/background-output tasks retain their mode. Install or enable Windows Terminal if it is missing; AgentPal reports an error rather than silently selecting the classic console. Each new window is independent of your existing Terminal tabs, and desktop targeting moves only its identified task window. No personal Claude or Terminal configuration file is changed.


## Startup and quick-task window controls

Startup displays the current build version and rotating feature summaries. Its progress reflects completed initialization stages; feature slides do not delay startup. In Quick tasks, Add/Delete/Edit share one row. Save and update is on the left of the bottom action row and Run history is on the right. The Pin button at the top-right keeps this window above other windows; click again to return to normal.


Folder quick tasks and resumed sessions use independent Windows Terminal windows. They retain live console input/output; CLI rendering is not reconstructed from captured text. Opening a running record restores its existing window, or flashes it if Windows prevents foreground activation. Your original Claude settings file remains unchanged.


## Quick-task presets and caption pin

Set the default preset in **Default settings → Quick tasks**. It can be empty. Apply saves without closing; Cancel discards changes since the last Apply. Each task request shows an editable copy. The preset and command are sent as one plain-text request with a single line break between them, preserving additional paragraphs. Native executables and standard npm Claude installations support this. Custom batch wrappers that cannot preserve multiline arguments report a configuration error; select a native Claude executable in that case.

The pin icon in settings and quick-task management is immediately left of the Minimize button. Click to pin or unpin that window. Install into your existing AgentPal directory after exiting the previous app, then confirm v1.0.10 on startup. A still-running older instance or a shortcut mapped to an older installation will retain its older console behavior.
