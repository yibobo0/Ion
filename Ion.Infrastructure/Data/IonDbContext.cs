using Ion.Core.Entities;
using Ion.Core.Entities.Auth;
using Ion.Core.Permissions;
using Ion.Core.Security;
using SqlSugar;

namespace Ion.Infrastructure.Data
{
    /// <summary>
    /// SQLite + SqlSugar 的数据库入口：负责建库、建表、权限清单同步与初始账号。
    /// </summary>
    public sealed class IonDbContext
    {
        public const string DefaultAdminUserName = "admin";
        public const string DefaultAdminPassword = "admin123";

        public ISqlSugarClient Db { get; }

        public string DatabasePath { get; }

        public IonDbContext(string databasePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

            DatabasePath = databasePath;

            string? directory = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // SqlSugarScope 是线程安全的单例用法，由容器注册为单例
            Db = new SqlSugarScope(new ConnectionConfig
            {
                ConnectionString = $"Data Source={databasePath}",
                DbType = DbType.Sqlite,
                IsAutoCloseConnection = true,
                InitKeyType = InitKeyType.Attribute,
            });
        }

        /// <summary>建库建表 + 同步页面权限 + 写入初始管理员。</summary>
        public void Initialize()
        {
            EnsureSchema();
            Seed();
        }

        /// <summary>建库、建表。</summary>
        public void EnsureSchema()
        {
            Db.DbMaintenance.CreateDatabase();
            Db.CodeFirst.InitTables(
                typeof(User),
                typeof(Role),
                typeof(Permission),
                typeof(RolePermission),
                typeof(TemperatureSample));
        }

        /// <summary>种子数据：页面权限清单、内置管理员角色与默认账号。</summary>
        public void Seed()
        {
            SyncPermissionCatalog();
            SeedAdministrator();
        }

        private void SyncPermissionCatalog()
        {
            var existing = Db.Queryable<Permission>().ToList();

            foreach (PageDefinition page in PermissionCatalog.Pages)
            {
                Permission? row = existing.FirstOrDefault(p =>
                    string.Equals(p.Key, page.Key, StringComparison.OrdinalIgnoreCase));

                if (row is null)
                {
                    Db.Insertable(new Permission
                    {
                        Key = page.Key,
                        Name = page.Name,
                        GroupName = page.GroupName,
                        SortOrder = page.SortOrder,
                    }).ExecuteCommand();
                }
                else if (row.Name != page.Name || row.GroupName != page.GroupName || row.SortOrder != page.SortOrder)
                {
                    row.Name = page.Name;
                    row.GroupName = page.GroupName;
                    row.SortOrder = page.SortOrder;
                    Db.Updateable(row).UpdateColumns(p => new { p.Name, p.GroupName, p.SortOrder }).ExecuteCommand();
                }
            }
        }

        private void SeedAdministrator()
        {
            Role? adminRole = Db.Queryable<Role>().First(r => r.IsBuiltIn);

            if (adminRole is null)
            {
                adminRole = new Role
                {
                    Name = "管理员",
                    Description = "内置角色，拥有全部页面权限",
                    IsBuiltIn = true,
                    CreatedAt = DateTime.Now,
                };

                adminRole.Id = Db.Insertable(adminRole).ExecuteReturnIdentity();
            }

            // 内置管理员角色始终关联全部页面权限，角色界面才能如实显示已授权状态
            List<Permission> permissions = Db.Queryable<Permission>().ToList();
            List<RolePermission> links = Db.Queryable<RolePermission>()
                .Where(rp => rp.RoleId == adminRole.Id)
                .ToList();

            List<RolePermission> missing = permissions
                .Where(p => links.All(l => l.PermissionId != p.Id))
                .Select(p => new RolePermission { RoleId = adminRole.Id, PermissionId = p.Id })
                .ToList();

            if (missing.Count > 0)
            {
                Db.Insertable(missing).ExecuteCommand();
            }

            if (Db.Queryable<User>().Any())
            {
                return;
            }

            (string hash, string salt) = PasswordHasher.Create(DefaultAdminPassword);

            Db.Insertable(new User
            {
                UserName = DefaultAdminUserName,
                DisplayName = "系统管理员",
                PasswordHash = hash,
                PasswordSalt = salt,
                RoleId = adminRole.Id,
                IsEnabled = true,
                CreatedAt = DateTime.Now,
            }).ExecuteCommand();
        }
    }
}
