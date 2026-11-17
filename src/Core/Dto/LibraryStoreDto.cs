namespace Core.Dto;

public record LibraryStoreDto(
    IReadOnlyList<BookDto> Books,
    IReadOnlyList<BookCopyDto> Copies,
    IReadOnlyList<ReaderDto> Readers,
    IReadOnlyList<LoanDto> Loans);
