using Core.Domain;

namespace Core.Abstractions;

public interface IBookStore
{
    IReadOnlyList<Book> ListBooks();
    Book? GetBookById(string id);
    void AddBook(Book book);

    IReadOnlyList<BookCopy> ListCopies();
    BookCopy? GetCopyById(string id);
    void AddCopy(BookCopy copy);

    IReadOnlyList<Reader> ListReaders();
    Reader? GetReaderById(string id);
    void AddReader(Reader reader);

    IReadOnlyList<Loan> ListLoans();
    Loan? GetLoanById(string id);
    void AddLoan(Loan loan);
    void UpdateLoan(Loan loan);
}
