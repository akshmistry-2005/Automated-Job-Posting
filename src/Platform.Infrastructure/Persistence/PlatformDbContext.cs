using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Platform.Application.Common.Interfaces;
using Platform.Domain.Common;
using Platform.Domain.Entities;
using ApplicationEntity = Platform.Domain.Entities.Application;

namespace Platform.Infrastructure.Persistence;

public sealed class PlatformDbContext : DbContext
{
    private readonly ITenantContext? _tenantContext;

    public PlatformDbContext(
        DbContextOptions<PlatformDbContext> options,
        ITenantContext? tenantContext = null)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public long? CurrentTenantId => _tenantContext?.TenantId;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantSetting> TenantSettings => Set<TenantSetting>();
    public DbSet<TenantOrigin> TenantOrigins => Set<TenantOrigin>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Counter> Counters => Set<Counter>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<FileRecord> Files => Set<FileRecord>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobPlatformPost> JobPlatformPosts => Set<JobPlatformPost>();
    public DbSet<ApplicationEntity> Applications => Set<ApplicationEntity>();
    public DbSet<ApplicationStatusHistory> ApplicationStatusHistories => Set<ApplicationStatusHistory>();
    public DbSet<EmailConnection> EmailConnections => Set<EmailConnection>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<EmailOutbox> EmailOutbox => Set<EmailOutbox>();
    public DbSet<GoogleConnection> GoogleConnections => Set<GoogleConnection>();
    public DbSet<LinkedInConnection> LinkedInConnections => Set<LinkedInConnection>();
    public DbSet<LinkedInPostTemplate> LinkedInPostTemplates => Set<LinkedInPostTemplate>();
    public DbSet<Interview> Interviews => Set<Interview>();
    public DbSet<InterviewCandidate> InterviewCandidates => Set<InterviewCandidate>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<OnboardingCase> OnboardingCases => Set<OnboardingCase>();
    public DbSet<OnboardingDocument> OnboardingDocuments => Set<OnboardingDocument>();
    public DbSet<OnboardingDocumentFile> OnboardingDocumentFiles => Set<OnboardingDocumentFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasCharSet("utf8mb4");

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.ToTable("tenants");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.Slug).HasColumnName("slug").HasMaxLength(64).IsRequired();
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.IsActive).HasColumnName("is_active").IsRequired();
            entity.Property(e => e.JobIdPadWidth).HasColumnName("job_id_pad_width").HasDefaultValue(4).IsRequired();
            entity.HasIndex(e => e.Slug).IsUnique();
        });

        modelBuilder.Entity<TenantSetting>(entity =>
        {
            entity.ToTable("tenant_settings");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.CompanyName).HasColumnName("company_name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.Address).HasColumnName("address").HasMaxLength(500).IsRequired();
            entity.Property(e => e.ContactEmail).HasColumnName("contact_email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.HrName).HasColumnName("hr_name").HasMaxLength(150).IsRequired();
            entity.Property(e => e.HrEmail).HasColumnName("hr_email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.LogoFileId).HasColumnName("logo_file_id");
            entity.Property(e => e.CareerSiteBaseUrl).HasColumnName("career_site_base_url").HasMaxLength(500).IsRequired();
            entity.HasIndex(e => e.TenantId).IsUnique();
            entity.HasOne<Tenant>().WithOne().HasForeignKey<TenantSetting>(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TenantOrigin>(entity =>
        {
            entity.ToTable("tenant_origins");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.Origin).HasColumnName("origin").HasMaxLength(255).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.Origin }).IsUnique();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash").HasMaxLength(512).IsRequired();
            entity.Property(e => e.FullName).HasColumnName("full_name").HasMaxLength(150).IsRequired();
            entity.Property(e => e.IsActive).HasColumnName("is_active").IsRequired();
            entity.Property(e => e.LastLoginAt).HasColumnName("last_login_at").HasColumnType("datetime(6)");
            entity.HasIndex(e => new { e.TenantId, e.Email }).IsUnique();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Counter>(entity =>
        {
            entity.ToTable("counters");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.CounterKey).HasColumnName("counter_key").HasMaxLength(32).IsRequired();
            entity.Property(e => e.Value).HasColumnName("value").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CounterKey }).IsUnique();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.Actor).HasColumnName("actor").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Action).HasColumnName("action").HasMaxLength(100).IsRequired();
            entity.Property(e => e.EntityType).HasColumnName("entity_type").HasMaxLength(100).IsRequired();
            entity.Property(e => e.EntityId).HasColumnName("entity_id").HasMaxLength(100).IsRequired();
            entity.Property(e => e.DetailsJson).HasColumnName("details_json").HasColumnType("json");
            entity.Property(e => e.Ip).HasColumnName("ip").HasMaxLength(64);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CreatedAt });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FileRecord>(entity =>
        {
            entity.ToTable("files");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.Purpose).HasColumnName("purpose").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.StorageKey).HasColumnName("storage_key").HasMaxLength(255).IsRequired();
            entity.Property(e => e.OriginalName).HasColumnName("original_name").HasMaxLength(255).IsRequired();
            entity.Property(e => e.MimeType).HasColumnName("mime_type").HasMaxLength(100).IsRequired();
            entity.Property(e => e.SizeBytes).HasColumnName("size_bytes").IsRequired();
            entity.Property(e => e.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.Purpose });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Job>(entity =>
        {
            entity.ToTable("jobs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.JobCode).HasColumnName("job_code").HasMaxLength(32).IsRequired();
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            entity.Property(e => e.Department).HasColumnName("department").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Designation).HasColumnName("designation").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Location).HasColumnName("location").HasMaxLength(150).IsRequired();
            entity.Property(e => e.YearsExperienceText).HasColumnName("years_experience_text").HasMaxLength(64).IsRequired();
            entity.Property(e => e.ExpMin).HasColumnName("exp_min");
            entity.Property(e => e.ExpMax).HasColumnName("exp_max");
            entity.Property(e => e.Vacancies).HasColumnName("vacancies").IsRequired();
            entity.Property(e => e.SkillsJson).HasColumnName("skills_json").HasColumnType("json").IsRequired();
            entity.Property(e => e.DescriptionHtml).HasColumnName("description_html").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.DescriptionText).HasColumnName("description_text").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.PlatformsJson).HasColumnName("platforms_json").HasColumnType("json").IsRequired();
            entity.Property(e => e.PostingDate).HasColumnName("posting_date").HasColumnType("date").IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(e => e.ConfirmedAt).HasColumnName("confirmed_at").HasColumnType("datetime(6)");
            entity.Property(e => e.ClosedAt).HasColumnName("closed_at").HasColumnType("datetime(6)");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.JobCode }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.Status, e.PostingDate });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JobPlatformPost>(entity =>
        {
            entity.ToTable("job_platform_posts");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.JobId).HasColumnName("job_id").IsRequired();
            entity.Property(e => e.Platform).HasColumnName("platform").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.ExternalUrl).HasColumnName("external_url").HasMaxLength(500);
            entity.Property(e => e.LastError).HasColumnName("last_error").HasMaxLength(2000);
            entity.Property(e => e.PostedAt).HasColumnName("posted_at").HasColumnType("datetime(6)");
            entity.HasIndex(e => new { e.TenantId, e.JobId, e.Platform }).IsUnique();
            entity.HasOne<Job>().WithMany().HasForeignKey(e => e.JobId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApplicationEntity>(entity =>
        {
            entity.ToTable("applications");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.JobId).HasColumnName("job_id").IsRequired();
            entity.Property(e => e.ApplicationCode).HasColumnName("application_code").HasMaxLength(32).IsRequired();
            entity.Property(e => e.FullName).HasColumnName("full_name").HasMaxLength(150).IsRequired();
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.EmailNormalized).HasColumnName("email_normalized").HasMaxLength(255).IsRequired();
            entity.Property(e => e.TotalExperienceYears).HasColumnName("total_experience_years").HasColumnType("decimal(4,1)").IsRequired();
            entity.Property(e => e.SkillsText).HasColumnName("skills_text").HasMaxLength(500).IsRequired();
            entity.Property(e => e.ResumeFileId).HasColumnName("resume_file_id").IsRequired();
            entity.Property(e => e.CoverLetterFileId).HasColumnName("cover_letter_file_id").IsRequired();
            entity.Property(e => e.ConsentAcceptedAt).HasColumnName("consent_accepted_at").HasColumnType("datetime(6)").IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.SourceLabel).HasColumnName("source_label").HasMaxLength(40).IsRequired();
            entity.Property(e => e.UtmSource).HasColumnName("utm_source").HasMaxLength(128);
            entity.Property(e => e.UtmMedium).HasColumnName("utm_medium").HasMaxLength(128);
            entity.Property(e => e.UtmCampaign).HasColumnName("utm_campaign").HasMaxLength(128);
            entity.Property(e => e.EvaluationRating).HasColumnName("evaluation_rating");
            entity.Property(e => e.EvaluationNote).HasColumnName("evaluation_note").HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.JobId, e.EmailNormalized }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.ApplicationCode }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.JobId, e.Status, e.SourceLabel });
            entity.HasOne<Job>().WithMany().HasForeignKey(e => e.JobId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApplicationStatusHistory>(entity =>
        {
            entity.ToTable("application_status_history");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.ApplicationId).HasColumnName("application_id").IsRequired();
            entity.Property(e => e.FromStatus).HasColumnName("from_status").HasConversion<string>().HasMaxLength(32);
            entity.Property(e => e.ToStatus).HasColumnName("to_status").HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(e => e.Note).HasColumnName("note").HasMaxLength(500);
            entity.Property(e => e.ChangedBy).HasColumnName("changed_by").HasMaxLength(100).IsRequired();
            entity.Property(e => e.ChangedAt).HasColumnName("changed_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.ApplicationId, e.ChangedAt });
            entity.HasOne<ApplicationEntity>().WithMany().HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmailConnection>(entity =>
        {
            entity.ToTable("email_connections");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.Host).HasColumnName("host").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Port).HasColumnName("port").IsRequired();
            entity.Property(e => e.Security).HasColumnName("security").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(e => e.Username).HasColumnName("username").HasMaxLength(255).IsRequired();
            entity.Property(e => e.EncryptedPassword).HasColumnName("encrypted_password").HasMaxLength(1024).IsRequired();
            entity.Property(e => e.FromName).HasColumnName("from_name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.FromAddress).HasColumnName("from_address").HasMaxLength(255).IsRequired();
            entity.Property(e => e.LastTestAt).HasColumnName("last_test_at").HasColumnType("datetime(6)");
            entity.Property(e => e.LastTestOk).HasColumnName("last_test_ok");
            entity.HasIndex(e => e.TenantId).IsUnique();
        });

        modelBuilder.Entity<EmailTemplate>(entity =>
        {
            entity.ToTable("email_templates");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.TemplateType).HasColumnName("template_type").HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            entity.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(255).IsRequired();
            entity.Property(e => e.BodyHtml).HasColumnName("body_html").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.TemplateType }).IsUnique();
        });

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.ToTable("email_outbox");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.EmailType).HasColumnName("email_type").HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.Property(e => e.ApplicationId).HasColumnName("application_id");
            entity.Property(e => e.ToEmail).HasColumnName("to_email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(255).IsRequired();
            entity.Property(e => e.BodyHtml).HasColumnName("body_html").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(e => e.Attempts).HasColumnName("attempts").IsRequired();
            entity.Property(e => e.LastError).HasColumnName("last_error").HasMaxLength(2000);
            entity.Property(e => e.QueuedAt).HasColumnName("queued_at").HasColumnType("datetime(6)").IsRequired();
            entity.Property(e => e.NextAttemptAt).HasColumnName("next_attempt_at").HasColumnType("datetime(6)").IsRequired();
            entity.Property(e => e.SentAt).HasColumnName("sent_at").HasColumnType("datetime(6)");
            entity.Property(e => e.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(160).IsRequired();
            entity.HasIndex(e => new { e.Status, e.NextAttemptAt, e.QueuedAt });
            entity.HasIndex(e => new { e.TenantId, e.QueuedAt });
            entity.HasIndex(e => new { e.TenantId, e.IdempotencyKey }).IsUnique();
        });

        modelBuilder.Entity<GoogleConnection>(entity =>
        {
            entity.ToTable("google_connections");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.AccountEmail).HasColumnName("account_email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.EncryptedRefreshToken).HasColumnName("encrypted_refresh_token").HasMaxLength(2048).IsRequired();
            entity.Property(e => e.ConnectedAt).HasColumnName("connected_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => e.TenantId).IsUnique();
        });

        modelBuilder.Entity<LinkedInConnection>(entity =>
        {
            entity.ToTable("linkedin_connections");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.MemberId).HasColumnName("member_id").HasMaxLength(128).IsRequired();
            entity.Property(e => e.DisplayName).HasColumnName("display_name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.AccountEmail).HasColumnName("account_email").HasMaxLength(255);
            entity.Property(e => e.EncryptedAccessToken).HasColumnName("encrypted_access_token").HasMaxLength(4096).IsRequired();
            entity.Property(e => e.EncryptedRefreshToken).HasColumnName("encrypted_refresh_token").HasMaxLength(4096);
            entity.Property(e => e.AccessTokenExpiresAt).HasColumnName("access_token_expires_at").HasColumnType("datetime(6)").IsRequired();
            entity.Property(e => e.ConnectedAt).HasColumnName("connected_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => e.TenantId).IsUnique();
        });

        modelBuilder.Entity<LinkedInPostTemplate>(entity =>
        {
            entity.ToTable("linkedin_post_templates");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            entity.Property(e => e.CaptionTemplate).HasColumnName("caption_template").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.ImageSvgTemplate).HasColumnName("image_svg_template").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.VisualConfigJson).HasColumnName("visual_config_json").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => e.TenantId).IsUnique();
        });

        modelBuilder.Entity<Interview>(entity =>
        {
            entity.ToTable("interviews");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.JobId).HasColumnName("job_id").IsRequired();
            entity.Property(e => e.Mode).HasColumnName("mode").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(e => e.StartsAtUtc).HasColumnName("starts_at_utc").HasColumnType("datetime(6)").IsRequired();
            entity.Property(e => e.EndsAtUtc).HasColumnName("ends_at_utc").HasColumnType("datetime(6)").IsRequired();
            entity.Property(e => e.Address).HasColumnName("address").HasMaxLength(500);
            entity.Property(e => e.MeetingLink).HasColumnName("meeting_link").HasMaxLength(500);
            entity.Property(e => e.GoogleEventId).HasColumnName("google_event_id").HasMaxLength(200);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.JobId, e.StartsAtUtc });
            entity.HasOne<Job>().WithMany().HasForeignKey(e => e.JobId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InterviewCandidate>(entity =>
        {
            entity.ToTable("interview_candidates");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.InterviewId).HasColumnName("interview_id").IsRequired();
            entity.Property(e => e.ApplicationId).HasColumnName("application_id").IsRequired();
            entity.Property(e => e.OutboxId).HasColumnName("outbox_id");
            entity.HasIndex(e => new { e.TenantId, e.InterviewId, e.ApplicationId }).IsUnique();
            entity.HasOne<Interview>().WithMany().HasForeignKey(e => e.InterviewId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ApplicationEntity>().WithMany().HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Offer>(entity =>
        {
            entity.ToTable("offers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.ApplicationId).HasColumnName("application_id").IsRequired();
            entity.Property(e => e.JoiningDate).HasColumnName("joining_date").HasColumnType("date").IsRequired();
            entity.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(255).IsRequired();
            entity.Property(e => e.BodyHtml).HasColumnName("body_html").HasColumnType("longtext").IsRequired();
            entity.Property(e => e.OutboxId).HasColumnName("outbox_id");
            entity.Property(e => e.SentAt).HasColumnName("sent_at").HasColumnType("datetime(6)").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.ApplicationId }).IsUnique();
            entity.HasOne<ApplicationEntity>().WithMany().HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OnboardingCase>(entity =>
        {
            entity.ToTable("onboarding_cases");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.ApplicationId).HasColumnName("application_id").IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)").IsRequired();
            entity.Property(e => e.CompletedAt).HasColumnName("completed_at").HasColumnType("datetime(6)");
            entity.HasIndex(e => new { e.TenantId, e.ApplicationId }).IsUnique();
            entity.HasOne<ApplicationEntity>().WithMany().HasForeignKey(e => e.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OnboardingDocument>(entity =>
        {
            entity.ToTable("onboarding_documents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.CaseId).HasColumnName("case_id").IsRequired();
            entity.Property(e => e.DocType).HasColumnName("doc_type").HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(24).IsRequired();
            entity.Property(e => e.Remark).HasColumnName("remark").HasMaxLength(500);
            entity.Property(e => e.VerifiedBy).HasColumnName("verified_by").HasMaxLength(200);
            entity.Property(e => e.VerifiedAt).HasColumnName("verified_at").HasColumnType("datetime(6)");
            entity.HasIndex(e => new { e.TenantId, e.CaseId, e.DocType }).IsUnique();
            entity.HasOne<OnboardingCase>().WithMany().HasForeignKey(e => e.CaseId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OnboardingDocumentFile>(entity =>
        {
            entity.ToTable("onboarding_document_files");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id").IsRequired();
            entity.Property(e => e.DocumentId).HasColumnName("document_id").IsRequired();
            entity.Property(e => e.FileId).HasColumnName("file_id").IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.DocumentId, e.FileId }).IsUnique();
            entity.HasOne<OnboardingDocument>().WithMany().HasForeignKey(e => e.DocumentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<FileRecord>().WithMany().HasForeignKey(e => e.FileId).OnDelete(DeleteBehavior.Cascade);
        });

        ApplyTenantGlobalQueryFilters(modelBuilder);
    }

    private void ApplyTenantGlobalQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantOwned).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var tenantIdProperty = Expression.Property(parameter, nameof(ITenantOwned.TenantId));
            var nullableTenantId = Expression.Convert(tenantIdProperty, typeof(long?));
            var contextTenantId = Expression.Property(Expression.Constant(this), nameof(CurrentTenantId));
            var equals = Expression.Equal(nullableTenantId, contextTenantId);
            var lambda = Expression.Lambda(equals, parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceTenantIdOnAddedEntities();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceTenantIdOnAddedEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnforceTenantIdOnAddedEntities()
    {
        if (CurrentTenantId is not long activeTenantId)
        {
            return;
        }

        foreach (var entry in ChangeTracker.Entries<ITenantOwned>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.TenantId = activeTenantId;
            }
        }
    }
}
