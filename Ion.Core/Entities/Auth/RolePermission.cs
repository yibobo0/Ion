using SqlSugar;

namespace Ion.Core.Entities.Auth
{
    /// <summary>角色与页面权限的多对多关联。</summary>
    [SugarTable("sys_role_permission")]
    public class RolePermission
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }

        public int RoleId { get; set; }

        public int PermissionId { get; set; }
    }
}
