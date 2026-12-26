<?php

declare(strict_types=1);

namespace App\Domain\Certificates;

/**
 * Minimal QR Code encoder (ISO/IEC 18004): byte mode, error-correction level M, versions 1-10 (up to 213 bytes).
 * Framework-free so it can be tested without Composer. Output is a boolean matrix: true = dark module.
 * Written for verification links (short ASCII URLs); it is not a general-purpose QR library.
 */
final class QrCode
{
    /** version => [data codewords per block group list as [count, dataPerBlock], EC codewords per block] for level M */
    private const BLOCKS = [
        1 => [[[1, 16]], 10], 2 => [[[1, 28]], 16], 3 => [[[1, 44]], 26], 4 => [[[2, 32]], 18], 5 => [[[2, 43]], 24],
        6 => [[[4, 27]], 16], 7 => [[[4, 31]], 18], 8 => [[[2, 38], [2, 39]], 22], 9 => [[[3, 36], [2, 37]], 22], 10 => [[[4, 43], [1, 44]], 26],
    ];

    private const ALIGN = [1 => [], 2 => [6, 18], 3 => [6, 22], 4 => [6, 26], 5 => [6, 30], 6 => [6, 34], 7 => [6, 22, 38], 8 => [6, 24, 42], 9 => [6, 26, 46], 10 => [6, 28, 50]];

    /** @var array<int,int> */
    private static array $exp = [];
    /** @var array<int,int> */
    private static array $log = [];

    /** @return list<list<bool>> */
    public static function encode(string $text): array
    {
        $bytes = array_values(unpack('C*', $text) ?: []);
        $len = count($bytes);

        $version = 0;
        for ($v = 1; $v <= 10; $v++) {
            $cap = self::dataCodewords($v);
            $countBits = $v <= 9 ? 8 : 16;
            if (4 + $countBits + 8 * $len <= $cap * 8) {
                $version = $v;
                break;
            }
        }
        if ($version === 0) {
            throw new \InvalidArgumentException('Text is too long for this QR encoder (max 213 bytes).');
        }

        // --- bit stream ---
        $bits = [];
        self::append($bits, 0b0100, 4);
        self::append($bits, $len, $version <= 9 ? 8 : 16);
        foreach ($bytes as $b) {
            self::append($bits, $b, 8);
        }
        $capBits = self::dataCodewords($version) * 8;
        self::append($bits, 0, min(4, $capBits - count($bits)));
        while (count($bits) % 8 !== 0) {
            $bits[] = 0;
        }
        $data = [];
        for ($i = 0; $i < count($bits); $i += 8) {
            $byte = 0;
            for ($j = 0; $j < 8; $j++) {
                $byte = ($byte << 1) | $bits[$i + $j];
            }
            $data[] = $byte;
        }
        for ($pad = 0xEC; count($data) < self::dataCodewords($version); $pad ^= 0xEC ^ 0x11) {
            $data[] = $pad;
        }

        $codewords = self::interleave($data, $version);

        // --- matrix ---
        $n = 17 + 4 * $version;
        $best = null;
        $bestPenalty = PHP_INT_MAX;
        for ($mask = 0; $mask < 8; $mask++) {
            [$m, $reserved] = self::blankMatrix($version);
            self::placeData($m, $reserved, $codewords, $mask, $n);
            self::drawFormat($m, $mask, $n);
            $p = self::penalty($m, $n);
            if ($p < $bestPenalty) {
                $bestPenalty = $p;
                $best = $m;
            }
        }
        return $best;
    }

    private static function dataCodewords(int $v): int
    {
        $t = 0;
        foreach (self::BLOCKS[$v][0] as [$count, $per]) {
            $t += $count * $per;
        }
        return $t;
    }

    /** @param list<int> $bits */
    private static function append(array &$bits, int $value, int $count): void
    {
        for ($i = $count - 1; $i >= 0; $i--) {
            $bits[] = ($value >> $i) & 1;
        }
    }

    /**
     * @param list<int> $data
     * @return list<int>
     */
    private static function interleave(array $data, int $version): array
    {
        self::initGf();
        [$groups, $ecLen] = self::BLOCKS[$version];
        $gen = self::generator($ecLen);
        $dataBlocks = [];
        $ecBlocks = [];
        $pos = 0;
        foreach ($groups as [$count, $per]) {
            for ($i = 0; $i < $count; $i++) {
                $block = array_slice($data, $pos, $per);
                $pos += $per;
                $dataBlocks[] = $block;
                $ecBlocks[] = self::remainder($block, $gen, $ecLen);
            }
        }
        $out = [];
        $max = max(array_map('count', $dataBlocks));
        for ($i = 0; $i < $max; $i++) {
            foreach ($dataBlocks as $b) {
                if (isset($b[$i])) {
                    $out[] = $b[$i];
                }
            }
        }
        for ($i = 0; $i < $ecLen; $i++) {
            foreach ($ecBlocks as $b) {
                $out[] = $b[$i];
            }
        }
        return $out;
    }

