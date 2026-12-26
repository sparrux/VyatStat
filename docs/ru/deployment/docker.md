# Docker: образ и продакшен-окружение

Продакшен — один VPS с Docker Compose ([ADR-006](../architecture/decisions/ADR-006-hosting-vps-docker-compose.md)), от 4 ГБ памяти. Для разработки Docker Compose не нужен: окружение запускает Aspire.

| Файл | Что |
|---|---|
| `infrastructure/docker/backend.Dockerfile` | Образ API, собирается из корня репозитория |
| `infrastructure/compose/docker-compose.yml` | Продакшен |
| `infrastructure/compose/docker-compose.dev.yml` | Проверка продакшен-схемы на своей машине: образ API собирается из исходников |
| `infrastructure/compose/.env.example` | Настройки и секреты, образец для `.env` (сам `.env` не коммитится) |
| `infrastructure/caddy/Caddyfile` | Reverse proxy и HTTPS |

## Сервисы

| Сервис | Доступен снаружи | Данные (том) |
|---|---|---|
| `caddy` | Порты 80 и 443. Проксирует только `/api/*`, на остальное отвечает `404` | `caddy-data` (сертификаты), `caddy-config` |
| `api` | Нет | — |
| `postgres` | Нет | `postgres-data` |
| `otel-lgtm` (Grafana) | Нет, порт 3000 слушает только `127.0.0.1` сервера | `otel-data` |

- **HTTPS.** Caddy сам получает и продлевает сертификат для `SITE_ADDRESS`. Для этого домен должен указывать на сервер, а порты 80 и 443 — быть открыты.
- **API за прокси.** API узнаёт о HTTPS из заголовка `X-Forwarded-Proto` (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`), без него он не выдаст `Secure` cookie ([ADR-021](../architecture/decisions/ADR-021-cookie-auth-csrf.md)). Заголовку верит от любого отправителя, поэтому порт API нельзя публиковать.
- **Миграции** API применяет сам при запуске ([ADR-023](../architecture/decisions/ADR-023-migrations-at-startup.md)).
- **Телеметрия.** Логи и метрики хранятся 30 дней, трейсы — 14. API работает и без `otel-lgtm`.
- **Память.** У каждого контейнера есть ограничение, в сумме около 3,3 ГБ.

## Запуск

Команды выполняются в `infrastructure/compose`. Сначала нужно скопировать `.env.example` в `.env` и заполнить его, пароли — `openssl rand -hex 32`.

Продакшен:

```bash
docker compose up -d --wait
```

На своей машине, `SITE_ADDRESS=localhost` (сертификат подписывает локальный CA, браузер предупредит о нём):

```bash
docker compose -f docker-compose.yml -f docker-compose.dev.yml up -d --build --wait
```

Остановить локальную проверку и удалить её данные:

```bash
docker compose -f docker-compose.yml -f docker-compose.dev.yml down --volumes
```

## Обслуживание

Новая ссылка-приглашение (старая перестаёт действовать; `show` вместо `generate` покажет текущую). Адрес сайта в ней — `SITE_ADDRESS`:

```bash
docker compose exec api dotnet Api.dll invite-code generate
```

Новый пароль пользователю, который забыл свой. Команда печатает его, старый пароль и все сессии пользователя перестают действовать:

```bash
docker compose exec api dotnet Api.dll reset-password <логин>
```

Grafana: открыть туннель со своей машины, затем `http://localhost:3000`, пользователь `admin`, пароль — `GRAFANA_PASSWORD`:

```bash
ssh -L 3000:127.0.0.1:3000 <пользователь>@<сервер>
```
