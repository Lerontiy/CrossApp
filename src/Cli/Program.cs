using Core.Dto;
using Core.Domain;
using Core.Import;
using Core.Services;
using Core.Abstractions;
using Core.Storage;
using Core.Events;
using Core.Reports;
using Core;
using System;
using System.IO;
using System.Linq;

string path = args.FirstOrDefault(arg =>
    !arg.StartsWith("--", StringComparison.Ordinal)
    && !arg.StartsWith("report-", StringComparison.OrdinalIgnoreCase))
    ?? Path.Combine("data", "sample.csv");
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

    foreach (Book book in SampleData.CreateBooks())
    {
        if (lendingService.GetBookById(book.Id) is null)
        {
            lendingService.AddBook(book.Id, book.Isbn, book.Title, book.Year, book.Author);
            libraryStore.AddCopy(BookCopy.Create($"BC-{book.Id}", book.Isbn));
        }
    }

    foreach (Reader reader in SampleData.CreateReaders())
    {
        if (libraryStore.GetReaderById(reader.Id) is null)
            libraryStore.AddReader(reader);
    }
}

string reportCommand = args.FirstOrDefault(arg =>
    !arg.StartsWith("--", StringComparison.Ordinal)) ?? "report-top";

if (reportCommand.StartsWith("report-", StringComparison.Ordinal))
{
    switch (reportCommand)
    {
        case "report-top":
            foreach (StockLine line in ReportService.TopReaders(
                         lendingService.AllLoans(), libraryStore.ListReaders(), 5))
                Console.WriteLine($" {line.Id,-8} {line.Name,-24} {line.Quantity,5} {line.Unit}");
            break;

        case "report-low":
            foreach (StockLine line in ReportService.AvailableCopies(lendingService.AllCopies()))
                Console.WriteLine($" {line.Id,-12} {line.Name,-30} {line.Quantity,5} {line.Unit}");
            break;

        case "report-groups":
            foreach (GroupSummary group in ReportService.ByYear(
                         lendingService.AllBooks(), lendingService.AllCopies()))
                Console.WriteLine($" {group.Key,-6} позицій: {group.Count,3} сумарно примірників: {group.TotalQuantity,4}");
            break;

        case "report-sum":
            var totals = ReportService.Totals(lendingService.AllBooks(), lendingService.AllCopies());
            Console.WriteLine($" примірників {totals.Items}, видано {totals.Issued}, доступно {totals.AvailablePercent:F2}%, макс. примірників на книгу {totals.MaxCopiesPerBook}");
            break;

        case "report-overdue":
            foreach (LoanReportLine line in ReportService.OverdueLoans(
                         lendingService.AllLoans(), DateOnly.FromDateTime(DateTime.Today)))
                Console.WriteLine($" {line.LoanId,-10} примірник {line.CopyId,-12} читач {line.ReaderId,-8} видано {line.IssuedOn:yyyy-MM-dd} строк {line.DueOn:yyyy-MM-dd}");
            break;

        case "report-delay":
            var deferredResult = ReportService.DeferredDemo(lendingService.AllCopies().ToList());
            Console.WriteLine($"Дефіцитних до зміни: {deferredResult.Before}");
            Console.WriteLine($"Дефіцитних після зміни: {deferredResult.After}");
            Console.WriteLine($"У знімку лишилось: {deferredResult.Snapshot}");
            break;

        default:
            Console.WriteLine("report-top | report-low | report-groups | report-sum | report-overdue | report-delay");
            break;
    }

    return 0;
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