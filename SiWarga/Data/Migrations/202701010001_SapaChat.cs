using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20270101000100_SapaChat")]
public sealed class SapaChat : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.CreateTable("chat_conversations", table => new
        {
            Id = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            OwnerUserId = table.Column<int>("int"),
            UpdatedAt = table.Column<DateTime>("datetime2")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_chat_conversations", x => x.Id);
            table.ForeignKey("FK_chat_conversations_users_OwnerUserId", x => x.OwnerUserId, "users", "id_user", onDelete: ReferentialAction.Restrict);
        });
        migration.CreateTable("chat_messages", table => new
        {
            Id = table.Column<long>("bigint").Annotation("SqlServer:Identity", "1, 1"),
            ConversationId = table.Column<int>("int"),
            SenderUserId = table.Column<int>("int"),
            ClientMessageId = table.Column<Guid>("uniqueidentifier"),
            Body = table.Column<string>("nvarchar(2000)"),
            SentAt = table.Column<DateTime>("datetime2"),
            NotificationId = table.Column<long>("bigint")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_chat_messages", x => x.Id);
            table.CheckConstraint("CK_chat_messages_body", "LEN(LTRIM(RTRIM([Body]))) BETWEEN 1 AND 2000");
            table.ForeignKey("FK_chat_messages_chat_conversations_ConversationId", x => x.ConversationId, "chat_conversations", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_chat_messages_users_SenderUserId", x => x.SenderUserId, "users", "id_user", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_chat_messages_app_notifications_NotificationId", x => x.NotificationId, "app_notifications", "id_notification", onDelete: ReferentialAction.Restrict);
        });
        migration.CreateTable("chat_reads", table => new
        {
            ConversationId = table.Column<int>("int"),
            UserId = table.Column<int>("int"),
            LastMessageId = table.Column<long>("bigint")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_chat_reads", x => new { x.ConversationId, x.UserId });
            table.ForeignKey("FK_chat_reads_chat_conversations_ConversationId", x => x.ConversationId, "chat_conversations", "Id", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_chat_reads_users_UserId", x => x.UserId, "users", "id_user", onDelete: ReferentialAction.Restrict);
        });
        migration.CreateIndex("IX_chat_conversations_OwnerUserId", "chat_conversations", "OwnerUserId", unique: true);
        migration.CreateIndex("IX_chat_conversations_UpdatedAt_Id", "chat_conversations", new[] { "UpdatedAt", "Id" });
        migration.CreateIndex("IX_chat_messages_ConversationId_Id", "chat_messages", new[] { "ConversationId", "Id" });
        migration.CreateIndex("IX_chat_messages_SenderUserId_ClientMessageId", "chat_messages", new[] { "SenderUserId", "ClientMessageId" }, unique: true);
        migration.CreateIndex("IX_chat_messages_NotificationId", "chat_messages", "NotificationId", unique: true);
        migration.CreateIndex("IX_chat_reads_UserId", "chat_reads", "UserId");
    }

    protected override void Down(MigrationBuilder migration)
    {
        migration.DropTable("chat_reads");
        migration.DropTable("chat_messages");
        migration.DropTable("chat_conversations");
    }

    protected override void BuildTargetModel(ModelBuilder model) => SiWargaDbContextModelSnapshot.BuildSapaChatModel(model);
}
