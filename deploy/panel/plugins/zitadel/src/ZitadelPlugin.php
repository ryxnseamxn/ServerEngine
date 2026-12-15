<?php

namespace OwnBase\Zitadel;

use Filament\Contracts\Plugin;
use Filament\Panel;

/** Pelican wants a Filament plugin class; the work is in Providers\ZitadelPluginProvider. */
class ZitadelPlugin implements Plugin
{
    public function getId(): string
    {
        return 'zitadel';
    }

    public function register(Panel $panel): void {}

    public function boot(Panel $panel): void {}
}
