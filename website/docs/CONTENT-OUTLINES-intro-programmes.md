# Content outlines: two introductory programmes (draft for owner review)

**Status:** outlines only. No lesson text, questions or seed data have been written or loaded, and nothing here is implemented (the Academy tables await schema approval, see `PROPOSAL-academy-schema.md`).
**Programmes** (both already exist as starter rows in `AcademySeeder`; both beginner level):
1. `cybersecurity-foundations` — **Cybersecurity Foundations**
2. `linux-command-line` — **Linux and Command Line**

## Alignment with the ZERO//DAY vision
- **Story fit:** each programme is framed as NEXUS Security trainee onboarding with Maya Okafor as mentor (the vision names her as the mentor). Lessons use fictional organisations, hosts, users and incidents only. No plot beyond the vision's Act and incident names is invented here.
- **Game fit:** Foundations prepares the player for the first game incidents (UNKNOWN LOGIN, PERFECT EMAIL); Linux prepares them for the simulated terminal. Game missions stay separate: completing a programme never grants game rewards by itself, and game results never complete lessons (server rules decide, see schema proposal section 3).
- **Safety:** defensive and investigative content only. Every hands-on activity runs in the fictional simulation or as read-only examples. No instructions for attacking, scanning or accessing real systems; where attacks are explained (brute force, phishing) it is to recognise and respond to them. Legal and ethical module included.
- **Honesty:** certificates for these programmes are ZERO//DAY platform-issued learning credentials; lessons and the certificate page must say so and make no accreditation claim.
- **Compatibility with the shared contract:** these map onto `courses`, `course_modules`, `lessons`, `assessments` and the existing `certificates.programme_key = courses.certificate_key` rule. Nothing new in `/shared`.

## Conventions used below
Lesson kinds: **R** reading, **G** guided exercise (simulated, step by step with hints), **K** knowledge check (short server-scored quiz). Minutes are estimates for planning. Each course ends with a final assessment (pass mark 70 percent, up to 3 attempts, matching the existing seeded settings). Placeholder sample questions in the current seeder must be replaced by reviewed questions before any certificate is presented as meaningful.

---
## Programme 1: Cybersecurity Foundations
**Audience:** complete beginners (students, career changers, gamers). **Prerequisites:** none. **Estimated total:** about 5 hours 30 minutes.
**Learning outcomes:** explain core security ideas (assets, threats, vulnerabilities, risk, confidentiality, integrity, availability); recognise common account attacks and phishing; read a simple authentication log and spot anomalies; describe sensible first steps and escalation in a security incident; explain responsible and legal conduct for security work.
**Skills tagged on the certificate (matches seeded data):** Threat and risk basics; Authentication and access control; Reading simple logs; Incident triage.

### Module 1: Welcome to NEXUS Security (about 60 min)
| # | Lesson | Kind | Min | Objective |
|---|---|---|---|---|
| 1.1 | What security teams actually do | R | 10 | Describe the roles in a security operations team and where a trainee fits |
| 1.2 | Assets, threats, vulnerabilities and risk | R | 15 | Define each term and give a fictional-company example of each |
| 1.3 | Confidentiality, integrity, availability | R | 15 | Match real-world incidents (fictional) to the CIA property affected |
| 1.4 | Spot the risk: the NEXUS front office | G | 10 | Identify risks in a described fictional office scenario |
| 1.5 | Module check | K | 10 | 6 questions |

### Module 2: Identity and access (about 70 min)
| 2.1 | Passwords, passphrases and password managers | R | 12 | Explain why length and uniqueness matter; use a manager safely |
| 2.2 | Multi-factor authentication | R | 12 | Compare factors; explain MFA limits (fatigue, phishing) |
| 2.3 | Least privilege and access reviews | R | 12 | Apply least privilege to a role table |
| 2.4 | How account attacks look: brute force and credential reuse | R | 14 | Recognise the signs in a log; link to the game incident UNKNOWN LOGIN (no attack technique detail) |
| 2.5 | Guided exercise: who should have access? | G | 10 | Fix an over-permissive fictional access list |
| 2.6 | Module check | K | 10 | 6 questions |

