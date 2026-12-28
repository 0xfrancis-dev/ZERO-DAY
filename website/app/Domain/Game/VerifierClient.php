<?php

declare(strict_types=1);

namespace App\Domain\Game;

/**
 * Calls the ZeroDay.Verifier program (the authoritative game logic) with one JSON request and returns its JSON answer.
 *
 * The command is an ARRAY run without a shell, so no user input can ever be interpreted as a command. Requests have a
 * timeout and a size limit. A failing or hung verifier raises VerifierException; it never returns a made-up result.
 */
class VerifierClient
{
    /** @param list<string> $command e.g. ['dotnet', '/opt/zeroday/ZeroDay.Verifier.dll'] */
    public function __construct(
        private readonly array $command,
        private readonly int $timeoutSeconds = 20,
        private readonly int $maxRequestBytes = 2_097_152,
        private readonly int $maxResponseBytes = 4_194_304,
    ) {
        if ($command === []) {
            throw new VerifierException('No verifier command is configured.');
        }
    }

    /**
     * @param array<string,mixed> $request
     * @return array<string,mixed>
     */
    public function call(array $request): array
    {
        $json = json_encode($request, JSON_UNESCAPED_SLASHES | JSON_UNESCAPED_UNICODE | JSON_THROW_ON_ERROR);
        if (strlen($json) > $this->maxRequestBytes) {
            throw new VerifierException('Request is too large.');
        }

        $process = @proc_open(
            $this->command,
            [0 => ['pipe', 'r'], 1 => ['pipe', 'w'], 2 => ['pipe', 'w']],
            $pipes,
            null,
            // Inherit the normal environment (Windows needs SystemRoot, USERPROFILE etc. for dotnet to start) and add two switches.
            array_merge(getenv() ?: [], ['DOTNET_CLI_TELEMETRY_OPTOUT' => '1', 'DOTNET_NOLOGO' => '1']),
        );
        if (!is_resource($process)) {
            throw new VerifierException('Could not start the verifier.');
        }

        stream_set_blocking($pipes[1], false);
        stream_set_blocking($pipes[2], false);

        // write the request, then close stdin so the verifier sees end-of-input
        $written = 0;
        $len = strlen($json);
        stream_set_blocking($pipes[0], true);
        while ($written < $len) {
            $n = @fwrite($pipes[0], substr($json, $written, 65536));
            if ($n === false || $n === 0) {
                break;
            }
            $written += $n;
        }
        fclose($pipes[0]);

        $out = '';
        $err = '';
        $deadline = microtime(true) + $this->timeoutSeconds;
        while (true) {
            $status = proc_get_status($process);
            $read = [$pipes[1], $pipes[2]];
            $w = $e = null;
            if (@stream_select($read, $w, $e, 0, 200000) > 0) {
                foreach ($read as $stream) {
                    $chunk = fread($stream, 65536);
                    if ($chunk !== false && $chunk !== '') {
                        if ($stream === $pipes[1]) {
                            $out .= $chunk;
                        } else {
                            $err .= substr($chunk, 0, 2000);
                        }
                    }
                }
            }
            if (strlen($out) > $this->maxResponseBytes) {
                $this->kill($process, $pipes);
                throw new VerifierException('The verifier produced too much output.');
            }
            if (!$status['running']) {
                $out .= (string) stream_get_contents($pipes[1]);
                break;
            }
            if (microtime(true) > $deadline) {
                $this->kill($process, $pipes);
                throw new VerifierException('The verifier timed out.');
            }
        }
        fclose($pipes[1]);
        fclose($pipes[2]);
        proc_close($process);

        $decoded = json_decode($out, true);
        if (!is_array($decoded)) {
            throw new VerifierException('The verifier returned an unreadable answer.' . ($err !== '' ? ' (' . trim($err) . ')' : ''));
        }
        return $decoded;
    }

    /** @param resource $process @param array<int,resource> $pipes */
    private function kill($process, array $pipes): void
    {
        proc_terminate($process, 9);
        foreach ([1, 2] as $i) {
            if (isset($pipes[$i]) && is_resource($pipes[$i])) {
                fclose($pipes[$i]);
            }
        }
        proc_close($process);
    }
}
