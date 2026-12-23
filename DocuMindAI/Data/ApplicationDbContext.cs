using DocuMindAI.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DocuMindAI.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    public DbSet<MessageSource> MessageSources => Set<MessageSource>();

    public DbSet<DocumentSummary> DocumentSummaries => Set<DocumentSummary>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(x => x.MessageId);

            entity.Property(x => x.Role)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(x => x.Message)
                .IsRequired();

            entity.HasOne(x => x.Session)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        // ChatSession configuration
        builder.Entity<ChatSession>(entity =>
        {
            entity.HasKey(x => x.SessionId);

            entity.Property(x => x.Title)
                .HasMaxLength(200);

            entity.HasOne(x => x.User)
                .WithMany(x => x.ChatSessions)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ChatMessage configuration
        builder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(x => x.MessageId);

            entity.HasOne(x => x.Session)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DocumentChunk>(entity =>
        {
            entity.HasKey(x => x.ChunkId);

            entity.Property(x => x.Content)
                .IsRequired();

            entity.HasOne(x => x.Document)
                .WithMany(x => x.Chunks)
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new
            {
                x.DocumentId,
                x.ChunkIndex
            }).IsUnique();
        });
        builder.Entity<Document>()
            .HasOne<ApplicationUser>()
            .WithMany(u => u.Documents)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Document>()
            .HasIndex(d => d.UserId);

        builder.Entity<DocumentChunk>()
            .HasOne(c => c.Document)
            .WithMany(d => d.Chunks)
            .HasForeignKey(c => c.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<DocumentChunk>()
            .HasIndex(c => new { c.DocumentId, c.ChunkIndex })
            .IsUnique();

        builder.Entity<ChatSession>()
            .HasOne(s => s.User)
            .WithMany(u => u.ChatSessions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        //builder.Entity<ChatMessage>()
        //    .HasOne(m => m.Session)
        //    .WithMany(s => s.Messages)
        //    .HasForeignKey(m => m.SessionId)
        //    .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MessageSource>()
            .HasOne(s => s.Message)
            .WithMany(m => m.Sources)
            .HasForeignKey(s => s.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MessageSource>()
            .HasOne(s => s.Document)
            .WithMany()
            .HasForeignKey(s => s.DocumentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<MessageSource>()
            .HasOne(s => s.Chunk)
            .WithMany()
            .HasForeignKey(s => s.ChunkId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Entity<Document>()
            .HasOne(d => d.Summary)
            .WithOne(s => s.Document)
            .HasForeignKey<DocumentSummary>(s => s.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<DocumentSummary>()
            .HasIndex(s => s.DocumentId)
            .IsUnique();
    }
}