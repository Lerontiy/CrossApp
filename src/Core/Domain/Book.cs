using Core.Dto;

namespace Core.Domain;

public sealed class Book
{
    public string Id { get; }
    public string Isbn { get; }
    public string Title { get; }
    public int Year { get; }
    public string? Author { get; }

    private Book(string id, string isbn, string title, int year, string? author)
    {
        Id = id;
        Isbn = isbn;
        Title = title;
        Year = year;
        Author = author;
    }

    public static Book Create(string id, string isbn, string title, int year, string? author = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор книги обов'язковий", nameof(id));
        if (string.IsNullOrWhiteSpace(isbn))
            throw new ArgumentException("ISBN не може бути порожнім", nameof(isbn));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Назва книги обов'язкова", nameof(title));
        if (year <= 0)
            throw new ArgumentOutOfRangeException(nameof(year), year, "Рік видання має бути більшим за нуль");

        return new Book(
            id.Trim(),
            isbn.Trim().ToUpperInvariant(),
            title.Trim(),
            year,
            string.IsNullOrWhiteSpace(author) ? null : author.Trim());
    }

    public BookDto ToDto() => new(Id, Isbn, Title, Year, Author);

    public static Book FromDto(BookDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return Create(dto.Id, dto.Isbn, dto.Title, dto.Year, dto.Author);
    }
}

public sealed class Reader
{
    public string Id { get; }
    public string Name { get; }

    private Reader(string id, string name)
    {
        Id = id;
        Name = name;
    }

    public static Reader Create(string id, string name)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Ідентифікатор читача обов'язковий", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ім'я читача обов'язкове", nameof(name));

        return new Reader(id.Trim(), name.Trim());
    }

    public ReaderDto ToDto() => new(Id, Name);

    public static Reader FromDto(ReaderDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return Create(dto.Id, dto.Name);
    }
}
