using Prism.Commands;
using Prism.Mvvm;
using Ion.Services.Auth;
using Wpf.Ui.Controls;

namespace Ion.Modules.Login.ViewModels
{
    public class LoginViewModel : BindableBase
    {
        private readonly IAuthService _authService;
        private readonly ISessionService _sessionService;

        private string _userName = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isBusy;
        private bool _hasUserNameError;
        private bool _hasPasswordError;

        public LoginViewModel(IAuthService authService, ISessionService sessionService)
        {
            _authService = authService;
            _sessionService = sessionService;

            // 登录按钮把 PasswordBox 作为 CommandParameter 传进来，密码直接从控件读取
            LoginCommand = new AsyncDelegateCommand<object>(ExecuteLoginAsync, _ => !IsBusy)
                .ObservesProperty(() => IsBusy);
        }

        public event Action<bool>? CloseRequested;

        public AsyncDelegateCommand<object> LoginCommand { get; }

        public string UserName
        {
            get => _userName;
            set
            {
                if (SetProperty(ref _userName, value))
                {
                    HasUserNameError = false;
                    ErrorMessage = string.Empty;
                }
            }
        }

        public bool HasUserNameError
        {
            get => _hasUserNameError;
            private set => SetProperty(ref _hasUserNameError, value);
        }

        public bool HasPasswordError
        {
            get => _hasPasswordError;
            private set => SetProperty(ref _hasPasswordError, value);
        }

        public void ClearPasswordError()
        {
            HasPasswordError = false;
            ErrorMessage = string.Empty;
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                if (SetProperty(ref _errorMessage, value))
                {
                    RaisePropertyChanged(nameof(HasError));
                }
            }
        }

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private async Task ExecuteLoginAsync(object? parameter)
        {
            if (IsBusy)
            {
                return;
            }

            string password = ExtractPassword(parameter);

            ErrorMessage = string.Empty;

            HasUserNameError = string.IsNullOrWhiteSpace(UserName);
            HasPasswordError = string.IsNullOrEmpty(password);
            if (HasUserNameError || HasPasswordError)
            {
                return;
            }

            IsBusy = true;

            try
            {
                LoginResult result = await _authService.LoginAsync(UserName, password);

                if (!result.Success)
                {
                    ErrorMessage = result.Message;
                    return;
                }

                _sessionService.SignIn(result);
                CloseRequested?.Invoke(true);
            }
            catch (Exception ex)
            {
                ErrorMessage = "登录失败，请稍后重试。";
                System.Diagnostics.Trace.TraceError(ex.ToString());
            }
            finally
            {
                IsBusy = false;
            }
        }

        private static string ExtractPassword(object? parameter) => parameter switch
        {
            PasswordBox passwordBox => passwordBox.Password,
            string text => text,
            _ => string.Empty,
        };
    }
}
