# Registration.Web

Регистрация участников мероприятий (.NET 8, Razor Pages, EF Core + PostgreSQL, ASP.NET Core Identity).

## Требования

- .NET SDK 8
- ASP.NET Core Runtime 8
- Docker / Docker Compose

### Arch / CachyOS (системно)

```bash
sudo pacman -S --needed dotnet-sdk-8.0 aspnet-runtime-8.0 aspnet-targeting-pack-8.0
```

### Локально в `~/.dotnet` (без sudo)

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --channel 8.0
curl -sSL https://dot.net/v1/dotnet-install.sh | bash /dev/stdin --runtime aspnetcore --channel 8.0
export DOTNET_ROOT=$HOME/.dotnet
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH"
```

## Запуск БД

```bash
cp .env.example .env   # задайте DB_PASSWORD
docker compose up -d db
docker compose down      # остановка
```

Данные хранятся в томе `pgdata` (удалить: `docker compose down -v`).

## Запуск приложения

```bash
cd Registration.Web
dotnet ef database update
dotnet run
```

Для Development пароль БД задан в `appsettings.Development.json`; иначе используйте `ConnectionStrings__DefaultConnection` (в `appsettings.json` плейсхолдер `${DB_PASSWORD}` .NET сам не подставляет).

Администратор: `admin@local` / `Admin123!`

## Тесты (NUnit)

Проект `Registration.Web.Tests` — unit-тесты сервисов (EF Core InMemory + Moq). Порог покрытия строк **70%** (coverlet; Pages / Migrations / Program / SeedData / ReminderWorker исключены).

```bash
dotnet test Registration.sln
# отчёт: Registration.Web.Tests/coverage/coverage.cobertura.xml
```

## Этап 1

- CRUD мероприятий, категорий, доп. вопросов
- Регистрация с лимитами, кодом, письмом в лог
- Роли Admin / Organizer / Volunteer / Participant
- Фильтры участников, check-in, история изменений
- Отчёты CSV, бейджи, импорт CSV, seed

## Этап 2 (реализовано)

- `ReminderWorker` — напоминания за N дней (`Reminders:DaysBefore`, по умолчанию 3)
- Уведомления участникам при смене даты/места мероприятия (+ `RegistrationChange` «Event (system)»)
- Скачивание `.ics`, заглушка `ICalendarProvider` (лог)
- Каналы email/sms/push через `NotificationDispatcher` + заглушки SMS/Push
- Экспорт Excel (ClosedXML) и PDF (QuestPDF), графики Chart.js на `/Reports`
- Демо-оплата: платные категории → `PendingPayment` → `/Payments/Pay/{id}` → Confirmed

## Демо-оплата

В seed уже есть платная категория **VIP** (1500) у демо-мероприятия. Если БД создана раньше — при старте VIP добавится автоматически.

Как проверить:
1. Главная → «Зарегистрироваться» на мероприятии.
2. Выберите категорию **VIP** (платная) → отправка формы.
3. Откроется `/Payments/Pay/{id}` с суммой и кнопкой «Оплатить (демо)».
4. После оплаты статус станет Confirmed; Admin/Organizer может сделать возврат на той же странице.
5. Неоплаченную запись также видно в «Мои записи» → ссылка «Оплатить».

## Решения

- Сущность `EventRegistration` — избежание конфликта с namespace `Registration.Web`.
- Код участника: алфавит `ABCDEFGHJKLMNPQRSTUVWXYZ23456789`.
- Места категории считают `Confirmed` и `PendingPayment`.
- Длительность события в `.ics` по умолчанию 2 часа.
- QuestPDF: Community license в `ReportService`.
- PostgreSQL через Docker; включён `Npgsql.EnableLegacyTimestampBehavior` для DateTime из форм.

## Этап 3 — только интерфейсы/заглушки

Реальные SMTP, SMS, push, OAuth Google/Outlook, платёжные шлюзы — не реализованы.
