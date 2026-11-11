using Core.Domain;

namespace Core.Services;

public sealed class LoanService
{
    public Loan Open(
        string id,
        BookCopy copy,
        string readerId,
        DateOnly issuedOn,
        IReadOnlyCollection<Loan> existingLoans)
    {
        ArgumentNullException.ThrowIfNull(existingLoans);
        if (string.IsNullOrWhiteSpace(readerId))
            throw new ArgumentException("Ідентифікатор читача обов'язковий", nameof(readerId));

        readerId = readerId.Trim();
        int openLoans = existingLoans.Count(loan =>
            loan.ReturnedOn is null &&
            string.Equals(loan.ReaderId, readerId, StringComparison.Ordinal));

        if (openLoans >= 5)
            throw new InvalidOperationException($"Читач {readerId} вже має 5 відкритих позик");

        return Loan.Open(id, copy, readerId, issuedOn);
    }
}
