<?php

declare(strict_types=1);

namespace App\Domain\Certificates;

/**
 * Builds a one-page A4 landscape certificate as a PDF (PDF 1.4, standard Helvetica fonts, no external libraries).
 * Framework-free. The QR code encodes the public verification URL; the PDF itself is NOT the proof: the verification
 * page re-checks the signature on the server, so a forged PDF fails to verify.
 */
final class CertificatePdf
{
    private const W = 842.0;
    private const H = 595.0;

    /** Helvetica glyph widths for ASCII 32..126 (1000 units per em). */
    private const WIDTHS = [
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584,
    ];

    /**
     * @param array{id:string,holder:string,title:string,skills:list<string>,issued_at:string,issuer:string,version:int} $c
     * @param list<list<bool>> $qr
     */
    public static function render(array $c, string $verifyUrl, array $qr, string $disclaimer): string
    {
        $o = '';
        // page frame: navy border with a thin cyan inner rule
        $o .= self::rgb(0.02, 0.07, 0.13, true) . "28 28 " . (self::W - 56) . " " . (self::H - 56) . " re 3 w S\n";
        $o .= self::rgb(0.13, 0.83, 0.93, true) . "38 38 " . (self::W - 76) . " " . (self::H - 76) . " re 0.75 w S\n";

        $o .= self::centered('ZERO//DAY ACADEMY', 500, 'F2', 14, [0.13, 0.55, 0.65], 3.0);
        $o .= self::centered('Certificate of Completion', 455, 'F2', 34, [0.02, 0.07, 0.13]);
        $o .= self::centered('This certifies that', 415, 'F1', 13, [0.3, 0.3, 0.3]);
        $holder = self::fit($c['holder'], 'F2', 30, 640);
        $o .= self::centered($holder, 372, 'F2', 30, [0.02, 0.07, 0.13]);
        $o .= self::centered('has completed the learning programme', 340, 'F1', 13, [0.3, 0.3, 0.3]);
        $o .= self::centered(self::fit($c['title'], 'F2', 22, 640), 306, 'F2', 22, [0.05, 0.4, 0.5]);

        $skills = $c['skills'] === [] ? '' : 'Skills covered: ' . implode(', ', $c['skills']);
        $y = 278;
        foreach (array_slice(self::wrap($skills, 'F1', 10.5, 600), 0, 2) as $line) {
            $o .= self::centered($line, $y, 'F1', 10.5, [0.3, 0.3, 0.3]);
            $y -= 14;
        }

        // details, bottom left
        $x = 70;
        $o .= self::text('Issued', $x, 150, 'F1', 9, [0.45, 0.45, 0.45]);
        $o .= self::text($c['issued_at'], $x, 136, 'F2', 12, [0.02, 0.07, 0.13]);
        $o .= self::text('Issued by', $x + 130, 150, 'F1', 9, [0.45, 0.45, 0.45]);
        $o .= self::text($c['issuer'], $x + 130, 136, 'F2', 12, [0.02, 0.07, 0.13]);
        $o .= self::text('Certificate ID', $x, 108, 'F1', 9, [0.45, 0.45, 0.45]);
        $o .= self::text($c['id'] . '   (version ' . $c['version'] . ')', $x, 94, 'F2', 12, [0.02, 0.07, 0.13]);

        // QR, bottom right
        $n = count($qr);
        $module = 3.0;
        $size = $n * $module;
        $qx = self::W - 70 - $size;
        $qy = 70.0;
        $o .= '1 1 1 rg ' . ($qx - 6) . ' ' . ($qy - 6) . ' ' . ($size + 12) . ' ' . ($size + 12) . " re f\n";
        $o .= "0 0 0 rg\n";
        for ($row = 0; $row < $n; $row++) {
            $col = 0;
            while ($col < $n) {
                if (!$qr[$row][$col]) {
                    $col++;
                    continue;
                }
                $start = $col;
                while ($col < $n && $qr[$row][$col]) {
                    $col++;
                }
                $o .= self::num($qx + $start * $module) . ' ' . self::num($qy + ($n - 1 - $row) * $module) . ' '
                    . self::num(($col - $start) * $module) . ' ' . self::num($module) . " re f\n";
            }
        }
        $o .= self::text('Scan to verify', $qx, $qy + $size + 12, 'F2', 9, [0.02, 0.07, 0.13]);
        $o .= self::text(self::fit($verifyUrl, 'F1', 7, 280), self::W - 70 - 280, $qy - 18, 'F1', 7, [0.45, 0.45, 0.45]);

        // disclaimer, bottom centre-left
        $y = 66;
        foreach (self::wrap($disclaimer, 'F1', 7.5, 440) as $line) {
            $o .= self::text($line, $x, $y, 'F1', 7.5, [0.45, 0.45, 0.45]);
            $y -= 10;
        }

        return self::document($o);
    }

