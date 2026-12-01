using Ion.Core.Entities.Auth;

namespace Ion.Services.Auth
{
    public sealed class LoginResult
    {
        public bool Success { get; private init; }

        public string Message { get; private init; } = string.Empty;

        public User? User { get; private init; }

        public string RoleName { get; private init; } = string.Empty;

        public bool IsAdministrator { get; private init; }

        public IReadOnlyList<string> Permissions { get; private init; } = [];

        public static LoginResult Fail(string message) => new() { Success = false, Message = message };

        public static LoginResult Ok(
            User user,
            string roleName,
            bool isAdministrator,
            IReadOnlyList<string> permissions) => new()
            {
                Success = true,
                User = user,
                RoleName = roleName,
                IsAdministrator = isAdministrator,
                Permissions = permissions,
            };
    }

    public interface IAuthService
    {
        Task<LoginResult> LoginAsync(string userName, string password);
    }
}
