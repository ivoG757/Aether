using System;

namespace Aether.Data.Models.Enums
{
    [Flags]
    public enum RealmPermission
    {
        None = 0,
        ViewChannel = 1 << 0,
        SendMessages = 1 << 1,
        ManageMessages = 1 << 2,
        ManageChannels = 1 << 3,
        ManageRoles = 1 << 4,
        ManageUsers = 1 << 5,
        ManageCategories = 1 << 6,
        Connect = 1 << 7,
        Administrator = 1 << 8
    }
}