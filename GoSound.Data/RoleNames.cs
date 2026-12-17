using GoSound.Data.Enums;

namespace GoSound.Data;

public static class RoleNames
{
    public const string Listener = nameof(UserRole.Listener);
    public const string Creator = nameof(UserRole.Creator);
    public const string Admin = nameof(UserRole.Admin);
    public const string Studio = Creator + "," + Admin;
}
