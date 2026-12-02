using System.Collections.ObjectModel;
using System.Windows.Threading;
using Ion.Engine.Facades;
using Ion.Hardware.Core;
using Ion.Hardware.Temperature;
using Prism.Commands;
using Prism.Mvvm;

namespace Ion.Modules.Debug.ViewModels
{
    public sealed class DeviceStatusRow
    {
        public required string Name { get; init; }

        public required string State { get; init; }
    }

    public sealed class ChannelStatusRow
    {
        public int Index { get; init; }

        public string Temperature { get; init; } = string.Empty;

        public string Setpoint { get; init; } = string.Empty;

        public string Output { get; init; } = string.Empty;

        public string Mode { get; init; } = string.Empty;

        public string AutoTune { get; init; } = string.Empty;
    }

    /// <summary>设备调试视图模型：轮询门面快照，展示设备状态与温控通道遥测。</summary>
    public class DebugViewModel : BindableBase
    {
        private readonly IHardwareFacade _hardwareFacade;
        private readonly DispatcherTimer _timer;

        public DebugViewModel(IHardwareFacade hardwareFacade)
        {
            _hardwareFacade = hardwareFacade;
            ReconnectCommand = new DelegateCommand(async () => await ReconnectAsync());

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _timer.Tick += (_, _) => Refresh();
        }

        public ObservableCollection<DeviceStatusRow> Devices { get; } = [];

        public ObservableCollection<ChannelStatusRow> Channels { get; } = [];

        public DelegateCommand ReconnectCommand { get; }

        private string _lastUpdate = "—";
        public string LastUpdate
        {
            get => _lastUpdate;
            private set => SetProperty(ref _lastUpdate, value);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            private set => SetProperty(ref _isBusy, value);
        }

        public void OnLoaded()
        {
            Refresh();
            _timer.Start();
        }

        public void OnUnloaded()
        {
            _timer.Stop();
        }

        private void Refresh()
        {
            Devices.Clear();
            foreach (IDevice device in _hardwareFacade.Devices)
            {
                Devices.Add(new DeviceStatusRow { Name = device.Name, State = device.State.ToString() });
            }

            Channels.Clear();
            if (_hardwareFacade.LatestSnapshot is { } snapshot)
            {
                for (int i = 0; i < snapshot.Channels.Count; i++)
                {
                    TemperatureChannel channel = snapshot.Channels[i];
                    Channels.Add(new ChannelStatusRow
                    {
                        Index = i,
                        Temperature = $"{channel.TemperatureCelsius:0.0} °C",
                        Setpoint = $"{channel.SetpointCelsius:0.0} °C",
                        Output = $"{channel.OutputPercent:0.0} %",
                        Mode = channel.IsEnabled ? "控制" : "监视",
                        AutoTune = channel.IsAutoTuning ? "是" : "否",
                    });
                }

                LastUpdate = snapshot.Timestamp.LocalDateTime.ToString("HH:mm:ss.fff");
            }
        }

        private async Task ReconnectAsync()
        {
            if (IsBusy)
            {
                return;
            }

            IsBusy = true;
            try
            {
                await _hardwareFacade.ShutdownAsync();
                await _hardwareFacade.InitializeAsync();
                Refresh();
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
