module.exports = {
	root: true,
	env: {
		node: true,
		jest: true,
	},
	ignorePatterns: ['dist'],
	overrides: [
		{
			files: ['**/*.{ts,tsx}'],
			parser: '@typescript-eslint/parser',
			parserOptions: {
				projectService: true,
				tsconfigRootDir: __dirname,
			},
			plugins: [
				'@typescript-eslint/eslint-plugin',
				'import',
				'boundaries',
			],
			extends: [
				'plugin:@typescript-eslint/recommended',
				'plugin:prettier/recommended',
			],
			settings: {
				'import/resolver': {
					typescript: {
						alwaysTryTypes: true,
					},
				},
				// A feature may import only itself; App.tsx and AppRoutes.tsx put the features together.
				'boundaries/elements': [
					{
						type: 'app',
						pattern: 'src/*.{ts,tsx}',
						partialMatch: false,
					},
					{
						type: 'feature',
						pattern: 'src/features/(*)',
						capture: ['feature'],
					},
				],
			},
			rules: {
				'@typescript-eslint/interface-name-prefix': 'off',
				'@typescript-eslint/explicit-function-return-type': 'error',
				'@typescript-eslint/explicit-module-boundary-types': 'off',
				'@typescript-eslint/no-explicit-any': 'off',
				'@typescript-eslint/no-empty-function': 'off',
				'@typescript-eslint/no-floating-promises': 'error',
				'no-restricted-imports': [
					'error',
					{
						patterns: [
							{
								group: ['./*', '../*'],
								message:
									'Relative imports are not allowed. Use absolute imports.',
							},
						],
					},
				],
				'import/no-internal-modules': [
					'error',
					{
						forbid: [
							'**/index',
							'**/index.ts',
							'**/index.tsx',
							'**/index.js',
							'**/index.jsx',
						],
					},
				],
				'boundaries/dependencies': [
					2,
					{
						default: 'disallow',
						policies: [
							{
								from: { element: { type: 'app' } },
								allow: {
									to: {
										element: { type: ['app', 'feature'] },
									},
								},
							},
							{
								from: { element: { type: 'feature' } },
								allow: {
									to: {
										element: {
											type: 'feature',
											captured: {
												feature:
													'{{ from.captured.feature }}',
											},
										},
									},
								},
							},
						],
					},
				],
			},
		},
	],
};
