<?php

namespace OwnBase\Zitadel\Providers;

use App\Extensions\OAuth\OAuthService;
use Illuminate\Support\ServiceProvider;
use OwnBase\Zitadel\ZitadelSchema;

class ZitadelPluginProvider extends ServiceProvider
{
    public function register(): void
    {
        // extend() also reaches an OAuthService that was already resolved.
        $this->app->extend(OAuthService::class, function (OAuthService $service) {
            $service->register(new ZitadelSchema());

            return $service;
        });
    }
}
