# Frontend workspace

Nx quản lý ứng dụng web tại `apps/web/`. Chạy các lệnh dưới đây từ thư mục `fe/`:

```sh
npm install
npm run dev
npm run dev:mobile
npm run lint
npm run typecheck:web
npm run typecheck:mobile
npm run typecheck:all
```

Web dùng Vite proxy `/api` đến backend tại `http://localhost:5113` và đọc file `.env.development.local` ở gốc `fe/`. Sau khi backend chạy, dùng `npm run api:generate` để cập nhật kiểu OpenAPI của web. `npm run dev:mobile` chạy bản React Native Web, mặc định tại `http://localhost:4200`. `npm run typecheck` tiếp tục kiểm tra web để tương thích với lệnh cũ.

## React + TypeScript + Vite

This template provides a minimal setup to get React working in Vite with HMR and some ESLint rules.

## Local environment configuration

Add local development settings to `.env.development.local`. Vite loads this file
automatically in development mode, and Git ignores it via the `*.local` rule.
Prefix variables used by frontend code with `VITE_` and access them through
`import.meta.env`, for example `import.meta.env.VITE_API_URL`. Restart the dev
server after changing the file. Variables exposed to frontend code are public;
do not put passwords or API secrets in them.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Oxc](https://oxc.rs)
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/)

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

## Expanding the ESLint configuration

If you are developing a production application, we recommend updating the configuration to enable type-aware lint rules:

```js
export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...

      // Remove tseslint.configs.recommended and replace with this
      tseslint.configs.recommendedTypeChecked,
      // Alternatively, use this for stricter rules
      tseslint.configs.strictTypeChecked,
      // Optionally, add this for stylistic rules
      tseslint.configs.stylisticTypeChecked,

      // Other configs...
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```

You can also install [eslint-plugin-react-x](https://npmx.dev/package/eslint-plugin-react-x) and [eslint-plugin-react-dom](https://npmx.dev/package/eslint-plugin-react-dom) for React-specific lint rules:

```js
// eslint.config.js
import reactX from 'eslint-plugin-react-x'
import reactDom from 'eslint-plugin-react-dom'

export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...
      // Enable lint rules for React
      reactX.configs['recommended-typescript'],
      // Enable lint rules for React DOM
      reactDom.configs.recommended,
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```
