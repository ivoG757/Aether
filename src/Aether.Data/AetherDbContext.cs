using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Aether.Data.Models;
namespace Aether.Data
{
    public class AetherDbContext(DbContextOptions<AetherDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Realm> Realms { get; set; }
        public DbSet<TextChannel> TextChannels { get; set; }
        public DbSet<VoiceChannel> VoiceChannels { get; set; }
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
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Realm>()
                .HasIndex(realm => realm.InviteCode)
                .IsUnique();

            modelBuilder.Entity<RealmUser>()
                .HasKey(ru => new { ru.RealmId, ru.UserId });

            modelBuilder.Entity<RealmUserRole>()
                .HasKey(rur => new 
                { 
                    rur.RealmId,
                    rur.UserId,
                    rur.RoleId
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

                //Matching the principal key of the Role entity to the composite foreign key in RealmUserRole to ensure that the realm has this role.
                .HasPrincipalKey(role => new
                {
                    role.RealmId,
                    role.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Category>()
                .HasMany(c => c.TextChannels)
                .WithOne(m => m.Category)
                .HasForeignKey(m => m.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Category>() 
                .HasMany(c => c.VoiceChannels)
                .WithOne(m => m.Category)
                .HasForeignKey(m => m.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure the relationship between TextChannel and Message with cascade delete
            //For now they have required relationship with category, but later I will make it optional TODO

            modelBuilder.Entity<TextChannel>()
                .HasMany(m => m.Messages)
                .WithOne(msg => msg.TextChannel)
                .HasForeignKey(msg => msg.TextChannelId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
