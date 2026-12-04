# CRM для громадських організацій

CRM з відкритим кодом для громадських організацій: користувачі та ролі з
гнучкими правами доступу, профілі організацій, запрошення, власні поля
профілю.

> **Статус: у розробці.**

**Документація:** <https://uniia-ave-team.github.io/crm-with-ngos/>
— швидкий старт, розгортання, посібник користувача,
[розділ для розробників](https://uniia-ave-team.github.io/crm-with-ngos/developers/setup/)
і [довідник API](https://uniia-ave-team.github.io/crm-with-ngos/api/).

## Встановлення

CRM запускається в Docker з готових образів. Кожен
[реліз](https://github.com/uniia-ave-team/crm-with-ngos/releases) містить
набір для встановлення:

- [на сервер](https://uniia-ave-team.github.io/crm-with-ngos/deployment/installation/)
  з доменом і HTTPS: `./yavir install`;
- [на комп'ютер](https://uniia-ave-team.github.io/crm-with-ngos/deployment/laptop/)
  з Docker Desktop: `start.cmd` на Windows, `./yavir install --laptop` на
  macOS і Linux.

## Стек

| Частина   | Технології                                                        |
| --------- | ----------------------------------------------------------------- |
| API       | .NET 10, ASP.NET Core, EF Core 10, PostgreSQL 17, Mediator, FluentValidation, Mapster, Serilog |
| Вебклієнт | Angular 22, Ionic 9, TypeScript, Vitest                           |
| Розробка  | just, Docker Compose (база, API й вебклієнт)                      |

## Структура репозиторію

```
apps/api/                ASP.NET Core API (рішення Crm.slnx), Dockerfile
apps/web/                Ionic Angular клієнт, Dockerfile і nginx.conf
packages/api-contract/   openapi.json — контракт API, генерується з коду
docs/                    сайт документації (Starlight)
deploy/                  набір для встановлення: Docker Compose, Caddy, скрипти yavir
compose.yaml             локальний стек: PostgreSQL, API, вебклієнт
justfile                 усі команди розробки
```

## Швидкий старт

Потрібні [Docker Desktop](https://www.docker.com/products/docker-desktop/)
і [just](https://just.systems).

```powershell
winget install Casey.Just      # Windows
```

```bash
brew install just              # macOS
```

### Усе в Docker

```bash
just up       # зібрати й запустити: вебклієнт http://localhost:8080, API http://localhost:5065
just down     # зупинити; дані лишаються
just reset    # зупинити й видалити всі локальні дані
```

### Розробка з hot reload

Додатково потрібні [.NET SDK 10](https://dotnet.microsoft.com/download) і
[Node.js 24](https://nodejs.org). Один раз після клонування:

```bash
just setup    # залежності .NET і npm, локальні секрети API
```

Щоразу для роботи — кожна команда в окремому терміналі:

```bash
just db       # PostgreSQL у Docker
just api      # API з hot reload: http://localhost:5065
just web      # вебклієнт: http://localhost:4200
```

Інтерактивна документація API (Scalar) доступна в режимі розробки за адресою
<http://localhost:5065/scalar>.

## Команди

`just` без аргументів показує всі команди. Основні:

| Команда                   | Дія                                                  |
| ------------------------- | ---------------------------------------------------- |
| `just setup`              | Встановити залежності й налаштувати секрети          |
| `just up`                 | Зібрати й запустити все в Docker                     |
| `just down` / `just reset` | Зупинити контейнери / і видалити всі локальні дані  |
| `just logs`               | Логи API й вебклієнта в Docker                       |
| `just db`                 | Запустити лише базу в Docker                         |
| `just psql`               | Консоль `psql` до бази розробки                      |
| `just api` / `just web`   | Запустити API / вебклієнт                            |
| `just docs`               | Запустити сайт документації локально                 |
| `just migration-add Name` | Створити міграцію EF Core                            |
| `just contract`           | Оновити `openapi.json` і Angular-клієнт після зміни API |
| `just fmt`                | Відформатувати код                                   |
| `just lint`               | Перевірити форматування й lint                       |
| `just test`               | Запустити всі тести                                  |
| `just test-coverage`      | Тести API зі звітом покриття                         |
| `just ci`                 | Усі перевірки, які виконує CI                        |

## Конфігурація API

`just setup` записує в
[user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)
проєкту `Crm.Api` рядок підключення до бази з `compose.yaml` та випадковий
JWT-секрет. Наявні значення не перезаписуються. Решта налаштувань — у
`apps/api/src/Crm.Api/appsettings*.json`.

## Участь у проєкті

Див. [CONTRIBUTING.md](CONTRIBUTING.md) і розділ
[«Для розробників»](https://uniia-ave-team.github.io/crm-with-ngos/developers/workflow/)
на сайті документації.

## Ліцензія

Правовласник — Громадська організація «Молодіжна ініціатива „Унія“» (код
ЄДРПОУ 45608152). CRM — вільна програма: її можна використовувати, змінювати
й поширювати, зокрема комерційно, на умовах GNU Affero General Public License
версії 3 або, на ваш вибір, будь-якої пізнішої версії (`AGPL-3.0-or-later`).
Хто поширює змінену версію або дає людям працювати з нею через мережу, має
надати її вихідний код на тих самих умовах.

Повний текст ліцензії — у файлі [LICENSE](LICENSE), пояснення простими
словами — на сторінці
[«Ліцензія»](https://uniia-ave-team.github.io/crm-with-ngos/start/license/)
документації. Юридичну силу має лише англійський текст ліцензії й
повідомлення нижче.

> Copyright (C) 2026 Громадська організація «Молодіжна ініціатива „Унія“»
> (код ЄДРПОУ 45608152)
>
> This program is free software: you can redistribute it and/or modify it
> under the terms of the GNU Affero General Public License as published by
> the Free Software Foundation, either version 3 of the License, or (at your
> option) any later version.
>
> This program is distributed in the hope that it will be useful, but
> WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY
> or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public
> License for more details.
>
> You should have received a copy of the GNU Affero General Public License
> along with this program. If not, see <https://www.gnu.org/licenses/>.
>
> As section 7(e) of the license allows, it grants no rights under trademark
> law to use the name “Явір” (Yavir) or its logo.
>
> The partner logos in apps/web/src/assets/logos and
> apps/web/src/assets/logos_white belong to their owners and are not
> covered by this license.

Сторонні компоненти мають власні ліцензії, їх перелік — у
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Логотипи партнерів у
`apps/web/src/assets/logos` і `apps/web/src/assets/logos_white` (Унія,
Ave Team, NED, PD, Let's NGO) належать їхнім власникам і не поширюються на
умовах цієї ліцензії.
