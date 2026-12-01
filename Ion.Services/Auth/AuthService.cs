using Ion.Core.Entities.Auth;
using Ion.Core.Permissions;
using Ion.Core.Security;
using Ion.Infrastructure.Data;
using SqlSugar;

namespace Ion.Services.Auth
{
    public sealed class AuthService : IAuthService
    {
        private readonly IonDbContext _context;

        public AuthService(IonDbContext context)
        {
            _context = context;
        }

        public async Task<LoginResult> LoginAsync(string userName, string password)
        {
            string name = (userName ?? string.Empty).Trim();

            if (name.Length == 0 || string.IsNullOrEmpty(password))
            {
                return LoginResult.Fail("请输入用户名和密码");
            }

            ISqlSugarClient db = _context.Db;

            User? user = await db.Queryable<User>().FirstAsync(u => u.UserName == name);

            if (user is null || !PasswordHasher.Verify(password, user.PasswordSalt, user.PasswordHash))
            {
                return LoginResult.Fail("用户名或密码错误");
            }

            if (!user.IsEnabled)
            {
                return LoginResult.Fail("账号已被禁用，请联系管理员");
            }

            Role? role = null;

            if (user.RoleId is int roleId)
            {
                role = await db.Queryable<Role>().FirstAsync(r => r.Id == roleId);
            }

            bool isAdministrator = role?.IsBuiltIn == true;

            List<string> permissions = isAdministrator
                ? PermissionCatalog.Pages.Select(p => p.Key).ToList()
                : await LoadPermissionKeysAsync(role?.Id);

            user.LastLoginAt = DateTime.Now;
            user.RoleName = role?.Name;

            await db.Updateable(user)
                .UpdateColumns(u => new { u.LastLoginAt })
                .ExecuteCommandAsync();

            return LoginResult.Ok(user, role?.Name ?? string.Empty, isAdministrator, permissions);
        }

        private async Task<List<string>> LoadPermissionKeysAsync(int? roleId)
        {
            if (roleId is null)
            {
                return [];
            }

            ISqlSugarClient db = _context.Db;

            List<RolePermission> links = await db.Queryable<RolePermission>()
                .Where(rp => rp.RoleId == roleId.Value)
                .ToListAsync();

            if (links.Count == 0)
            {
                return [];
            }

            List<int> permissionIds = links.Select(rp => rp.PermissionId).ToList();

            List<Permission> permissions = await db.Queryable<Permission>()
                .Where(p => permissionIds.Contains(p.Id))
                .ToListAsync();

            return permissions.Select(p => p.Key).ToList();
        }
    }
}
