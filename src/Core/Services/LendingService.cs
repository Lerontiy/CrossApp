using Core.Abstractions;
using Core.Domain;
using Core.Events;

namespace Core.Services;

public sealed class LendingService(IBookStore store)
{
    private readonly IBookStore _store = store ?? throw new ArgumentNullException(nameof(store));
    private readonly LoanService _loanService = new();
    public event EventHandler<LibraryChangedEventArgs>? Changed;

    private void OnChanged(string copyId, LibraryChangeKind kind, string? readerId = null,
        DateOnly? dueDate = null) =>
        Changed?.Invoke(this, new LibraryChangedEventArgs(copyId, kind, readerId, dueDate));

    public Book AddBook(string id, string isbn, string title, int year, string? author = null)
    {
        Book book = Book.Create(id, isbn, title, year, author);
        _store.AddBook(book);
        OnChanged(book.Id, LibraryChangeKind.BookAdded);
        return book;
    }

    public Loan IssueCopy(string copyId, string readerId, DateOnly issuedOn)
    {
        BookCopy copy = _store.GetCopyById(copyId)
            ?? throw new InvalidOperationException($"Примірник з id={copyId} не знайдено");
        _ = _store.GetReaderById(readerId)
            ?? throw new InvalidOperationException($"Читача з id={readerId} не знайдено");

        Loan loan = _loanService.Open(
            Guid.NewGuid().ToString("N")[..8],
            copy,
            readerId,
            issuedOn,
            _store.ListLoans());
        _store.AddLoan(loan);
        OnChanged(copy.Id, LibraryChangeKind.CopyIssued, readerId, issuedOn);
        return loan;
    }

    public Loan ReturnCopy(string loanId, DateOnly returnedOn)
    {
        Loan loan = _store.GetLoanById(loanId)
            ?? throw new InvalidOperationException($"Позика з id={loanId} не знайдена");
        BookCopy copy = _store.GetCopyById(loan.BookCopyId)
            ?? throw new InvalidOperationException($"Примірник з id={loan.BookCopyId} не знайдено");

        loan.Close(copy, returnedOn);
        _store.UpdateLoan(loan);
        OnChanged(copy.Id, LibraryChangeKind.CopyReturned, loan.ReaderId, returnedOn);
        return loan;
    }

    public IReadOnlyList<Book> AllBooks() => _store.ListBooks();

    public Book? GetBookById(string id) => _store.GetBookById(id);

    public IReadOnlyList<BookCopy> AllCopies() => _store.ListCopies();

    public IReadOnlyList<Loan> AllLoans() => _store.ListLoans();

    public IReadOnlyList<BookCopy> FindAll(Func<BookCopy, bool> predicate) =>
        _store.ListCopies().Where(predicate).ToList();
}
