# GitHub and LinkedIn

## Repository setup

```bash
cd ZERO-DAY
git init
git add .
git commit -m "ZERO//DAY: complete source, mission data and documentation"
git branch -M main
git remote add origin https://github.com/0xfrancis-dev/ZERO-DAY.git
git push -u origin main
```

- A Unity-appropriate `.gitignore` is already included (it excludes `Library`, `Temp`, `Obj`, `Logs`, `Builds` and IDE files).
- Open the project in Unity once **before** your first commit so `.meta` files are generated, then commit them.
- Large binary builds do not belong in git: upload `ZERO-DAY.exe` (zipped from `Builds/Windows`) as a **GitHub Release** instead.
- Add a licence (for example MIT) if you want others to reuse the code.

**Suggested repository description:** First-person cybersecurity SOC simulation built in Unity and C#. Investigate fictional incidents, classify evidence, and respond.

**Suggested topics:** `unity`, `csharp`, `cybersecurity`, `game-development`, `simulation`, `educational-game`, `soc`, `incident-response`, `blue-team`, `portfolio`

## LinkedIn post template

> Excited to share **ZERO//DAY**, a first-person cybersecurity simulation I built in Unity and C#.
>
> You play a new analyst in a Security Operations Center: investigate an alert, review evidence (some of it deliberately normal activity that only *looks* suspicious), run a threat analysis, then choose to block, allow or isolate. Every decision has consequences and an explanation.
>
> Across five linked missions it covers phishing, suspicious logins, malware beaconing, network reconnaissance and privilege escalation, using entirely fictional data.
>
> Under the hood: a data-driven mission system with ScriptableObjects, an event-driven architecture, a crash-safe save system, unit-tested scoring and analysis logic, and an interface generated entirely from code.
>
> [Link to repo] [Link to video]
>
> #Cybersecurity #GameDev #Unity3D #CSharp #SOC #IncidentResponse

**Be accurate about scope:** describe it as a prototype/portfolio project. Mention that the environment uses primitives and placeholder audio if asked. Add the video and screenshots only after you have captured them.
