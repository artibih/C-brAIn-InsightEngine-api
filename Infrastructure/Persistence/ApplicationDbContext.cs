using Cbrain.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;

namespace Cbrain.Infrastructure.Persistence
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<KnowledgeBase> KnowledgeBases => Set<KnowledgeBase>();
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
        public DbSet<FileMetadata> FileMetadata => Set<FileMetadata>();
        public DbSet<ChatSessionSummary> ChatSessionSummaries => Set<ChatSessionSummary>();
        public DbSet<UserSummary> UserSummaries => Set<UserSummary>();
        public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
        public DbSet<Feedback> Feedbacks => Set<Feedback>();
        public DbSet<PreBuiltWorkflow> PreBuiltWorkflows => Set<PreBuiltWorkflow>();



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureKnowledgeBase(modelBuilder);
            ConfigureProject(modelBuilder);
            ConfigureChatSession(modelBuilder);
            ConfigureChatMessage(modelBuilder);
            ConfigureFileMetadata(modelBuilder);
            ConfigureFeedback(modelBuilder);
            ConfigurePreBuiltWorkflow(modelBuilder);

            modelBuilder.Entity<KnowledgeBase>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<Project>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<ChatSession>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<ChatMessage>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<FileMetadata>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<ChatSessionSummary>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<UserSummary>().HasQueryFilter(x => !x.IsDeleted);

            modelBuilder.Entity<Feedback>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<PreBuiltWorkflow>().HasQueryFilter(x => !x.IsDeleted);

            modelBuilder.Entity<UserPreference>(b =>
            {
                b.HasKey(x => x.Id);

                b.Property(x => x.UserId).IsRequired();
                b.HasIndex(x => new { x.OrganizationId, x.UserId }).IsUnique();

                b.Property(x => x.PromptWritingAssistantEnabled).HasDefaultValue(false);
                b.Property(x => x.AutoSaveConversationsEnabled).HasDefaultValue(false);
                b.Property(x => x.ShowResponseTimesEnabled).HasDefaultValue(false);

                b.HasQueryFilter(x => !x.IsDeleted);
            });
        }

        private static void ConfigureKnowledgeBase(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<KnowledgeBase>();

            e.ToTable("KnowledgeBases");
            e.HasKey(x => x.Id);

            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(1000);

            e.Property(x => x.OrganizationId).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();

            e.Property(x => x.IsDeleted).HasDefaultValue(false);
        }

        private static void ConfigureProject(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<Project>();

            e.ToTable("Projects");
            e.HasKey(x => x.Id);

            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(1000);

            e.Property(x => x.Color).HasMaxLength(100);
            e.Property(x => x.Icon).HasMaxLength(100);

            e.Property(x => x.OrganizationId).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();

            e.Property(x => x.IsDeleted).HasDefaultValue(false);

            e.HasIndex(x => x.OrganizationId);
        }

        private static void ConfigureChatSession(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<ChatSession>();

            e.ToTable("ChatSessions");
            e.HasKey(x => x.Id);

            e.Property(x => x.UserId).IsRequired();
            e.Property(x => x.OrganizationId).IsRequired();
            e.Property(x => x.Mode).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.LlmProvider)
                .IsRequired()
                .HasMaxLength(64)
                .HasDefaultValue("openai");
            e.Property(x => x.LlmModelKey)
                .IsRequired()
                .HasMaxLength(128)
                .HasDefaultValue("azure-openai-gpt-4.1");
            e.Property(x => x.LlmDisplayName)
                .HasMaxLength(200)
                .HasDefaultValue("OpenAI GPT-4.1");

            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.LastActivityAt).IsRequired();
            e.Property(x => x.IsDeleted).HasDefaultValue(false);
            e.Property(x => x.DatasetPaths)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>())
                .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                    (c1, c2) => c1.SequenceEqual(c2),
                    c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                    c => c.ToList()));

            e.HasOne(x => x.KnowledgeBase)
                .WithMany(k => k.ChatSessions)
                .HasForeignKey(x => x.KnowledgeBaseId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Project)
                .WithMany(p => p.ChatSessions)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.OrganizationId);
            e.HasIndex(x => x.KnowledgeBaseId);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.ProjectId);
        }

        private static void ConfigureChatMessage(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<ChatMessage>();

            e.ToTable("ChatMessages");
            e.HasKey(x => x.Id);

            e.Property(x => x.Role).IsRequired();
            e.Property(x => x.Content).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.Rating)
                .IsRequired(false);
            e.Property(x => x.FeedbackComment)
                .IsRequired(false)
                .HasMaxLength(2000);
            e.Property(x => x.IsDeleted).HasDefaultValue(false);

            e.HasOne(x => x.Session)
                .WithMany(s => s.Messages)
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.SessionId);
            e.HasIndex(x => x.CreatedAt);
        }

        private static void ConfigureFileMetadata(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<FileMetadata>();

            e.ToTable("FileMetadata");
            e.HasKey(x => x.Id);

            e.Property(x => x.FileName).IsRequired().HasMaxLength(500);
            e.Property(x => x.FileSizeBytes).IsRequired();
            e.Property(x => x.ContentType).IsRequired().HasMaxLength(200);
            e.Property(x => x.UploadedAt).IsRequired();
            e.Property(x => x.IsDeleted).HasDefaultValue(false);
            e.Property(x => x.ThumbnailStoredFileName).HasMaxLength(500);
            e.Property(x => x.ThumbnailContentType).HasMaxLength(200);

            e.HasOne(x => x.KnowledgeBase)
                .WithMany(k => k.Files)
                .HasForeignKey(x => x.KnowledgeBaseId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.OrganizationId);
            e.HasIndex(x => x.KnowledgeBaseId);
        }

        private static void ConfigureFeedback(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<Feedback>();

            e.ToTable("Feedbacks");
            e.HasKey(x => x.Id);

            e.Property(x => x.OrganizationId).IsRequired();
            e.Property(x => x.UserId).IsRequired();

            e.Property(x => x.Email).HasMaxLength(500);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Affiliation).HasMaxLength(500);
            e.Property(x => x.ToolFamiliarity).HasMaxLength(50);

            e.Property(x => x.StartTime).IsRequired();
            e.Property(x => x.CompletionTime).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.IsDeleted).HasDefaultValue(false);

            e.HasIndex(x => x.OrganizationId);
        }

        private static void ConfigurePreBuiltWorkflow(ModelBuilder modelBuilder)
        {
            var e = modelBuilder.Entity<PreBuiltWorkflow>();

            e.ToTable("PreBuiltWorkflows");
            e.HasKey(x => x.Id);

            e.Property(x => x.OrganizationId).IsRequired();
            e.Property(x => x.Question).IsRequired().HasMaxLength(4000);
            e.Property(x => x.FilePath).HasMaxLength(1000);
            e.Property(x => x.Note).HasMaxLength(2000);
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.UpdatedAt).IsRequired();
            e.Property(x => x.IsDeleted).HasDefaultValue(false);

            e.HasOne(x => x.File)
                .WithMany()
                .HasForeignKey(x => x.FileId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(x => x.OrganizationId);
            e.HasIndex(x => x.FileId);
        }
    }
}
