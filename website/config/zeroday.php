<?php

return [
    'issuer' => env('ZERODAY_ISSUER', 'ZERO//DAY Academy'),

    // Shown with every verification result. Required honesty: these are NOT externally accredited qualifications.
    'disclaimer' => 'ZERO//DAY certificates are platform-issued learning credentials. They are not government-recognised '
        . 'qualifications and are not equivalent to external industry certifications.',

    'certificate_keys' => [
        'public' => env('ZERODAY_CERT_PUBLIC_KEY'),
        'secret' => env('ZERODAY_CERT_SECRET_KEY'), // keep ONLY on the issuing server; never commit
    ],

    // Owner decision 2026-12-25: the .NET verifier integration is now in scope. Set false to switch the game/career routes off.
    'game_api_enabled' => (bool) env('ZERODAY_GAME_API_ENABLED', true),

    'verifier' => [
        // Pipe-separated so it stays a plain env value, e.g. "dotnet|/opt/zeroday/ZeroDay.Verifier.dll"
        'command' => array_values(array_filter(explode('|', (string) env('ZERODAY_VERIFIER_COMMAND', 'dotnet|/opt/zeroday/ZeroDay.Verifier.dll')))),
        'timeout' => (int) env('ZERODAY_VERIFIER_TIMEOUT', 20),
    ],

    // Academy rules (owner decisions 2026-12-20): lessons must be finished before the final assessment; lessons open in any order.
    'require_lessons_for_assessment' => (bool) env('ZERODAY_REQUIRE_LESSONS', true),
    'sequential_lessons' => (bool) env('ZERODAY_SEQUENTIAL_LESSONS', false),
    // Set true only after a qualified reviewer has approved the lesson and question content.
    'content_reviewed' => (bool) env('ZERODAY_CONTENT_REVIEWED', false),

    // Download centre. A button is shown only for a link that is set; empty means "not published yet" (no dead buttons).
    'downloads' => [
        'android_apk' => env('ZERODAY_DOWNLOAD_ANDROID_APK'),
        'android_version' => env('ZERODAY_DOWNLOAD_ANDROID_VERSION'),
        'windows_game' => env('ZERODAY_DOWNLOAD_WINDOWS_GAME'),
        'windows_version' => env('ZERODAY_DOWNLOAD_WINDOWS_VERSION'),
        'ios_url' => env('ZERODAY_DOWNLOAD_IOS_URL'),
    ],

    'assessment_cooldown_seconds' => (int) env('ZERODAY_ASSESSMENT_COOLDOWN', 30),
];
