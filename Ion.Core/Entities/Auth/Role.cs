using SqlSugar;

namespace Ion.Core.Entities.Auth
{
    /// <summary>
    /// 角色即「权限组」：一个角色绑定若干页面权限，用户再绑定角色。
    /// </summary>
    [SugarTable("sys_role")]
    public class Role
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }

        [SugarColumn(Length = 64, IsNullable = false)]
        public string Name { get; set; } = string.Empty;

        [SugarColumn(Length = 256)]
        public string Description { get; set; } = string.Empty;

        /// <summary>内置管理员角色：拥有全部页面权限，且不允许删除。</summary>
        public bool IsBuiltIn { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
