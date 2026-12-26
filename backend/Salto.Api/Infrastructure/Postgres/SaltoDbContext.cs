using Microsoft.EntityFrameworkCore;
using Salto.Api.Domain.Links;
using Salto.Api.Domain.Users;

namespace Salto.Api.Infrastructure.Postgres;

public sealed class SaltoDbContext(DbContextOptions<SaltoDbContext> options) : DbContext(options)
{
    public DbSet<Link> Links => Set<Link>();
    public DbSet<LinkStats> LinkStats => Set<LinkStats>();
    public DbSet<Click> Clicks => Set<Click>();
    public DbSet<User> Users => Set<User>();
    public DbSet<LinkRequest> LinkRequests => Set<LinkRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id).HasName("pk_users");
            entity.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid");
            entity.Property(x => x.Username).HasColumnName("username").HasColumnType("varchar(32)").IsRequired();
            entity.Property(x => x.PasswordHash).HasColumnName("password_hash").HasColumnType("text").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()").IsRequired();
            entity.HasIndex(x => x.Username).IsUnique().HasDatabaseName("ux_users_username");
        });

        modelBuilder.Entity<LinkRequest>(entity =>
        {
            entity.ToTable("link_requests");
            entity.HasKey(x => x.Id).HasName("pk_link_requests");
            entity.Property(x => x.Id).HasColumnName("id").HasColumnType("uuid");
            entity.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            entity.Property(x => x.LongUrl).HasColumnName("long_url").HasColumnType("text").IsRequired();
            entity.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Code).HasColumnName("code").HasColumnType("char(7)");
            entity.Property(x => x.ErrorMessage).HasColumnName("error_message").HasColumnType("text");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()").IsRequired();
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()").IsRequired();
            entity.HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true).HasDatabaseName("ix_link_requests_user_created");
            entity.HasIndex(x => x.Code).HasDatabaseName("ix_link_requests_code");
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Link>(entity =>
        {
            entity.ToTable("links", table =>
            {
                table.HasCheckConstraint("chk_code_format", "code ~ '^[0-9A-Za-z]{7}$'");
            });

            entity.HasKey(x => x.Code).HasName("pk_links");
            entity.Property(x => x.Code)
                .HasColumnName("code")
                .HasColumnType("char(7)")
                .IsRequired();

            entity.Property(x => x.LongUrl)
                .HasColumnName("long_url")
                .HasColumnType("text")
                .IsRequired();

            entity.Property(x => x.UserId)
                .HasColumnName("user_id")
                .HasColumnType("uuid")
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("timestamptz")
                .HasDefaultValueSql("now()")
                .IsRequired();

            entity.Property(x => x.ExpiresAt)
                .HasColumnName("expires_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            entity.Property(x => x.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true)
                .IsRequired();

            entity.HasIndex(x => new { x.UserId, x.CreatedAt })
                .IsDescending(false, true)
                .HasDatabaseName("ix_links_user_created");

            entity.HasOne(x => x.Stats)
                .WithOne(x => x.Link)
                .HasForeignKey<LinkStats>(x => x.LinkCode)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LinkStats>(entity =>
        {
            entity.ToTable("link_stats");
            entity.HasKey(x => x.LinkCode).HasName("pk_link_stats");

            entity.Property(x => x.LinkCode)
                .HasColumnName("link_code")
                .HasColumnType("char(7)")
                .IsRequired();

            entity.Property(x => x.TotalClicks)
                .HasColumnName("total_clicks")
                .HasColumnType("bigint")
                .HasDefaultValue(0L)
                .IsRequired();

            entity.Property(x => x.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("timestamptz")
                .HasDefaultValueSql("now()")
                .IsRequired();
        });

        modelBuilder.Entity<Click>(entity =>
        {
            entity.ToTable("clicks");
            entity.HasKey(x => x.ClickId).HasName("pk_clicks");

            entity.Property(x => x.ClickId)
                .HasColumnName("click_id")
                .HasColumnType("uuid")
                .IsRequired();

            entity.Property(x => x.LinkCode)
                .HasColumnName("link_code")
                .HasColumnType("char(7)")
                .IsRequired();

            entity.Property(x => x.ClickedAt)
                .HasColumnName("clicked_at")
                .HasColumnType("timestamptz")
                .IsRequired();

            entity.Property(x => x.Referrer)
                .HasColumnName("referrer")
                .HasColumnType("text");

            entity.Property(x => x.UserAgent)
                .HasColumnName("user_agent")
                .HasColumnType("text");

            entity.Property(x => x.Country)
                .HasColumnName("country")
                .HasColumnType("char(2)");

            entity.HasIndex(x => new { x.LinkCode, x.ClickedAt })
                .IsDescending(false, true)
                .HasDatabaseName("ix_clicks_link_time");
        });
    }
}