    private static function document(string $content): string
    {
        $objs = [];
        $objs[1] = '<< /Type /Catalog /Pages 2 0 R >>';
        $objs[2] = '<< /Type /Pages /Kids [3 0 R] /Count 1 >>';
        $objs[3] = '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 ' . self::num(self::W) . ' ' . self::num(self::H) . '] '
            . '/Resources << /Font << /F1 5 0 R /F2 6 0 R >> >> /Contents 4 0 R >>';
        $objs[4] = '<< /Length ' . strlen($content) . " >>\nstream\n" . $content . "endstream";
        $objs[5] = '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>';
        $objs[6] = '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>';
        $objs[7] = '<< /Title (ZERO//DAY certificate) /Producer (ZERO//DAY Academy) >>';

        $pdf = "%PDF-1.4\n";
        $offsets = [];
        foreach ($objs as $i => $body) {
            $offsets[$i] = strlen($pdf);
            $pdf .= "$i 0 obj\n$body\nendobj\n";
        }
        $xref = strlen($pdf);
        $pdf .= "xref\n0 " . (count($objs) + 1) . "\n0000000000 65535 f \n";
        foreach ($offsets as $off) {
            $pdf .= sprintf("%010d 00000 n \n", $off);
        }
        $pdf .= "trailer\n<< /Size " . (count($objs) + 1) . " /Root 1 0 R /Info 7 0 R >>\nstartxref\n$xref\n%%EOF\n";
        return $pdf;
    }

    /** @param list<float> $rgb */
    private static function centered(string $s, float $y, string $font, float $size, array $rgb, float $spacing = 0.0): string
    {
        $w = self::width($s, $font, $size) + $spacing * max(0, strlen(self::encode($s)) - 1);
        return self::text($s, (self::W - $w) / 2, $y, $font, $size, $rgb, $spacing);
    }

    /** @param list<float> $rgb */
    private static function text(string $s, float $x, float $y, string $font, float $size, array $rgb, float $spacing = 0.0): string
    {
        return 'BT ' . self::rgb($rgb[0], $rgb[1], $rgb[2], false) . self::num($spacing) . ' Tc ' // always set: character spacing persists between text objects
            . "/$font " . self::num($size) . ' Tf ' . self::num($x) . ' ' . self::num($y) . ' Td (' . self::escape(self::encode($s)) . ") Tj ET\n";
    }

    private static function rgb(float $r, float $g, float $b, bool $stroke): string
    {
        return self::num($r) . ' ' . self::num($g) . ' ' . self::num($b) . ($stroke ? ' RG ' : ' rg ');
    }

    private static function num(float $n): string
    {
        $s = rtrim(rtrim(number_format($n, 2, '.', ''), '0'), '.');
        return $s === '' || $s === '-0' ? '0' : $s;
    }

    /** Convert UTF-8 to the single-byte WinAnsi (CP1252) the standard fonts use; unmappable characters become '?'. */
    private static function encode(string $s): string
    {
        $s = preg_replace('/[\x00-\x1F\x7F]/u', ' ', $s) ?? '';
        $out = function_exists('iconv') ? @iconv('UTF-8', 'CP1252//TRANSLIT//IGNORE', $s) : false;
        if ($out === false || $out === '') {
            $out = preg_replace('/[^\x20-\x7E]/u', '?', $s) ?? '';
        }
        return $out;
    }

    private static function escape(string $s): string
    {
        return str_replace(['\\', '(', ')'], ['\\\\', '\\(', '\\)'], $s);
    }

    private static function width(string $s, string $font, float $size): float
    {
        $total = 0;
        foreach (str_split(self::encode($s)) as $ch) {
            $c = ord($ch);
            $total += ($c >= 32 && $c <= 126) ? self::WIDTHS[$c - 32] : 556;
        }
        return $total * $size / 1000 * ($font === 'F2' ? 1.07 : 1.0); // bold is slightly wider; close enough for centring
    }

    private static function fit(string $s, string $font, float $size, float $max): string
    {
        if (self::width($s, $font, $size) <= $max) {
            return $s;
        }
        while ($s !== '' && self::width($s . '...', $font, $size) > $max) {
            $s = mb_substr($s, 0, -1);
        }
        return rtrim($s) . '...';
    }

    /** @return list<string> */
    private static function wrap(string $s, string $font, float $size, float $max): array
    {
        $lines = [];
        $line = '';
        foreach (preg_split('/\s+/', trim($s)) ?: [] as $word) {
            $try = $line === '' ? $word : "$line $word";
            if ($line !== '' && self::width($try, $font, $size) > $max) {
                $lines[] = $line;
                $line = $word;
            } else {
                $line = $try;
            }
        }
        if ($line !== '') {
            $lines[] = $line;
        }
        return $lines;
    }
}
