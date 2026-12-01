using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Ion.Modules.Administration.ViewModels;

namespace Ion.Modules.Administration.Views
{
    public partial class UsersView : UserControl
    {
        private UsersViewModel? _viewModel;

        public UsersView()
        {
            InitializeComponent();

            // Prism 在解析 XAML 时就设置了 DataContext（早于构造函数体），
            // 因此这里既在 Loaded 里兜底绑定，也监听后续的 DataContext 变化。
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e) => AttachViewModel(DataContext as UsersViewModel);

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
            => AttachViewModel(e.NewValue as UsersViewModel);

        private void AttachViewModel(UsersViewModel? viewModel)
        {
            if (ReferenceEquals(viewModel, _viewModel))
            {
                return;
            }

            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            }

            _viewModel = viewModel;

            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            }
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // 切换选中用户时清空密码框，避免上一次输入残留（PasswordBox 不支持绑定）
            if (e.PropertyName == nameof(UsersViewModel.SelectedUser))
            {
                PasswordInput.Password = string.Empty;
            }

            // 重置密码成功后 ViewModel 会清空密码，这里同步清掉控件内容
            if (e.PropertyName == nameof(UsersViewModel.EditPassword)
                && string.IsNullOrEmpty(_viewModel?.EditPassword))
            {
                PasswordInput.Password = string.Empty;
            }
        }

        private void OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is UsersViewModel viewModel && sender is Wpf.Ui.Controls.PasswordBox box)
            {
                viewModel.EditPassword = box.Password;
            }
        }
    }
}
