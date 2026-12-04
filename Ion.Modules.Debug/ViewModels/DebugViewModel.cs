using System.Collections.ObjectModel;
using System.Windows.Threading;
using Ion.Engine.Facades;
using Ion.Engine.Plc;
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

    /// <summary>设备调试视图模型，从内存快照展示 PLC 与温控遥测。</summary>
    public class DebugViewModel : BindableBase
    {
        private readonly IHardwareFacade _hardwareFacade;
        private readonly IPlcSnapshotSource _plc;
        private readonly DispatcherTimer _timer;

        public DebugViewModel(IHardwareFacade hardwareFacade, IPlcSnapshotSource plc)
        {
            _hardwareFacade = hardwareFacade;
            _plc = plc;
            ReconnectCommand = new DelegateCommand(async () => await ReconnectAsync(), () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _timer.Tick += (_, _) => Refresh();
        }

        public ObservableCollection<DeviceStatusRow> Devices { get; } = [];

        public ObservableCollection<ChannelStatusRow> Channels { get; } = [];

        public DelegateCommand ReconnectCommand { get; }

        private string _plcStatus = "暂无快照";
        public string PlcStatus
        {
            get => _plcStatus;
            private set => SetProperty(ref _plcStatus, value);
        }

        private string _reconnectError = string.Empty;
        public string ReconnectError
        {
            get => _reconnectError;
            private set => SetProperty(ref _reconnectError, value);
        }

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

            PlcStatus = _plc.LatestSnapshot is { } plc
                ? $"更新 {plc.Timestamp.LocalDateTime:HH:mm:ss.fff}    急停输入 {(plc.IO.EmergencyStop ? 1 : 0)}    " +
                  $"运动初始化 {(plc.Interlocks.MotionInitialized ? 1 : 0)}    左升降轴位置 {plc.LeftElevator.ActualPosition:0.###}"
                : "暂无快照";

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
            else LastUpdate = "—";
        }

        private async Task ReconnectAsync()
        {
            if (IsBusy)
            {
                return;
            }

            IsBusy = true;
            ReconnectError = string.Empty;
            try
            {
                await _hardwareFacade.ReconnectAsync();
            }
            catch (Exception ex) { ReconnectError = $"重连失败：{ex.GetBaseException().Message}"; }
            finally
            {
                IsBusy = false;
                Refresh();
            }
        }
    }
}
