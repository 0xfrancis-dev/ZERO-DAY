<?php

namespace App\Providers;

use App\Domain\Certificates\CertificateSigner;
use App\Domain\Game\VerifierClient;
use Illuminate\Support\ServiceProvider;

/** Register in bootstrap/providers.php:  App\Providers\ZeroDayServiceProvider::class */
class ZeroDayServiceProvider extends ServiceProvider
{
    public function register(): void
    {
        $this->app->singleton(CertificateSigner::class, function () {
            $keys = config('zeroday.certificate_keys');
            return new CertificateSigner($keys['secret'] ?: null, (string) $keys['public']);
        });

        $this->app->singleton(VerifierClient::class, function () {
            return new VerifierClient(config('zeroday.verifier.command'), (int) config('zeroday.verifier.timeout'));
        });
    }
}
