using Microsoft.EntityFrameworkCore;

namespace SiWarga.Data;

// Keep the exact issued document, independently of later resident/profile edits.
public sealed class LetterIssue
{
    public int RequestId { get; set; }
    public LetterRequest Request { get; set; } = null!;
    public DateTime IssuedAt { get; set; }
    public byte[] Pdf { get; set; } = [];
}

public static class LetterIssueMapping
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LetterIssue>(issue =>
        {
            issue.ToTable("letter_issues");
            issue.HasKey(x => x.RequestId);
            issue.Property(x => x.RequestId).ValueGeneratedNever().HasColumnName("id_permohonan");
            issue.Property(x => x.IssuedAt).HasColumnName("issued_at").HasColumnType("datetime2");
            issue.Property(x => x.Pdf).HasColumnName("pdf").HasColumnType("varbinary(max)");
            issue.HasOne(x => x.Request).WithOne().HasForeignKey<LetterIssue>(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
