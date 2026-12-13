using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Aether.Data.Models;

namespace Aether.Data
{
    public class AetherDbContext(DbContextOptions<AetherDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Realm> Realms { get; set; }
        public DbSet<BaseChannel> Channels { get; set; }
        public DbSet<TextChannel> TextChannels { get; set; }
        public DbSet<VoiceChannel> VoiceChannels { get; set; }
        public DbSet<ChannelPermission> ChannelPermissions { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<RealmUser> RealmUsers { get; set; }
        public DbSet<Role> RealmRoles { get; set; }
        public DbSet<RealmUserRole> RealmUserRoles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ApplicationUser>(user =>
            {
                user.Property(u => u.IsDeleted).HasDefaultValue(false);
            });

            modelBuilder.Entity<Message>()
                .HasIndex(message => new
                {
                    message.TextChannelId,
                    message.CreatedAt,
                    message.Id
                });

            modelBuilder.Entity<Realm>()
                .HasOne(realm => realm.Owner)
                .WithMany()
                .HasForeignKey(realm => realm.OwnerId)
                .OnDelete(DeleteBehavior.Restrict); // Prevents deleting a user if they own any realms.

            modelBuilder.Entity<Realm>()
                .HasIndex(realm => realm.InviteCode)
                .IsUnique(); //TODO

            modelBuilder.Entity<RealmUser>()
                .HasKey(membership => new { membership.RealmId, membership.UserId });

            modelBuilder.Entity<RealmUserRole>()
                .HasKey(assignment => new
                {
                    assignment.RealmId,
                    assignment.UserId,
                    assignment.RoleId
                });

            modelBuilder.Entity<RealmUserRole>()
                .HasOne(assignment => assignment.Membership)
                .WithMany(membership => membership.Roles)
                .HasForeignKey(assignment => new
                {
                    assignment.RealmId,
                    assignment.UserId
                });

            modelBuilder.Entity<RealmUserRole>()
                .HasOne(assignment => assignment.Role)
                .WithMany(role => role.RealmUsers)
                .HasForeignKey(assignment => new
                {
                    assignment.RealmId,
                    assignment.RoleId
                })
                .HasPrincipalKey(role => new
                {
                    role.RealmId,
                    role.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Category>()
                .HasMany(category => category.Channels)
                .WithOne(channel => channel.Category)
                .HasForeignKey(channel => new
                {
                    channel.RealmId,
                    channel.CategoryId
                })
                .HasPrincipalKey(category => new
                {
                    category.RealmId,
                    category.Id
                })
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ChannelPermission>()
                .HasOne(permission => permission.Channel)
                .WithMany(channel => channel.PermissionOverrides)
                .HasForeignKey(permission => new
                {
                    permission.RealmId,
                    permission.ChannelId
                })
                .HasPrincipalKey(channel => new
                {
                    channel.RealmId,
                    channel.Id
                })
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ChannelPermission>()
                .HasOne(permission => permission.Role)
                .WithMany(role => role.ChannelPermissions)
                .HasForeignKey(permission => new
                {
                    permission.RealmId,
                    permission.RoleId
                })
                .HasPrincipalKey(role => new
                {
                    role.RealmId,
                    role.Id
                })
                // Remove a role's override rows explicitly before deleting it
                // This avoids a second database cascade path from Realm
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChannelPermission>()
                .ToTable(table => table.HasCheckConstraint(
                    "CK_ChannelPermissions_Allow_Deny_Disjoint",
                    "([AllowedPermissions] & [DeniedPermissions]) = 0")); // Ensures that permissions are not contradicting

            modelBuilder.Entity<TextChannel>()
                .HasMany(channel => channel.Messages)
                .WithOne(message => message.TextChannel)
                .HasForeignKey(message => message.TextChannelId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}