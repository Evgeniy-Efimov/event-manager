# EventManager

ASP.NET Core Web API сервис для управления мероприятиями

## Основные возможности

Сервис предоставляет RESTful API для управления мероприятиями с базовыми CRUD-операциями

- Создание новых мероприятий с основной информацией (заголовок, описание, время, количество мест)
- Обновление существующих мероприятий
- Удаление мероприятий
- Создание бронирования для мероприятия
- Swagger документация

Обработка бронирований выполняется в фоновом режиме с использованием BackgroundService

### Модели и перечисления

#### Event

| Поле           | Тип      | Описание                           |
| -------------- | -------- | ---------------------------------- |
| Id             | Guid     | ID мероприятия                     |
| Title          | string   | Заголовок                          |
| Description    | string?  | Описание                           |
| StartAt        | DateTime | Дата и время начала                |
| EndAt          | DateTime | Дата и время окончания             |
| TotalSeats     | int      | Общее количество мест              |
| AvailableSeats | int      | Количество свободных мест          |
| CreatedAt      | DateTime | Дата и время создания              |
| UpdatedAt      | DateTime | Дата и время последнего обновления |

Поле `TotalSeats` задается при создании мероприятия (обязательное, от 1 до 100000)  
При создании `AvailableSeats` инициализируется значением `TotalSeats`  
Каждое созданное бронирование уменьшает `AvailableSeats` на 1, при отклонении бронирования место возвращается  
Обновить `TotalSeats` и `AvailableSeats` вручную нельзя

#### Booking

| Поле        | Тип           | Описание                            |
| ----------- | ------------- | ----------------------------------- |
| Id          | Guid          | ID бронирования                     |
| EventId     | Guid          | ID мероприятия                      |
| Status      | BookingStatus | Статус бронирования                 |
| ProcessedAt | DateTime?     | Дата и время обработки бронирования |
| CreatedAt   | DateTime      | Дата и время создания               |
| UpdatedAt   | DateTime      | Дата и время последнего обновления  |

#### Статусы бронирования (BookingStatus)

| Статус    | Описание                                                  |
| --------- | --------------------------------------------------------- |
| Pending   | Бронирование создано и ожидает обработки в фоновом режиме |
| Confirmed | Бронирование подтверждено                                 |
| Rejected  | Бронирование отклонено                                    |
| Cancelled | Бронирование отменено                                     |

### Аутентификация и авторизация

Для доступа к API используется аутентификация на основе JWT токенов  
Для выполнения запросов к защищенным методам необходимо получить JWT токен и передавать его в HTTP заголовке `Authorization`:

```http
Authorization: Bearer <jwt-token>
```

#### Ролевая модель

| Роль  | Права                                                                             |
|-------|-----------------------------------------------------------------------------------|
| User  | Просмотр мероприятий, создание бронирований, просмотр и отмена своих бронирований |
| Admin | Все возможности пользователя, а также создание, изменение и удаление мероприятий  |

#### Разграничение доступа

- Регистрация и получение JWT токена доступны без авторизации
- Просмотр списка мероприятий и отдельного мероприятия доступен авторизованным пользователям
- Создание, изменение и удаление мероприятий доступны только пользователям с ролью `Admin`
- Создание бронирования выполняется от имени текущего пользователя
- Отмена бронирования выполняется либо администратором, либо пользователем, создавшим бронирование

#### Авторизация через Swagger

1. Запустите API и откройте Swagger UI:
   `http://localhost:5226/swagger/index.html`
2. Найдите endpoint `POST /api/auth/login`
3. Нажмите `Try it out`, укажите логин и пароль зарегистрированного пользователя и нажмите `Execute`
4. Скопируйте JWT токен из ответа
5. Нажмите кнопку `Authorize` в верхней части Swagger UI
6. Вставьте и сохраните полученный токен
7. После этого Swagger будет автоматически передавать токен в заголовке `Authorization`

### Примеры запросов и ответов

#### Регистрация пользователя

**Запрос:**

```http
POST http://localhost:5226/api/auth/register
```

**Тело запроса:**

```json
{
  "login": "test_user",
  "password": "TestPassword123!"
}
```

При успешной регистрации возвращается `204 No Content`

#### Получение JWT токена

**Запрос:**

```http
POST http://localhost:5226/api/auth/login
```

**Тело запроса:**

```json
{
  "login": "test_user",
  "password": "TestPassword123!"
}
```

При успешной аутентификации возвращается строка с JWT токеном

#### Получение мероприятия по ID

**Запрос:**

```http
GET http://localhost:5226/api/events/8f3ac62f-c330-4971-87b3-6d4fa2dc72d0
```

