using Core.Domain;

namespace Core.Reports;

public static class ReportService
{
    public static IReadOnlyList<StockLine> TopReaders(
        IEnumerable<Loan> loans,
        IEnumerable<Reader> readers,
        int n)
    {
        ArgumentNullException.ThrowIfNull(loans);
        ArgumentNullException.ThrowIfNull(readers);

        var readerNames = readers.ToDictionary(reader => reader.Id, reader => reader.Name,
            StringComparer.OrdinalIgnoreCase);

        return loans
            .GroupBy(loan => loan.ReaderId, StringComparer.OrdinalIgnoreCase)
            .Select(group => new
            {
                ReaderId = group.Key,
                Count = group.Count(),
                Name = readerNames.TryGetValue(group.Key, out string? name) ? name : "Невідомий читач"
            })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.ReaderId, StringComparer.Ordinal)
            .Take(Math.Max(0, n))
            .Select(item => new StockLine(item.ReaderId, item.Name, item.Count, "видань"))
            .ToList();
    }

    public static IReadOnlyList<LoanReportLine> OverdueLoans(
        IEnumerable<Loan> loans,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(loans);

        return loans
            .Where(loan => loan.ReturnedOn is null)
            .Select(loan => new
            {
                Loan = loan,
                DueOn = loan.IssuedOn.AddDays(14)
            })
            .Where(item => item.DueOn < today)
            .OrderBy(item => item.DueOn)
            .ThenBy(item => item.Loan.BookCopyId, StringComparer.Ordinal)
            .Select(item => new LoanReportLine(
                item.Loan.Id,
                item.Loan.BookCopyId,
                item.Loan.ReaderId,
                item.Loan.IssuedOn,
                item.DueOn,
                item.Loan.ReturnedOn))
            .ToList();
    }

    public static IReadOnlyList<GroupSummary> ByYear(
        IEnumerable<Book> books,
        IEnumerable<BookCopy> copies)
    {
        ArgumentNullException.ThrowIfNull(books);
        ArgumentNullException.ThrowIfNull(copies);

        var copyCounts = copies
            .GroupBy(copy => copy.Isbn, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        return books
            .GroupBy(book => book.Year)
            .Select(group => new GroupSummary(
                group.Key.ToString(),
                group.Count(),
                group.Sum(book => copyCounts.TryGetValue(book.Isbn, out int count) ? count : 0)))
            .OrderByDescending(summary => summary.TotalQuantity)
            .ThenBy(summary => summary.Key, StringComparer.Ordinal)
            .ToList();
    }

    public static IReadOnlyList<StockLine> AvailableCopies(IEnumerable<BookCopy> copies)
    {
        ArgumentNullException.ThrowIfNull(copies);

        return copies
            .Where(copy => !copy.IsIssued)
            .OrderBy(copy => copy.Id, StringComparer.Ordinal)
            .Select(copy => new StockLine(copy.Id, copy.Isbn, 1, "шт"))
            .ToList();
    }

    public static (int Items, int Issued, double AvailablePercent, int MaxCopiesPerBook) Totals(
        IEnumerable<Book> books,
        IEnumerable<BookCopy> copies)
    {
        ArgumentNullException.ThrowIfNull(books);
        ArgumentNullException.ThrowIfNull(copies);

        var bookList = books.ToList();
        var copyList = copies.ToList();
        if (bookList.Count == 0)
            return (0, 0, 0d, 0);

        int issued = copyList.Count(copy => copy.IsIssued);
        double availablePercent = copyList.Count == 0
            ? 0d
            : copyList.Count(copy => !copy.IsIssued) * 100d / copyList.Count;
        int maxCopiesPerBook = bookList
            .Select(book => copyList.Count(copy =>
                string.Equals(copy.Isbn, book.Isbn, StringComparison.OrdinalIgnoreCase)))
            .DefaultIfEmpty(0)
            .Max();

        return (copyList.Count, issued, availablePercent, maxCopiesPerBook);
    }

    public static (int Before, int After, int Snapshot) DeferredDemo(List<BookCopy> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var query = source.Where(copy => !copy.IsIssued);
        int before = query.Count();

        source.Add(BookCopy.Create("tmp00001", "978-000-000-000-1"));
        int after = query.Count();

        var snapshot = query.ToList();
        source.Clear();
        return (before, after, snapshot.Count);
    }
}
