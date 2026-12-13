using Aether.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aether.Data.Models
{
    // One row stores one role's channel-specific permission overrides.
    [PrimaryKey(nameof(ChannelId), nameof(RoleId))]
    public class ChannelPermission
    {
        // Used in both composite foreign keys to enforce same-realm links.
        public Guid RealmId { get; set; }

        public Guid ChannelId { get; set; }
        public BaseChannel Channel { get; set; } = null!;

        public Guid RoleId { get; set; }
        public Role Role { get; set; } = null!;

        // A permission bit absent from both masks inherits the role's base setting.
        public RealmPermission AllowedPermissions { get; set; } = RealmPermission.None;
        public RealmPermission DeniedPermissions { get; set; } = RealmPermission.None;
    }
}