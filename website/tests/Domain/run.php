<?php

declare(strict_types=1);

/**
 * Dependency-free tests for the framework-free domain code (no Composer, no Laravel needed).
 *
 *   php tests/Domain/run.php
 *   ZERODAY_VERIFIER_DLL=/path/to/ZeroDay.Verifier.dll php tests/Domain/run.php     # also runs the PHP -> .NET round trip
 */

require __DIR__ . '/../../app/Domain/Certificates/CertificateSigner.php';
require __DIR__ . '/../../app/Domain/Certificates/PublicIdGenerator.php';
require __DIR__ . '/../../app/Domain/Academy/AssessmentScorer.php';
require __DIR__ . '/../../app/Domain/Game/VerifierException.php';
require __DIR__ . '/../../app/Domain/Game/VerifierClient.php';

use App\Domain\Academy\AssessmentScorer;
use App\Domain\Certificates\CertificateSigner;
use App\Domain\Certificates\PublicIdGenerator;
use App\Domain\Game\VerifierClient;
use App\Domain\Game\VerifierException;

$passed = 0;
$failed = 0;

function check(bool $ok, string $name): void
{
    global $passed, $failed;
    if ($ok) {
        $passed++;
        echo "  PASS  $name\n";
    } else {
        $failed++;
        echo "  FAIL  $name\n";
    }
}

function throws(callable $fn, string $class = Throwable::class): bool
{
    try {
        $fn();
    } catch (Throwable $e) {
        return $e instanceof $class;
    }
    return false;
}

echo "ZERO//DAY backend domain tests\n\n";

// ---------- certificate signing ----------
$keys = CertificateSigner::generateKeypair();
$signer = new CertificateSigner($keys['secret'], $keys['public']);
$verifyOnly = new CertificateSigner(null, $keys['public']);
$cert = [
    'id' => 'ZD-7K2M-Q9XH-4TBD-R8WN', 'holder' => 'Ada Obi', 'programme' => 'cybersecurity-foundations',
    'title' => 'Cybersecurity Foundations', 'skills' => ['Log analysis', 'Linux basics', 'Triage'],
    'issued_at' => '2031-03-20', 'issuer' => 'ZERO//DAY Academy', 'version' => 1,
];
$sig = $signer->sign($cert);

check(strlen($sig) > 60 && preg_match('/^[A-Za-z0-9_-]+$/', $sig) === 1, 'signature is URL-safe base64');
check($verifyOnly->verify($cert, $sig), 'a verify-only signer (public key) accepts a genuine certificate');
check(throws(fn () => $verifyOnly->sign($cert), InvalidArgumentException::class), 'a verify-only signer cannot sign');
foreach (['holder' => 'Ada Obi Jr', 'programme' => 'incident-response', 'title' => 'Incident Response', 'issued_at' => '2031-03-21', 'issuer' => 'Someone Else', 'version' => 2, 'id' => 'ZD-AAAA-BBBB-CCCC-DDDD'] as $field => $value) {
    $forged = $cert;
    $forged[$field] = $value;
    check(!$verifyOnly->verify($forged, $sig), "changing '$field' invalidates the signature");
}
$forged = $cert;
$forged['skills'][] = 'Penetration testing';
check(!$verifyOnly->verify($forged, $sig), "adding a skill invalidates the signature");
$reordered = $cert;
$reordered['skills'] = ['Triage', 'Log analysis', 'Linux basics'];
check($verifyOnly->verify($reordered, $sig), 'skill order does not matter');
$other = CertificateSigner::generateKeypair();
check(!(new CertificateSigner(null, $other['public']))->verify($cert, $sig), 'a different public key rejects it');
check(!$verifyOnly->verify($cert, 'AAAA') && !$verifyOnly->verify($cert, '') && !$verifyOnly->verify($cert, str_repeat('A', 86)), 'garbage signatures are rejected, not crashed on');
check(!$verifyOnly->verify(['id' => 'x'], $sig), 'a certificate missing fields is rejected');
check(throws(fn () => new CertificateSigner(null, 'not-a-key'), InvalidArgumentException::class), 'a malformed public key is refused');
check($signer->sign($cert) === $sig, 'Ed25519 signatures are deterministic');

