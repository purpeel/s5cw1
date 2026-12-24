# База данных музея

Сервис `museum` входит в [общий стенд](../../compose.yaml). Все команды выполняются
из корня репозитория.

```bash
docker compose up -d --build --wait
docker compose exec museum psql -U postgres -d museum
```

Для подключения с хоста: `127.0.0.1:55431`, база `museum`, пользователь `postgres`,
пароль `demo`.

При первом запуске на пустом томе `museum-data` PostgreSQL применяет
[полную схему](migrations/0001_init_schema.sql), затем загружает
[демоданные](demo.sql). Дополнительные данные для музея и бронирования
создаёт [Go-генератор](../seeder/README.md).

## Миграции

Полная схема уже включает все патчи. Для существующей БД со старой схемой
применяются только недостающие патчи из [migrations/incremental](migrations/incremental)
в хронологическом порядке. Пример команды:

```bash
docker compose exec -T museum psql -U postgres -d museum -v ON_ERROR_STOP=1 < infrastructure/museum/migrations/incremental/261127_phone_mail_cons/apply01.sql
```

Проверить журнал применённых патчей:

```bash
docker compose exec museum psql -U postgres -d museum -c "SELECT * FROM applied_patches"
```

При изменении схемы нужно обновлять и `0001_init_schema.sql`, и добавлять инкрементальный патч: БД, поднятая из init, и БД, прошедшая через патчи, должны иметь одинаковую структуру.
