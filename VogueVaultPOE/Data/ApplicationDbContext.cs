using VogueVault.Models;
using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VogueVaultPOE.Models;

namespace VogueVaultPOE.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        { }

        public DbSet<OrderStatus> OrderStatuses { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(b =>
            {
                b.ToTable("Users");

                b.Property(u => u.Id)
                    .HasColumnName("UserId")
                    .ValueGeneratedOnAdd();

                b.Property(u => u.FullName)
                    .HasColumnName("FullName")
                    .HasMaxLength(200);

                b.Property(u => u.Email)
                    .HasColumnName("Email")
                    .HasMaxLength(256);

                b.Property(u => u.PasswordHash)
                    .HasColumnName("PasswordHash");

                b.Property(u => u.Role)
                    .HasColumnName("Role")
                    .HasMaxLength(50);

                b.Property(u => u.PhoneNumber)
                    .HasColumnName("PhoneNumber")
                    .HasMaxLength(50);

                b.Property(u => u.CreatedAt)
                    .HasColumnName("CreatedAt")
                    .HasDefaultValueSql("GETUTCDATE()");
            });
        }
    }
}
