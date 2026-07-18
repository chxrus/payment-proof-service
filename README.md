# Payment Proof Service

Сервис создаёт платёжные операции, надёжно передаёт их внешнему провайдеру и считает платёж завершённым только после callback-квитанции. Он рассчитан на повторные и конкурентные запросы, сетевые сбои и перезапуск процесса.

Главный инвариант: одной `operationId` соответствует не более одного платежа у провайдера. Повторная отправка всегда использует тот же ключ идемпотентности.

## Быстрый запуск

Требуются Docker и Docker Compose. На чистом клоне выполните:

```bash
docker compose up --build
```

Сервис будет доступен по `http://localhost:8080`, симулятор провайдера — по `http://localhost:8081`.

Проверка готовности:

```bash
curl http://localhost:8080/health
# {"status":"ok"}
```

Compose запускает PostgreSQL с volume `postgres-data`, поэтому операции и намерения отправки переживают пересоздание контейнера `candidate-service`. Пароль базы по умолчанию — `change_me`. Чтобы задать другой, создайте `.env`:

```bash
cp .env.example .env
docker compose up --build
```

В `.env` используется переменная `POSTGRES_PASSWORD`.

## API

| Метод | Маршрут | Успешный ответ | Назначение |
|---|---|---:|---|
| `GET` | `/health` | `200` | Проверка готовности |
| `POST` | `/operations` | `201` | Создать операцию |
| `POST` | `/operations/{operationId}/submit` | `202` / `200` | Надёжно запланировать отправку |
| `GET` | `/operations/{operationId}` | `200` | Получить состояние операции |
| `GET` | `/operations/{operationId}/events` | `200` | Получить историю переходов |
| `POST` | `/receipts` | `204` | Принять callback-квитанцию |
| `GET` | `/metrics` | `200` | Метрики в формате Prometheus |

### Создание операции

```http
POST /operations
Content-Type: application/json
```

```json
{
  "operationId": "operation-123",
  "amount": "1000.00",
  "currency": "RUB",
  "description": "Оплата заказа"
}
```

Правила валидации:

- `operationId` обязателен и имеет длину до 128 символов;
- `amount` — положительная десятичная строка, максимум два знака после точки, максимум `9999999999999999.99`;
- поддерживается только `RUB`;
- `description` необязателен, до 512 символов.

Повторное создание той же `operationId` возвращает `409 Conflict`.

Ответ содержит:

```json
{
  "operationId": "operation-123",
  "amount": "1000.00",
  "currency": "RUB",
  "description": "Оплата заказа",
  "status": "CREATED",
  "providerPaymentId": null
}
```

### Отправка и состояния

У операции четыре состояния: `CREATED`, `PROCESSING`, `COMPLETED` и `REJECTED`.

Первый `POST /operations/{operationId}/submit` в транзакции сохраняет intent отправки и переводит операцию в `PROCESSING`, затем отвечает `202 Accepted`. Сетевой вызов не выполняется в HTTP-запросе клиента: его берёт фоновый worker уже после фиксации intent.

Повторный или конкурентный `submit` не создаёт новый intent и возвращает текущее состояние с `200 OK`. Захват задачи в PostgreSQL использует `FOR UPDATE SKIP LOCKED`, поэтому два worker'а не возьмут одну отправку одновременно.

### История

`GET /operations/{operationId}/events` возвращает события в порядке фиксации. Каждое событие содержит `eventId`, `type`, `fromStatus`, `toStatus`, `message` и `occurredAt`. Идентификатор события монотонно возрастает в рамках операции. Повторная квитанция не создаёт второй переход.

### Callback-квитанция

Симулятор отправляет `POST /receipts`:

```json
{
  "providerPaymentId": "aa5b7856-e9f2-4fd5-955b-38b1f28d9c57",
  "operationId": "operation-123",
  "result": "COMPLETED",
  "message": "Payment completed",
  "occurredAt": "2026-07-15T12:00:00Z"
}
```

`result` принимает `COMPLETED` или `REJECTED`. Квитанция и переход состояния сохраняются одной транзакцией.

- первая корректная квитанция устанавливает `providerPaymentId` и финальное состояние;
- та же квитанция повторно возвращает `204 No Content` без нового перехода;
- поздняя квитанция с противоположным результатом фиксируется как проигнорированная и возвращает `204`;
- квитанция с другим `providerPaymentId` для уже связанной операции возвращает `409 Conflict`;
- неизвестная операция возвращает `404 Not Found`.