### Module 3: Phishing and social engineering (about 65 min)
| 3.1 | Why people are targeted | R | 10 | Explain urgency, authority and trust as manipulation levers |
| 3.2 | Anatomy of a phishing email | R | 15 | Identify sender, link, attachment and tone red flags |
| 3.3 | Beyond email: calls, texts and fake invoices | R | 10 | Recognise non-email variants |
| 3.4 | Guided exercise: triage a reported email | G | 20 | Examine a fictional email's headers and links safely; decide report, block or ignore. Links to the game incident PERFECT EMAIL |
| 3.5 | Module check | K | 10 | 6 questions |

### Module 4: Reading logs (about 75 min)
| 4.1 | What a log is and why it matters | R | 10 | Explain timestamps, sources and events |
| 4.2 | Reading an authentication log | R | 15 | Interpret successes, failures, source address and user fields |
| 4.3 | Normal versus unusual | R | 10 | Define a baseline; explain false positives |
| 4.4 | Building a simple timeline | R | 10 | Order events and note gaps |
| 4.5 | Guided exercise: find the burst | G | 20 | In a fictional log, find a failed-login burst and a suspicious success, and record evidence |
| 4.6 | Module check | K | 10 | 7 questions |

### Module 5: Incident triage and professional conduct (about 60 min)
| 5.1 | Incident response in six steps | R | 12 | Describe prepare, identify, contain, eradicate, recover, learn |
| 5.2 | Severity and escalation | R | 10 | Rate a scenario and choose who to tell |
| 5.3 | Evidence handling basics | R | 10 | Explain preserving evidence and recording what you did |
| 5.4 | Law, ethics and authorisation | R | 10 | Explain why only authorised testing is acceptable and what responsible disclosure means |
| 5.5 | Guided exercise: first-hour decisions | G | 10 | Choose and justify actions for a fictional incident; decisions can be defended with evidence |
| 5.6 | Module check | K | 8 | 5 questions |

### Final assessment (key `cybersecurity-foundations-final`)
20 questions in a fixed set for the first release (the current model has no question randomisation; drawing 20 from a larger bank per attempt would be a later, separately approved feature). Mix: single choice 60 percent, multiple choice 20 percent, true/false 10 percent, short answer 10 percent. Weighting by module: 1 (15 percent), 2 (25), 3 (20), 4 (25), 5 (15). Pass 70 percent, 3 attempts, 30 second cooldown. Answers and per-question results never returned to clients.
**Capstone link (not a certificate requirement):** suggested optional game activity, UNKNOWN LOGIN; game performance is recorded separately and may count toward career progression under the approved combined-requirement rules, not toward this certificate.

---
## Programme 2: Linux and Command Line
**Audience:** beginners who have never used a terminal. **Prerequisites:** none; Foundations recommended, not required. **Estimated total:** about 5 hours 30 minutes.
**Learning outcomes:** navigate a file system; read and search files; combine commands with pipes and redirection; understand permissions and users; use the command line to answer questions from log data.
**Skills tagged on the certificate (matches seeded data):** Navigating a file system; Searching and filtering text; Permissions; Pipes and redirection.

**Engine alignment (checked against `src/ZeroDay.Engine`):** the simulated terminal supports `pwd, ls (with -l and -a), cd, cat, head, tail, grep, wc, sort, uniq, cut, echo, env, id, whoami, ps, history, clear, help, hint, sha256sum`, globbing, pipes (`|`) and redirection (`>`, `>>`). It does **not** currently implement `find, chmod, chown, cp, mv, mkdir, touch, rm, sudo, man, less`. Those are taught as **concept-only reading** (with static annotated examples) and are not used in graded exercises unless Agent 3 / the owner decide to add them to the engine. Exercises below use only supported commands. Command behaviour must be re-checked against the engine before content is finalised.

### Module 1: Your first terminal (about 50 min)
| # | Lesson | Kind | Min | Objective |
|---|---|---|---|---|
| 1.1 | What is a shell and why analysts use it | R | 10 | Explain terminal, shell, command, argument and option |
| 1.2 | Where am I? `pwd`, `ls`, `cd` | G | 15 | Navigate a fictional NEXUS workstation file system |
| 1.3 | Getting help: `help`, `hint`, reading usage text | G | 10 | Find what a command does without leaving the terminal |
| 1.4 | Absolute and relative paths | R | 8 | Convert between path styles |
| 1.5 | Module check | K | 7 | 5 questions |