    private static function initGf(): void
    {
        if (self::$exp !== []) {
            return;
        }
        $x = 1;
        for ($i = 0; $i < 255; $i++) {
            self::$exp[$i] = $x;
            self::$log[$x] = $i;
            $x <<= 1;
            if ($x & 0x100) {
                $x ^= 0x11D;
            }
        }
        for ($i = 255; $i < 512; $i++) {
            self::$exp[$i] = self::$exp[$i - 255];
        }
    }

    private static function mul(int $a, int $b): int
    {
        return ($a === 0 || $b === 0) ? 0 : self::$exp[self::$log[$a] + self::$log[$b]];
    }

    /** @return list<int> generator polynomial coefficients without the leading 1 */
    private static function generator(int $degree): array
    {
        $poly = [1];
        for ($i = 0; $i < $degree; $i++) {
            $next = array_fill(0, count($poly) + 1, 0);
            foreach ($poly as $j => $c) {
                $next[$j] ^= $c;
                $next[$j + 1] ^= self::mul($c, self::$exp[$i]);
            }
            $poly = $next;
        }
        return array_slice($poly, 1);
    }

    /**
     * @param list<int> $block
     * @param list<int> $gen
     * @return list<int>
     */
    private static function remainder(array $block, array $gen, int $ecLen): array
    {
        $rem = array_fill(0, $ecLen, 0);
        foreach ($block as $b) {
            $factor = $b ^ array_shift($rem);
            $rem[] = 0;
            foreach ($gen as $i => $g) {
                $rem[$i] ^= self::mul($g, $factor);
            }
        }
        return $rem;
    }

    /** @return array{0:list<list<bool>>,1:list<list<bool>>} */
    private static function blankMatrix(int $version): array
    {
        $n = 17 + 4 * $version;
        $m = array_fill(0, $n, array_fill(0, $n, false));
        $r = array_fill(0, $n, array_fill(0, $n, false));
        $set = static function (int $x, int $y, bool $dark) use (&$m, &$r, $n): void {
            if ($x >= 0 && $x < $n && $y >= 0 && $y < $n) {
                $m[$y][$x] = $dark;
                $r[$y][$x] = true;
            }
        };
        // timing
        for ($i = 0; $i < $n; $i++) {
            $set(6, $i, $i % 2 === 0);
            $set($i, 6, $i % 2 === 0);
        }
        // finders with separators
        foreach ([[3, 3], [$n - 4, 3], [3, $n - 4]] as [$cx, $cy]) {
            for ($dy = -4; $dy <= 4; $dy++) {
                for ($dx = -4; $dx <= 4; $dx++) {
                    $d = max(abs($dx), abs($dy));
                    $set($cx + $dx, $cy + $dy, $d !== 2 && $d !== 4);
                }
            }
        }
        // alignment
        $pos = self::ALIGN[$version];
        $last = count($pos) - 1;
        foreach ($pos as $i => $px) {
            foreach ($pos as $j => $py) {
                if (($i === 0 && $j === 0) || ($i === 0 && $j === $last) || ($i === $last && $j === 0)) {
                    continue;
                }
                for ($dy = -2; $dy <= 2; $dy++) {
                    for ($dx = -2; $dx <= 2; $dx++) {
                        $set($px + $dx, $py + $dy, max(abs($dx), abs($dy)) !== 1);
                    }
                }
            }
        }
        // reserve format areas (drawn later per mask) and the dark module
        // (only mark them reserved: the timing modules that cross these areas keep their value)
        $reserve = static function (int $x, int $y) use (&$r): void {
            $r[$y][$x] = true;
        };
        for ($i = 0; $i < 9; $i++) {
            $reserve(8, $i);
            $reserve($i, 8);
        }
        for ($i = 0; $i < 8; $i++) {
            $reserve($n - 1 - $i, 8);
            $reserve(8, $n - 1 - $i);
        }
        $set(8, $n - 8, true);
        // version information
        if ($version >= 7) {
            $rem = $version;
            for ($i = 0; $i < 12; $i++) {
                $rem = ($rem << 1) ^ (($rem >> 11) * 0x1F25);
            }
            $bits = ($version << 12) | $rem;
            for ($i = 0; $i < 18; $i++) {
                $bit = (($bits >> $i) & 1) === 1;
                $a = $n - 11 + $i % 3;
                $b = intdiv($i, 3);
                $set($a, $b, $bit);
                $set($b, $a, $bit);
            }
        }
        return [$m, $r];
    }

