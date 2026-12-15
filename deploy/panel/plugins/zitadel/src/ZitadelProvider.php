<?php

namespace OwnBase\Zitadel;

use GuzzleHttp\RequestOptions;
use InvalidArgumentException;
use SocialiteProviders\Manager\OAuth2\AbstractProvider;
use SocialiteProviders\Manager\OAuth2\User;

/**
 * Socialite provider for ZITADEL's OpenID Connect endpoints. Written here rather than pulled from Composer:
 * a plugin's Composer packages don't survive a container restart, its own files do.
 */
class ZitadelProvider extends AbstractProvider
{
    public const IDENTIFIER = 'ZITADEL';

    protected $scopeSeparator = ' ';

    protected $scopes = ['openid', 'profile', 'email'];

    protected $usesPKCE = true;

    public static function additionalConfigKeys(): array
    {
        return ['base_url'];
    }

    protected function getAuthUrl($state): string
    {
        return $this->buildAuthUrlFromBase($this->baseUrl() . '/oauth/v2/authorize', $state);
    }

    protected function getTokenUrl(): string
    {
        return $this->baseUrl() . '/oauth/v2/token';
    }

    protected function getUserByToken($token)
    {
        $response = $this->getHttpClient()->get($this->baseUrl() . '/oidc/v1/userinfo', [
            RequestOptions::HEADERS => ['Authorization' => 'Bearer ' . $token],
        ]);

        return json_decode((string) $response->getBody(), true);
    }

    protected function mapUserToObject(array $user)
    {
        return (new User())->setRaw($user)->map([
            'id' => $user['sub'],
            'email' => $user['email'] ?? null,
            'email_verified' => $user['email_verified'] ?? null,
            'name' => $user['name'] ?? null,
            'nickname' => $user['preferred_username'] ?? null,
        ]);
    }

    private function baseUrl(): string
    {
        $url = $this->getConfig('base_url');
        if (!$url) {
            throw new InvalidArgumentException('Set OAUTH_ZITADEL_BASE_URL to the ZITADEL issuer URL');
        }

        return rtrim($url, '/');
    }
}
