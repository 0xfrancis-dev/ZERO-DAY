<?php

namespace App\Console\Commands;

use App\Domain\Certificates\CertificateSigner;
use Illuminate\Console\Command;

/** Prints a fresh Ed25519 keypair. It is NOT stored anywhere: copy the two lines into .env yourself. */
class GenerateCertificateKeys extends Command
{
    protected $signature = 'zeroday:keys';
    protected $description = 'Generate the Ed25519 keypair used to sign certificates';

    public function handle(): int
    {
        $pair = CertificateSigner::generateKeypair();
        $this->line('Add these to your .env. Keep the secret key on the issuing server only and back it up safely:');
        $this->newLine();
        $this->line('ZERODAY_CERT_PUBLIC_KEY=' . $pair['public']);
        $this->line('ZERODAY_CERT_SECRET_KEY=' . $pair['secret']);
        $this->newLine();
        $this->warn('Losing the secret key means no new certificates can be signed. Leaking it means certificates can be forged: rotate immediately.');
        return self::SUCCESS;
    }
}