// ---------- public ids ----------
$ids = [];
for ($i = 0; $i < 2000; $i++) {
    $ids[PublicIdGenerator::generate()] = true;
}
check(count($ids) === 2000, '2,000 generated ids are all different');
check(count(array_filter(array_keys($ids), [PublicIdGenerator::class, 'isValid'])) === 2000, 'every generated id matches the public format');
check(!PublicIdGenerator::isValid('ZD-1234-0OIL-ABCD-EFGH') && !PublicIdGenerator::isValid('zd-7k2m-q9xh-4tbd-r8wn') && !PublicIdGenerator::isValid("ZD-7K2M-Q9XH-4TBD-R8WN\n") && !PublicIdGenerator::isValid('1; DROP TABLE'), 'look-alike characters, lower case, trailing newline and junk are rejected');

// ---------- assessment scoring ----------
$questions = [
    ['id' => 1, 'type' => 'single', 'correct' => ['b'], 'points' => 2],
    ['id' => 2, 'type' => 'multi', 'correct' => ['a', 'c'], 'points' => 2],
    ['id' => 3, 'type' => 'truefalse', 'correct' => [false], 'points' => 1],
    ['id' => 4, 'type' => 'short', 'correct' => ['grep', 'GREP command'], 'points' => 1],
];
$all = AssessmentScorer::score($questions, [1 => 'b', 2 => ['c', 'a'], 3 => false, 4 => '  Grep  ']);
check($all['percent'] === 100 && $all['earned'] === 6 && $all['possible'] === 6, 'a fully correct paper scores 100%');
$part = AssessmentScorer::score($questions, ['1' => 'b', '2' => ['a'], '3' => 'false', '4' => 'cat']);
check($part['earned'] === 3 && $part['percent'] === 50 && $part['details'] === [1 => true, 2 => false, 3 => true, 4 => false], 'partial credit, string keys and "false" strings are handled');
check(AssessmentScorer::score($questions, [])['percent'] === 0, 'an empty paper scores 0%');
check(AssessmentScorer::score($questions, [1 => ['b'], 2 => 'a', 3 => 'maybe', 4 => ['grep']])['earned'] === 0, 'wrong answer shapes score nothing and do not crash');
check(AssessmentScorer::score([], [1 => 'x'])['percent'] === 0, 'no questions gives 0%, no division by zero');
check(AssessmentScorer::passed(['percent' => 70], 70) && !AssessmentScorer::passed(['percent' => 69], 70), 'the pass mark is inclusive');
check(AssessmentScorer::canAttempt(3, 3, null, 0) !== null && AssessmentScorer::canAttempt(2, 3, null, 0) === null, 'the attempt limit is enforced');
check(str_contains((string) AssessmentScorer::canAttempt(0, 3, 10, 60), '50 more seconds') && AssessmentScorer::canAttempt(0, 3, 90, 60) === null, 'the cooldown is enforced');
check(AssessmentScorer::canAttempt(99, 0, null, 0) === null, 'max attempts of 0 means unlimited');

// ---------- verifier client ----------
check(throws(fn () => new VerifierClient([]), VerifierException::class), 'an empty verifier command is refused');
check(throws(fn () => (new VerifierClient(['/definitely/not/a/program']))->call(['action' => 'career']), VerifierException::class), 'a missing verifier program raises, it does not invent a result');
check(throws(fn () => (new VerifierClient([PHP_BINARY, '-r', 'echo "not json";']))->call(['action' => 'x']), VerifierException::class), 'an unreadable answer raises');
check(throws(fn () => (new VerifierClient([PHP_BINARY, '-r', 'sleep(10);'], 1))->call(['action' => 'x']), VerifierException::class), 'a hung verifier is killed after the timeout');
check(throws(fn () => (new VerifierClient([PHP_BINARY, '-r', 'echo str_repeat("x", 5000);'], 10, 1000, 1000))->call(['action' => 'x']), VerifierException::class), 'runaway output is cut off');
check(throws(fn () => (new VerifierClient([PHP_BINARY, '-r', 'echo "{}";'], 5, 100))->call(['pad' => str_repeat('x', 500)]), VerifierException::class), 'an oversized request is refused');
$echo = (new VerifierClient([PHP_BINARY, '-r', 'echo stream_get_contents(STDIN);']))->call(['action' => 'ping', 'text' => "quote\" \$(rm -rf /) ; `id` é"]);
check(($echo['text'] ?? '') === "quote\" \$(rm -rf /) ; `id` é", 'hostile text is passed as data, never as a shell command');

