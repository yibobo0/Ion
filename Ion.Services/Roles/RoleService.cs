using Ion.Core.Entities.Auth;
using Ion.Infrastructure.Data;
using Ion.Services.Common;
using SqlSugar;

namespace Ion.Services.Roles
{
    public interface IRoleService
    {
        Task<IReadOnlyList<RoleListItem>> GetRolesAsync();

        Task<IReadOnlyList<PermissionGroup>> GetPermissionGroupsAsync(int roleId);

        Task<OperationResult> SaveAsync(RoleEditModel model, IReadOnlyCollection<string> permissionKeys);

        Task<OperationResult> DeleteAsync(int roleId);
    }

    public sealed class RoleService : IRoleService
    {
        private readonly IonDbContext _context;

        public RoleService(IonDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<RoleListItem>> GetRolesAsync()
        {
            ISqlSugarClient db = _context.Db;

            List<Role> roles = await db.Queryable<Role>().OrderBy(r => r.Id).ToListAsync();
            List<User> users = await db.Queryable<User>().ToListAsync();

            return roles
                .Select(r => new RoleListItem
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    IsBuiltIn = r.IsBuiltIn,
                    UserCount = users.Count(u => u.RoleId == r.Id),
                })
                .ToList();
        }

        public async Task<IReadOnlyList<PermissionGroup>> GetPermissionGroupsAsync(int roleId)
        {
            ISqlSugarClient db = _context.Db;

            List<Permission> permissions = await db.Queryable<Permission>()
                .OrderBy(p => p.SortOrder)
                .ToListAsync();

            HashSet<string> checkedKeys = [];

            if (roleId > 0)
            {
                List<RolePermission> links = await db.Queryable<RolePermission>()
                    .Where(rp => rp.RoleId == roleId)
                    .ToListAsync();

                List<int> ids = links.Select(rp => rp.PermissionId).ToList();

                if (ids.Count > 0)
                {
                    List<Permission> granted = await db.Queryable<Permission>()
                        .Where(p => ids.Contains(p.Id))
                        .ToListAsync();

                    checkedKeys = new HashSet<string>(granted.Select(p => p.Key), StringComparer.OrdinalIgnoreCase);
                }
            }

            return permissions
                .GroupBy(p => string.IsNullOrWhiteSpace(p.GroupName) ? "其他" : p.GroupName)
                .Select(g => new PermissionGroup
                {
                    GroupName = g.Key,
                    Items = g.Select(p => new PermissionItem
                    {
                        Key = p.Key,
                        Name = p.Name,
                        IsChecked = checkedKeys.Contains(p.Key),
                    }).ToList(),
                })
                .ToList();
        }

        public async Task<OperationResult> SaveAsync(RoleEditModel model, IReadOnlyCollection<string> permissionKeys)
        {
            string name = (model.Name ?? string.Empty).Trim();

            if (name.Length == 0)
            {
                return OperationResult.Fail("角色名称不能为空");
            }

            ISqlSugarClient db = _context.Db;

            int duplicates = await db.Queryable<Role>()
                .Where(r => r.Name == name && r.Id != model.Id)
                .CountAsync();

            if (duplicates > 0)
            {
                return OperationResult.Fail("角色名称已存在");
            }

            int roleId = model.Id;

            if (roleId == 0)
            {
                roleId = await db.Insertable(new Role
                {
                    Name = name,
                    Description = model.Description ?? string.Empty,
                    IsBuiltIn = false,
                    CreatedAt = DateTime.Now,
                }).ExecuteReturnIdentityAsync();
            }
            else
            {
                Role? role = await db.Queryable<Role>().FirstAsync(r => r.Id == roleId);

                if (role is null)
                {
                    return OperationResult.Fail("角色不存在");
                }

                role.Name = role.IsBuiltIn ? role.Name : name;
                role.Description = model.Description ?? string.Empty;

                await db.Updateable(role)
                    .UpdateColumns(r => new { r.Name, r.Description })
                    .ExecuteCommandAsync();
            }

            await db.Deleteable<RolePermission>().Where(rp => rp.RoleId == roleId).ExecuteCommandAsync();

            if (permissionKeys.Count > 0)
            {
                List<string> keys = permissionKeys.ToList();

                List<Permission> permissions = await db.Queryable<Permission>()
                    .Where(p => keys.Contains(p.Key))
                    .ToListAsync();

                if (permissions.Count > 0)
                {
                    List<RolePermission> links = permissions
                        .Select(p => new RolePermission { RoleId = roleId, PermissionId = p.Id })
                        .ToList();

                    await db.Insertable(links).ExecuteCommandAsync();
                }
            }

            return OperationResult.Ok("角色与页面权限已保存");
        }

        public async Task<OperationResult> DeleteAsync(int roleId)
        {
            ISqlSugarClient db = _context.Db;

            Role? role = await db.Queryable<Role>().FirstAsync(r => r.Id == roleId);

            if (role is null)
            {
                return OperationResult.Fail("角色不存在");
            }

            if (role.IsBuiltIn)
            {
                return OperationResult.Fail("内置管理员角色不能删除");
            }

            int users = await db.Queryable<User>().Where(u => u.RoleId == roleId).CountAsync();

            if (users > 0)
            {
                return OperationResult.Fail($"还有 {users} 个用户属于该角色，请先调整这些用户的角色");
            }

            await db.Deleteable<RolePermission>().Where(rp => rp.RoleId == roleId).ExecuteCommandAsync();
            await db.Deleteable<Role>().Where(r => r.Id == roleId).ExecuteCommandAsync();

            return OperationResult.Ok("角色已删除");
        }
    }
}
