using SqlSugar;

namespace Ion.Core.Entities.Auth
{
    /// <summary>
    /// 系统用户。一个用户只归属一个角色，角色决定他能看到哪些页面。
    /// </summary>
    [SugarTable("sys_user")]
    public class User
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }

        [SugarColumn(Length = 64, IsNullable = false)]
        public string UserName { get; set; } = string.Empty;

        [SugarColumn(Length = 128, IsNullable = false)]
        public string DisplayName { get; set; } = string.Empty;

        [SugarColumn(Length = 256, IsNullable = false)]
        public string PasswordHash { get; set; } = string.Empty;

        [SugarColumn(Length = 64, IsNullable = false)]
        public string PasswordSalt { get; set; } = string.Empty;

        /// <summary>所属角色，为空表示没有任何页面权限。</summary>
        [SugarColumn(IsNullable = true)]
        public int? RoleId { get; set; }

        /// <summary>禁用后无法登录。</summary>
        public bool IsEnabled { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        [SugarColumn(IsNullable = true)]
        public DateTime? LastLoginAt { get; set; }

        [SugarColumn(IsIgnore = true)]
        public string? RoleName { get; set; }
    }
}
