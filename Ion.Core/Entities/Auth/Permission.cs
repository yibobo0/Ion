using SqlSugar;

namespace Ion.Core.Entities.Auth
{
    /// <summary>
    /// 页面权限。由代码里的 <see cref="Permissions.PermissionCatalog"/> 定义并同步进库，
    /// 角色通过 <see cref="RolePermission"/> 关联。
    /// </summary>
    [SugarTable("sys_permission")]
    public class Permission
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }

        /// <summary>稳定的权限标识，例如 users / roles。</summary>
        [SugarColumn(Length = 64, IsNullable = false)]
        public string Key { get; set; } = string.Empty;

        [SugarColumn(Length = 64, IsNullable = false)]
        public string Name { get; set; } = string.Empty;

        [SugarColumn(Length = 64)]
        public string GroupName { get; set; } = string.Empty;

        public int SortOrder { get; set; }
    }
}
