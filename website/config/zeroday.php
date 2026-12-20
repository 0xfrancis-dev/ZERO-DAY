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

    // Owner decision: the .NET verifier integration is deferred. Game/career routes (routes/game.php) stay off until enabled.
    'game_api_enabled' => (bool) env('ZERODAY_GAME_API_ENABLED', false),

    'verifier' => [
        // Pipe-separated so it stays a plain env value, e.g. "dotnet|/opt/zeroday/ZeroDay.Verifier.dll"
        'command' => array_values(array_filter(explode('|', (string) env('ZERODAY_VERIFIER_COMMAND', 'dotnet|/opt/zeroday/ZeroDay.Verifier.dll')))),
        'timeout' => (int) env('ZERODAY_VERIFIER_TIMEOUT', 20),
    ],

    'assessment_cooldown_seconds' => (int) env('ZERODAY_ASSESSMENT_COOLDOWN', 30),
];
