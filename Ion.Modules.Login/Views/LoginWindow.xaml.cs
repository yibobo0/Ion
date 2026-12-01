using System.Windows;
using System.Windows.Input;
using Ion.Modules.Login.ViewModels;
using Wpf.Ui.Controls;

namespace Ion.Modules.Login.Views
{
    public partial class LoginWindow : FluentWindow
    {
        private LoginViewModel? _viewModel;

        public LoginWindow()
        {
            InitializeComponent();

            // Prism 在解析 XAML 时就会设置 DataContext（早于构造函数体），
            // 所以这里在 Loaded 里再绑定一次，用于接收 ViewModel 的关闭请求。
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
            Closed += OnClosed;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(DataContext as LoginViewModel);
            Dispatcher.BeginInvoke(new Action(() => UserNameInput.Focus()));
        }

        private void OnPasswordChanged(object sender, RoutedEventArgs e)
            => (DataContext as LoginViewModel)?.ClearPasswordError();

        private void OnClosed(object? sender, EventArgs e) => AttachViewModel(null);

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
            => AttachViewModel(e.NewValue as LoginViewModel);

        private void AttachViewModel(LoginViewModel? viewModel)
        {
            if (ReferenceEquals(viewModel, _viewModel))
            {
                return;
            }

            if (_viewModel is not null)
            {
                _viewModel.CloseRequested -= OnCloseRequested;
            }

            _viewModel = viewModel;

            if (_viewModel is not null)
            {
                _viewModel.CloseRequested += OnCloseRequested;
            }
        }

        private void OnCloseRequested(bool success)
        {
            try
            {
                DialogResult = success;
            }
            catch (InvalidOperationException)
            {
                // 非模态显示时 DialogResult 不可用，直接关闭
                Close();
            }
        }

        /// <summary>
        /// 回车等价于点登录按钮：把密码框作为参数传给命令。
        /// </summary>
        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || DataContext is not LoginViewModel viewModel)
            {
                return;
            }

            viewModel.LoginCommand.Execute(PasswordInput);
            e.Handled = true;
        }
    }
}
