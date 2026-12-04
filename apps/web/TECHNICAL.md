# Вебклієнт «Явір»: технічна довідка

Стисла довідка; повний опис — у `README.md`.

## Стек

| Частина     | Версія / інструмент                                            |
|-------------|----------------------------------------------------------------|
| Фреймворк   | Angular 22, standalone-компоненти                              |
| UI          | Ionic Framework 9; іконки — Lucide і Material Symbols          |
| Локалізація | `@ngx-translate/core` 18, рядки — `src/assets/i18n/*.json`     |
| Мова        | TypeScript 6                                                   |
| Збірка      | Angular CLI 22 (`@angular/build:application`), результат — `www/` |
| Тести       | Vitest 4 через `ng test`                                       |
| Лінтер      | ESLint 10, angular-eslint, typescript-eslint                   |

Потрібен Node.js 22.22.3+ (рекомендовано 24, як у `.nvmrc`).

## Команди (у `apps/web`)

```bash
npm install          # залежності
npm start            # ng serve, http://localhost:4200
npm run build        # production-збірка у www/
npm run test:ci      # тести, один прогін
npm run lint         # ESLint
npm run generate     # клієнт API і список мов
```

З кореня: `just web`, `just test-web`, `just web-ci`.

## Інтеграція з API

- Контракт — `packages/api-contract/openapi.json`.
- Клієнт генерується (`ng-openapi-gen.json`) у `src/app/api/generated` перед `start`, `build`,
  тестами й лінтом; у git не комітиться.
- Запити роблять сервіси в `src/app/core/*` (звірка відповідей — `core/http/api-contract.ts`,
  причини невдач — `core/http/request-failure.ts`, таймаути — `core/http/timeouts.ts`).
- Адресу сервера користувач вводить на сторінці входу; API за замовчуванням слухає `:5065`.

## Розгортання

- `npm run build` → статика в `www/`.
- `Dockerfile` збирає клієнт і віддає `www/` через nginx (`nginx.conf`).
- Локально весь стек: `just up` з кореня (`compose.yaml`), клієнт — http://localhost:8080.
- Бюджети збірки: початковий бандл 2 МБ (попередження) / 5 МБ (помилка); стилі компонента 4 / 8 КБ.
