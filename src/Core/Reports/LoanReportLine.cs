using Core.Domain;

namespace Core.Reports;

public sealed record LoanReportLine(
    string LoanId,
    string CopyId,
    string ReaderId,
    DateOnly IssuedOn,
    DateOnly DueOn,
    DateOnly? ReturnedOn);
