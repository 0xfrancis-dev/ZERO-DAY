<?php

use Database\Seeders\Content\Q;

/**
 * DRAFT CONTENT pending review by a qualified person (see config zeroday.content_reviewed).
 * Fictional organisations, hosts and addresses only (203.0.113.0/24, 198.51.100.0/24 and 10.0.0.0/8 are documentation/private ranges).
 */
return [
    'course' => [
        'key' => 'cybersecurity-foundations', 'title' => 'Cybersecurity Foundations', 'difficulty' => 'beginner',
        'description' => 'Start your NEXUS Security training: core security ideas, account safety, phishing, reading logs and first steps in an incident. Draft content, pending review.',
        'skills' => ['Threat and risk basics', 'Authentication and access control', 'Reading simple logs', 'Incident triage'],
    ],
    'modules' => [
        [
            'key' => 'welcome', 'title' => 'Welcome to NEXUS Security', 'summary' => 'What security teams do and the ideas everything else builds on.',
            'lessons' => [
                ['key' => 'fnd-what-security-teams-do', 'title' => 'What security teams actually do', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
You have just joined NEXUS Security, a fictional company, as a trainee. Your mentor, Maya Okafor, starts with a simple question: what does a security team actually do all day?

Mostly, it **notices, decides and acts**. Different people cover different parts:

- **Security operations (SOC) analysts** watch alerts and logs, and decide what is suspicious.
- **Incident responders** take over when something real happens and work to limit the damage.
- **Systems administrators** keep machines and accounts configured safely.
- **Security engineers** build protections, such as email filters and access controls.
- **Governance and risk staff** write policies and check that the rules are followed.

Notice what is missing: movie-style hacking. Most defensive work is careful reading, asking good questions and writing clear notes. This programme teaches the habits that every one of those roles shares.
MD],
                ['key' => 'fnd-assets-threats-vulnerabilities-risk', 'title' => 'Assets, threats, vulnerabilities and risk', 'kind' => 'reading', 'minutes' => 15, 'body' => <<<'MD'
Four words come up constantly. Learn them precisely.

- **Asset**: anything of value that needs protecting, such as customer records, a server, or the company's reputation.
- **Threat**: something that could cause harm, such as a criminal group, a careless mistake, or a flood.
- **Vulnerability**: a weakness that a threat could use, such as a missing update or a password that is easy to guess.
- **Risk**: the chance that a threat uses a vulnerability to harm an asset, combined with how bad that harm would be.

## Example
A fictional NEXUS file server holds payroll data (the **asset**). Criminals send fake emails to steal logins (a **threat**). Staff can log in with only a password (a **vulnerability**). The **risk** is that payroll data is stolen, and it is high because the harm would be serious and the weakness is easy to use.

Risk is always about two things together: **how likely** and **how severe**. Reducing either one reduces the risk.
MD],
                ['key' => 'fnd-confidentiality-integrity-availability', 'title' => 'Confidentiality, integrity, availability', 'kind' => 'reading', 'minutes' => 15, 'body' => <<<'MD'
Security goals are usually described with three properties, called the **CIA triad**.

| Property | Meaning | Fictional example of it failing |
|---|---|---|
| **Confidentiality** | Only authorised people can see the data | A customer list is emailed to the wrong company |
| **Integrity** | Data is accurate and has not been changed without permission | Someone alters the amounts in a payment file |
| **Availability** | Systems and data are usable when needed | Ransomware locks staff out of their files |

An incident can affect more than one property. A good first question when you see a problem is: **which of the three is at stake?** The answer guides what you protect first and how urgent it is.

Notice that availability counts. A system that nobody can use is a security problem even if no data was stolen.
MD],
                ['key' => 'fnd-spot-the-risk', 'title' => 'Guided exercise: spot the risk in the NEXUS front office', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
Maya shows you a fictional photo description of the NEXUS front office. Read it, then list the risks before you open the model answer.

**Scene:** A visitor sign-in tablet is left unlocked on the desk. A sticky note on a monitor reads "Wifi password: nexus2024". A door to the server cupboard is propped open with a chair. A printer tray holds pages marked "Payroll draft".

## Your task
For each item, name the **asset**, the **vulnerability**, and the **CIA property** most at risk.

## Model answer
- **Tablet:** the asset is visitor data; leaving it unlocked is a vulnerability; confidentiality.
- **Sticky note:** the asset is the company network; a written, guessable password is a vulnerability; confidentiality and integrity.
- **Server cupboard:** the asset is the servers; an open door lets anyone reach them; availability, integrity and confidentiality.
- **Printer tray:** the asset is payroll data; unattended printouts are a vulnerability; confidentiality.

If you found most of these, well done. If you missed some, re-read the previous lesson and try again; there is no penalty.
MD],
                ['key' => 'fnd-check-welcome', 'title' => 'Module check: Welcome to NEXUS Security', 'kind' => 'knowledge_check', 'minutes' => 10, 'check' => [
                    Q::s('Which term describes something of value that needs protecting, such as customer data or a server?', ['Asset', 'Threat', 'Vulnerability', 'Exploit'], 0),
                    Q::s('A weakness that could be used to cause harm is called a...', ['Asset', 'Vulnerability', 'Control', 'Backup'], 1),
                    Q::s('Someone alters the amounts in a payment file. Which CIA property is mainly affected?', ['Confidentiality', 'Integrity', 'Availability', 'Accountability'], 1),
                    Q::s('Ransomware locks staff out of the files they need. Which CIA property is mainly affected?', ['Confidentiality', 'Integrity', 'Availability', 'Authenticity'], 2),
                    Q::t('Risk is only about how likely something is to happen, not how bad it would be.', false),
                    Q::m('Which are typical tasks for a security operations (SOC) analyst?', ['Monitoring alerts', 'Investigating suspicious activity', 'Designing the company logo', 'Escalating real incidents'], [0, 1, 3]),
                ]],
            ],
        ],
        [
            'key' => 'identity-and-access', 'title' => 'Identity and access', 'summary' => 'Passwords, multi-factor authentication, least privilege and how account attacks look in logs.',
            'lessons' => [
                ['key' => 'fnd-passwords-and-managers', 'title' => 'Passwords, passphrases and password managers', 'kind' => 'reading', 'minutes' => 12, 'body' => <<<'MD'
Most account break-ins start with a stolen or guessed password. Three habits make a large difference.

1. **Make passwords long.** Length beats cleverness. A passphrase of several unrelated words is easier to remember and harder to guess than a short word with symbols swapped in.
2. **Never reuse them.** When one website is breached, attackers try the same email and password on other sites. A password used in one place cannot be used against another.
3. **Use a password manager.** It creates and stores a different random password for every account, so you only remember one strong passphrase.

## What to avoid
- Names, birthdays, pet names, keyboard patterns (`qwerty`) and common words with a number on the end.
- Sharing passwords with colleagues, even trusted ones. Ask for proper access instead.
- Writing passwords where others can see them.
MD],
                ['key' => 'fnd-multi-factor-authentication', 'title' => 'Multi-factor authentication', 'kind' => 'reading', 'minutes' => 12, 'body' => <<<'MD'
**Multi-factor authentication (MFA)** asks for more than one kind of proof that you are you. The kinds are:

- **Something you know**: a password or PIN.
- **Something you have**: a phone app, a hardware key, a smart card.
- **Something you are**: a fingerprint or face scan.

If a password is stolen, the attacker still lacks the second factor, so MFA stops most account takeovers.

## It is not magic
- **Approval fatigue:** attackers can trigger many approval prompts hoping you tap "Approve" to make them stop. If you did not ask for a prompt, **deny it and report it**.
- **Phishing:** a fake login page can ask for a one-time code and pass it on immediately. Hardware keys and app prompts that show the real site's name resist this better than text-message codes.

MFA greatly reduces risk. It does not replace careful behaviour.
MD],
                ['key' => 'fnd-least-privilege', 'title' => 'Least privilege and access reviews', 'kind' => 'reading', 'minutes' => 12, 'body' => <<<'MD'
**Least privilege** means giving each person the minimum access needed to do their job, and no more.

Why it matters: if an account is compromised, the attacker only gets what that account could reach. A finance assistant who cannot read the HR database cannot leak it, and an attacker who steals their login cannot either.

## Good practice
- Grant access by **role**, not by who asks the loudest.
- Give temporary access an **end date**.
- Keep **administrator** accounts separate from everyday accounts.
- Run an **access review** regularly: ask each manager to confirm who still needs what. Remove access when people change roles or leave.

## A warning sign
"Just give them admin so it works" is a classic shortcut that creates risk. The better question is: what exactly do they need to do?
MD],
                ['key' => 'fnd-how-account-attacks-look', 'title' => 'How account attacks look: brute force and credential reuse', 'kind' => 'reading', 'minutes' => 14, 'body' => <<<'MD'
Defenders need to recognise account attacks in their data. This lesson describes what they look like, not how to carry them out.

- **Brute force / password guessing:** many failed logins in a short time, often against one account or against many accounts, from one or a few source addresses.
- **Credential stuffing:** attackers try email and password pairs leaked from other breaches. Expect many different accounts, each with one or two failures, and the occasional success.
- **A success after many failures:** the pattern that deserves the closest look. The attacker may have found the right password.

## What a log line may show
```
2026-03-02 09:14:07 FAILED login user=dcarter src=203.0.113.50
```
Look at four things: **when**, **which account**, **from where**, and **what happened next**.

Later in the game you meet this pattern in the incident called UNKNOWN LOGIN. The skill is the same: find the burst, find the success, then ask whether it is explained by something normal.
MD],
                ['key' => 'fnd-who-should-have-access', 'title' => 'Guided exercise: who should have access?', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
Here is a fictional NEXUS access list for the shared folder `Payroll`.

| Person | Role | Access to Payroll |
|---|---|---|
| A. Bello | Payroll manager | Read and write |
| C. Mensah | Receptionist | Read and write |
| J. Park | Systems administrator | Read and write |
| L. Ortiz | Intern, marketing | Read |
| Everyone | All staff group | Read |

## Your task
Decide who should keep access, who should lose it, and what else you would change. Write your answer before reading on.

## Model answer
- **A. Bello:** keep. Needs it for the job.
- **C. Mensah:** remove. A receptionist has no payroll duty.
- **J. Park:** review. Administrators may need to manage the folder, but not necessarily read the contents. Prefer access to manage permissions without reading salaries, or time-limited access when needed.
- **L. Ortiz:** remove. No business need.
- **Everyone group:** remove immediately. It exposes salaries to the whole company.

Then **record** what you changed and why, so the next access review can follow your reasoning.
MD],
                ['key' => 'fnd-check-identity', 'title' => 'Module check: Identity and access', 'kind' => 'knowledge_check', 'minutes' => 10, 'check' => [
                    Q::s('Which password approach is generally strongest?', ['A short word with symbols swapped for letters', 'A long passphrase made of several unrelated words', 'Your pet\'s name followed by your birth year', 'The same strong password reused on every site'], 1),
                    Q::t('Reusing one password across many sites is safe as long as the password is long.', false),
                    Q::s('Multi-factor authentication mainly helps when...', ['The password has been stolen or guessed', 'The user forgets their password', 'The website is offline', 'The device battery is low'], 0),
                    Q::s('Least privilege means...', ['Users get only the access they need for their job', 'Everyone gets admin access to avoid delays', 'Only managers may log in', 'Passwords never expire'], 0),
                    Q::s('Forty failed logins for one account from one address in two minutes most likely suggests...', ['A password-guessing attempt', 'A normal logout', 'A scheduled backup', 'A software licence renewal'], 0),
                    Q::m('Which of these reduce the risk from credential stuffing?', ['Using a unique password on each site', 'Turning on multi-factor authentication', 'Sharing passwords with teammates', 'Limiting repeated login attempts'], [0, 1, 3]),
                ]],
            ],
        ],
        [
            'key' => 'phishing-and-social-engineering', 'title' => 'Phishing and social engineering', 'summary' => 'How people are manipulated, how to recognise it, and what to do.',
            'lessons' => [
                ['key' => 'fnd-why-people-are-targeted', 'title' => 'Why people are targeted', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
It is often easier to trick a person than to break a system. **Social engineering** is manipulating people into giving away access or information.

Attackers lean on a few predictable levers:

- **Urgency:** "Your account closes in one hour."
- **Authority:** a message that appears to come from the CEO or IT.
- **Fear:** "We detected a problem with your payment."
- **Reward or curiosity:** "You have won", or a file named "Salary review".
- **Helpfulness:** a friendly stranger who just needs a quick favour.

Being fooled is not a character flaw; these messages are designed to work on busy, decent people. The defence is a **habit**: when a message pushes you to act fast, slow down and verify through a second channel, such as calling the person on a number you already know.
MD],
                ['key' => 'fnd-anatomy-of-a-phishing-email', 'title' => 'Anatomy of a phishing email', 'kind' => 'reading', 'minutes' => 15, 'body' => <<<'MD'
**Phishing** is a message that pretends to be someone trustworthy in order to steal information or install malware. Check these parts.

## The sender
The display name can say anything. Look at the **actual address**. Watch for look-alikes such as `nexus-security.example` versus `nexus-securlty.example`.

## The links
Hover over a link (do not click) to see where it **really** goes. A button that says "Review invoice" may point somewhere unrelated.

## The attachment
Unexpected attachments, especially archives, documents asking you to "enable content", and files with double extensions such as `invoice.pdf.exe`, are risky.

## The message itself
Look for urgency, threats, unusual requests (gift cards, changing bank details), generic greetings, and requests to log in through a link.

No single sign proves anything. A **pattern** of signs is what justifies reporting it.
MD],
                ['key' => 'fnd-beyond-email', 'title' => 'Beyond email: calls, texts and fake invoices', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
The same tricks appear in other channels.

- **Voice phishing ("vishing"):** a caller claims to be IT support and asks for your password or a code. Real IT staff do not need your password.
- **Text message phishing ("smishing"):** a text says a parcel is held and asks you to pay a small fee through a link.
- **Fake invoices and changed bank details:** an email "from a supplier" asks you to pay into a new account. This costs organisations a great deal of money.
- **Impersonation in chat tools:** a new account using a colleague's name and photo asks for an urgent favour.

## A safe habit for all of them
1. **Stop.** Do not click, pay or give information yet.
2. **Verify** through a separate, known channel: the official website typed in yourself, or a phone number you already had.
3. **Report** it to the security team, even if you did nothing wrong. Your report helps protect others.
MD],
                ['key' => 'fnd-triage-a-reported-email', 'title' => 'Guided exercise: triage a reported email', 'kind' => 'guided_exercise', 'minutes' => 20, 'body' => <<<'MD'
A NEXUS employee reports this fictional email. You are the analyst on duty. Everything below is made up.

```
From: "NEXUS IT Helpdesk" <helpdesk@nexus-securlty.example>
To: all-staff@nexus.example
Subject: ACTION REQUIRED: mailbox full - verify within 1 hour
Date: Mon, 2 Mar 2026 08:55:12 +0000

Dear user,
Your mailbox is 99% full. To avoid losing mail, verify your account now:
https://nexus-login.example.test/verify?u=staff

IT Helpdesk
```

## Step 1: look at the evidence
1. Compare the sender domain with the real company domain, `nexus.example`.
2. Note the pressure: "within 1 hour".
3. Note the generic greeting and a link to a different domain.

## Step 2: decide
Options: **ignore**, **report and block**, or **reply**. Choose one and say why.

## Model answer
**Report and block.** The sender domain is a look-alike (`securlty`), the message creates urgency, the link leaves the company domain, and it was sent to everyone. Steps: do not click; keep the original message and its headers as evidence; block the sender domain; search mail logs for others who received it and whether anyone clicked; warn staff using the official channel.

In the game this is the idea behind the incident called PERFECT EMAIL, where the message is far more convincing.
MD],
                ['key' => 'fnd-check-phishing', 'title' => 'Module check: Phishing and social engineering', 'kind' => 'knowledge_check', 'minutes' => 10, 'check' => [
                    Q::s('Which is the strongest phishing warning sign?', ['An unexpected message demanding urgent action and a login through a link', 'A message from a colleague you were expecting', 'An email with a normal company footer', 'A meeting invitation from a known calendar'], 0),
                    Q::t('A padlock icon in the browser proves a website is trustworthy.', false),
                    Q::s('A text says a parcel is held and asks you to pay a fee through a link. What should you do?', ['Do not click; check with the courier through its official website or app', 'Click quickly before the link expires', 'Forward it to all your friends', 'Reply with your card details'], 0),
                    Q::m('Which are good things to check in a suspicious email?', ['The real sender address', 'Where the links actually point', 'Whether it pressures you to act fast', 'Whether the font looks attractive'], [0, 1, 2]),
                    Q::s('A colleague reports a phishing email. What is a good first step for the analyst?', ['Keep the message and headers safely and investigate who else received it', 'Delete it and tell nobody', 'Reply to the sender to ask if it is real', 'Forward it to the whole company'], 0),
                    Q::s('Pretending to be IT support to get someone\'s password is an example of...', ['Social engineering', 'Encryption', 'Patching', 'Backup'], 0),
                ]],
            ],
        ],
        [
            'key' => 'reading-logs', 'title' => 'Reading logs', 'summary' => 'What logs are, how to read an authentication log, and how to build a timeline.',
            'lessons' => [
                ['key' => 'fnd-what-a-log-is', 'title' => 'What a log is and why it matters', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
A **log** is a time-ordered record of events that a system writes about itself: logins, file access, network connections, errors.

Most log entries answer four questions:

1. **When?** A timestamp.
2. **Where from?** The system or source that wrote the entry.
3. **Who or what?** A user, process or address involved.
4. **What happened?** The event, such as success, failure or change.

Logs matter because they are often the **only record** of what happened. Without them you are guessing; with them you can reconstruct events and prove what occurred.

## Two cautions
- Logs can be incomplete, switched off or tampered with. Treat them as evidence, not as unquestionable truth.
- Different systems may use different time zones. Always note which one a log uses.
MD],
                ['key' => 'fnd-reading-an-authentication-log', 'title' => 'Reading an authentication log', 'kind' => 'reading', 'minutes' => 15, 'body' => <<<'MD'
An **authentication log** records attempts to sign in. Here is a short fictional extract.

```
09:01:12 OK      alice    10.0.0.5
09:02:40 FAILED  bob      203.0.113.9
09:02:43 FAILED  bob      203.0.113.9
09:02:47 FAILED  bob      203.0.113.9
09:03:10 OK      bob      203.0.113.9
09:04:02 OK      alice    10.0.0.5
```

Read it column by column: **time, result, account, source address**.

## What stands out?
- Three quick failures for `bob`, all from `203.0.113.9`, then a success from the **same** address.
- `alice` signs in from `10.0.0.5`, a private (internal) address, which fits a normal office pattern.

## What it does *not* tell you
It does not prove an attack. Bob might have mistyped his password three times. You need more context: is `203.0.113.9` known? Is Bob travelling? Did anything unusual happen after 09:03? The log tells you **where to look next**.
MD],
                ['key' => 'fnd-normal-versus-unusual', 'title' => 'Normal versus unusual', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
To spot something unusual you must know what **normal** looks like. That reference is called a **baseline**: typical sign-in times, usual locations, usual volumes.

## Examples
- Staff normally sign in between 07:00 and 19:00 from office addresses. A sign-in at 03:00 from another country is unusual.
- A server normally restarts monthly. Five restarts in an hour is unusual.

## False positives and false negatives
- A **false positive** is an alert that looks bad but is harmless, such as an employee on holiday signing in from abroad.
- A **false negative** is a real problem that raised no alert.

Both cost something. Too many false positives and analysts stop trusting alerts. Too many false negatives and attacks go unseen.

## A good habit
When something looks unusual, ask: **what normal explanation could there be?** Test that explanation against the evidence before you decide.
MD],
                ['key' => 'fnd-building-a-timeline', 'title' => 'Building a simple timeline', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
A **timeline** puts events from one or more sources in order. It turns scattered log lines into a story you can check.

## Steps
1. **Collect** the relevant entries from each source.
2. **Normalise time**: convert everything to one time zone, ideally UTC.
3. **Sort** by time.
4. **Annotate**: write beside each event what it means and where it came from.
5. **Mark gaps**: periods with no data are findings too. A missing hour might mean logging stopped.

## Example (fictional)
| Time (UTC) | Source | Event |
|---|---|---|
| 09:02:40 | Auth log | First failed sign-in for bob from 203.0.113.9 |
| 09:03:10 | Auth log | Successful sign-in for bob from the same address |
| 09:05:00 | File server | Bob's account opens the payroll folder |

Each row can be checked against its source. That is what makes a timeline useful as evidence.
MD],
                ['key' => 'fnd-find-the-burst', 'title' => 'Guided exercise: find the burst', 'kind' => 'guided_exercise', 'minutes' => 20, 'body' => <<<'MD'
You are given a fictional authentication log for NEXUS. Find the suspicious pattern and record your evidence.

```
08:58:02 OK      alice    10.0.0.5
09:10:11 FAILED  dcarter  203.0.113.50
09:10:13 FAILED  dcarter  203.0.113.50
09:10:15 FAILED  dcarter  203.0.113.50
09:10:17 FAILED  dcarter  203.0.113.50
09:10:19 FAILED  dcarter  203.0.113.50
09:10:41 OK      dcarter  203.0.113.50
09:12:30 OK      maya     10.0.0.8
```

## Your task
1. Which account and which address are involved?
2. How many failures came before the success, and over how long?
3. Write one sentence you could put in a report.
4. Name two things you would check next.

## Model answer
1. Account `dcarter`, source `203.0.113.50` (not an internal address).
2. Five failures in 8 seconds (09:10:11 to 09:10:19), then a success at 09:10:41.
3. "Between 09:10:11 and 09:10:41 the account dcarter had five failed sign-ins from 203.0.113.50, followed by a successful sign-in from the same address."
4. Examples: who owns or is using `203.0.113.50` and whether Daniel normally signs in from there; what the account did after 09:10:41; whether the user's registered devices and access records match.

Notice that the answer **describes what the log shows** without declaring anyone guilty. Evidence first, conclusions later.
MD],
                ['key' => 'fnd-check-logs', 'title' => 'Module check: Reading logs', 'kind' => 'knowledge_check', 'minutes' => 10, 'check' => [
                    Q::s('What do most log entries contain?', ['A timestamp, a source and details of the event', 'Only a colour and a font', 'Only the user\'s photograph', 'Only the file size'], 0),
                    Q::s('Why do analysts care about consistent time zones in logs?', ['So events from different systems can be put in the right order', 'So the logs look tidy', 'To save disk space', 'Time zones do not matter'], 0),
                    Q::s('What does this line record? 2026-03-02 09:14:07 FAILED login user=dcarter src=203.0.113.50', ['A failed login attempt for dcarter from 203.0.113.50', 'A successful login', 'A file download', 'A password change'], 0),
                    Q::s('A baseline is...', ['A description of what normal activity looks like', 'A type of malware', 'A firewall brand', 'A backup schedule'], 0),
                    Q::t('Every unusual event in a log is a confirmed attack.', false),
                    Q::s('A burst of failed logins followed by a success from the same address is worth investigating because...', ['The password may have been guessed', 'It proves the user forgot their password', 'It shows the network is offline', 'It means logging is broken'], 0),
                    Q::m('Which actions help when building a timeline?', ['Ordering events by time', 'Noting gaps where there is no data', 'Recording the source of each event', 'Deleting older entries'], [0, 1, 2]),
                ]],
            ],
        ],
        [
            'key' => 'incident-triage', 'title' => 'Incident triage and professional conduct', 'summary' => 'The first steps in an incident, handling evidence, and working legally and ethically.',
            'lessons' => [
                ['key' => 'fnd-incident-response-six-steps', 'title' => 'Incident response in six steps', 'kind' => 'reading', 'minutes' => 12, 'body' => <<<'MD'
An **incident** is an event that harms, or could harm, the confidentiality, integrity or availability of your assets. Teams follow a repeatable process so they act calmly rather than guessing.

1. **Prepare:** have tools, contacts, procedures and backups ready before anything happens.
2. **Identify:** decide whether something is really an incident and how big it is.
3. **Contain:** limit the spread and damage, for example by isolating a machine or disabling an account.
4. **Eradicate:** remove the cause, such as malware or a stolen credential.
5. **Recover:** restore systems and data safely and watch for a repeat.
6. **Learn:** review what happened, what worked, and what to change.

Real incidents do not always go in a straight line, and teams loop back. But the order tells you what to ask: *Do we know what this is? Is it still spreading? Can we safely restore?*
MD],
                ['key' => 'fnd-severity-and-escalation', 'title' => 'Severity and escalation', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
Not every alert deserves the same response. **Severity** is a judgement of how serious an incident is, based on questions like:

- Which **assets** are affected, and how valuable are they?
- Is **sensitive data** involved?
- Is it **still happening**, or contained?
- How many **people or systems** are affected?
- Is there a **legal or regulatory** duty to report?

Organisations usually define levels, such as low, medium, high and critical, with a matching response time and people to inform.

## Escalation
**Escalating** means passing an issue to someone with more authority or skill. Do it **early** when severity is high or you are unsure. Escalating a false alarm costs a few minutes; failing to escalate a real incident can cost far more.

When you escalate, give facts: what you saw, when, what you have done, and what you need.
MD],
                ['key' => 'fnd-evidence-handling-basics', 'title' => 'Evidence handling basics', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
What you collect during an incident may later be used to understand what happened, to improve defences, or even in legal or disciplinary action. Handle it carefully.

- **Preserve the original.** Work on **copies** wherever possible, and do not edit or tidy the source.
- **Record what you do.** Write down what you collected, from where, when, and who handled it. This is sometimes called a **chain of custody**.
- **Fingerprint files.** A cryptographic **hash** of a file lets you show later that it has not changed.
- **Be careful with live systems.** Actions such as rebooting can destroy evidence that exists only in memory. Follow your procedure or ask a senior colleague.
- **Keep it private.** Evidence often contains personal or sensitive data. Share it only with people who need it.

Good notes protect everyone: they let others repeat your work and defend your conclusions.
MD],
                ['key' => 'fnd-law-ethics-authorisation', 'title' => 'Law, ethics and authorisation', 'kind' => 'reading', 'minutes' => 10, 'body' => <<<'MD'
Security skills are powerful, so professionals work under clear rules.

## Authorisation is everything
Testing or accessing a system without **explicit permission from its owner** can be illegal, even if you mean well and cause no damage. Professional testing is done under a written agreement that says what may be tested, when and how.

## Responsible disclosure
If you find a weakness in someone else's system, report it privately to the owner and give them time to fix it. Do not publish it immediately, sell it, or "prove" it by using it.

## Privacy and proportionality
Collect only what you need, and protect personal data you encounter.

## Honesty
Report what you found, including mistakes you made. A reputation for honesty matters more than looking perfect.

Everything you practise in ZERO//DAY happens in a **fictional simulation**. Nothing in this programme gives you permission to touch real systems.
MD],
                ['key' => 'fnd-first-hour-decisions', 'title' => 'Guided exercise: first-hour decisions', 'kind' => 'guided_exercise', 'minutes' => 10, 'body' => <<<'MD'
**Scenario (fictional):** At 10:05, a NEXUS employee reports that a payroll spreadsheet on a shared drive was modified overnight. Logs show a sign-in to the manager's account from an unfamiliar address at 02:14.

## Your task
Put these actions in the order you would do them, and explain each choice.

- A. Disable the manager's account sessions and require a password reset.
- B. Tell the incident response lead and the system owner.
- C. Copy the relevant logs and the modified file, with hashes, to a safe location.
- D. Announce the incident to all staff by email.
- E. Restore the spreadsheet from the last good backup.

## Model answer
A sensible order is **B, C, A, E**, and **D only later** if needed.

- **B first:** escalate early; others may need to make decisions and may know context.
- **C before changing things:** preserve evidence before it is altered by your own actions.
- **A:** contain by cutting the suspect access.
- **E:** recover once the cause is contained, otherwise the change may happen again.
- **D:** wider announcements should follow the communications process, not be your first move.

Different teams may order A and C slightly differently. What matters is that you can **justify** your order with the evidence and the goals of containing harm and preserving proof.
MD],
                ['key' => 'fnd-check-incident', 'title' => 'Module check: Incident triage and conduct', 'kind' => 'knowledge_check', 'minutes' => 8, 'check' => [
                    Q::s('Which is the usual order of incident response phases?', ['Prepare, identify, contain, eradicate, recover, learn', 'Recover, eradicate, prepare, contain, learn, identify', 'Contain, learn, prepare, identify, recover, eradicate', 'Identify, learn, prepare, recover, contain, eradicate'], 0),
                    Q::s('Why record what you did during an incident?', ['So actions can be reviewed and your conclusions defended', 'To make the report longer', 'Because logs delete themselves', 'It is never useful'], 0),
                    Q::t('It is acceptable to test a company\'s systems for weaknesses without permission if you mean well.', false),
                    Q::s('An incident may have exposed customer personal data. What should you do?', ['Escalate promptly through the severity process', 'Wait a week to be sure', 'Keep it to yourself', 'Post about it publicly'], 0),
                    Q::m('Good evidence handling includes...', ['Keeping the original data unchanged', 'Noting who handled it and when', 'Working on copies where possible', 'Editing the original to tidy it up'], [0, 1, 2]),
                ]],
            ],
        ],
    ],
    'final' => [
        'key' => 'cybersecurity-foundations-final', 'title' => 'Cybersecurity Foundations - Final assessment (draft)', 'pass_percent' => 70, 'max_attempts' => 3,
        'questions' => [
            Q::s('Which pairing is correct?', ['A threat is something that could cause harm; a vulnerability is a weakness', 'A threat is a weakness; a vulnerability is something that could cause harm', 'A threat is a backup; a vulnerability is a password', 'A threat is an asset; a vulnerability is a policy'], 0),
            Q::s('Customer records are read by someone who is not authorised. Which property has been lost?', ['Confidentiality', 'Integrity', 'Availability', 'Authenticity'], 0),
            Q::t('A system being unavailable can be a security incident even when no data is stolen.', true),
            Q::s('Why do password managers improve security?', ['They let you use long, unique passwords without memorising each one', 'They make every password identical', 'They remove the need for MFA', 'They stop phishing emails arriving'], 0),
            Q::s('An MFA approval prompt arrives that you did not request. What is the best action?', ['Deny it, report it and change the password', 'Approve it to make it stop', 'Ignore it and tell nobody', 'Approve it and then change your mind'], 0),
            Q::s('A new starter in finance asks for access to the HR database "just in case". Least privilege says...', ['Do not grant it unless the role requires it', 'Grant it because it is quicker', 'Grant read-only access to everything', 'Share an administrator account'], 0),
            Q::m('Which patterns in an authentication log suggest password guessing?', ['Many failures in a short time', 'Many failures against one account from one source', 'One success at 09:00 from the usual office address', 'Failures across many accounts from one source'], [0, 1, 3]),
            Q::t('Using the same password for work email and a shopping site is fine if you change one letter.', false),
            Q::s('Why is it useful to hover over a link in an email without clicking?', ['It shows where the link really goes', 'It opens the link safely', 'It scans the page for viruses', 'It deletes the email'], 0),
            Q::s('An email appears to come from the chief executive and urgently asks for gift cards. Which levers are being used?', ['Authority and urgency', 'Curiosity and humour', 'Nostalgia', 'Generosity'], 0),
            Q::s('What should you do with an unexpected suspicious attachment?', ['Not open it and report it to the security team', 'Open it in a spare window', 'Save it to the desktop', 'Rename the file and open it'], 0),
            Q::s('Two systems record events in different time zones. What helps an analyst combine them?', ['Converting all times to a common standard such as UTC', 'Ignoring the timestamps', 'Using only the earlier log', 'Deleting one system\'s logs'], 0),
            Q::s('Which describes a false positive?', ['An alert that looks malicious but is actually harmless', 'A real attack nobody noticed', 'Another word for malware', 'A password that has expired'], 0),
            Q::t('A successful login from an unfamiliar country, by itself, proves the account owner is guilty of misconduct.', false),
            Q::s('In incident response, containment means...', ['Limiting the spread and impact of the incident', 'Deleting all logs', 'Announcing the incident publicly', 'Replacing every computer'], 0),
            Q::s('Which action best preserves evidence?', ['Working from a copy and noting each step', 'Rebooting the machine repeatedly', 'Wiping and reinstalling first', 'Editing the logs to remove noise'], 0),
            Q::s('Responsible disclosure means...', ['Reporting a weakness privately to the owner so it can be fixed', 'Publishing it immediately', 'Selling it', 'Using it a little to prove it exists'], 0),
            Q::m('Who might a serious incident be escalated to?', ['The incident response lead', 'The system owner', 'Every employee at once by group email', 'Management, as the process requires'], [0, 1, 3]),
            Q::s('Why is testing a system without authorisation a problem?', ['It can be illegal and cause harm even with good intentions', 'It is legal if you tell people afterwards', 'It is encouraged for learning', 'It only affects your own computer'], 0),
            Q::x('Which CIA property is about keeping data accurate and unaltered? (one word)', ['integrity']),
        ],
    ],
];
