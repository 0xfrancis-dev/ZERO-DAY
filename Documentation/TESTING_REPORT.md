# Testing Report

This report separates **what has been verified** from **what is still to do**. Nothing below is marked as passed unless someone actually ran it.

## 1. Environment

- Unity 2021.3.45f2 LTS, Windows
- Tested by: the developer (reported results only)
- Date of last update: (fill in)

## 2. Verified so far

| Item | Result | Source |
|---|---|---|
| Stage 1 scripts compile with no Console errors | Passed | Developer report |
| Mission data generates and validates (5 missions) | Passed | Developer report (Console: "validation passed") |
| EditMode unit tests (14) | Passed | Developer report after stage 1 |
| Stage 2 scripts, menu and SOC scenes open with no Console errors | Passed | Developer report |

> The `JsonFile` corrupt-file test was updated after its first run to expect the intentional warning. Re-run the Test Runner once more to confirm all 14 still pass.

## 3. Automated tests (14)

| Group | Tests |
|---|---|
| Scoring | perfect run scores 100 and Excellent; dangerous allow fails and is penalised; correct decision with minimal investigation does not pass; partial decision earns half points; very slow run loses all time points |
| Decisions and analysis | evaluator grades correct/partial/incorrect/none; one indicator is inconclusive; two of three is conclusive; full evidence escalates severity; wrongly flagged benign items are reported as false positives; no indicators gives low severity |
| Persistence | save round-trip with backup file; recovery from a corrupt save using the backup |
| Data | generated mission database passes validation (ignored until generated) |

## 4. Manual QA checklist (to be completed on a Unity machine)

Mark each row `PASS`, `FAIL` (with notes) or `N/A`. All rows start untested.

### Technical
| Check | Status | Notes |
|---|---|---|
| No missing script references in either scene | | |
| No runtime exceptions during a full playthrough | | |
| No missing materials (the room is not pink) | | |
| Scene transitions: menu to SOC, SOC to menu, replay, next mission | | |

### Main menu
| Check | Status | Notes |
|---|---|---|
| New Game starts mission 1 | | |
| Continue disabled with no save, works after progress | | |
| Mission Selection shows locks, status, best score | | |
| Locked missions cannot be started | | |
| Settings opens, closes, values persist after restart | | |
| Credits opens and closes | | |
| Exit closes the game | | |
| Button hover and click sounds | | |

### Player and world
| Check | Status | Notes |
|---|---|---|
| WASD, sprint, mouse look | | |
| Cannot walk through walls, desk or racks | | |
| Terminal prompt appears on the centre monitor and keyboard | | |
| Rack interaction toast and LED colour change with system status | | |
| Cursor locked in the room, free in the terminal and menus | | |
| Wall and desk monitors are readable | | |

### Mission flow (repeat for all five missions)
| Check | M1 | M2 | M3 | M4 | M5 |
|---|---|---|---|---|---|
| Mission starts and briefing shows | | | | | |
| BEGIN SHIFT fires the alert and log entry | | | | | |
| INVESTIGATE opens the investigation view | | | | | |
| Evidence review and classification work | | | | | |
| Analysis is inconclusive with 1 indicator, conclusive with 2+ | | | | | |
| Decision console is locked until analysis | | | | | |
| Expected decision scores as correct | | | | | |
| Partial decision (M2 to M5) scores as partial | | | | | |
| Allow produces the severe outcome and penalty | | | | | |
| Dashboard values change after the decision | | | | | |
| Score, rating and feedback are sensible | | | | | |
| Incident report shows timeline and exports to file | | | | | |
| Next mission unlocks only on a pass | | | | | |

### Interface
| Check | Status | Notes |
|---|---|---|
| 1920x1080 layout: no overlapping panels, no clipped text | | |
| 1366x768 and 2560x1440 layouts | | |
| Event log scrolls, newest first, no duplicates, toggles with L | | |
| Esc behaviour: closes terminal, pauses, closes dialogs | | |
| Reset progress asks for confirmation and works | | |

### Persistence
| Check | Status | Notes |
|---|---|---|
| Progress survives closing and reopening the game | | |
| Settings survive closing and reopening the game | | |
| Corrupt `progress.json` recovers from the `.bak` | | |

### Presentation and performance
| Check | Status | Notes |
|---|---|---|
| Lighting is atmospheric but readable | | |
| Ambience loops without a click | | |
| Steady frame rate on target hardware | | |
| Windows build launches outside the Editor | | |
| Built game plays all five missions | | |

## 5. Not yet produced

- Windows executable (`ZERO-DAY > Build Windows Player`)
- Screenshots and gameplay video (see SCREENSHOT_AND_VIDEO_GUIDE.md)
- Completed manual QA results above
