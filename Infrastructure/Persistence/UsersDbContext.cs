using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using User = AlAmwaj.Core.Entities.Users.User;
namespace AlAmwaj.Infrastructure.Persistence;

public partial class UsersDbContext : DbContext
{
    public UsersDbContext()
    {
    }

    public UsersDbContext(DbContextOptions<UsersDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("users_pkey");

            entity.ToTable("users");

            entity.HasIndex(e => e.Email, "ux_users_email").IsUnique();
            entity.HasIndex(e => e.Phone, "ux_users_phone").IsUnique();
            entity.HasIndex(e => e.Name, "ix_users_name_trgm")
                .HasMethod("gin")
                .HasOperators("gin_trgm_ops");

            entity.Property(e => e.Id).UseIdentityByDefaultColumn().HasColumnName("id");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("createdat");
            entity.Property(e => e.Email)
                .HasMaxLength(260)
                .HasColumnName("email");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .HasColumnName("name");
            entity.Property(e => e.Passwordhash).HasColumnName("passwordhash");
            entity.Property(e => e.Phone).HasColumnName("phone");
        });
    }
}

