using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class InMemoryBookStore : IBookStore
{
    private readonly Dictionary<string, Book> _books = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, BookCopy> _copies = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Reader> _readers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Loan> _loans = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<Book> ListBooks() => _books.Values.ToList();

    public Book? GetBookById(string id) => _books.GetValueOrDefault(id);

    public void AddBook(Book book)
    {
        ArgumentNullException.ThrowIfNull(book);
        _books.Add(book.Id, book);
    }

    public IReadOnlyList<BookCopy> ListCopies() => _copies.Values.ToList();

    public BookCopy? GetCopyById(string id) => _copies.GetValueOrDefault(id);

    public void AddCopy(BookCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);
        _copies.Add(copy.Id, copy);
    }

    public IReadOnlyList<Reader> ListReaders() => _readers.Values.ToList();

    public Reader? GetReaderById(string id) => _readers.GetValueOrDefault(id);

    public void AddReader(Reader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        _readers.Add(reader.Id, reader);
    }

    public IReadOnlyList<Loan> ListLoans() => _loans.Values.ToList();

    public Loan? GetLoanById(string id) => _loans.GetValueOrDefault(id);

    public void AddLoan(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);
        _loans.Add(loan.Id, loan);
    }

    public void UpdateLoan(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);
        if (!_loans.ContainsKey(loan.Id))
            throw new InvalidOperationException($"Позика з id={loan.Id} не знайдена");

        _loans[loan.Id] = loan;
    }
}
