using Aether.Data.Models.Enums;

namespace Aether.Data.Models.Constants
{
    public static class RealmRoleDefaults
    {
        public const string MemberName = "Member";
        public const string MemberDescription = "Default permissions for a realm member.";
        public const string MemberHexColor = "#FFFFFF";

        public const RealmPermission MemberPermissions =
            RealmPermission.ViewChannel |
            RealmPermission.SendMessages |
            RealmPermission.Connect;
    }
}