$dll = getenv('ZERODAY_VERIFIER_DLL');
if ($dll !== false && is_file($dll)) {
    $v = new VerifierClient(['dotnet', $dll]);

    $career = $v->call(['action' => 'career', 'profile' => null, 'certificates' => []]);
    check(($career['ok'] ?? false) === true && str_contains($career['career'], 'NEXUS CAREER RECORD'), 'ROUND TRIP: the .NET verifier answers a career request from PHP');

    $start = $v->call(['action' => 'start-attempt', 'profile' => null, 'certificates' => [], 'missionId' => 'M01', 'difficulty' => 'Beginner']);
    check(($start['ok'] ?? false) === true && $start['attemptId'] === 1, 'ROUND TRIP: a new player is given attempt 1 for M01');
    $locked = $v->call(['action' => 'start-attempt', 'profile' => null, 'certificates' => [], 'missionId' => 'M02', 'difficulty' => 'Beginner']);
    check(($locked['ok'] ?? true) === false && str_contains($locked['error'], 'locked'), 'ROUND TRIP: M02 is refused while locked');

    $commands = [
        'cat /var/log/auth.log',
        'evidence add /var/log/auth.log "FAILED.*src=203.0.113.47"',
        'evidence add /var/log/auth.log "LOGIN SUCCESS user=dcarter src=203.0.113.47"',
        'evidence add /var/log/auth.log "FILE ACCESS user=dcarter"',
        'cat /srv/it/vpn_geo.csv',
        'cat /srv/it/device_inventory.txt',
        'cat /srv/security/badge_log.txt',
        'report --verdict compromised --account dcarter --ip 203.0.113.47 --action reset-credentials',
    ];
    $transcript = array_map(fn (string $c): array => ['k' => 'cmd', 't' => $c, 'n' => '', 'c' => 0], $commands);
    $submit = $v->call(['action' => 'submit-attempt', 'profile' => $start['profile'], 'certificates' => [], 'missionId' => 'M01', 'difficulty' => 'Beginner', 'attemptId' => 1, 'transcript' => $transcript, 'score' => 100]);
    check(($submit['ok'] ?? false) === true && $submit['result']['score'] === 100 && $submit['result']['passed'] === true, 'ROUND TRIP: a hand-written perfect transcript is replayed and scored 100 by the engine');
    check($submit['summary']['balance'] === 1980 && $submit['summary']['passed'] === ['M01'], 'ROUND TRIP: pay and mission record come back from the server logic');

    $weak = $v->call(['action' => 'submit-attempt', 'profile' => $start['profile'], 'certificates' => [], 'missionId' => 'M01', 'difficulty' => 'Beginner', 'attemptId' => 1,
        'transcript' => [['k' => 'cmd', 't' => 'report --verdict benign --account dcarter --ip 203.0.113.47 --action ignore', 'n' => '', 'c' => 0]], 'score' => 100, 'passed' => true]);
    check(($weak['ok'] ?? false) === true && $weak['result']['passed'] === false && $weak['result']['score'] < 60, 'ROUND TRIP: claiming score 100 in the request changes nothing; the engine marks the bad report itself');

    $replay = $v->call(['action' => 'submit-attempt', 'profile' => $submit['profile'], 'certificates' => [], 'missionId' => 'M01', 'difficulty' => 'Beginner', 'attemptId' => 1, 'transcript' => $transcript]);
    check(($replay['ok'] ?? true) === false && str_contains($replay['error'], 'next open attempt'), 'ROUND TRIP: resubmitting the same attempt is refused');

    $none = $v->call(['action' => 'promote', 'profile' => $submit['profile'], 'certificates' => []]);
    check(str_contains($none['message'], 'Not eligible'), 'ROUND TRIP: no promotion without the missions and certificates');
} else {
    echo "  SKIP  PHP -> .NET round trip (set ZERODAY_VERIFIER_DLL to run it)\n";
}

echo "\n$passed passed, $failed failed\n";
exit($failed === 0 ? 0 : 1);
