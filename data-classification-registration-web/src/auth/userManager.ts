'use client';
import { env, PublicEnvScript } from 'next-runtime-env';
import { UserManager, WebStorageStateStore } from 'oidc-client-ts';
import { AuthProvider, type AuthProviderProps } from 'react-oidc-context';

export const authOidcConfig: AuthProviderProps = {
	authority: env('NEXT_PUBLIC_OIDC_DOMAIN') ?? '',
	client_id: env('NEXT_PUBLIC_OIDC_CLIENT_ID') ?? '',
	redirect_uri: `${typeof window !== 'undefined' ? window.location.origin : env('NEXT_PUBLIC_BASE_URL')}/auth/signin-oidc`,
	scope: env('NEXT_PUBLIC_OIDC_SCOPE'),
	response_type: 'code',
	automaticSilentRenew: true,
	post_logout_redirect_uri: `${typeof window !== 'undefined' ? window.location.origin : env('NEXT_PUBLIC_BASE_URL')}/auth/signout-callback-oidc`,
	userStore: typeof window !== 'undefined' ? new WebStorageStateStore({ store: localStorage }) : undefined
};
export const userManager = new UserManager(authOidcConfig);
