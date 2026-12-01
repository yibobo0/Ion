namespace Ion.Services.Users
{
    public sealed class UserListItem
    {
        public int Id { get; init; }

        public string UserName { get; init; } = string.Empty;

        public string DisplayName { get; init; } = string.Empty;

        public string RoleName { get; init; } = string.Empty;

        public int? RoleId { get; init; }

        public bool IsEnabled { get; init; }

        public DateTime? LastLoginAt { get; init; }
    }

    public sealed class UserEditModel
    {
        public int Id { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public int? RoleId { get; set; }

        public bool IsEnabled { get; set; } = true;

        /// <summary>仅新增用户时使用。</summary>
        public string Password { get; set; } = string.Empty;
    }
}
