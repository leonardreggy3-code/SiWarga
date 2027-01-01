namespace SiWarga.Models;

public sealed record AdminCashTransaction(
    DateOnly Date,
    string Category,
    string Description,
    decimal Amount,
    string CategoryKey);

public sealed record AdminCashbookViewModel(
    IReadOnlyList<AdminCashTransaction> Transactions);
