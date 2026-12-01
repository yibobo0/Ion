namespace Ion.Services.Roles
{
    public sealed class RoleListItem
    {
        public int Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public string Description { get; init; } = string.Empty;

        public bool IsBuiltIn { get; init; }

        public int UserCount { get; init; }
    }

    public sealed class RoleEditModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;
    }

    public sealed class PermissionItem
    {
        public string Key { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public bool IsChecked { get; set; }
    }

    public sealed class PermissionGroup
    {
        public string GroupName { get; init; } = string.Empty;

        public IReadOnlyList<PermissionItem> Items { get; init; } = [];
    }
}
