# GoSound — платформа за подкасти и аудио предавания

Работеща основна версия за етап 2: Identity профили, каталог, авторско табло, CRUD на предавания/епизоди, качване и слушане на аудио, следвания и ръчно запазване на прогрес.

- [Documentation by task](docs/guides/README.md)
- [Реализирано, демонстрация и оставащи задачи](docs/Stage2.md)
- [Глава 2 — изисквания към програмния продукт](docs/Chapter2.md)
- [Автоматични проверки](https://github.com/victordespodski/GoSound/actions)

## Изисквания
.NET 8 SDK; Visual Studio 2022 17.8+ с ASP.NET workload (или .NET CLI); SQL Server/LocalDB; права за запис в `GoSound/App_Data/audio`. Всички EF и Identity пакети са от съвместимата серия 8. Не ги заменяйте с 10/11 за този проект.

## Windows: стартиране с демонстрационни данни
Разархивирайте или клонирайте в нова папка. Отворете `GoSound.sln`. От PowerShell в папката на solution изпълнете:

```powershell
.\Start-GoSound.ps1
```

Изберете LocalDB или въведете своя SQL Server connection string. Скриптът прилага и двете миграции, пита за собствена демо парола и стартира сайта на http://localhost:5180. Демо профил: `creator@example.test`. При повторно стартиране съществуващият профил запазва първоначалната парола. Можете вместо него да регистрирате нов автор.

`Open-GoSound-Workspace.ps1` отваря solution в асоциираното Visual Studio, документацията (ако DOCX е поставен в папка `Documentation`) и SSMS, ако е инсталиран. Скриптът работи **на вашия Windows**, не създава дистанционен достъп. По подразбиране SSMS се свързва с LocalDB; за Docker използвайте действителния сървър и порт.

## Ръчно настройване без демо данни
```powershell
dotnet restore GoSound.sln
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=GoSound;Trusted_Connection=True;TrustServerCertificate=True;" --project GoSound/GoSound.csproj
dotnet ef database update --project GoSound/GoSound.csproj
dotnet run --project GoSound/GoSound.csproj
```

За custom SQL Server задайте собствения connection string чрез user-secrets или `ConnectionStrings__DefaultConnection`. Не публикувайте пароли. В Production user-secrets не се зареждат; използвайте защитени настройки на средата и HTTPS.

## Тестове
```powershell
dotnet test GoSound.Tests/GoSound.Tests.csproj -c Release
```

Тестовете използват отделна SQLite база и реални MVC форми/маршрути чрез WebApplicationFactory. GitHub Actions допълнително създава временен SQL Server 2022, прилага миграциите и изпълнява HTTP сценарий за регистрация, създаване, качване, audio range, следване, прогрес, редакция и изтриване. Проверете конкретния run преди да отбележите SQL проверката като успешна.

## Важни ограничения
Аудиото е WAV/MP3/OGG до 10 MB с проверка на началната сигнатура. Това не замества антивирусно сканиране или пълно декодиране. Авторът може да управлява само собствените си предавания. Admin панел и модерация предстоят. Напредъкът се записва чрез бутон; възпроизвеждането не е непрекъснато между страници. Каталогът е ограничен до 24 резултата без странициране. При backup запазете базата **и** папката с аудио.

Консултация с дипломния консултант и реално стартиране на компютъра на дипломанта не са потвърдени от тази автоматична разработка.
