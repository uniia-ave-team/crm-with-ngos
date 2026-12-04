# Набір для встановлення CRM «Явір»

Усе потрібне, щоб запустити CRM з готових образів у Docker: на сервері з
доменом і HTTPS або на власному комп'ютері. Покрокові інструкції — у
[документації](https://uniia-ave-team.github.io/crm-with-ngos/deployment/installation/).

## Сервер (Linux)

Потрібні Docker Engine із Compose v2.20 або новішим, домен і відкриті порти
80, 443 і 5065.

```bash
./yavir install    # запитає домен, e-mail для Let's Encrypt і дані адміністратора
./yavir help       # решта команд
```

## Комп'ютер (Windows, macOS)

Потрібен [Docker Desktop](https://www.docker.com/products/docker-desktop/).

- Windows: `start.cmd` запускає CRM і відкриває <http://localhost:8080>;
  `stop.cmd` зупиняє, `backup.cmd` робить копію, `update.cmd` оновлює,
  `restore.cmd` відновлює з копії.
- macOS: `./yavir install --laptop`, далі `./yavir start` і `./yavir stop`.

## Що тут

| Файл                  | Що робить                                                   |
| --------------------- | ----------------------------------------------------------- |
| `compose.yaml`        | База, API, вебклієнт і щоденні резервні копії               |
| `compose.server.yaml` | Caddy: HTTPS для домену, API на ньому ж і на порту 5065     |
| `compose.laptop.yaml` | Лише цей комп'ютер: `localhost:8080`, API на `localhost:5065` |
| `Caddyfile`           | Налаштування Caddy                                          |
| `backup.sh`           | Створення й відновлення копій усередині сервісу `backup`     |
| `.env.example`        | Зразок налаштувань; скрипти створюють із нього `.env`       |
| `yavir`               | Керування на Linux і macOS                                  |
| `yavir.ps1`, `*.cmd`  | Керування на Windows                                        |

Резервні копії лягають у теку `backups` поруч. `.env` і копії містять паролі та
персональні дані: не передавайте їх стороннім.