### Module 2: Reading files (about 55 min)
| 2.1 | `cat`, `head`, `tail` | G | 15 | View whole files and their start or end |
| 2.2 | Hidden files and `ls -a`, details with `ls -l` | G | 12 | Read file size, owner and timestamps |
| 2.3 | Wildcards (`*`, `?`) | G | 10 | Select groups of files |
| 2.4 | Concept: creating, copying, moving and deleting files (`mkdir, cp, mv, rm`) | R | 10 | Describe what each does and why `rm` needs care (concept-only, not run in the simulation) |
| 2.5 | Module check | K | 8 | 5 questions |

### Module 3: Searching and filtering text (about 70 min)
| 3.1 | `grep` basics | G | 15 | Find lines that match a word |
| 3.2 | `grep` options: ignore case, count, invert | G | 12 | Refine searches |
| 3.3 | Counting and sorting: `wc`, `sort`, `uniq` | G | 15 | Count lines; find the most frequent values |
| 3.4 | Picking columns with `cut` | G | 10 | Extract a field such as a user or address |
| 3.5 | Concept: finding files with `find` | R | 8 | Describe how it differs from `grep` (concept-only) |
| 3.6 | Module check | K | 10 | 6 questions |

### Module 4: Pipes and redirection (about 60 min)
| 4.1 | What a pipe does | R | 8 | Explain output feeding input |
| 4.2 | Building pipelines step by step | G | 20 | Combine `grep`, `cut`, `sort`, `uniq`, `wc` |
| 4.3 | Saving output with `>` and `>>` | G | 12 | Redirect results to a fictional report file; explain overwrite versus append |
| 4.4 | Debugging a pipeline | G | 10 | Fix a broken pipeline by running it one stage at a time |
| 4.5 | Module check | K | 10 | 6 questions |

### Module 5: Users, permissions and processes (about 55 min)
| 5.1 | Users and groups: `whoami`, `id` | G | 10 | Identify current user and groups |
| 5.2 | Reading permissions in `ls -l` | R+G | 15 | Decode `rwx` for owner, group, others |
| 5.3 | Concept: changing permissions and elevation (`chmod`, `chown`, `sudo`) | R | 10 | Explain least privilege applied to files (concept-only) |
| 5.4 | Processes: `ps` | G | 10 | Read a process list and spot an unfamiliar entry in a fictional host |
| 5.5 | Module check | K | 10 | 5 questions |

### Module 6: Capstone — answer questions from logs (about 40 min)
| 6.1 | Guided investigation: the NEXUS log trove | G | 30 | Use only supported commands to answer five questions about a fictional authentication log (counts, top sources, a time window) and save the findings with `>` |
| 6.2 | Reflect and next steps | R | 10 | Summarise skills; point to the game terminal and the Foundations programme |

### Final assessment (key `linux-command-line-final`)
20 questions, mix: single choice 40 percent, multiple choice 15, true/false 10, **practical output questions 35 percent** ("what does this pipeline print?" with a fixed sample file, scored by the server; no free execution on any real machine). Weighting: modules 1 (10 percent), 2 (15), 3 (25), 4 (25), 5 (15), 6 (10). Pass 70 percent, 3 attempts, 30 second cooldown. A server-side simulated-terminal practical (running the engine on the server) is **out of scope** here because it depends on the deferred .NET verifier.
**Game link (not a certificate requirement):** the same skills support all six game incidents; game performance is recorded separately.

---
## Production notes and open items
1. **Subject-matter review** by a qualified person is needed for every lesson and question before publishing; I have not verified teaching content, only structured it.
2. **Question bank sizing:** at least 2 questions per planned slot so that attempts can differ; randomisation needs an approved feature (not in the current model).
3. **Linux engine gaps** listed above are a decision for the owner and Agent 3: keep concept-only, or request engine additions.
4. **Accessibility:** short paragraphs, descriptive headings, text alternatives for any diagrams, no information conveyed by colour alone.
5. **Reading level and language:** plain English, define each term on first use; translation is out of scope.
6. **Totals:** Foundations 5 modules, 28 lessons (about 5.5 hours); Linux 6 modules, 28 lessons (about 5.5 hours); both subject to the review above.