    /**
     * @param list<list<bool>> $m
     * @param list<list<bool>> $reserved
     * @param list<int> $codewords
     */
    private static function placeData(array &$m, array $reserved, array $codewords, int $mask, int $n): void
    {
        $totalBits = count($codewords) * 8;
        $i = 0;
        for ($right = $n - 1; $right >= 1; $right -= 2) {
            if ($right === 6) {
                $right = 5;
            }
            for ($vert = 0; $vert < $n; $vert++) {
                for ($j = 0; $j < 2; $j++) {
                    $x = $right - $j;
                    $upward = (($right + 1) & 2) === 0;
                    $y = $upward ? $n - 1 - $vert : $vert;
                    if ($reserved[$y][$x]) {
                        continue;
                    }
                    $dark = false;
                    if ($i < $totalBits) {
                        $dark = (($codewords[$i >> 3] >> (7 - ($i & 7))) & 1) === 1;
                        $i++;
                    }
                    $m[$y][$x] = $dark !== self::maskBit($mask, $x, $y);
                }
            }
        }
    }

    private static function maskBit(int $mask, int $x, int $y): bool
    {
        return match ($mask) {
            0 => ($x + $y) % 2 === 0,
            1 => $y % 2 === 0,
            2 => $x % 3 === 0,
            3 => ($x + $y) % 3 === 0,
            4 => (intdiv($x, 3) + intdiv($y, 2)) % 2 === 0,
            5 => $x * $y % 2 + $x * $y % 3 === 0,
            6 => ($x * $y % 2 + $x * $y % 3) % 2 === 0,
            default => (($x + $y) % 2 + $x * $y % 3) % 2 === 0,
        };
    }

    /** @param list<list<bool>> $m */
    private static function drawFormat(array &$m, int $mask, int $n): void
    {
        $data = (0 << 3) | $mask; // error correction level M = 00
        $rem = $data;
        for ($i = 0; $i < 10; $i++) {
            $rem = ($rem << 1) ^ (($rem >> 9) * 0x537);
        }
        $bits = (($data << 10) | $rem) ^ 0x5412;
        $bit = static fn (int $i): bool => (($bits >> $i) & 1) === 1;
        for ($i = 0; $i <= 5; $i++) {
            $m[$i][8] = $bit($i);
        }
        $m[7][8] = $bit(6);
        $m[8][8] = $bit(7);
        $m[8][7] = $bit(8);
        for ($i = 9; $i < 15; $i++) {
            $m[8][14 - $i] = $bit($i);
        }
        for ($i = 0; $i < 8; $i++) {
            $m[8][$n - 1 - $i] = $bit($i);
        }
        for ($i = 8; $i < 15; $i++) {
            $m[$n - 15 + $i][8] = $bit($i);
        }
        $m[$n - 8][8] = true;
    }

    /** @param list<list<bool>> $m */
    private static function penalty(array $m, int $n): int
    {
        $score = 0;
        $dark = 0;
        $lines = [];
        for ($y = 0; $y < $n; $y++) {
            $lines[] = $m[$y];
            $col = [];
            for ($x = 0; $x < $n; $x++) {
                $col[] = $m[$x][$y];
                $dark += $m[$y][$x] ? 1 : 0;
            }
            $lines[] = $col;
        }
        $finderA = [true, false, true, true, true, false, true, false, false, false, false];
        $finderB = array_reverse($finderA);
        foreach ($lines as $line) {
            $run = 1;
            for ($i = 1; $i <= $n; $i++) {
                if ($i < $n && $line[$i] === $line[$i - 1]) {
                    $run++;
                } else {
                    if ($run >= 5) {
                        $score += 3 + $run - 5;
                    }
                    $run = 1;
                }
            }
            for ($i = 0; $i + 11 <= $n; $i++) {
                $w = array_slice($line, $i, 11);
                if ($w === $finderA || $w === $finderB) {
                    $score += 40;
                }
            }
        }
        for ($y = 0; $y < $n - 1; $y++) {
            for ($x = 0; $x < $n - 1; $x++) {
                if ($m[$y][$x] === $m[$y][$x + 1] && $m[$y][$x] === $m[$y + 1][$x] && $m[$y][$x] === $m[$y + 1][$x + 1]) {
                    $score += 3;
                }
            }
        }
        $total = $n * $n;
        $k = intdiv(abs($dark * 20 - $total * 10) + $total - 1, $total) - 1;
        return $score + max(0, $k) * 10;
    }
}
