<?php

namespace App\Support;

use Illuminate\Contracts\Pagination\LengthAwarePaginator;

/** The one pagination envelope used by every list endpoint: {"data": [...], "meta": {page, per_page, total, last_page}}. */
final class Page
{
    public const MAX_PER_PAGE = 50;

    public static function perPage(mixed $requested, int $default = 20): int
    {
        return max(1, min(self::MAX_PER_PAGE, (int) ($requested ?: $default)));
    }

    /** @return array{data:list<mixed>,meta:array<string,int>} */
    public static function of(LengthAwarePaginator $p, callable $map): array
    {
        return [
            'data' => array_values(array_map($map, $p->items())),
            'meta' => ['page' => $p->currentPage(), 'per_page' => $p->perPage(), 'total' => $p->total(), 'last_page' => $p->lastPage()],
        ];
    }
}
