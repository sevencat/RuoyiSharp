/// <reference types="vite/client" />

declare module '*.vue' {
	import type { DefineComponent } from 'vue';
	const component: DefineComponent<Record<string, unknown>, Record<string, unknown>, any>;
	export default component;
}

interface ImportMetaEnv {
	readonly VITE_APP_TITLE: string;
	readonly VITE_APP_LOGO_TITLE: string;
	readonly VITE_APP_ENV: string;
	readonly VITE_APP_BASE_API: string;
	readonly VITE_APP_PROXY_TARGET: string;
	readonly VITE_APP_CONTEXT_PATH: string;
	readonly VITE_APP_PORT: string;
	readonly VITE_APP_ENCRYPT: string;
	readonly VITE_APP_RSA_PUBLIC_KEY: string;
	readonly VITE_APP_RSA_PRIVATE_KEY: string;
	readonly VITE_APP_CLIENT_ID: string;
	readonly VITE_APP_MESSAGE_ENABLED: string;
	readonly VITE_APP_MESSAGE_TRANSPORT: string;
	readonly VITE_APP_MESSAGE_PATH: string;
}

interface ImportMeta {
	readonly env: ImportMetaEnv;
}
