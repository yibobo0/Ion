using System.Windows.Threading;
using Wpf.Ui.Controls;

namespace Ion.Modules.Initialization.Views
{
    internal partial class InitializationWindow : FluentWindow
    {
        private static readonly string[] Stages =
        [
            "正在加载系统配置…",
            "正在模拟检查设备连接…",
            "正在准备工作区…",
        ];

        private readonly DispatcherTimer _stageTimer = new() { Interval = TimeSpan.FromSeconds(1) };
        private int _stageIndex;

        public InitializationWindow()
        {
            InitializeComponent();
            ShowStage();
            ContentRendered += (_, _) => _stageTimer.Start();
            Closed += (_, _) => _stageTimer.Stop();
            _stageTimer.Tick += OnStageTick;
        }

        private void OnStageTick(object? sender, EventArgs e)
        {
            _stageIndex++;
            if (_stageIndex == Stages.Length)
            {
                DialogResult = true;
                return;
            }

            ShowStage();
        }

        private void ShowStage()
        {
            StageText.Text = Stages[_stageIndex];
            InitializationProgress.Value = _stageIndex * 100.0 / Stages.Length;
        }
    }
}
