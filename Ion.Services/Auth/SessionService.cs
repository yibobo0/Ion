using Ion.Core.Entities.Auth;

namespace Ion.Services.Auth
{
    /// <summary>登录后的会话：当前用户 + 他可见的页面。</summary>
    public interface ISessionService
    {
        User? CurrentUser { get; }

        string DisplayName { get; }

        string RoleName { get; }

        bool IsAdministrator { get; }

        IReadOnlyCollection<string> Permissions { get; }

        event EventHandler? SignedOut;

        void SignIn(LoginResult result);

        void SignOut();

        bool HasPermission(string permissionKey);
    }

    public sealed class SessionService : ISessionService
    {
        private HashSet<string> _permissions = new(StringComparer.OrdinalIgnoreCase);

        public User? CurrentUser { get; private set; }

        public string DisplayName => CurrentUser?.DisplayName ?? CurrentUser?.UserName ?? string.Empty;

        public string RoleName { get; private set; } = string.Empty;

        public bool IsAdministrator { get; private set; }

        public IReadOnlyCollection<string> Permissions => _permissions;

        public event EventHandler? SignedOut;

        public void SignIn(LoginResult result)
        {
            CurrentUser = result.User;
            RoleName = result.RoleName;
            IsAdministrator = result.IsAdministrator;
            _permissions = new HashSet<string>(result.Permissions, StringComparer.OrdinalIgnoreCase);
        }

        public void SignOut()
        {
            CurrentUser = null;
            RoleName = string.Empty;
            IsAdministrator = false;
            _permissions.Clear();
            SignedOut?.Invoke(this, EventArgs.Empty);
        }

        public bool HasPermission(string permissionKey)
        {
            if (string.IsNullOrWhiteSpace(permissionKey))
            {
                return false;
            }

            return IsAdministrator || _permissions.Contains(permissionKey);
        }
    }
}
