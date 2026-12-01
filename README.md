# Registration.Web

Регистрация участников мероприятий (.NET 8, Razor Pages, EF Core + SQLite, ASP.NET Core Identity).

## Требования

- .NET SDK 8
- ASP.NET Core Runtime 8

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

Добавьте `export` в `~/.zshrc` / `~/.bashrc`, если системный `/usr/bin/dotnet` без ASP.NET Runtime.

## Запуск

```bash
cd Registration.Web
dotnet ef database update   # при первом запуске не обязательно: Seed сам делает Migrate
dotnet run
```

Администратор по умолчанию: `admin@local` / `Admin123!`  
(пароль задаётся в `appsettings.json` → `Seed:AdminPassword`).

## Возможности (этап 1)

- CRUD мероприятий, категорий участников и доп. вопросов формы
- Регистрация с валидацией, лимитами категории/вместимости, 8-символьным кодом
- Письмо-подтверждение через `INotificationSender` (пишет в лог)
- Роли: Admin, Organizer, Volunteer, Participant
- Список участников с фильтрами, отметка присутствия, история изменений
- Отчёты по категориям и источникам, экспорт CSV, печать бейджей
- Импорт участников из CSV
- Seed: admin + тестовое мероприятие с двумя категориями

## Решения по неоднозначностям

- Сущность названа `EventRegistration`, чтобы не конфликтовать с корневым namespace `Registration.Web`.
- Алфавит кода участника (Base32 без похожих символов): `ABCDEFGHJKLMNPQRSTUVWXYZ23456789`.
- Публичная регистрация без входа; при входе регистрация привязывается к пользователю.
- `Registrations/Details` доступна анонимно (подтверждение после регистрации); для Participant чужие записи запрещены в коде страницы.

## Точки расширения (этап 2, не реализовано)

- `IReminderService` — напоминания по расписанию (BackgroundService)
- `ISmsSender` — SMS-уведомления
- `IPushSender` — push-уведомления
- хуки уведомлений об изменениях в `RegistrationService.UpdateAsync`
- `IDocumentExporter` — PDF / Excel
- `IAnalyticsProvider` — графики и дашборды
- `IPaymentGateway` — платежи
- `ICalendarSync` — Google Calendar / Outlook
