using Core.Dto;
using Core.Domain;
using Core.Import;
using Core.Services;
using Core.Abstractions;
using Core.Storage;
using Core.Events;
using System;
using System.IO;
using System.Linq;

string path = args.FirstOrDefault(arg => !arg.StartsWith("--", StringComparison.Ordinal)) ?? Path.Combine("data", "sample.csv");
if (!File.Exists(path)) 
{ 
    Console.WriteLine($"Файл не знайдено: {Path.GetFullPath(path)}");  
    return 1; 
} 

var importService = new ImportService();
ImportResult result = importService.ImportFile(path);

Console.WriteLine($"Завантажено книг: {result.Books.Count}"); 
foreach (BookDto b in result.Books.Take(5)) 
    Console.WriteLine($" [B] {b.Id,-6} {b.Isbn,-10} {b.Title,-26} {b.Year,5} {b.Author}"); 

Console.WriteLine($"Завантажено читачів: {result.Readers.Count}"); 
foreach (ReaderDto r in result.Readers.Take(5)) 
    Console.WriteLine($" [R] {r.Id,-6} {r.Name}"); 

if (result.Errors.Count > 0) 
{ 
    Console.WriteLine($"Пропущено рядків/елементів: {result.Errors.Count}"); 
    foreach (string e in result.Errors.Take(5)) 
        Console.WriteLine($" ! {e}"); 
} 

var stats = ImportStatistics.Create(result);
Console.WriteLine($"\n[Статистика] Усього: {stats.Total} | Прийнято: {stats.Accepted} | Пропущено: {stats.Skipped} | Помилок: {stats.ErrorPercent:F1}%");

DomainImportResult domainResult = importService.ImportEntities(result);
Console.WriteLine($"Доменні об'єкти: книг {domainResult.Books.Count}, читачів {domainResult.Readers.Count}, помилок імпорту/інваріантів {domainResult.Errors.Count}");

DomainImportResult invalidDomainResult = importService.ImportEntities(new ImportResult(
    [new BookDto("B-BAD", " ", "Книга без ISBN", 2026)],
    [new ReaderDto("R-BAD", " ")],
    []));
foreach (string error in invalidDomainResult.Errors)
    Console.WriteLine($" ! Перевірка домену: {error}");

Console.WriteLine("\n=== Доменна модель: успішний сценарій ===");
BookCopy copy = BookCopy.Create("BC-001", "978-617-000-001-1");
Console.WriteLine(copy);
Loan loan = Loan.Open("L-001", copy, "R-101", new DateOnly(2026, 11, 4));
// loan.BookCopyId = "BC-001";
Console.WriteLine(copy);
Console.WriteLine(loan);

LoanDto loanSnapshot = loan.ToDto();
Console.WriteLine($"Відновлено позику з DTO: {Loan.FromDto(loanSnapshot)}");

loan.Close(copy, new DateOnly(2026, 11, 5));
Console.WriteLine(copy);
Console.WriteLine(loan);

BookCopyDto snapshot = copy.ToDto();
Console.WriteLine($"Відновлено з DTO: {BookCopy.FromDto(snapshot)}");

Console.WriteLine("\n=== Доменна модель: порушення інваріантів ===");
copy.Issue();
Console.WriteLine($"Стан: {copy}"); // після відмов
TryDo("повторна видача", copy.Issue);
TryDo("повторне відкриття позики", () => Loan.Open("L-002", copy, "R-102", new DateOnly(2026, 11, 6)));
TryDo("порожній ISBN", () => BookCopy.Create("BC-002", " "));
TryDo("повернення невиданого примірника", () =>
    BookCopy.Create("BC-003", "978-617-000-003-5").ReturnCopy());

Console.WriteLine("\n=== Міжсутнісний інваріант ===");
var loanService = new LoanService();
var activeLoans = new List<Loan>();
for (int i = 1; i <= 5; i++)
{
    BookCopy activeCopy = BookCopy.Create($"BC-LIMIT-{i}", "978-617-000-010-0");
    activeLoans.Add(Loan.Open($"L-LIMIT-{i}", activeCopy, "R-LIMIT", new DateOnly(2026, 11, 7)));
}

BookCopy sixthCopy = BookCopy.Create("BC-LIMIT-6", "978-617-000-012-4");
TryDo("шоста відкрита позика читача", () =>
    loanService.Open("L-LIMIT-6", sixthCopy, "R-LIMIT", new DateOnly(2026, 11, 7), activeLoans));