**Ответ `200 OK`:**

```json
{
  "id": "8f3ac62f-c330-4971-87b3-6d4fa2dc72d0",
  "title": "Event1",
  "description": "Event1 details",
  "startAt": "2026-09-15T10:00:00Z",
  "endAt": "2026-09-15T17:00:00Z",
  "totalSeats": 100,
  "availableSeats": 99,
  "createdAt": "2026-09-26T14:38:49.45Z",
  "updatedAt": "2026-09-26T14:38:49.45Z"
}
```

#### Получение списка мероприятий

**Запрос с фильтрацией и пагинацией:**

```http
GET http://localhost:5226/api/events?Page=1&PageSize=10&Title=Event&From=2026-09-01T00:00:00Z&To=2026-09-30T23:59:59Z
```

**Query параметры:**

| Параметр | Тип       | Описание                                   |
| -------- | --------- | ------------------------------------------ |
| Page     | int?      | Номер страницы (начиная с 1)               |
| PageSize | int?      | Размер страницы (по умолчанию 10)          |
| Title    | string?   | Фильтр по заголовку (частичное совпадение) |
| From     | DateTime? | Начало периода (фильтр по StartAt)         |
| To       | DateTime? | Конец периода (фильтр по EndAt)            |

**Ответ `200 OK`:**

```json
{
  "totalCount": 2,
  "page": 1,
  "pageSize": 10,
  "results": [
    {
      "id": "c3742abd-c104-45a6-90dd-17b4afcbe258",
      "title": "Event2",
      "description": "Event2 details",
      "startAt": "2026-09-16T14:00:00Z",
      "endAt": "2026-09-16T15:30:00Z",
      "totalSeats": 50,
      "availableSeats": 50,
      "createdAt": "2026-09-26T14:38:59.86Z",
      "updatedAt": "2026-09-26T14:38:59.86Z"
    },
    {
      "id": "8f3ac62f-c330-4971-87b3-6d4fa2dc72d0",
      "title": "Event1",
      "description": "Event1 details",
      "startAt": "2026-09-15T10:00:00Z",
      "endAt": "2026-09-15T17:00:00Z",
      "totalSeats": 100,
      "availableSeats": 99,
      "createdAt": "2026-09-26T14:38:49.45Z",
      "updatedAt": "2026-09-26T14:38:49.45Z"
    }
  ]
}
```

#### Создание нового мероприятия

**Запрос:**

```http
POST http://localhost:5226/api/events
```

```json
{
  "title": "Event3",
  "description": "Event3 description",
  "startAt": "2026-10-01T09:00:00Z",
  "endAt": "2026-10-01T11:00:00Z",
  "totalSeats": 75
}
```

**Ответ `201 Created`:**

```json
{
  "id": "a8a6ee72-24cb-47d1-b959-529c0d90498a",
  "title": "Event3",
  "description": "Event3 description",
  "startAt": "2026-10-01T09:00:00Z",
  "endAt": "2026-10-01T11:00:00Z",
  "totalSeats": 75,
  "availableSeats": 75,
  "createdAt": "2026-09-26T14:37:04.29Z",
  "updatedAt": "2026-09-26T14:37:04.29Z"
}
```

#### Создание бронирования для мероприятия

**Запрос:**

```http
POST http://localhost:5226/api/events/a4d47004-9eaf-4bdb-9ac5-32a9b79e7e71/book
```

**Ответ `202 Accepted`:**

```json
{
  "id": "d4bbbd9f-80b6-42bf-9c3b-b23cea931709",
  "eventId": "a4d47004-9eaf-4bdb-9ac5-32a9b79e7e71",
  "status": "Pending",
  "processedAt": null,
  "createdAt": "2026-09-28T15:12:57.43Z",
  "updatedAt": "2026-09-28T15:12:57.43Z"
}
```

**Заголовки ответа:**

```
Location: http://localhost:5226/api/bookings/d4bbbd9f-80b6-42bf-9c3b-b23cea931709
```

**Ответ `409 Conflict` (если свободных мест нет):**

```json
{
  "title": "No available seats for this event",
  "status": 409,
  "instance": "/api/events/ce425271-33e0-4fb4-b91c-ca27fc28f66d/book"
}
```

#### Получение бронирования по ID

**Запрос:**

```http
GET http://localhost:5226/api/bookings/d4bbbd9f-80b6-42bf-9c3b-b23cea931709
```

**Ответ `200 OK`:**

