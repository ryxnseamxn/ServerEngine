<?php

namespace OwnBase\Zitadel;

use App\Extensions\OAuth\Schemas\OAuthSchema;
use Filament\Forms\Components\TextInput;

/**
 * "Sign in with OwnBase" on the panel's login page. Configured by environment variables on the panel:
 * OAUTH_ZITADEL_ENABLED, _CLIENT_ID, _CLIENT_SECRET, _BASE_URL, _SHOULD_LINK_MISSING_USERS and _DISPLAY_NAME.
 */
final class ZitadelSchema extends OAuthSchema
{
    public function getId(): string
    {
        return 'zitadel';
    }

    public function getSocialiteProvider(): string
    {
        return ZitadelProvider::class;
    }

    public function getServiceConfig(): array
    {
        return array_merge(parent::getServiceConfig(), [
            'base_url' => config('extensions.OAUTH_ZITADEL_BASE_URL'),
        ]);
    }

    public function getSettingsForm(): array
    {
        return array_merge(parent::getSettingsForm(), [
            TextInput::make('OAUTH_ZITADEL_BASE_URL')
                ->label('Issuer URL')
                ->columnSpan(2)
                ->required()
                ->url()
                ->autocomplete(false)
                ->default(config('extensions.OAUTH_ZITADEL_BASE_URL')),
            TextInput::make('OAUTH_ZITADEL_DISPLAY_NAME')
                ->label('Display Name')
                ->autocomplete(false)
                ->default(config('extensions.OAUTH_ZITADEL_DISPLAY_NAME', 'OwnBase')),
        ]);
    }

    public function getName(): string
    {
        return (string) config('extensions.OAUTH_ZITADEL_DISPLAY_NAME', 'OwnBase');
    }
}
