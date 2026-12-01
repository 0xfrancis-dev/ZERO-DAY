# ZERO//DAY: Game Design Document

## 1. Vision

ZERO//DAY teaches how a security analyst thinks. The player investigates realistic but fictional incidents, separates real indicators from normal noise, and commits to a response whose consequences are shown honestly. It should be educational without feeling like a textbook.

**Pillars**
1. *Evidence before action.* The best score comes from understanding, not clicking.
2. *Normal looks weird sometimes.* Decoy evidence teaches that unusual is not the same as malicious.
3. *Every response has a cost.* Wrong decisions are explained, not just penalised.
4. *Safe and self-contained.* Everything is fictional.

**Audience:** cybersecurity beginners, students, technology enthusiasts and gamers curious about security.

## 2. Core loop

```
Briefing > Alert > Investigate > Review evidence (flag each item) > Threat analysis >
Decision (block / allow / isolate) > Consequences + score > Incident report > Next mission
```

Gates keep the loop honest: analysis needs at least one reviewed item, the decision console needs an analysis, and the analysis stays inconclusive until enough key indicators are confirmed.

## 3. Setting and narrative

NEXUS is a fictional company. The player is a newly assigned analyst. Characters:

- **Supervisor Elena Voss** briefs missions and sets the stakes.
- **Senior Analyst Marcus Hale** gives technical hints.
- **NIGHTJAR** is the unseen threat actor behind all five incidents.

The missions form one attack chain: stolen credentials (1), phishing infrastructure (2), malware foothold (3), internal reconnaissance from a compromised server (4), and privilege escalation using that server (5). Debriefs link each incident to the next.

## 4. Systems

### Evidence
Each mission has five items: three genuine indicators of compromise and two decoys. Items have a category, description, raw data, risk significance and an analyst note. The player marks each reviewed item **Suspicious** or **Benign**. The classification is final, after which the game reveals risk, type and the analyst note, and says whether the call was correct.

### Threat analysis
Built only from reviewed evidence. Confidence is the share of key indicators found. At 60% or more the analysis is conclusive, produces an assessed severity (one level higher if every indicator is found) and recommends a response. Below that it says INCONCLUSIVE and recommends nothing. Items wrongly flagged suspicious are called out as false positives.

### Decisions
| Decision | Meaning |
|---|---|
| Block Access | Deny and terminate access, block the source |
| Allow Access | Approve as legitimate |
| Isolate Device | Cut a device off the network |

Each mission defines an expected decision, an optional partial decision, and a text outcome and explanation for all three. Outcomes also set the dashboard: threat level, system status, network status and whether the alert is resolved.

### Scoring (100 points)
| Component | Points |
|---|---|
| Key evidence reviewed | 25 |
| Evidence classified correctly | 20 |
| Investigation completed (started 2, analysed 3) | 5 |
| Decision (correct 40, partial 20, incorrect 0) | 40 |
| Time efficiency (full marks within target, zero at 3x target) | 10 |
| Penalty for allowing a real threat | -15 |

Ratings: Excellent 90+, Good 75+, Satisfactory 60+, Needs Improvement 40+, Failed below. **A mission is passed with 70+ points and a non-incorrect decision**, which unlocks the next mission.

### Event log
Timestamped using a simulated SOC clock, newest first, de-duplicated, scrollable and kept until the next mission starts.

### Progression and saves
Missions unlock in order. Best score, rating, attempts and completion are stored per mission. Continue resumes at the first unlocked, unfinished mission. Progress can be reset after confirmation.

## 5. Presentation

**Palette:** dark navy, black, blue-grey, cyan and electric blue, with green for secure, yellow for warnings and red for critical. **Interface:** clean, high-contrast, one view at a time, subtle glow and fades. **Environment:** a dark SOC with server racks, monitors, wall displays and cyan lighting. **Audio:** ambient drones for menu and SOC, short synthesised cues for interaction, alerts, warnings and mission results.

## 6. Educational coverage

Authentication attacks and suspicious logins, phishing and link inspection, malware, persistence and beaconing, endpoint isolation, port scanning and lateral movement, privilege escalation and change management, incident response and containment.

## 7. Out of scope for this version

Animated 3D characters, voice acting, imported art assets, procedural missions, multiplayer, and gamepad or non-Windows support.
