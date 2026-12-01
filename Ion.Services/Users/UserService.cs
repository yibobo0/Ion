using Ion.Core.Entities.Auth;
using Ion.Core.Security;
using Ion.Infrastructure.Data;
using Ion.Services.Common;
using SqlSugar;

namespace Ion.Services.Users
{
    public interface IUserService
    {
        Task<IReadOnlyList<UserListItem>> GetAllAsync();

        Task<OperationResult> SaveAsync(UserEditModel model);

        Task<OperationResult> DeleteAsync(int userId);

        Task<OperationResult> SetPasswordAsync(int userId, string newPassword);
    }

    public sealed class UserService : IUserService
    {
        private const int MinPasswordLength = 6;

        private readonly IonDbContext _context;

        public UserService(IonDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<UserListItem>> GetAllAsync()
        {
            ISqlSugarClient db = _context.Db;

            List<User> users = await db.Queryable<User>().OrderBy(u => u.Id).ToListAsync();
            List<Role> roles = await db.Queryable<Role>().ToListAsync();
            Dictionary<int, string> roleNames = roles.ToDictionary(r => r.Id, r => r.Name);

            return users
                .Select(u => new UserListItem
                {
                    Id = u.Id,
                    UserName = u.UserName,
                    DisplayName = u.DisplayName,
                    RoleName = u.RoleId is int id && roleNames.TryGetValue(id, out string? name) ? name : "未分配",
                    RoleId = u.RoleId,
                    IsEnabled = u.IsEnabled,
                    LastLoginAt = u.LastLoginAt,
                })
                .ToList();
        }

        public async Task<OperationResult> SaveAsync(UserEditModel model)
        {
            string userName = (model.UserName ?? string.Empty).Trim();
            string displayName = (model.DisplayName ?? string.Empty).Trim();

            if (userName.Length == 0)
            {
                return OperationResult.Fail("用户名不能为空");
            }

            if (displayName.Length == 0)
            {
                displayName = userName;
            }

            ISqlSugarClient db = _context.Db;

            int duplicates = await db.Queryable<User>()
                .Where(u => u.UserName == userName && u.Id != model.Id)
                .CountAsync();

            if (duplicates > 0)
            {
                return OperationResult.Fail("用户名已存在");
            }

            if (model.Id == 0)
            {
                if (model.Password.Length < MinPasswordLength)
                {
                    return OperationResult.Fail($"初始密码至少 {MinPasswordLength} 位");
                }

                (string hash, string salt) = PasswordHasher.Create(model.Password);

                await db.Insertable(new User
                {
                    UserName = userName,
                    DisplayName = displayName,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = model.RoleId,
                    IsEnabled = model.IsEnabled,
                    CreatedAt = DateTime.Now,
                }).ExecuteCommandAsync();

                return OperationResult.Ok("用户已创建");
            }

            User? user = await db.Queryable<User>().FirstAsync(u => u.Id == model.Id);

            if (user is null)
            {
                return OperationResult.Fail("用户不存在");
            }

            user.UserName = userName;
            user.DisplayName = displayName;
            user.RoleId = model.RoleId;
            user.IsEnabled = model.IsEnabled;

            await db.Updateable(user)
                .UpdateColumns(u => new { u.UserName, u.DisplayName, u.RoleId, u.IsEnabled })
                .ExecuteCommandAsync();

            return OperationResult.Ok("用户已保存");
        }

        public async Task<OperationResult> DeleteAsync(int userId)
        {
            ISqlSugarClient db = _context.Db;

            User? user = await db.Queryable<User>().FirstAsync(u => u.Id == userId);

            if (user is null)
            {
                return OperationResult.Fail("用户不存在");
            }

            if (string.Equals(user.UserName, IonDbContext.DefaultAdminUserName, StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult.Fail("内置管理员账号不能删除");
            }

            await db.Deleteable<User>().Where(u => u.Id == userId).ExecuteCommandAsync();

            return OperationResult.Ok("用户已删除");
        }

        public async Task<OperationResult> SetPasswordAsync(int userId, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < MinPasswordLength)
            {
                return OperationResult.Fail($"密码至少 {MinPasswordLength} 位");
            }

            ISqlSugarClient db = _context.Db;

            User? user = await db.Queryable<User>().FirstAsync(u => u.Id == userId);

            if (user is null)
            {
                return OperationResult.Fail("用户不存在");
            }

            (string hash, string salt) = PasswordHasher.Create(newPassword);

            user.PasswordHash = hash;
            user.PasswordSalt = salt;

            await db.Updateable(user)
                .UpdateColumns(u => new { u.PasswordHash, u.PasswordSalt })
                .ExecuteCommandAsync();

            return OperationResult.Ok("密码已重置");
        }
    }
}