Console.WriteLine("\n=== Сервіс бібліотеки та сховище ===");
bool useFile = args.Contains("--file", StringComparer.Ordinal);
string libraryDataPath = Path.Combine(AppContext.BaseDirectory, "data", "library.json");
IBookStore libraryStore = useFile
    ? new FileBookStore(libraryDataPath)
    : new InMemoryBookStore();
var lendingService = new LendingService(libraryStore);
Console.WriteLine($"Сховище бібліотеки: {libraryStore.GetType().Name}");

if (lendingService.AllBooks().Count == 0)
{
    foreach (Book book in domainResult.Books)
    {
        lendingService.AddBook(book.Id, book.Isbn, book.Title, book.Year, book.Author);
        libraryStore.AddCopy(BookCopy.Create($"BC-{book.Id}", book.Isbn));
    }

    foreach (Reader reader in domainResult.Readers)
        libraryStore.AddReader(reader);
}

var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "app.log");
Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

int changes = 0;

void OnLibraryChanged(object? sender, LibraryChangedEventArgs e)
{
    string line = e.Kind switch
    {
        LibraryChangeKind.BookAdded =>
            $"{e.At:HH:mm:ss} {e.Kind,-13} Книга {e.CopyId}",
        LibraryChangeKind.CopyIssued =>
            $"{e.At:HH:mm:ss} {e.Kind,-13} Примірник {e.CopyId} видано читачу {e.ReaderId} до {e.DueDate:yyyy-MM-dd}",
        LibraryChangeKind.CopyReturned =>
            $"{e.At:HH:mm:ss} {e.Kind,-13} Примірник {e.CopyId} повернено читачем {e.ReaderId} {e.DueDate:yyyy-MM-dd}",
        _ => $"{e.At:HH:mm:ss} {e.Kind,-13} Примірник {e.CopyId}"
    };

    Console.WriteLine(line);
    File.AppendAllText(logPath, line + Environment.NewLine);
}

lendingService.Changed += OnLibraryChanged;
lendingService.Changed += (_, _) => changes++;

Console.WriteLine($"Книг у каталозі: {lendingService.AllBooks().Count}");
Console.WriteLine($"Примірників: {lendingService.AllCopies().Count}");
Book? foundBook = lendingService.AllBooks().FirstOrDefault();
if (foundBook is not null)
    Console.WriteLine($"Знайдено книгу: {foundBook.Id} | {foundBook.Title}");

BookCopy availableCopy = lendingService.AllCopies().FirstOrDefault(item => !item.IsIssued)
    ?? throw new InvalidOperationException("У бібліотеці немає доступних примірників для демонстрації видачі");
Reader firstReader = libraryStore.ListReaders().FirstOrDefault()
    ?? throw new InvalidOperationException("У бібліотеці немає читачів для демонстрації видачі");

Loan issuedLoan = lendingService.IssueCopy(availableCopy.Id, firstReader.Id, DateOnly.FromDateTime(DateTime.Today));
Console.WriteLine($"Видано примірник {availableCopy.Id} читачу {firstReader.Name}: {issuedLoan.Id}");

TryDo("повторна видача виданого примірника", () =>
    lendingService.IssueCopy(availableCopy.Id, firstReader.Id, DateOnly.FromDateTime(DateTime.Today)));
Console.WriteLine($"Подій отримано: {changes}");

lendingService.ReturnCopy(issuedLoan.Id, DateOnly.FromDateTime(DateTime.Today));
Console.WriteLine($"Повернуто примірник {availableCopy.Id}; активних позик: {lendingService.AllLoans().Count(loan => loan.ReturnedOn is null)}");
Console.WriteLine($"Подій отримано: {changes}");

lendingService.Changed -= OnLibraryChanged;
Loan silentLoan = lendingService.IssueCopy(availableCopy.Id, firstReader.Id, DateOnly.FromDateTime(DateTime.Today));
Console.WriteLine($"Після -= видано примірник {silentLoan.BookCopyId}; рядка події в журналі немає");
Console.WriteLine($"Подій отримано: {changes}");

TryDo("видача неіснуючого примірника", () =>
    lendingService.IssueCopy("missing", firstReader.Id, DateOnly.FromDateTime(DateTime.Today)));

IReadOnlyList<BookCopy> issuedCopies = lendingService.FindAll(item => item.IsIssued);
Console.WriteLine("Видані примірники за FindAll(Func<BookCopy, bool>):");
foreach (BookCopy issuedCopy in issuedCopies)
    Console.WriteLine($" - {issuedCopy.Id}");

return 0;

static void TryDo(string title, Action action)
{
    try
    {
        action();
        Console.WriteLine($" {title}: виняток НЕ спрацював — інваріант відсутній!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($" {title}: {ex.GetType().Name} — {ex.Message}");
    }
}