Успешный HTTP-ответ провайдера не меняет статус на финальный: он только сохраняет `providerPaymentId`. Финальный статус устанавливает исключительно callback.

## Сквозной сценарий

После запуска Compose создайте операцию и поставьте её в очередь:

```bash
curl -i http://localhost:8080/operations \
  -H 'Content-Type: application/json' \
  -d '{
    "operationId": "operation-123",
    "amount": "1000.00",
    "currency": "RUB",
    "description": "Оплата заказа"
  }'

curl -i -X POST http://localhost:8080/operations/operation-123/submit
```

Первый запрос возвращает `201 Created`, второй — `202 Accepted`. Дождитесь callback от симулятора и проверьте итог:

```bash
curl -s http://localhost:8080/operations/operation-123
curl -s http://localhost:8080/operations/operation-123/events
```

Операция должна стать `COMPLETED` или `REJECTED`, а `providerPaymentId` должен быть заполнен. Повторный `submit` вернёт `200 OK` и не создаст второй платёж.

## Взаимодействие с провайдером и восстановление

Адрес провайдера задаётся переменной `PROVIDER_URL`; в Compose это `http://provider-simulator:8081`. Для каждой попытки сервис выполняет:

```http
POST {PROVIDER_URL}/payments
Idempotency-Key: {operationId}
X-Correlation-ID: {operationId}
Content-Type: application/json
```

Тело неизменно для всех попыток одной операции. При `503 Service Unavailable` или транспортной ошибке задача остаётся в `PROCESSING` и планируется повторно с тем же `Idempotency-Key`.

Задержка — экспоненциальный backoff с jitter ±20%; итоговая задержка ограничена 30 секундами. После старта worker возвращает незавершённые `DISPATCHING` intent'ы и отправленные, но ещё не завершённые callback'ом intent'ы в очередь. Поэтому остановка между принятием платежа провайдером и локальным сохранением ответа не создаёт второй платёж.

При остановке процесса worker получает `stoppingToken`, прекращает ожидание и не планирует новый retry после отмены. Незавершённый intent будет восстановлен после следующего запуска.

## Наблюдаемость

Логи отправки структурированы и содержат `OperationId`, `ProviderPaymentId` и `Attempt`. Повторная отправка логируется с пустым `ProviderPaymentId`, потому что он ещё неизвестен.

`GET /metrics` отдаёт Prometheus text exposition format:

```text
payment_dispatch_unfinished_operations 0
payment_dispatch_retries_total 0
```

- `payment_dispatch_unfinished_operations` — число операций в состоянии `PROCESSING`, включая уже принятые провайдером, но ещё не подтверждённые callback'ом;
- `payment_dispatch_retries_total` — число запланированных повторов с момента старта процесса.

Метрики также публикуются через .NET `Meter` с именем `PaymentProofService.Dispatching`.

## Проверки

HTTP-контракт можно проверить импортом [Postman-коллекции](postman/PaymentProofService.FullCheck.postman_collection.json) и запуском Collection Runner. Она покрывает healthcheck, создание и валидацию операции, идемпотентный `submit`, сценарии `COMPLETED` и `REJECTED`, повторную, позднюю и конфликтующую квитанции, историю, неизвестные ресурсы и `/metrics`. По умолчанию используется `http://localhost:8080` — при необходимости поменяйте переменную `baseUrl`.

Сценарии финальных статусов отправляют квитанцию вручную сразу после `submit`. Если callback симулятора пришёл раньше, он уже мог завершить операцию с другим `providerPaymentId`; запустите коллекцию заново — она генерирует новые `operationId`.

Unit-тесты запускаются командой:

```bash
dotnet test PaymentProofService.slnx
```

В проекте тестов проверяются:

- конкурентный вызов dispatcher: захваченный intent отправляется провайдеру ровно один раз;
- восстановление intent после прерванной отправки с сохранением номера попытки;
- отмена диспетчинга при остановке без постановки retry.

## Структура проекта

```text
src/PaymentProofService.Api/
├── Application/       Контракты хранилища и внешнего провайдера
├── Domain/            Сущности, состояния и инварианты операций
├── Features/          HTTP API, диспетчинг и метрики
└── Infrastructure/    PostgreSQL, миграции, HTTP-клиент и фоновый worker
tests/PaymentProofService.Tests/
└── DispatchingTests.cs  Unit-тесты диспетчинга и восстановления
postman/
└── PaymentProofService.FullCheck.postman_collection.json
```
