# Mission Guide (contains spoilers)

All data is fictional. Addresses use RFC 5737 documentation ranges; domains use `.example`.

## Mission 1: Suspicious Login
**Target:** j.alvarez (Finance Director, privileged). **Severity:** High. **Teaches:** authentication attacks, device and location anomalies.

| Evidence | Type |
|---|---|
| Unfamiliar Login Location (first login from a hosting provider, not the HQ network) | Indicator |
| Repeated Authentication Failures (14 failures then a success) | Indicator |
| New Device Fingerprint (unmanaged, never seen) | Indicator |
| Nightly Password Policy Audit | Normal |
| Previous Login: Office Workstation (baseline) | Normal |

**Expected:** Block Access. **Partial:** none. Allowing leads to a payroll export; isolating hits the legitimate workstation, not the attacker.

## Mission 2: Phishing Campaign
**Target:** all-staff mailbox group (212 recipients). **Severity:** High. **Teaches:** phishing, spoofed domains, link inspection.

Indicators: Spoofed Sender Domain (`nexus-c0rp.example`, SPF fail), Suspicious Link (display text differs from destination, 2-day-old domain), Urgent Password Verification Request. Normal: Legitimate IT Maintenance Notice, Gateway Spam Scan Summary.

**Expected:** Block Access. **Partial:** Isolate Device (contains one victim, but the campaign continues).

## Mission 3: Endpoint Malware
**Target:** WS-HR-014. **Severity:** High. **Teaches:** malware, persistence, beaconing, endpoint isolation.

Indicators: Unknown Executable (`svchost32.exe` unsigned, in a user folder, one device), Persistence Attempt (Run key and scheduled task), Suspicious Outbound Connection (60-second beacon to `198.51.100.23`). Normal: Antivirus Signature Update, Printer Driver Installation.

**Expected:** Isolate Device. **Partial:** Block Access (disables the account but leaves the malware running).

## Mission 4: Network Intrusion
**Target:** SRV-APP-02 (10.20.8.12). **Severity:** High. **Teaches:** reconnaissance, lateral movement, containment.

Indicators: Port Scanning Activity (4,102 SYN packets in 90 s), Repeated Restricted-Service Access (38 denials), Abnormal Internal Traffic (2.3 GB to a staging share). Normal: Scheduled Backup Window, Authorised Vulnerability Scanner.

**Expected:** Isolate Device. **Partial:** Block Access (closes one door but the server stays connected).

## Mission 5: Privilege Escalation
**Target:** svc-reporting (service account). **Severity:** Critical. **Teaches:** privilege escalation, least privilege, change management.

Indicators: Out-of-Hours Privilege Assignment (self-elevated to Domain Admins at 02:47, no ticket), Unrecognised Session (interactive logon from SRV-APP-02), Suspicious Access to Sensitive Resources (312 payroll and HR files). Normal: Approved Change Ticket CHG-2291 (covers a different server), Normal Reporting Batch Run.

**Expected:** Block Access. **Partial:** Isolate Device (removes one connection point but the privilege stays valid).

## How to score highly

1. Review all three indicators and at least the decoys you are unsure about.
2. Classify every item. Decoys are normal activity that merely looks unusual.
3. Run the analysis only after reviewing enough evidence to make it conclusive.
4. Pick the response that removes the attacker's *capability*: the account for credential problems, the device for infections.
5. Stay under the target time (240, 270, 300, 330 and 360 seconds for missions 1 to 5).
