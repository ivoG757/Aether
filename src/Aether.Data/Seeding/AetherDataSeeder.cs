using Aether.Data.Models;
using Aether.Data.Models.Constants;
using Aether.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aether.Data.Seeding
{
    public static class AetherDataSeeder
    {
        private const string DemoUserId = "00000000-0000-0000-0000-000000000001";
        private const string DemoUserName = "aether-demo-owner";
        private const string DemoEmail = "aether-demo-owner@seed.invalid";
        private const string DemoInviteCode = "aether-demo-evaluator-2026";

        private static readonly Guid DemoRealmId = Guid.Parse("10000000-0000-0000-0000-000000000001");
        private static readonly Guid DemoRoleId = Guid.Parse("20000000-0000-0000-0000-000000000001");
        private static readonly Guid DemoCategoryId = Guid.Parse("30000000-0000-0000-0000-000000000001");
        private static readonly Guid DemoTextChannelId = Guid.Parse("40000000-0000-0000-0000-000000000001");
        private static readonly Guid DemoVoiceChannelId = Guid.Parse("40000000-0000-0000-0000-000000000002");
        private static readonly Guid DemoMessageId = Guid.Parse("50000000-0000-0000-0000-000000000001");

        public static void Seed(AetherDbContext context)
        {
            EnsureDefaultMemberRoles(context);

            Realm? demoRealm = context.Realms.SingleOrDefault(realm => realm.Id == DemoRealmId);
            if (demoRealm is null)
            {
                context.Realms.Add(CreateDemoRealm());
            }
            else
            {
                demoRealm.InviteCode = DemoInviteCode;
            }

            context.SaveChanges();
        }

        public static async Task SeedAsync(AetherDbContext context, CancellationToken cancellationToken)
        {
            await EnsureDefaultMemberRolesAsync(context, cancellationToken);

            Realm? demoRealm = await context.Realms
                .SingleOrDefaultAsync(realm => realm.Id == DemoRealmId, cancellationToken);
            if (demoRealm is null)
            {
                context.Realms.Add(CreateDemoRealm());
            }
            else
            {
                demoRealm.InviteCode = DemoInviteCode;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private static void EnsureDefaultMemberRoles(AetherDbContext context)
        {
            List<Realm> realms = GetRealmsWithMemberships(context).ToList();
            AddDefaultMemberRoles(realms);
        }

        private static async Task EnsureDefaultMemberRolesAsync(
            AetherDbContext context,
            CancellationToken cancellationToken)
        {
            List<Realm> realms = await GetRealmsWithMemberships(context)
                .ToListAsync(cancellationToken);
            AddDefaultMemberRoles(realms);
        }

        private static IQueryable<Realm> GetRealmsWithMemberships(AetherDbContext context)
        {
            return context.Realms
                .AsSplitQuery()
                .Include(realm => realm.Roles)
                .Include(realm => realm.Members)
                    .ThenInclude(membership => membership.User)
                .Include(realm => realm.Members)
                    .ThenInclude(membership => membership.Roles);
        }

        private static void AddDefaultMemberRoles(IEnumerable<Realm> realms)
        {
            foreach (Realm realm in realms)
            {
                Role? memberRole = realm.Roles.FirstOrDefault(role =>
                    string.Equals(role.Name, RealmRoleDefaults.MemberName, StringComparison.OrdinalIgnoreCase));

                if (memberRole is null)
                {
                    memberRole = CreateDefaultMemberRole(realm);
                    realm.Roles.Add(memberRole);
                }

                foreach (RealmUser membership in realm.Members.Where(membership =>
                             !membership.IsDeleted && !membership.User.IsDeleted))
                {
                    AddDefaultMemberRole(membership, memberRole);
                }
            }
        }

        private static Role CreateDefaultMemberRole(Realm realm)
        {
            return new Role
            {
                Id = Guid.NewGuid(),
                RealmId = realm.Id,
                Realm = realm,
                Name = RealmRoleDefaults.MemberName,
                Description = RealmRoleDefaults.MemberDescription,
                HexColor = RealmRoleDefaults.MemberHexColor,
                Permissions = RealmRoleDefaults.MemberPermissions
            };
        }

        private static void AddDefaultMemberRole(RealmUser membership, Role role)
        {
            if (membership.Roles.Any(assignment => assignment.RoleId == role.Id))
            {
                return;
            }

            membership.Roles.Add(new RealmUserRole
            {
                RealmId = membership.RealmId,
                UserId = membership.UserId,
                RoleId = role.Id,
                Membership = membership,
                Role = role
            });
        }


        private static Realm CreateDemoRealm()
        {
            DateTime createdAt = DateTime.UtcNow;

            var user = new ApplicationUser
            {
                Id = DemoUserId,
                UserName = DemoUserName,
                NormalizedUserName = DemoUserName.ToUpperInvariant(),
                Email = DemoEmail,
                NormalizedEmail = DemoEmail.ToUpperInvariant(),
                EmailConfirmed = false,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
                AccountCreationDate = createdAt
            };

            var realm = new Realm
            {
                Id = DemoRealmId,
                Name = "Aether Demo Realm",
                Description = "Sample community data created by Aether's database seeder.",
                CreatedAt = createdAt,
                OwnerId = user.Id,
                Owner = user,
                InviteCode = DemoInviteCode,
                IsPublic = false
            };

            var membership = new RealmUser
            {
                RealmId = realm.Id,
                Realm = realm,
                UserId = user.Id,
                User = user,
                JoinedAt = createdAt
            };

            var role = new Role
            {
                Id = DemoRoleId,
                RealmId = realm.Id,
                Realm = realm,
                Name = RealmRoleDefaults.MemberName,
                Description = RealmRoleDefaults.MemberDescription,
                HexColor = RealmRoleDefaults.MemberHexColor,
                Permissions = RealmRoleDefaults.MemberPermissions
            };

            var roleAssignment = new RealmUserRole
            {
                RealmId = realm.Id,
                UserId = user.Id,
                RoleId = role.Id,
                Membership = membership,
                Role = role
            };

            var category = new Category
            {
                Id = DemoCategoryId,
                Name = "Getting Started",
                RealmId = realm.Id,
                Realm = realm,
                Position = 0
            };

            var textChannel = new TextChannel
            {
                Id = DemoTextChannelId,
                Name = "general",
                Description = "A sample text channel.",
                RealmId = realm.Id,
                CategoryId = category.Id,
                Category = category,
                Position = 0
            };

            var voiceChannel = new VoiceChannel
            {
                Id = DemoVoiceChannelId,
                Name = "Hangout",
                RealmId = realm.Id,
                CategoryId = category.Id,
                Category = category,
                Position = 1
            };

            var channelPermission = new ChannelPermission
            {
                RealmId = realm.Id,
                ChannelId = textChannel.Id,
                Channel = textChannel,
                RoleId = role.Id,
                Role = role,
                AllowedPermissions = RealmPermission.ViewChannel,
                DeniedPermissions = RealmPermission.None
            };

            var message = new Message
            {
                Id = DemoMessageId,
                Type = MessageType.Text,
                Text = "Welcome to the Aether demo realm!",
                CreatedAt = createdAt,
                TextChannelId = textChannel.Id,
                TextChannel = textChannel,
                UserId = user.Id,
                User = user
            };

            realm.Members.Add(membership);
            realm.Roles.Add(role);
            realm.Categories.Add(category);
            membership.Roles.Add(roleAssignment);
            category.Channels.Add(textChannel);
            category.Channels.Add(voiceChannel);
            textChannel.PermissionOverrides.Add(channelPermission);
            textChannel.Messages.Add(message);

            return realm;
        }
    }
}