```json
{
  "id": "d4bbbd9f-80b6-42bf-9c3b-b23cea931709",
  "eventId": "a4d47004-9eaf-4bdb-9ac5-32a9b79e7e71",
  "status": "Confirmed",
  "processedAt": "2026-09-26T14:35:14.07Z",
  "createdAt": "2026-09-26T14:35:11.15Z",
  "updatedAt": "2026-09-26T14:35:14.07Z"
}
```

#### Формат ответа при ошибках

```json
{
  "title": "Resource not found",
  "status": 404,
  "detail": "Event '3fa85f64-5717-4562-b3fc-2c963f66afa6' not found",
  "instance": "/api/events/3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

| Поле     | Тип     | Описание                         |
| -------- | ------- | -------------------------------- |
| title    | string  | Сообщение об ошибке              |
| status   | int     | HTTP код ответа                  |
| detail   | string? | Описание ошибки                  |
| instance | string  | URI запроса, вызвавшего ошибку   |

### Потокобезопасность и примитивы синхронизации

Сервис обрабатывает входящие запросы параллельно  
Фоновый сервис подтверждения бронирований получает записи пачками, элементы пачки также обрабатываются параллельно  
Для корректной работы с разделяемыми ресурсами используются примитивы синхронизации

| Примитив                                       | Где используется              | Назначение                                           |
| ---------------------------------------------- | ----------------------------- | ---------------------------------------------------- |
| SemaphoreSlim(1, 1)                            | BookingService + EventService | Изменение счетчика мест, обновление мероприятия      |
| Channel<TEntity>                               | InMemoryQueue<TEntity>        | Потокобезопасная очередь ожидающих бронирований      |
| Parallel.ForEachAsync + MaxDegreeOfParallelism | BookingBackgroundService      | Ограничение степени параллелизма при обработке пачки |

Хранение сущностей реализовано через EF Core  
DbContext не является потокобезопасным, поэтому используется scoped регистрация  
Фоновый сервис создает отдельный scope для каждой итерации

### Работа с бронированием мероприятий

#### Логика фоновой обработки бронирований

Обработку бронирований выполняет `BookingBackgroundService` в фоновом режиме:

1. **Поиск ожидающих бронирований** - сервис пытается получить пакет бронирований (до 10 шт.) в статусе `Pending`, которые были созданы раньше других
2. **Имитация обработки** - если бронирования найдены, сервис имитирует операцию параллельной обработки каждого, ожидая 2 секунды
3. **Подтверждение** - после паузы бронирования переводятся в статус `Confirmed` и устанавливается дата `ProcessedAt`, при ошибке статус меняется на `Rejected`
4. **Повтор цикла обработки** - сервис повторяет цикл с задержкой в 1 секунду между итерациями
5. **Обработка ошибок** - исключения логируются, но не прерывают работу сервиса

#### Пример сценария бронирования

**1. Создание бронирования**

```http
POST http://localhost:5226/api/events/a4d47004-9eaf-4bdb-9ac5-32a9b79e7e71/book
```

Сервис немедленно возвращает ответ `202 Accepted` с идентификаторами мероприятия и бронирования, текущим статусом (`Pending`):

```json
{
  "id": "d4bbbd9f-80b6-42bf-9c3b-b23cea931709",
  "eventId": "a4d47004-9eaf-4bdb-9ac5-32a9b79e7e71",
  "status": "Pending",
  "processedAt": null,
  "createdAt": "2026-09-26T14:35:11.15Z",
  "updatedAt": "2026-09-26T14:35:11.15Z"
}
```

В заголовке `Location` указан URL для отслеживания бронирования:

```
Location: http://localhost:5226/api/bookings/d4bbbd9f-80b6-42bf-9c3b-b23cea931709
```

**2. Ожидание обработки**

Фоновый сервис `BookingBackgroundService` обнаружит бронирование со статусом `Pending`, выдержит паузу и подтвердит его  
В среднем обработка занимает от 2 до 3 секунд (с учетом периодичности опроса в 1 секунду)

**3. Проверка статуса**

```http
GET http://localhost:5226/api/bookings/d4bbbd9f-80b6-42bf-9c3b-b23cea931709
```

Ответ `200 OK`:

```json
{
  "id": "d4bbbd9f-80b6-42bf-9c3b-b23cea931709",
  "eventId": "a4d47004-9eaf-4bdb-9ac5-32a9b79e7e71",
  "status": "Confirmed",
  "processedAt": "2026-09-26T14:35:14.07Z",
  "createdAt": "2026-09-26T14:35:11.15Z",
  "updatedAt": "2026-09-26T14:35:14.07Z"
}
```

Статус изменился на `Confirmed`, а `processedAt` содержит дату и время подтверждения

#### Пример сценария овербукинга

На примере мероприятия с `totalSeats: 1` и `availableSeats: 1`

**1. Создание первого бронирования**

```http
POST http://localhost:5226/api/events/1b2c3d4e-5f60-4a7b-8c9d-0e1f2a3b4c5d/book
```

Ответ `202 Accepted`:

```json
{
  "id": "d4bbbd9f-80b6-42bf-9c3b-b23cea931709",
  "eventId": "1b2c3d4e-5f60-4a7b-8c9d-0e1f2a3b4c5d",
  "status": "Pending",
  "processedAt": null,
  "createdAt": "2026-09-28T15:12:57.43Z",
  "updatedAt": "2026-09-28T15:12:57.43Z"
}
```

В момент создания бронирования `availableSeats` уменьшается до 0

**2. Создание второго бронирования (мест нет)**

```http
POST http://localhost:5226/api/events/1b2c3d4e-5f60-4a7b-8c9d-0e1f2a3b4c5d/book
```

Ответ `409 Conflict`:

```json
{
  "title": "No available seats for this event",
  "status": 409,
  "instance": "/api/events/1b2c3d4e-5f60-4a7b-8c9d-0e1f2a3b4c5d/book"
}
```

Бронирование не создается

## Технологии и архитектура

- **Язык**: C#
- **Фреймворк**: .NET 10
- **Документация**: Swagger
- **Архитектурный стиль**: RESTful
- **Формат данных**: JSON

### Структура проекта

- **EventManager.Domain**  
  Доменные сущности и доменные исключения  
  **Зависимости:** отсутствуют

- **EventManager.Application**  
  Use cases, сервисы, интерфейсы портов (репозитории) и DTO модели  
  **Зависимости:** Domain

- **EventManager.Infrastructure**  
  Реализации портов (репозитории), `DbContext`, миграции  
  **Зависимости:** Application, Domain

- **EventManager.WebApi**  
  Контроллеры, HTTP-маппинг, регистрация зависимостей  
  **Зависимости:** Application, Infrastructure

## Запуск сервиса

### Предварительные требования

- .NET 10 SDK
- Git
- PostgreSQL 14+

### Шаги для запуска

#### 1. Клонирование репозитория

```bash
git clone https://github.com/Evgeniy-Efimov/event-manager.git EventManager
cd EventManager
```

#### 2. Настройка строки подключения

По умолчанию используется строка из `EventManager.WebApi/appsettings.json`:

```json
"ConnectionStrings": {
  "Default": "Host=localhost;Port=5432;Database=eventapi;Username=postgres;Password=postgres"
}
```

#### 3. Настройка JWT

Параметры JWT токена задаются в секции `Auth:JwtToken` файла `EventManager.WebApi/appsettings.json`

Секретный ключ `SecretKey` задается отдельно от общей конфигурации  
Для Development окружении его можно указать в `EventManager.WebApi/appsettings.Development.json`  
Для Production окружения **не рекомендуется хранить секретный ключ в файлах конфигурации или репозитории**  
Используйте переменные окружения или специализированное хранилище секретов

##### Создание и удаление миграций

Схема базы данных управляется миграциями `EF Core`

Создать Initial миграцию:

```bash
dotnet ef migrations add InitialCreate --project EventManager.Infrastructure --startup-project EventManager.WebApi
```

Удалить последнюю миграцию:

```bash
dotnet ef migrations remove --project EventManager.Infrastructure --startup-project EventManager.WebApi
```

##### Применение миграций

В окружении `Development` миграции автоматически применяются при запуске приложения  
В других окружениях миграции необходимо применять вручную:

```bash
dotnet ef database update --project EventManager.Infrastructure --startup-project EventManager.WebApi
```

#### 3. Запуск API

```bash
dotnet run --project EventManager.WebApi
```

#### 4. Проверка работы

Swagger UI будет доступен по адресу http://localhost:5226/swagger/index.html

## Запуск тестов

#### Запуск Unit тестов

```bash
dotnet test EventManager.UnitTests
```

Unit-тесты используют провайдер EF Core InMemory, поэтому для их запуска PostgreSQL и реальная БД не требуются

#### Запуск интеграционных тестов

```bash
dotnet test EventManager.IntegrationTests
```

Интеграционные тесты используют PostgreSQL в Docker-контейнере через `TestContainers`  
Для их запуска необходим установленный и запущенный Docker  
При запуске тестов `TestContainers` автоматически создает и запускает контейнер PostgreSQL, а после завершения тестов останавливает и удаляет его
