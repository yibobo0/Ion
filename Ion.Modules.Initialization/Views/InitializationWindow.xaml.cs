using Ion.Engine.Facades;
using Wpf.Ui.Controls;

namespace Ion.Modules.Initialization.Views
{
    internal partial class InitializationWindow : FluentWindow
    {
        private readonly IHardwareFacade _hardwareFacade;

        public InitializationWindow(IHardwareFacade hardwareFacade)
        {
            _hardwareFacade = hardwareFacade;
            InitializeComponent();
            ContentRendered += OnContentRendered;
        }

        private async void OnContentRendered(object? sender, EventArgs e)
        {
            StageText.Text = "正在初始化硬件…";
            InitializationProgress.IsIndeterminate = true;

            try
            {
                await _hardwareFacade.InitializeAsync();
                DialogResult = true;
            }
            catch (Exception ex)
            {
                StageText.Text = $"硬件初始化失败：{ex.Message}";
                InitializationProgress.IsIndeterminate = false;
                InitializationProgress.Value = 100;
            }
        }
    }
}
