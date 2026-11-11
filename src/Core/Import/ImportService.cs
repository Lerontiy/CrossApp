using Core.Dto;
using Core.Domain;
using System.IO;

namespace Core.Import;

public class ImportService
{
    public ImportResult ImportFile(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();

        return extension switch
        {
            ".csv" => BookCsvImporter.Load(path), 
            ".json" => BookJsonImporter.Load(path),
            _ => new ImportResult([], [], [$"Непідтримуваний формат файлу: {extension}"])
        };
    }

    public DomainImportResult ImportEntities(ImportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(result.Books);
        ArgumentNullException.ThrowIfNull(result.Readers);
        ArgumentNullException.ThrowIfNull(result.Errors);

        var books = new List<Book>();
        var readers = new List<Reader>();
        var errors = new List<string>(result.Errors);

        for (int i = 0; i < result.Books.Count; i++)
        {
            BookDto dto = result.Books[i];
            try
            {
                books.Add(Book.FromDto(dto));
            }
            catch (ArgumentException ex)
            {
                errors.Add($"Книга {i + 1} (ID «{dto?.Id ?? "без ID"}»): {ex.Message}");
            }
        }

        for (int i = 0; i < result.Readers.Count; i++)
        {
            ReaderDto dto = result.Readers[i];
            try
            {
                readers.Add(Reader.FromDto(dto));
            }
            catch (ArgumentException ex)
            {
                errors.Add($"Читач {i + 1} (ID «{dto?.Id ?? "без ID"}»): {ex.Message}");
            }
        }

        return new DomainImportResult(books.AsReadOnly(), readers.AsReadOnly(), errors.AsReadOnly());
    }
}

public sealed record DomainImportResult(
    IReadOnlyList<Book> Books,
    IReadOnlyList<Reader> Readers,
    IReadOnlyList<string> Errors);