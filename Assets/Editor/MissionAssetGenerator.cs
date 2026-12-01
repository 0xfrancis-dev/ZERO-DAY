using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ZeroDay.EditorTools
{
    /// <summary>
    /// Generates every ScriptableObject for the five missions plus the MissionDatabase in Assets/Resources.
    /// Safe to run repeatedly: existing assets are updated in place so references are preserved.
    /// Fictional data only: IPs use RFC 5737 documentation ranges, domains use the reserved .example TLD.
    /// </summary>
    public static class MissionAssetGenerator
    {
        const string EvidenceDir = "Assets/ScriptableObjects/Evidence";
        const string MissionDir = "Assets/ScriptableObjects/Missions";
        const string ResourcesDir = "Assets/Resources";

        const string Supervisor = "SUPERVISOR ELENA VOSS";
        const string Senior = "SENIOR ANALYST MARCUS HALE";

        [MenuItem("ZERO-DAY/Generate Mission Data")]
        public static void Generate()
        {
            EnsureFolder(EvidenceDir);
            EnsureFolder(MissionDir);
            EnsureFolder(ResourcesDir);

            var missions = new List<MissionData>
            {
                BuildMission1(), BuildMission2(), BuildMission3(), BuildMission4(), BuildMission5()
            };

            var db = GetOrCreate<MissionDatabase>(ResourcesDir + "/MissionDatabase.asset");
            db.missions = missions;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            List<string> problems = db.Validate();
            if (problems.Count == 0)
            {
                Debug.Log("[ZERO//DAY] Mission data generated: " + missions.Count + " missions, validation passed.");
            }
            else
            {
                foreach (string p in problems) Debug.LogWarning("[ZERO//DAY] " + p);
                Debug.LogWarning("[ZERO//DAY] Mission data generated with " + problems.Count + " validation problem(s).");
            }
        }

        [MenuItem("ZERO-DAY/Validate Mission Data")]
        public static void Validate()
        {
            var db = Resources.Load<MissionDatabase>("MissionDatabase");
            if (db == null)
            {
                EditorUtility.DisplayDialog("ZERO//DAY", "MissionDatabase not found. Run 'ZERO-DAY > Generate Mission Data' first.", "OK");
                return;
            }

            List<string> problems = db.Validate();
            if (problems.Count == 0)
            {
                EditorUtility.DisplayDialog("ZERO//DAY", "Mission data is valid (" + db.Count + " missions).", "OK");
            }
            else
            {
                foreach (string p in problems) Debug.LogWarning("[ZERO//DAY] " + p);
                EditorUtility.DisplayDialog("ZERO//DAY", problems.Count + " problem(s) found. See the Console.", "OK");
            }
        }

        // ---------------------------------------------------------------- helpers

        static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static EvidenceData Ev(int mission, int n, string file, string name, EvidenceCategory cat, Severity risk,
                               bool indicator, string desc, string relevance, string raw)
        {
            var e = GetOrCreate<EvidenceData>(EvidenceDir + "/Evidence_M" + mission + "_" + n.ToString("00") + "_" + file + ".asset");
            e.evidenceId = "M" + mission + "-E" + n;
            e.displayName = name;
            e.category = cat;
            e.riskSignificance = risk;
            e.isIndicator = indicator;
            e.description = desc;
            e.investigationRelevance = relevance;
            e.rawData = raw;
            EditorUtility.SetDirty(e);
            return e;
        }

        static MissionData NewMission(int id, string slug)
        {
            var m = GetOrCreate<MissionData>(MissionDir + "/Mission_" + id.ToString("00") + "_" + slug + ".asset");
            m.missionId = id;
            return m;
        }

        static DialogueLine L(string speaker, string text)
        {
            return new DialogueLine { speaker = speaker, text = text };
        }

        /// <summary>Builds an outcome whose dashboard effects follow how the decision grades (call after expected/partial are set).</summary>
        static DecisionOutcome Outcome(MissionData m, SecurityDecision d, string text, string why)
        {
            var o = new DecisionOutcome { decision = d, outcomeText = text, explanation = why };
            switch (DecisionEvaluator.Evaluate(m, d))
            {
                case DecisionEvaluation.Correct:
                    o.resultingThreatLevel = ThreatLevel.Low;
                    o.resultingSystemStatus = SystemStatus.Online;
                    o.resultingNetworkStatus = d == SecurityDecision.IsolateDevice ? NetworkStatus.Restricted : NetworkStatus.Monitored;
                    o.resolvesAlert = true;
                    break;
                case DecisionEvaluation.Partial:
                    o.resultingThreatLevel = ThreatLevel.Elevated;
                    o.resultingSystemStatus = SystemStatus.Degraded;
                    o.resultingNetworkStatus = NetworkStatus.Restricted;
                    o.resolvesAlert = true;
                    break;
                default:
                    if (d == SecurityDecision.AllowAccess)
                    {
                        o.resultingThreatLevel = ThreatLevel.Critical;
                        o.resultingSystemStatus = SystemStatus.Compromised;
                        o.resultingNetworkStatus = NetworkStatus.Compromised;
                    }
                    else
                    {
                        o.resultingThreatLevel = ThreatLevel.High;
                        o.resultingSystemStatus = SystemStatus.Degraded;
                        o.resultingNetworkStatus = NetworkStatus.Degraded;
                    }
                    o.resolvesAlert = false;
                    break;
            }
            return o;
        }

        static void Finish(MissionData m) { EditorUtility.SetDirty(m); }

        // ---------------------------------------------------------------- Mission 1

        static MissionData BuildMission1()
        {
            var m = NewMission(1, "SuspiciousLogin");
            m.title = "Suspicious Login";
            m.subtitle = "Compromised credentials";
            m.conceptsTaught = "Authentication attacks, suspicious logins, device and location anomalies";
            m.briefing = "Welcome to the NEXUS Security Operations Center, Analyst. Your first alert has just landed: a privileged account signed in successfully from a device we have never seen, immediately after a burst of failed attempts. Examine the evidence, decide how to respond, and document your reasoning.";
            m.briefingDialogue = new[]
            {
                L(Supervisor, "You are up, Analyst. The Finance Director's account just triggered a high-severity alert."),
                L(Senior, "Do not trust the alert title alone. Open each piece of evidence, ask whether it fits the user's normal behaviour, and flag what does not.")
            };
            m.debriefDialogue = new[]
            {
                L(Supervisor, "That login was the first move in something bigger. Stay sharp, Analyst: another alert is already queuing."),
                L(Senior, "Failures, then a success from a new device. Burn that pattern into your memory.")
            };
            m.alertTitle = "Privileged login from unrecognised device";
            m.alertDescription = "The Finance Director's account authenticated successfully from an unfamiliar device and location after repeated failed login attempts.";
            m.affectedTarget = "j.alvarez (Finance Director, privileged account)";
            m.alertSeverity = Severity.High;
            m.initialThreatLevel = ThreatLevel.Elevated;
            m.simulationStartTime = "14:32:00";
            m.detectionTime = "14:32:08";
            m.targetTimeSeconds = 240f;

            m.evidence = new List<EvidenceData>
            {
                Ev(1, 1, "UnfamiliarLocation", "Unfamiliar Login Location", EvidenceCategory.LoginHistory, Severity.High, true,
                   "Geo-IP and network ownership details for the successful privileged login.",
                   "j.alvarez has only ever signed in from the HQ office network. A first-ever login from a hosting-provider address outside any NEXUS site is a strong sign that someone else is using the account.",
                   "ACCOUNT: j.alvarez (Finance Director, privileged)\nEVENT: LOGIN SUCCESS 14:31:47\nSOURCE IP: 203.0.113.47 (commercial hosting provider)\nNORMAL SOURCE: 10.20.4.0/24 (HQ office network)\nFIRST LOGIN FROM THIS LOCATION: YES"),
                Ev(1, 2, "AuthFailures", "Repeated Authentication Failures", EvidenceCategory.AuthenticationFailure, Severity.High, true,
                   "Failed login attempts against the account in the minutes before the successful login.",
                   "Fourteen failures in four minutes from one address, followed by a success, is the classic pattern of password guessing or credential stuffing that finally worked.",
                   "ACCOUNT: j.alvarez\n14:27:12 LOGIN FAILED (bad password) 203.0.113.47\n14:27:31 LOGIN FAILED (bad password) 203.0.113.47\n... 11 further failures ...\n14:31:20 LOGIN FAILED (bad password) 203.0.113.47\n14:31:47 LOGIN SUCCESS 203.0.113.47\nTOTAL FAILURES IN 4 MINUTES: 14"),
                Ev(1, 3, "NewDevice", "New Device Fingerprint", EvidenceCategory.DeviceFingerprint, Severity.Medium, true,
                   "Browser and operating-system fingerprint of the session that logged in.",
                   "The fingerprint has never been seen for this user and the device is not enrolled in NEXUS device management. Legitimate staff sign in from managed devices.",
                   "SESSION DEVICE ID: FP-9C41-77AE (never seen before)\nOS / BROWSER: Linux x86_64 / Firefox 115\nMANAGED DEVICE ENROLMENT: NONE\nKNOWN DEVICES FOR USER: WS-FIN-007 (Windows 11 / Edge)"),
                Ev(1, 4, "PolicyAudit", "Nightly Password Policy Audit", EvidenceCategory.SystemAudit, Severity.Low, false,
                   "Scheduled nightly job that checks password-policy compliance across all accounts.",
                   "This job runs against every account every night and produces entries like this one. It is routine and unrelated to the login activity.",
                   "JOB: PWD-POLICY-AUDIT (scheduled 02:00 daily)\nSCOPE: ALL ACCOUNTS\nRESULT: COMPLETED, 0 policy violations for j.alvarez"),
                Ev(1, 5, "PreviousLogin", "Previous Login: Office Workstation", EvidenceCategory.LoginHistory, Severity.Low, false,
                   "The same user's most recent normal login, from the day before.",
                   "This is the user's baseline: office network, managed device, working hours. It is normal on its own and is useful for comparison against the suspicious login.",
                   "ACCOUNT: j.alvarez\nEVENT: LOGIN SUCCESS (yesterday 09:02)\nSOURCE IP: 10.20.4.31\nDEVICE: WS-FIN-007 (managed)")
            };

            m.incidentSummary = "Credential guessing against a privileged account was followed by a successful login from an unfamiliar device and location, consistent with account compromise.";
            m.recommendedActionText = "Terminate the session, block the source address and force a credential reset.";
            m.correctResponseExplanation = "A burst of failures followed by a success, from a never-seen device and location, is the signature of a successful brute-force or credential-stuffing attack. Blocking the access ends the attacker's session.";
            m.expectedDecision = SecurityDecision.BlockAccess;
            m.partialDecision = SecurityDecision.None;
            m.outcomes = new[]
            {
                Outcome(m, SecurityDecision.BlockAccess,
                    "The session was terminated, the source address blocked and j.alvarez's credentials reset. No financial data was accessed, and the account owner was contacted through a verified channel.",
                    "Correct. Repeated failures followed by a success from a never-seen device and location indicate stolen or guessed credentials. Blocking ends the attacker's access immediately."),
                Outcome(m, SecurityDecision.AllowAccess,
                    "The attacker kept privileged access to the finance systems. Forty minutes later a payroll export left the network, and the intruder now holds valid finance credentials.",
                    "Incorrect. Every indicator pointed to a compromised account. Allowing the session gave the attacker exactly what the guessing attack was designed to achieve."),
                Outcome(m, SecurityDecision.IsolateDevice,
                    "You quarantined the legitimate user's office workstation, which was not involved. The attacker's session stayed active while the Finance Director lost access to their work.",
                    "Incorrect. The suspicious activity came from an external device, not the user's workstation. Isolation targets a device you control; here the right control was to deny the access itself.")
            };
            Finish(m);
            return m;
        }

        // ---------------------------------------------------------------- Mission 2

        static MissionData BuildMission2()
        {
            var m = NewMission(2, "PhishingCampaign");
            m.title = "Phishing Campaign";
            m.subtitle = "Credential harvesting";
            m.conceptsTaught = "Phishing, spoofed domains, link inspection, social engineering";
            m.briefing = "A moment ago the mail gateway delivered an urgent password email to 212 employees, and three have already clicked the link. Examine the message, decide whether it is genuine, and stop it spreading.";
            m.briefingDialogue = new[]
            {
                L(Supervisor, "The helpdesk is flooded with questions about a password email. Check it before anyone else clicks."),
                L(Senior, "Look at the headers and the real link destination, never the display name.")
            };
            m.debriefDialogue = new[]
            {
                L(Supervisor, "Look-alike domain, hosted by the same provider as yesterday's login. Someone is building a campaign against us."),
                L(Senior, "Always check where a link really goes. The label means nothing.")
            };
            m.alertTitle = "Credential-harvesting email delivered to staff";
            m.alertDescription = "The mail gateway delivered an urgent password-verification email to 212 employees. Three recipients have already clicked the link.";
            m.affectedTarget = "All-staff mailbox group (212 recipients)";
            m.alertSeverity = Severity.High;
            m.initialThreatLevel = ThreatLevel.Elevated;
            m.simulationStartTime = "09:14:00";
            m.detectionTime = "09:15:42";
            m.targetTimeSeconds = 270f;

            m.evidence = new List<EvidenceData>
            {
                Ev(2, 1, "SpoofedSender", "Spoofed Sender Domain", EvidenceCategory.EmailHeader, Severity.High, true,
                   "Header analysis of the delivered message.",
                   "The sender domain nexus-c0rp.example swaps the letter o for a zero to imitate nexus-corp.example, and the message fails SPF and DKIM checks. Attackers use look-alike domains to appear legitimate.",
                   "FROM: IT Helpdesk <helpdesk@nexus-c0rp.example>\nREPLY-TO: collect@nexus-c0rp.example\nSPF: FAIL\nDKIM: NONE\nLEGITIMATE DOMAIN: nexus-corp.example"),
                Ev(2, 2, "SuspiciousLink", "Suspicious Link", EvidenceCategory.SuspiciousLink, Severity.High, true,
                   "Destination of the 'Verify My Account' button.",
                   "The visible text claims to be the NEXUS portal, but the real destination is a newly registered look-alike domain hosting a fake login page. Checking a link's true destination before clicking reveals this.",
                   "DISPLAYED TEXT: https://portal.nexus-corp.example/verify\nACTUAL DESTINATION: https://portal.nexus-c0rp.example/login?ref=7731\nDOMAIN AGE: 2 days\nPAGE CONTENT: login form posting to an external server"),
                Ev(2, 3, "UrgentRequest", "Urgent Password Verification Request", EvidenceCategory.EmailContent, Severity.Medium, true,
                   "Wording of the email body.",
                   "Threatening account suspension within one hour is a pressure tactic designed to make people act before thinking. Real IT teams do not ask staff to verify passwords through email links.",
                   "SUBJECT: ACTION REQUIRED: Verify your password within 60 minutes\nBODY: Your account will be suspended unless you confirm your credentials using the button below. Failure to act will result in loss of access."),
                Ev(2, 4, "MaintenanceNotice", "Legitimate IT Maintenance Notice", EvidenceCategory.EmailHeader, Severity.Low, false,
                   "A separate message sent earlier today by the IT team.",
                   "This notice comes from the real domain, passes SPF and DKIM, and contains no credential request. It is genuine and shows what legitimate IT email looks like.",
                   "FROM: IT Operations <itops@nexus-corp.example>\nSPF: PASS\nDKIM: PASS\nSUBJECT: Scheduled maintenance Saturday 22:00\nLINKS: none"),
                Ev(2, 5, "SpamSummary", "Gateway Spam Scan Summary", EvidenceCategory.SystemAudit, Severity.Low, false,
                   "Daily summary of mail-gateway filtering.",
                   "Routine statistics. A steady volume of blocked spam is normal and does not point to this incident by itself.",
                   "MESSAGES PROCESSED: 18,402\nBLOCKED AS SPAM: 3,117 (16.9%)\nQUARANTINED: 41\nTHRESHOLD ALERTS: none")
            };

            m.incidentSummary = "A spoofed look-alike domain delivered an urgent credential-harvesting email with a deceptive link, consistent with a phishing campaign.";
            m.recommendedActionText = "Block the sender domain and link, recall the email, and reset credentials for anyone who clicked.";
            m.correctResponseExplanation = "The campaign is the problem, not any single device. Blocking the malicious domain, link and sender stops every recipient from being harmed.";
            m.expectedDecision = SecurityDecision.BlockAccess;
            m.partialDecision = SecurityDecision.IsolateDevice;
            m.outcomes = new[]
            {
                Outcome(m, SecurityDecision.BlockAccess,
                    "The look-alike domain was blocked at the gateway and the message recalled from all 212 mailboxes. The three users who clicked were forced to reset their passwords before any account was misused.",
                    "Correct. Blocking the sender, link and domain stops the campaign at its source and protects everyone who has not yet clicked."),
                Outcome(m, SecurityDecision.IsolateDevice,
                    "You isolated the first clicker's workstation, which stopped that machine communicating, but the email stayed in the other mailboxes and the fake site stayed reachable. Eleven more staff submitted their passwords before the domain was blocked.",
                    "Partly effective. Isolating one device contained a single victim but did not remove the phishing message or block the malicious domain. The campaign itself needed to be stopped."),
                Outcome(m, SecurityDecision.AllowAccess,
                    "The messages stayed in every inbox. Nine employees entered their credentials on the fake page, and the attacker began using them within the hour.",
                    "Incorrect. A spoofed domain, a deceptive link and an urgent credential request are textbook phishing indicators. Allowing the email to stand put every recipient at risk.")
            };
            Finish(m);
            return m;
        }

        // ---------------------------------------------------------------- Mission 3

        static MissionData BuildMission3()
        {
            var m = NewMission(3, "EndpointMalware");
            m.title = "Endpoint Malware";
            m.subtitle = "Suspicious executable";
            m.conceptsTaught = "Malware detection, persistence mechanisms, command-and-control beaconing, endpoint isolation";
            m.briefing = "Endpoint protection has flagged an unusual program on an HR workstation. The user opened an invoice attachment earlier today. Find out whether the program is malware and contain it.";
            m.briefingDialogue = new[]
            {
                L(Supervisor, "WS-HR-014. Priya Nair reports nothing unusual, which is exactly what worries me."),
                L(Senior, "Check where the file lives, whether it is signed, and what it talks to.")
            };
            m.debriefDialogue = new[]
            {
                L(Senior, "Invoice lure, fake system process, beacon to 198.51.100.23. Write that address down; it will come up again."),
                L(Supervisor, "Stolen credentials, then malware. NIGHTJAR is building a chain, link by link.")
            };
            m.alertTitle = "Suspicious executable activity on HR workstation";
            m.alertDescription = "Endpoint protection flagged an unsigned executable running from a user profile folder on WS-HR-014.";
            m.affectedTarget = "WS-HR-014 (HR workstation, Priya Nair)";
            m.alertSeverity = Severity.High;
            m.initialThreatLevel = ThreatLevel.High;
            m.simulationStartTime = "11:02:00";
            m.detectionTime = "11:03:15";
            m.targetTimeSeconds = 300f;

            m.evidence = new List<EvidenceData>
            {
                Ev(3, 1, "UnknownExe", "Unknown Executable", EvidenceCategory.FileInformation, Severity.High, true,
                   "Properties of the running file.",
                   "A file posing as a Windows system process but located in a user folder, unsigned and seen on only one device in the company, is a typical malware disguise. Genuine system files live in protected directories and are digitally signed.",
                   "FILE: svchost32.exe\nPATH: C:\\Users\\pnair\\AppData\\Roaming\\Temp\\svchost32.exe\nSIGNATURE: NONE\nSHA-256: 4F2A...91C7 (fictional)\nFIRST SEEN IN COMPANY: 11:01:12 TODAY\nPREVALENCE: 1 DEVICE"),
                Ev(3, 2, "Persistence", "Persistence Attempt", EvidenceCategory.ProcessActivity, Severity.High, true,
                   "Changes made to start the program automatically.",
                   "The program registered itself to run at every login through a registry Run key and a scheduled task. Malware does this so it survives reboots; legitimate temporary files never need to.",
                   "11:01:40 REGISTRY WRITE HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run\\SysHelper = svchost32.exe\n11:01:44 SCHEDULED TASK CREATED 'SysHelperUpdate' (AT LOGON)\nPARENT PROCESS: invoice_Q3.pdf.exe"),
                Ev(3, 3, "Beacon", "Suspicious Outbound Connection", EvidenceCategory.NetworkTraffic, Severity.High, true,
                   "Network connections made by the executable.",
                   "Regular small connections to an unknown external address every sixty seconds are beaconing: the infected machine checking in with an attacker's command server.",
                   "SOURCE: WS-HR-014 (10.20.6.14)\nDESTINATION: 198.51.100.23:443 (no reverse DNS, not a known business service)\nPATTERN: 142 bytes out every 60 seconds since 11:01:50\nPROCESS: svchost32.exe"),
                Ev(3, 4, "AvUpdate", "Antivirus Signature Update", EvidenceCategory.ProcessActivity, Severity.Low, false,
                   "Scheduled update of the endpoint protection signatures.",
                   "A signed vendor process that updates on schedule from the vendor's own servers. Its network traffic is expected and not a sign of compromise.",
                   "PROCESS: avupdate.exe (signed by security vendor)\nDESTINATION: updates.avvendor.example:443\nSCHEDULE: every 4 hours\nSTATUS: SUCCESS"),
                Ev(3, 5, "PrinterDriver", "Printer Driver Installation", EvidenceCategory.FileInformation, Severity.Low, false,
                   "A driver package installed on the workstation this morning.",
                   "The driver is digitally signed, was deployed through the IT software catalogue and matches an approved change. A file that looks unusual is not automatically malicious.",
                   "PACKAGE: office-printer-driver-3.2.msi\nSIGNATURE: VALID (printer manufacturer)\nDEPLOYED BY: IT software catalogue\nCHANGE TICKET: CHG-2210 (approved)")
            };

            m.incidentSummary = "An unsigned executable masquerading as a system process established persistence and is beaconing to an unknown external server, consistent with active malware.";
            m.recommendedActionText = "Isolate the workstation from the network, preserve it for forensics and remove the malware.";
            m.correctResponseExplanation = "The malware is running on the endpoint, so the endpoint must be removed from the network. Isolation stops command-and-control and spread while preserving the evidence.";
            m.expectedDecision = SecurityDecision.IsolateDevice;
            m.partialDecision = SecurityDecision.BlockAccess;
            m.outcomes = new[]
            {
                Outcome(m, SecurityDecision.IsolateDevice,
                    "WS-HR-014 was cut off from the network. The beaconing stopped, the malware could not reach its command server or spread, and the machine was preserved for forensic imaging.",
                    "Correct. Isolating the endpoint contains active malware while keeping the evidence intact. Blocking an account would not stop a program already running on the machine."),
                Outcome(m, SecurityDecision.BlockAccess,
                    "You disabled the user's account, which limited some activity, but the malware stayed active on the workstation and kept contacting its command server.",
                    "Partly effective. Disabling the account limits what the attacker can do with the user's identity, but the infected endpoint still needed to be removed from the network."),
                Outcome(m, SecurityDecision.AllowAccess,
                    "The malware stayed connected. Within two hours it had harvested saved credentials and begun probing other HR systems.",
                    "Incorrect. An unsigned, disguised executable with persistence and beaconing is active malware. Leaving it connected let it spread and steal data.")
            };
            Finish(m);
            return m;
        }

        // ---------------------------------------------------------------- Mission 4

        static MissionData BuildMission4()
        {
            var m = NewMission(4, "NetworkIntrusion");
            m.title = "Network Intrusion";
            m.subtitle = "Lateral movement";
            m.conceptsTaught = "Network intrusion detection, reconnaissance, lateral movement, containment";
            m.briefing = "It is just after 03:00. An application server is behaving like an attacker's staging post. Establish whether the activity is genuine and decide how to contain it without breaking the wider network.";
            m.briefingDialogue = new[]
            {
                L(Supervisor, "Night shift only. You are the senior analyst on call, Analyst."),
                L(Senior, "Remember there are legitimate scanners and backups at night. Match each one against its schedule.")
            };
            m.debriefDialogue = new[]
            {
                L(Senior, "That server's address was 10.20.8.12. Keep it in mind."),
                L(Supervisor, "Whoever is inside is now hunting for privileged accounts. Be ready.")
            };
            m.alertTitle = "Internal server scanning restricted segments";
            m.alertDescription = "SRV-APP-02 is generating abnormal internal traffic and repeatedly attempting to reach services it has never used.";
            m.affectedTarget = "SRV-APP-02 (10.20.8.12)";
            m.alertSeverity = Severity.High;
            m.initialThreatLevel = ThreatLevel.High;
            m.simulationStartTime = "03:05:00";
            m.detectionTime = "03:07:51";
            m.targetTimeSeconds = 330f;

            m.evidence = new List<EvidenceData>
            {
                Ev(4, 1, "PortScan", "Port Scanning Activity", EvidenceCategory.NetworkTraffic, Severity.High, true,
                   "Connection attempts from the server across the database subnet.",
                   "Thousands of connection attempts across many ports and hosts within minutes is port scanning: an attacker mapping the network for services to attack. An application server has no reason to do this.",
                   "SOURCE: SRV-APP-02 (10.20.8.12)\nTARGET RANGE: 10.20.9.0/24, ports 1-1024\nSYN PACKETS: 4,102 IN 90 SECONDS\nBASELINE: fewer than 20 connections per hour to this subnet"),
                Ev(4, 2, "RestrictedAccess", "Repeated Restricted-Service Access", EvidenceCategory.SystemAudit, Severity.High, true,
                   "Denied access attempts to the backup and database administration services.",
                   "Thirty-eight denied attempts at administrative services this server has no business using suggests the attacker is probing for a way into more sensitive systems.",
                   "03:04:11-03:06:48 ACCESS DENIED x38\nSERVICES: DB-FIN-01 admin port 5985, BACKUP-01 management console\nACCOUNT USED: svc-reporting\nPOLICY: SRV-APP-02 NOT PERMITTED"),
                Ev(4, 3, "AbnormalTraffic", "Abnormal Internal Traffic", EvidenceCategory.NetworkTraffic, Severity.Medium, true,
                   "Data volume between the server and internal file shares.",
                   "2.3 GB moved to an internal staging share in the early hours is roughly forty times the normal volume. Attackers often stage data internally before moving it out.",
                   "SOURCE: SRV-APP-02\nDESTINATION: FS-STAGE-01 (internal file share)\nWINDOW: 02:40-03:06\nVOLUME: 2.3 GB (BASELINE: about 55 MB)\nPROTOCOL: SMB"),
                Ev(4, 4, "BackupWindow", "Scheduled Backup Window", EvidenceCategory.NetworkTraffic, Severity.Low, false,
                   "Nightly backup traffic from the backup server.",
                   "Large transfers between 01:00 and 02:00 from BACKUP-01 are expected and documented. This traffic is unrelated to SRV-APP-02.",
                   "SOURCE: BACKUP-01\nWINDOW: 01:00-02:00 daily\nVOLUME: about 180 GB\nSTATUS: COMPLETED, EXPECTED"),
                Ev(4, 5, "AuthorisedScanner", "Authorised Vulnerability Scanner", EvidenceCategory.NetworkTraffic, Severity.Low, false,
                   "Weekly internal vulnerability scan.",
                   "This scanner is registered, runs from a known address on a published schedule, and finished before the suspicious activity began. Scanning from an approved scanner is normal; scanning from an application server is not.",
                   "SOURCE: SCAN-01 (10.20.1.5), registered scanner\nSCHEDULE: Sunday 01:00-02:00\nAPPROVAL: SEC-CHG-118\nSTATUS: COMPLETED 02:03")
            };

            m.incidentSummary = "A compromised internal server is port scanning, probing restricted services and staging data, consistent with a network intrusion.";
            m.recommendedActionText = "Isolate the compromised server, preserve evidence and review the credentials used from it.";
            m.correctResponseExplanation = "The compromised server is the attacker's foothold. Isolating it contains the reconnaissance and the data staging in a single action.";
            m.expectedDecision = SecurityDecision.IsolateDevice;
            m.partialDecision = SecurityDecision.BlockAccess;
            m.outcomes = new[]
            {
                Outcome(m, SecurityDecision.IsolateDevice,
                    "SRV-APP-02 was cut off from the internal network. The scanning stopped, the staging transfer ended, and the server was kept intact for forensic analysis.",
                    "Correct. The server itself is compromised and acting as the attacker's foothold. Isolating it contains the intrusion and stops lateral movement."),
                Outcome(m, SecurityDecision.BlockAccess,
                    "You blocked the server's access to the restricted services, which stopped the denied attempts, but the server could still scan other segments and move data to the staging share.",
                    "Partly effective. Blocking specific services closes one door, but the compromised server remained connected and free to probe elsewhere."),
                Outcome(m, SecurityDecision.AllowAccess,
                    "The server kept scanning. By morning the attacker had mapped the database subnet and obtained administrative credentials for a finance server.",
                    "Incorrect. Port scanning, repeated restricted-service attempts and heavy internal transfers together describe a compromised internal host performing reconnaissance.")
            };
            Finish(m);
            return m;
        }

        // ---------------------------------------------------------------- Mission 5

        static MissionData BuildMission5()
        {
            var m = NewMission(5, "PrivilegeEscalation");
            m.title = "Privilege Escalation";
            m.subtitle = "Domain compromise";
            m.conceptsTaught = "Privilege escalation, least privilege, change management, incident response";
            m.briefing = "A service account has just become a domain administrator in the middle of the night. If this is the same intruder, this is the moment that decides whether NEXUS is breached. Investigate, decide, and close out the incident.";
            m.briefingDialogue = new[]
            {
                L(Supervisor, "Everything so far leads here. Take your time, but not too much."),
                L(Senior, "Ask who made the change, when, and whether any approved ticket covers it.")
            };
            m.debriefDialogue = new[]
            {
                L(Supervisor, "You followed this intruder from a stolen login to domain admin. That is what a full intrusion looks like, and why every earlier alert mattered."),
                L(Senior, "Escalation is where an incident becomes a breach. Catch the pattern early and you never get here.")
            };
            m.alertTitle = "Service account granted administrative privileges";
            m.alertDescription = "The service account svc-reporting was added to the Domain Admins group outside every approved maintenance window.";
            m.affectedTarget = "svc-reporting (service account)";
            m.alertSeverity = Severity.Critical;
            m.initialThreatLevel = ThreatLevel.Critical;
            m.simulationStartTime = "02:50:00";
            m.detectionTime = "02:52:20";
            m.targetTimeSeconds = 360f;

            m.evidence = new List<EvidenceData>
            {
                Ev(5, 1, "PrivilegeChange", "Out-of-Hours Privilege Assignment", EvidenceCategory.PrivilegeChange, Severity.Critical, true,
                   "Audit record of the group-membership change.",
                   "Privilege changes are only allowed in the approved Saturday 22:00 window with a change ticket. This one happened at 02:47 with no ticket, so it was not an authorised administrative action.",
                   "02:47:09 GROUP MEMBERSHIP CHANGE\nACCOUNT: svc-reporting ADDED TO Domain Admins\nCHANGED BY: svc-reporting (self-elevation)\nCHANGE TICKET: NONE\nAPPROVED WINDOW: Saturday 22:00-23:00"),
                Ev(5, 2, "UnrecognisedSession", "Unrecognised Session", EvidenceCategory.LoginHistory, Severity.High, true,
                   "Interactive session opened with the service account.",
                   "Service accounts run automated jobs and should never have interactive logins. This one came from SRV-APP-02, the server that was scanning the network earlier, linking the activity to the same intruder.",
                   "02:44:30 INTERACTIVE LOGON\nACCOUNT: svc-reporting\nSOURCE: SRV-APP-02 (10.20.8.12)\nNORMAL USAGE: BATCH JOBS ONLY, NO INTERACTIVE LOGON"),
                Ev(5, 3, "SensitiveAccess", "Suspicious Access to Sensitive Resources", EvidenceCategory.SystemAudit, Severity.High, true,
                   "Files and shares opened by the account after the privilege change.",
                   "Within minutes of gaining administrator rights the account opened payroll and HR archives that no reporting job has ever touched. That is data collection by someone with newly acquired power.",
                   "02:48:15-02:52:02 READ\n\\\\FIN-ARCHIVE\\Payroll\n\\\\HR-VAULT\\Personnel\nFILES OPENED: 312\nNORMAL ACCESS FOR ACCOUNT: reporting database only"),
                Ev(5, 4, "ChangeTicket", "Approved Change Ticket CHG-2291", EvidenceCategory.SystemAudit, Severity.Low, false,
                   "A change ticket for a patching task this week.",
                   "The ticket is real and approved but covers patching a different server. It does not authorise any change to svc-reporting.",
                   "TICKET: CHG-2291 (APPROVED)\nSCOPE: Patch SRV-WEB-01\nWINDOW: Saturday 22:00-23:00\nACCOUNTS AFFECTED: none"),
                Ev(5, 5, "BatchRun", "Normal Reporting Batch Run", EvidenceCategory.ProcessActivity, Severity.Low, false,
                   "The scheduled nightly job that uses this account.",
                   "The batch job ran at 02:00 as it does every night, from the reporting server, with normal permissions. It is expected behaviour and predates the escalation.",
                   "JOB: NIGHTLY-REPORTS\nACCOUNT: svc-reporting\nSTART: 02:00 EXIT: 02:09 SUCCESS\nHOST: RPT-01\nPERMISSIONS: standard")
            };

            m.incidentSummary = "A service account elevated itself to domain administrator outside any approved window and accessed sensitive data, consistent with privilege escalation by an intruder.";
            m.recommendedActionText = "Revoke the privileges, block the account's access, rotate its credentials and investigate what was accessed.";
            m.correctResponseExplanation = "The attacker's power comes from the stolen privilege on the account. Blocking and revoking the account's access ends it no matter where the attacker connects from.";
            m.expectedDecision = SecurityDecision.BlockAccess;
            m.partialDecision = SecurityDecision.IsolateDevice;
            m.outcomes = new[]
            {
                Outcome(m, SecurityDecision.BlockAccess,
                    "The administrator privileges were revoked, the session terminated and the service account's credentials rotated. Access to the payroll and HR archives ended before anything left the network, and the intrusion chain stopped here.",
                    "Correct. The account itself holds the stolen privilege, so blocking its access removes the attacker's power wherever they connect from."),
                Outcome(m, SecurityDecision.IsolateDevice,
                    "You isolated SRV-APP-02, which cut off the session you could see, but svc-reporting stayed in Domain Admins and the attacker used it from another system to copy the HR archive.",
                    "Partly effective. Isolation removed one connection point, but the stolen privilege remained valid and could be used from anywhere."),
                Outcome(m, SecurityDecision.AllowAccess,
                    "The attacker kept domain administrator rights. They created backdoor accounts and exported the payroll and HR archives, and NEXUS must now assume complete domain compromise.",
                    "Incorrect. An unauthorised, out-of-hours self-elevation with no ticket is a critical privilege escalation. Allowing it hands over the whole domain.")
            };
            Finish(m);
            return m;
        }
    }
}
