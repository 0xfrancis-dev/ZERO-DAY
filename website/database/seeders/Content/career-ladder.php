<?php

/**
 * Display copy of the fictional NEXUS career ladder, taken from the .NET engine's CareerLadder.cs (the engine is the
 * authority on eligibility; this only lets the website and app SHOW the ladder). Salaries are fictional NEXUS credits.
 * If the engine's ladder changes, update this file in the same change.
 */
return [
    ['index' => 0, 'key' => 'trainee', 'title' => 'Cybersecurity Trainee', 'salary' => 1800, 'requirements' => []],
    ['index' => 1, 'key' => 'junior', 'title' => 'Junior Security Analyst', 'salary' => 2600, 'requirements' => [
        'cert:cybersecurity-foundations' => 'Academy certificate: Cybersecurity Foundations',
        'missions:M01+M02' => 'Pass missions M01, M02',
        'avg:70' => 'Average mission score of 70 or more',
        'conduct:accused_carter' => 'No unresolved accusation made without evidence',
    ]],
    ['index' => 2, 'key' => 'analyst', 'title' => 'Security Analyst', 'salary' => 3500, 'requirements' => [
        'cert:linux-command-line' => 'Academy certificate: Linux and Command Line',
        'cert:networking-fundamentals' => 'Academy certificate: Networking Fundamentals',
        'missions:M03+M04' => 'Pass missions M03, M04',
        'avg:75' => 'Average mission score of 75 or more',
        'trust:1' => 'Colleague trust averaging +1 or better',
        'conduct:wiped_evidence' => 'No unresolved destruction of evidence',
        'conduct:broke_production' => 'No unresolved disruption of production services',
    ]],
    ['index' => 3, 'key' => 'senior', 'title' => 'Senior Security Analyst', 'salary' => 4800, 'requirements' => [
        'cert:siem-log-analysis' => 'Academy certificate: SIEM and Log Analysis',
        'cert:digital-forensics' => 'Academy certificate: Digital Forensics',
        'missions:M05+M06' => 'Pass missions M05, M06',
        'avg:80' => 'Average mission score of 80 or more',
        'trust:2' => 'Colleague trust averaging +2 or better',
    ]],
    ['index' => 4, 'key' => 'ir-specialist', 'title' => 'Incident Response Specialist', 'salary' => 6200, 'requirements' => [
        'cert:incident-response' => 'Academy certificate: Incident Response',
        'count:8' => 'Pass at least 8 missions',
        'avg:85' => 'Average mission score of 85 or more',
        'trust:3' => 'Colleague trust averaging +3 or better',
    ]],
    ['index' => 5, 'key' => 'secops-manager', 'title' => 'Security Operations Manager', 'salary' => 8000, 'requirements' => [
        'cert:security-governance-risk' => 'Academy certificate: Security Governance and Risk',
        'cert:cloud-security' => 'Academy certificate: Cloud Security',
        'count:12' => 'Pass at least 12 missions',
        'avg:88' => 'Average mission score of 88 or more',
        'trust:4' => 'Colleague trust averaging +4 or better',
    ]],
];
