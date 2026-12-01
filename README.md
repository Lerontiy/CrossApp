# CrossApp
Наскрізний проєкт з крос-платформного програмування

Предметна область: Бібліотека. Сутності: Book, BookCopy, Reader, Loan

Призначення: облік видач примірників читачам і повернень.

## Доменна модель
`Book`, `Reader`, `BookCopy` та `Loan` — доменні сутності. `Loan` — головна сутність процесу видачі: вона зберігає ідентифікатори примірника й читача та дати видачі/повернення. `BookCopy` — пов'язана сутність, що захищає стан конкретного примірника.

Позика відкривається через `Loan.Open`, що видає пов'язаний примірник, і закривається через `Loan.Close`, що повертає його. `BookCopyDto` та `LoanDto` переносять дані, але не є доменними сутностями.

`Book` і `Reader` відновлюються з імпортованих DTO через фабрики з перевіркою інваріантів. `ImportService.ImportEntities` перетворює імпортовані записи на доменні об'єкти та додає до результату повідомлення про рядки, які не пройшли перевірки; помилки початкового імпорту зберігаються.

Ліміт у п'ять відкритих позик перевіряє `LoanService`, бо правило залежить і від позики, і від інших активних позик читача; `Loan` окремо не має доступу до цієї колекції.

`IBookStore` визначає контракт сховища каталогу, примірників, читачів і позик. `InMemoryBookStore` зберігає їх у пам'яті, а `FileBookStore` завантажує та записує одним JSON-файлом DTO книг, примірників, читачів і позик. `LendingService` залежить лише від `IBookStore` та реалізує додавання книг, видачу примірників і їх повернення. CLI вручну вибирає сховище без DI-контейнера.

### Доменні події та делегати

`LendingService` оголошує подію `Changed` типу `EventHandler<LibraryChangedEventArgs>` і піднімає її лише після успішної зміни стану бібліотеки: додавання книги, видача примірника або повернення примірника. Типи подій описує `LibraryChangeKind`, а дані — `LibraryChangedEventArgs` (`CopyId`, `Kind`, `ReaderId`, `DueDate`, `At`). Домен не посилається на `Console` і файлову систему журналу.

У CLI перший підписник у вигляді локального методу виводить повідомлення в консоль і записує рядок у `logs/app.log` через `Path.Combine` та `Directory.CreateDirectory`. Другий підписник — лямбда із замиканням на змінну `changes` — збільшує лічильник для кожної події. Після демонстрації підписник `OnLibraryChanged` відписується через `-=`, тому наступна операція змінює дані, але не записується в журнал. Сценарії з повторною видачою та неіснуючим примірником перевіряють, що винятки не породжують події.

Для пошуку використано делегат `Func<BookCopy, bool>`: `LendingService.FindAll(predicate)` викликається з лямбдою `copy => copy.IsIssued`, а в неї передається критерій виклику, а не подія.

Інваріанти `BookCopy`:
- Ідентифікатор примірника не може бути порожнім (`ArgumentException`, `Create`).
- ISBN не може бути порожнім (`ArgumentException`, `Create`).
- Виданий примірник не можна видати повторно (`InvalidOperationException`, `Issue`).
- Невиданий примірник не можна повернути (`InvalidOperationException`, `ReturnCopy`).

Інваріанти `Loan`:
- ID позики, ID примірника та ID читача обов'язкові (`ArgumentException`, `Open` / `FromDto`).
- Не можна повернути примірник, який не належить позиці (`ArgumentException`, `Close`).
- Дата повернення не може бути раніше дати видачі (`ArgumentOutOfRangeException`, `Close` / `FromDto`).
- Закриту позику не можна закрити повторно (`InvalidOperationException`, `Close`).
- `FromDto` проходить ті самі перевірки даних, що й створення позики.

Інваріанти `Book` та `Reader`:
- Книга потребує ID, ISBN, назви та додатного року видання; читач — ID та імені.
- `FromDto` проходить ті самі перевірки, що й фабричне створення сутностей.

## Запуск
dotnet build

dotnet run --project src/Cli

dotnet run --project src/Cli -- --file

Без `--file` використовується `InMemoryBookStore`, тому дані зникають після завершення процесу. З `--file` використовується `FileBookStore`; файл `data/library.json` створюється поруч із виконуваним файлом CLI та зберігається між запусками.

## Пабліш
dotnet publish src/Cli -c Release -r win-x64 --self-contained true

src\Cli\bin\Release\net10.0\win-x64\Cli.exe
## Середовище
.NET SDK 10.0, Windows 11 x64

|RID|режим|розмір(мб)|чи потрібен встановлений runtime|
|---|---|---|---|
|win-x64|--self-contained|76.68|-|
|win-x64||0.19|+|
|linux-x64|--self-contained|78,81|-|
|linux-x64||0.11|+|
|win-x64|PublishSingleFile,self-contained|70.14|-|
|win-x64|PublishTrimmed,self-contained|19.1|-|
|win-x64|PublishTrimmed|19.3|+|
|win-x64|PublishSingleFile|70.15|+|



## Команда для запуску в докер контейнері
docker run --rm -v ${PWD}:/src -w /src mcr.microsoft.com/dotnet/runtime-deps:10.0 ./src/Cli/bin/Release/net10.0/linux-x64/publish/Cli