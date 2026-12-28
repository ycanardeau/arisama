import react from '@vitejs/plugin-react';
import { resolve } from 'node:path';
import { defineConfig } from 'vite';

// https://vitejs.dev/config/
export default defineConfig({
	resolve: {
		alias: {
			'@': resolve(__dirname, './src'),
		},
	},
	plugins: [react()],
	build: {
		dynamicImportVarsOptions: {
			exclude: [],
		},
	},
	// The AppHost gives the port (WithHttpEndpoint(env: "PORT")) and the address of the API
	// (WithReference(webApp)). The browser only knows this server, which passes API requests on.
	server: {
		proxy: {
			'/civil-registration': {
				target:
					process.env.services__webapp__https__0 ??
					process.env.services__webapp__http__0 ??
					'http://localhost:5145',
				// The ASP.NET Core development certificate is self-signed.
				secure: false,
			},
		},
		port:
			process.env.PORT !== undefined
				? parseInt(process.env.PORT)
				: undefined,
	},
});
