using System.Collections.ObjectModel;
using Ion.Modules.Administration.Views;
using Wpf.Ui.Controls;
using Ion.Services.Common;
using Ion.Services.Roles;
using Prism.Commands;
using Prism.Mvvm;

namespace Ion.Modules.Administration.ViewModels
{
    public class RolesViewModel : BindableBase
    {
        private readonly IRoleService _roleService;

        private RoleListItem? _selectedRole;
        private int _editId;
        private string _editName = string.Empty;
        private string _editDescription = string.Empty;
        private bool _isBuiltIn;
        private string _statusMessage = string.Empty;
        private InfoBarSeverity _statusSeverity;
        private bool _hasRoleNameError;
        private bool _isBusy;

        public RolesViewModel(IRoleService roleService)
        {
            _roleService = roleService;

            NewRoleCommand = new DelegateCommand(BeginNew, () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            SaveCommand = new DelegateCommand(async () => await SaveAsync(), () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            DeleteCommand = new DelegateCommand(
                    async () => await DeleteAsync(),
                    () => !IsBusy && SelectedRole is not null && !SelectedRole.IsBuiltIn)
                .ObservesProperty(() => IsBusy)
                .ObservesProperty(() => SelectedRole);

            _ = LoadAsync();
        }

        public ObservableCollection<RoleListItem> Roles { get; } = [];

        public DelegateCommand NewRoleCommand { get; }

        public DelegateCommand SaveCommand { get; }

        public DelegateCommand DeleteCommand { get; }

        public RoleListItem? SelectedRole
        {
            get => _selectedRole;
            set
            {
                if (SetProperty(ref _selectedRole, value) && value is not null)
                {
                    ApplySelection(value);
                }
            }
        }

        public ObservableCollection<PermissionGroup> PermissionGroups { get; } = [];

        public int EditId
        {
            get => _editId;
            private set
            {
                if (SetProperty(ref _editId, value))
                {
                    RaisePropertyChanged(nameof(IsNewRole));
                    RaisePropertyChanged(nameof(IsNameEditable));
                }
            }
        }

        public bool IsNewRole => EditId == 0;

        public string EditName
        {
            get => _editName;
            set
            {
                if (SetProperty(ref _editName, value))
                {
                    HasRoleNameError = false;
                }
            }
        }

        public string EditDescription
        {
            get => _editDescription;
            set => SetProperty(ref _editDescription, value);
        }

        public bool IsBuiltIn
        {
            get => _isBuiltIn;
            private set
            {
                if (SetProperty(ref _isBuiltIn, value))
                {
                    RaisePropertyChanged(nameof(IsNameEditable));
                    RaisePropertyChanged(nameof(ArePermissionsEditable));
                }
            }
        }

        public bool IsNameEditable => !IsBuiltIn;

        /// <summary>内置管理员拥有全部页面，勾选框只读。</summary>
        public bool ArePermissionsEditable => !IsBuiltIn;

        public string StatusMessage
        {
            get => _statusMessage;
            private set
            {
                if (SetProperty(ref _statusMessage, value))
                {
                    RaisePropertyChanged(nameof(HasStatusMessage));
                }
            }
        }

        public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

        public InfoBarSeverity StatusSeverity
        {
            get => _statusSeverity;
            private set => SetProperty(ref _statusSeverity, value);
        }

        public bool HasRoleNameError
        {
            get => _hasRoleNameError;
            private set => SetProperty(ref _hasRoleNameError, value);
        }

        private void ShowStatus(string message, InfoBarSeverity severity)
        {
            StatusSeverity = severity;
            StatusMessage = message;
        }

        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private async Task LoadAsync(int? selectId = null)
        {
            try
            {
                IsBusy = true;

                IReadOnlyList<RoleListItem> roles = await _roleService.GetRolesAsync();
                int targetId = selectId ?? SelectedRole?.Id ?? 0;

                Roles.Clear();
                foreach (RoleListItem role in roles)
                {
                    Roles.Add(role);
                }

                SelectedRole = Roles.FirstOrDefault(r => r.Id == targetId) ?? Roles.FirstOrDefault();

                if (SelectedRole is null)
                {
                    BeginNew();
                }
            }
            catch (Exception ex)
            {
                ShowStatus("加载失败：" + ex.Message, InfoBarSeverity.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void BeginNew()
        {
            SelectedRole = null;
            EditId = 0;
            EditName = string.Empty;
            EditDescription = string.Empty;
            IsBuiltIn = false;
            HasRoleNameError = false;
            if (!IsBusy)
            {
                StatusMessage = string.Empty;
            }
            _ = LoadPermissionGroupsAsync(0);
        }

        private void ApplySelection(RoleListItem role)
        {
            EditId = role.Id;
            EditName = role.Name;
            EditDescription = role.Description;
            IsBuiltIn = role.IsBuiltIn;
            HasRoleNameError = false;
            if (!IsBusy)
            {
                StatusMessage = string.Empty;
            }

            _ = LoadPermissionGroupsAsync(role.Id);
        }

        private async Task LoadPermissionGroupsAsync(int roleId)
        {
            try
            {
                IReadOnlyList<PermissionGroup> groups = await _roleService.GetPermissionGroupsAsync(roleId);

                PermissionGroups.Clear();
                foreach (PermissionGroup group in groups)
                {
                    PermissionGroups.Add(group);
                }
            }
            catch (Exception ex)
            {
                ShowStatus("加载页面权限失败：" + ex.Message, InfoBarSeverity.Error);
            }
        }

        private async Task SaveAsync()
        {
            StatusMessage = string.Empty;
            HasRoleNameError = string.IsNullOrWhiteSpace(EditName);
            if (HasRoleNameError)
            {
                return;
            }

            var model = new RoleEditModel
            {
                Id = EditId,
                Name = EditName,
                Description = EditDescription,
            };

            List<string> checkedKeys = PermissionGroups
                .SelectMany(g => g.Items)
                .Where(i => i.IsChecked)
                .Select(i => i.Key)
                .ToList();

            try
            {
                IsBusy = true;
                OperationResult result = await _roleService.SaveAsync(model, checkedKeys);
                ShowStatus(result.Message, result.Success ? InfoBarSeverity.Success : InfoBarSeverity.Error);

                if (result.Success)
                {
                    await LoadAsync();
                }
            }
            catch (Exception ex)
            {
                ShowStatus("保存失败：" + ex.Message, InfoBarSeverity.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task DeleteAsync()
        {
            RoleListItem? role = SelectedRole;

            if (role is null || role.IsBuiltIn)
            {
                return;
            }

            if (!await DeleteConfirmation.ShowAsync("删除角色", $"确定删除角色「{role.Name}」吗？"))
            {
                return;
            }

            try
            {
                IsBusy = true;
                OperationResult result = await _roleService.DeleteAsync(role.Id);
                ShowStatus(result.Message, result.Success ? InfoBarSeverity.Success : InfoBarSeverity.Error);

                if (result.Success)
                {
                    await LoadAsync();
                }
            }
            catch (Exception ex)
            {
                ShowStatus("删除失败：" + ex.Message, InfoBarSeverity.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
