using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

public sealed class FileBookStore(string path) : IBookStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path = Path.GetFullPath(path);
    private readonly InMemoryBookStore _store = new();
    private bool _loaded;

    private void EnsureLoaded()
    {
        if (_loaded)
            return;

        if (File.Exists(_path))
        {
            LibraryStoreDto data = JsonSerializer.Deserialize<LibraryStoreDto>(File.ReadAllText(_path))
                ?? throw new InvalidDataException($"Файл сховища бібліотеки порожній: {_path}");

            foreach (BookDto dto in data.Books)
                _store.AddBook(Book.FromDto(dto));
            foreach (BookCopyDto dto in data.Copies)
                _store.AddCopy(BookCopy.FromDto(dto));
            foreach (ReaderDto dto in data.Readers)
                _store.AddReader(Reader.FromDto(dto));
            foreach (LoanDto dto in data.Loans)
                _store.AddLoan(Loan.FromDto(dto));
        }

        _loaded = true;
    }

    private void Flush()
    {
        string? directory = Path.GetDirectoryName(_path);
        if (directory is not null)
            Directory.CreateDirectory(directory);

        LibraryStoreDto data = new(
            _store.ListBooks().Select(book => book.ToDto()).ToList(),
            _store.ListCopies().Select(copy => copy.ToDto()).ToList(),
            _store.ListReaders().Select(reader => reader.ToDto()).ToList(),
            _store.ListLoans().Select(loan => loan.ToDto()).ToList());
        File.WriteAllText(_path, JsonSerializer.Serialize(data, Options));
    }

    public IReadOnlyList<Book> ListBooks()
    {
        EnsureLoaded();
        return _store.ListBooks();
    }

    public Book? GetBookById(string id)
    {
        EnsureLoaded();
        return _store.GetBookById(id);
    }

    public void AddBook(Book book)
    {
        EnsureLoaded();
        _store.AddBook(book);
        Flush();
    }

    public IReadOnlyList<BookCopy> ListCopies()
    {
        EnsureLoaded();
        return _store.ListCopies();
    }

    public BookCopy? GetCopyById(string id)
    {
        EnsureLoaded();
        return _store.GetCopyById(id);
    }

    public void AddCopy(BookCopy copy)
    {
        EnsureLoaded();
        _store.AddCopy(copy);
        Flush();
    }

    public IReadOnlyList<Reader> ListReaders()
    {
        EnsureLoaded();
        return _store.ListReaders();
    }

    public Reader? GetReaderById(string id)
    {
        EnsureLoaded();
        return _store.GetReaderById(id);
    }

    public void AddReader(Reader reader)
    {
        EnsureLoaded();
        _store.AddReader(reader);
        Flush();
    }

    public IReadOnlyList<Loan> ListLoans()
    {
        EnsureLoaded();
        return _store.ListLoans();
    }

    public Loan? GetLoanById(string id)
    {
        EnsureLoaded();
        return _store.GetLoanById(id);
    }

    public void AddLoan(Loan loan)
    {
        EnsureLoaded();
        _store.AddLoan(loan);
        Flush();
    }

    public void UpdateLoan(Loan loan)
    {
        EnsureLoaded();
        _store.UpdateLoan(loan);
        Flush();
    }
}
