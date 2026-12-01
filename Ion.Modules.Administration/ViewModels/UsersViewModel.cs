using System.Collections.ObjectModel;
using Ion.Modules.Administration.Views;
using Wpf.Ui.Controls;
using Ion.Services.Auth;
using Ion.Services.Common;
using Ion.Services.Roles;
using Ion.Services.Users;
using Prism.Commands;
using Prism.Mvvm;

namespace Ion.Modules.Administration.ViewModels
{
    public class UsersViewModel : BindableBase
    {
        private readonly IUserService _userService;
        private readonly IRoleService _roleService;
        private readonly ISessionService _sessionService;

        private UserListItem? _selectedUser;
        private int _editId;
        private string _editUserName = string.Empty;
        private string _editDisplayName = string.Empty;
        private int _editRoleId;
        private bool _editIsEnabled = true;
        private string _editPassword = string.Empty;
        private string _statusMessage = string.Empty;
        private InfoBarSeverity _statusSeverity;
        private bool _hasUserNameError;
        private bool _isBusy;

        public UsersViewModel(
            IUserService userService,
            IRoleService roleService,
            ISessionService sessionService)
        {
            _userService = userService;
            _roleService = roleService;
            _sessionService = sessionService;

            NewUserCommand = new DelegateCommand(BeginNew, () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            SaveCommand = new DelegateCommand(async () => await SaveAsync(), () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            DeleteCommand = new DelegateCommand(
                    async () => await DeleteAsync(),
                    () => !IsBusy && SelectedUser is not null)
                .ObservesProperty(() => IsBusy)
                .ObservesProperty(() => SelectedUser);

            ResetPasswordCommand = new DelegateCommand(
                    async () => await ResetPasswordAsync(),
                    () => !IsBusy && SelectedUser is not null)
                .ObservesProperty(() => IsBusy)
                .ObservesProperty(() => SelectedUser);

            _ = LoadAsync();
        }

        public ObservableCollection<UserListItem> Users { get; } = [];

        public ObservableCollection<RoleListItem> RoleOptions { get; } = [];

        public DelegateCommand NewUserCommand { get; }

        public DelegateCommand SaveCommand { get; }

        public DelegateCommand DeleteCommand { get; }

        public DelegateCommand ResetPasswordCommand { get; }

        public UserListItem? SelectedUser
        {
            get => _selectedUser;
            set
            {
                if (SetProperty(ref _selectedUser, value))
                {
                    ApplySelection(value);
                }
            }
        }

        public int EditId
        {
            get => _editId;
            private set
            {
                if (SetProperty(ref _editId, value))
                {
                    RaisePropertyChanged(nameof(IsNewUser));
                }
            }
        }

        public bool IsNewUser => EditId == 0;

        public string EditUserName
        {
            get => _editUserName;
            set
            {
                if (SetProperty(ref _editUserName, value))
                {
                    HasUserNameError = false;
                }
            }
        }

        public string EditDisplayName
        {
            get => _editDisplayName;
            set => SetProperty(ref _editDisplayName, value);
        }

        public int EditRoleId
        {
            get => _editRoleId;
            set => SetProperty(ref _editRoleId, value);
        }

        public bool EditIsEnabled
        {
            get => _editIsEnabled;
            set => SetProperty(ref _editIsEnabled, value);
        }

        /// <summary>新建用户时的初始密码；编辑已有用户时用于「重置密码」。</summary>
        public string EditPassword
        {
            get => _editPassword;
            set => SetProperty(ref _editPassword, value);
        }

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

        public bool HasUserNameError
        {
            get => _hasUserNameError;
            private set => SetProperty(ref _hasUserNameError, value);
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

                IReadOnlyList<UserListItem> users = await _userService.GetAllAsync();
                IReadOnlyList<RoleListItem> roles = await _roleService.GetRolesAsync();

                int targetId = selectId ?? SelectedUser?.Id ?? 0;

                RoleOptions.Clear();
                RoleOptions.Add(new RoleListItem { Id = 0, Name = "（不分配）" });
                foreach (RoleListItem role in roles)
                {
                    RoleOptions.Add(role);
                }

                Users.Clear();
                foreach (UserListItem user in users)
                {
                    Users.Add(user);
                }

                SelectedUser = Users.FirstOrDefault(u => u.Id == targetId) ?? Users.FirstOrDefault();

                if (SelectedUser is null)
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
            SelectedUser = null;
            EditId = 0;
            EditUserName = string.Empty;
            EditDisplayName = string.Empty;
            EditRoleId = 0;
            EditIsEnabled = true;
            EditPassword = string.Empty;
            HasUserNameError = false;
            if (!IsBusy)
            {
                StatusMessage = string.Empty;
            }
        }

        private void ApplySelection(UserListItem? user)
        {
            if (user is null)
            {
                return;
            }

            EditId = user.Id;
            EditUserName = user.UserName;
            EditDisplayName = user.DisplayName;
            EditRoleId = user.RoleId ?? 0;
            EditIsEnabled = user.IsEnabled;
            EditPassword = string.Empty;
            HasUserNameError = false;
            if (!IsBusy)
            {
                StatusMessage = string.Empty;
            }
        }

        private async Task SaveAsync()
        {
            StatusMessage = string.Empty;
            HasUserNameError = string.IsNullOrWhiteSpace(EditUserName);
            if (HasUserNameError)
            {
                return;
            }

            var model = new UserEditModel
            {
                Id = EditId,
                UserName = EditUserName,
                DisplayName = EditDisplayName,
                RoleId = EditRoleId == 0 ? null : EditRoleId,
                IsEnabled = EditIsEnabled,
                Password = EditPassword,
            };

            try
            {
                IsBusy = true;
                OperationResult result = await _userService.SaveAsync(model);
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
            UserListItem? user = SelectedUser;

            if (user is null)
            {
                return;
            }

            if (user.Id == _sessionService.CurrentUser?.Id)
            {
                ShowStatus("不能删除当前登录的账号", InfoBarSeverity.Warning);
                return;
            }

            if (!await DeleteConfirmation.ShowAsync("删除用户", $"确定删除用户「{user.UserName}」吗？"))
            {
                return;
            }

            try
            {
                IsBusy = true;
                OperationResult result = await _userService.DeleteAsync(user.Id);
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

        private async Task ResetPasswordAsync()
        {
            UserListItem? user = SelectedUser;

            if (user is null)
            {
                return;
            }

            try
            {
                IsBusy = true;
                OperationResult result = await _userService.SetPasswordAsync(user.Id, EditPassword);
                ShowStatus(result.Message, result.Success ? InfoBarSeverity.Success : InfoBarSeverity.Error);

                if (result.Success)
                {
                    EditPassword = string.Empty;
                }
            }
            catch (Exception ex)
            {
                ShowStatus("重置密码失败：" + ex.Message, InfoBarSeverity.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
