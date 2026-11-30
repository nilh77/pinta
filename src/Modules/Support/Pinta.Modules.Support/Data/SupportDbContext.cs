using Microsoft.EntityFrameworkCore;
using Pinta.Modules.Support.Domain;
using Pinta.SharedKernel.Data;

namespace Pinta.Modules.Support.Data;

public sealed class SupportDbContext(DbContextOptions<SupportDbContext> options) : DbContext(options)
{
    public const string Schema = "support";

    public DbSet<SupportTicket> Tickets => Set<SupportTicket>();

    public DbSet<TicketMessage> Messages => Set<TicketMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<SupportTicket>(ticket =>
        {
            ticket.ToTable("tickets");
            ticket.Property(t => t.Id).ValueGeneratedNever();
            ticket.Property(t => t.Role).HasSnakeCaseConversion(20);
            ticket.Property(t => t.Status).HasSnakeCaseConversion(20);
            ticket.Property(t => t.Page).HasMaxLength(SupportTicket.MaxContext);
            ticket.Property(t => t.UserAgent).HasMaxLength(SupportTicket.MaxContext);
            ticket.HasMany(t => t.Messages).WithOne().HasForeignKey(m => m.TicketId);
            ticket.HasIndex(t => new { t.Status, t.CreatedAt });
            ticket.HasIndex(t => new { t.UserId, t.CreatedAt });
        });
        modelBuilder.Entity<TicketMessage>(message =>
        {
            message.ToTable("ticket_messages");
            message.Property(m => m.Id).ValueGeneratedNever();
            message.Property(m => m.Text).HasMaxLength(SupportTicket.MaxText);
            message.HasIndex(m => m.TicketId);
        });
    }
}
