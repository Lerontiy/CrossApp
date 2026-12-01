using Core.Domain;

namespace Core;

public static class SampleData
{
    public static IReadOnlyList<Book> CreateBooks()
    {
        var books = new[]
        {
            ("1", "978-617-000-001-1", "Clean Code", 2008),
            ("2", "978-617-000-002-8", "The Pragmatic Programmer", 1999),
            ("3", "978-617-000-003-5", "Refactoring", 1999),
            ("4", "978-617-000-004-2", "Design Patterns", 1994),
            ("5", "978-617-000-005-9", "Code Complete", 2004),
            ("6", "978-617-000-006-6", "Introduction to Algorithms", 2009),
            ("7", "978-617-000-007-3", "Effective Java", 2018),
            ("8", "978-617-000-008-0", "C# in Depth", 2019),
            ("9", "978-617-000-009-7", "CLR via C#", 2012),
            ("10", "978-617-000-010-3", "Working Effectively with Legacy Code", 2004),
            ("11", "978-617-000-011-0", "Patterns of Enterprise Application Architecture", 2002),
            ("12", "978-617-000-012-7", "Domain-Driven Design", 2003),
            ("13", "978-617-000-013-4", "Artificial Intelligence: A Modern Approach", 2020),
            ("14", "978-617-000-014-1", "Operating System Concepts", 2018),
            ("15", "978-617-000-015-8", "Computer Networks", 2011),
            ("16", "978-617-000-016-5", "Database System Concepts", 2019),
            ("17", "978-617-000-017-2", "Structure and Interpretation of Computer Programs", 1996),
            ("18", "978-617-000-018-9", "The Mythical Man-Month", 1995)
        };

        return books
            .Select(item => Book.Create(item.Item1, item.Item2, item.Item3, item.Item4))
            .ToList();
    }

    public static IReadOnlyList<Reader> CreateReaders() =>
        new[]
        {
            Reader.Create("101", "Іван Франко"),
            Reader.Create("102", "Леся Українка"),
            Reader.Create("103", "Тарас Шевченко"),
            Reader.Create("104", "Григорій Сковорода"),
            Reader.Create("105", "Олена Пчілка"),
            Reader.Create("106", "Михайло Коцюбинський")
        };

    public static IReadOnlyList<BookCopy> CreateCopies(IEnumerable<Book> books)
    {
        var copies = new List<BookCopy>();
        int index = 1;
        foreach (Book book in books)
        {
            int count = index % 4 == 0 ? 2 : 1;
            for (int copyNumber = 1; copyNumber <= count; copyNumber++)
            {
                copies.Add(BookCopy.Create($"BC-{book.Id}-{copyNumber}", book.Isbn));
            }

            index++;
        }

        return copies;
    }
}
