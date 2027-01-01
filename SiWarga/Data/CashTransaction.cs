namespace SiWarga.Data;

public sealed class CashTransaction
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public UserAccount? User { get; set; }
    public string Kind { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string? Description { get; set; }
    public string? ReceiptPath { get; set; }
}

public static class CashKind
{
    public const string Income = "income";
    public const string Expense = "expense";
    public static string Label(string kind) => kind == Income ? "Pemasukan" : "Pengeluaran";
}
