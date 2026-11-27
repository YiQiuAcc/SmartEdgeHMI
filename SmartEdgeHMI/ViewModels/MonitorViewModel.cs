using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Serilog;
using SmartEdgeHMI.Common;
using SmartEdgeHMI.Core.Domain.MachineState;
using SmartEdgeHMI.Core.Services;
using SmartEdgeHMI.Data.Entities;
using SmartEdgeHMI.Data.Repositories;
using SmartEdgeHMI.Models.Dtos;
using SmartEdgeHMI.Models.Messages;
using SmartEdgeHMI.Protocols;
using SmartEdgeHMI.Protocols.Transports;
using SmartEdgeHMI.Utils;

namespace SmartEdgeHMI.ViewModels;

/// <summary>监控页视图模型: 遥测写入数据库、报警评估与阈值下发的中转站</summary>
/// <remarks>
/// 数据处理链路由 <see cref="Receive"/> 触发, 实际执行发生在串口读线程上,
/// 遥测写入数据库, 交给报警状态机, 新报警则写入数据库并广播。因此这里的成员不能假设自己运行在 UI 线程,
/// 需要更新绑定集合时必须显式切回 UI 线程。
/// </remarks>
public partial class MonitorViewModel : ViewModelBase,
    IRecipient<DeviceTelemetry>
{
    private readonly ISettingsService _settingsService;
    private readonly IDeviceCommunicationCoordinator _coordinator;
    private readonly IAlarmStateMachine _alarmStateMachine;
    private readonly ITelemetryRepository _telemetryRepo;
    private readonly IAlarmRepository _alarmRepo;
    private readonly IDeviceStateContainer _deviceState;
    private readonly ITransportService _transport;

    private CancellationTokenSource? _saveThresholdCts;
    private bool _isInitializing;

    public double CurrentTemperature => _deviceState.LatestTemperature.Celsius;

    /// <summary>设备回读的板载 LED 状态; null 表示设备尚未提供回读值</summary>
    public bool? IsLedOn => _deviceState.LatestLedOn;

    /// <summary>设备侧回读的报警阈值; null 表示设备不支持回读或尚未读到</summary>
    public double? DeviceThresholdCelsius => _deviceState.LatestDeviceThreshold?.Celsius;

    [ObservableProperty]
    private double _alarmThreshold = 50.0;

    [ObservableProperty]
    private bool _hasPendingAlarms;

    public MonitorViewModel(
        ISettingsService settingsService,
        IDeviceCommunicationCoordinator coordinator,
        IAlarmStateMachine alarmStateMachine,
        ITelemetryRepository telemetryRepo,
        IAlarmRepository alarmRepo,
        IDeviceStateContainer deviceState,
        ITransportService transport)
    {
        _settingsService = settingsService;
        _coordinator = coordinator;
        _alarmStateMachine = alarmStateMachine;
        _telemetryRepo = telemetryRepo;
        _alarmRepo = alarmRepo;
        _deviceState = deviceState;
        _transport = transport;

        _deviceState.PropertyChanged += OnDeviceStatePropertyChanged;
        _alarmStateMachine.AlarmStatesChanged += OnAlarmStatesChanged;
        _transport.StateChanged += OnSerialPortStateChanged;

        WeakReferenceMessenger.Default.RegisterAll(this);
        LoadSavedThreshold();
    }

    private void OnSerialPortStateChanged(string portName, ConnectionState state)
    {
        _deviceState.UpdateConnectionState(portName, state);

        // 设备侧阈值只保存在 RAM 中, 掉电重启即丢失, 每次连接建立后都重新下发界面当前值
        if (state == ConnectionState.Connected)
            _ = SaveThresholdSafeAsync(AlarmThreshold);
    }

    private void OnDeviceStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(IDeviceStateContainer.LatestTemperature):
                OnPropertyChanged(nameof(CurrentTemperature));
                _ = OnNewTelemetryAsync();
                break;
            case nameof(IDeviceStateContainer.LatestLedOn):
                OnPropertyChanged(nameof(IsLedOn));
                break;
            case nameof(IDeviceStateContainer.LatestDeviceThreshold):
                OnPropertyChanged(nameof(DeviceThresholdCelsius));
                break;
        }
    }

    private async Task OnNewTelemetryAsync()
    {
        try
        {
            var record = new SensorReadingRecord
            {
                DeviceId = AppConstants.DefaultDeviceName,
                Timestamp = DateTime.Now,
                Temperature = _deviceState.LatestTemperature,
                Humidity = _deviceState.LatestHumidity,
                StatusCode = _deviceState.LatestDeviceStatus,
                ErrorCode = _deviceState.LatestErrorCode,
                QualityCode = _deviceState.LatestQuality
            };
            // 读线程不等待, 仓储内部是异步入队, 队列满时该任务会在后台等待, 数据不会丢失
            _ = _telemetryRepo.SaveTelemetryAsync(record);

            var payload = new TelemetryPayload
            {
                DeviceId = AppConstants.DefaultDeviceName,
                Temperature = _deviceState.LatestTemperature,
                Humidity = _deviceState.LatestHumidity,
                StatusCode = _deviceState.LatestDeviceStatus,
                ErrorCode = _deviceState.LatestErrorCode,
                QualityCode = _deviceState.LatestQuality
            };

            var alarmRecord = _alarmStateMachine.Evaluate(payload);
            if (alarmRecord is not null)
                _ = HandleNewAlarmAsync(alarmRecord).ObserveAndLogAsync("处理新报警");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "处理新遥测数据异常");
        }
    }

    public void Receive(DeviceTelemetry message)
    {
        var payload = message.Payload;
        _deviceState.UpdateTelemetry(message.PortName, payload.Temperature,
            payload.Humidity, payload.StatusCode, payload.ErrorCode, payload.QualityCode);
    }

    private void OnAlarmStatesChanged()
    {
        HasPendingAlarms = _alarmStateMachine.PendingAlarms.Count > 0;
        _deviceState.UpdateActiveAlarms(_alarmStateMachine.ActiveAlarms);
        _ = SyncAlarmStatesToDbAsync();
    }

    private async Task SyncAlarmStatesToDbAsync()
    {
        try
        {
            await _alarmRepo.UpdateAlarmStatesAsync(_alarmStateMachine.PendingAlarms);
            // 同步任务的 SQLite 调用同步完成, 但事件窗口内 NORMAL 记录仍会短暂存在,
            // 用非 NORMAL 过滤保证刚恢复的记录不会使待确认按钮可见
            HasPendingAlarms = _alarmStateMachine.PendingAlarms.Any(a => a.State != AlarmState.NORMAL);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "同步报警状态到数据库失败");
        }
    }

    private void LoadSavedThreshold()
    {
        try
        {
            double threshold = _settingsService.Current.Hardware.DefaultThreshold;
            // 初始化赋值不触发防抖保存
            _isInitializing = true;
            AlarmThreshold = threshold;
            _isInitializing = false;
        }
        catch (Exception ex)
        {
            _isInitializing = false;
            Log.Error(ex, "加载保存的阈值配置时发生错误");
        }
    }

    private async Task<long> HandleNewAlarmAsync(AlarmRecord alarmRecord)
    {
        _deviceState.UpdateActiveAlarms(_alarmStateMachine.ActiveAlarms);

        long id = await _alarmRepo.SaveAlarmRecordAsync(alarmRecord);
        alarmRecord.Id = id;

        WeakReferenceMessenger.Default.Send(new AlarmRecorded(alarmRecord));
        HasPendingAlarms = true;

        Log.Warning("报警触发: {DeviceId}, 错误码: {AlarmCode}, Id: {Id}, 触发值: {Value}",
            alarmRecord.DeviceId, alarmRecord.AlarmCode, id, alarmRecord.TriggerValue);

        return id;
    }

    partial void OnAlarmThresholdChanged(double value)
    {
        if (_isInitializing) return;
        _ = DebounceSaveThreshold(value);
    }

    private async Task DebounceSaveThreshold(double value)
    {
        if (_saveThresholdCts != null)
        {
            await _saveThresholdCts.CancelAsync();
            _saveThresholdCts.Dispose();
        }
        _saveThresholdCts = new CancellationTokenSource();
        var token = _saveThresholdCts.Token;

        try
        {
            await Task.Delay(AppConstants.SettingsSaveDebounceMs, token);
            await SaveThresholdAsync(value, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // 新的输入取代本次防抖, 正常路径
        }
        catch (Exception ex)
        {
            Log.Error(ex, "阈值防抖保存失败");
        }
    }

    private async Task SaveThresholdSafeAsync(double value)
    {
        try
        {
            await SaveThresholdAsync(value, CancellationToken.None);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "设备连接后自动下发阈值配置失败");
        }
    }

    private async Task SaveThresholdAsync(double value, CancellationToken token)
    {
        _settingsService.Current.Hardware.DefaultThreshold = value;
        await _settingsService.SaveAsync(token);
        await _coordinator.SendThresholdAsync(value);
    }

    [RelayCommand]
    private void AcknowledgeAllAlarms()
    {
        _alarmStateMachine.AcknowledgeAll();
    }

    [RelayCommand]
    private async Task ResetDeviceAsync()
    {
        await _coordinator.ResetDeviceAsync();
    }

    [RelayCommand]
    private async Task ToggleLedAsync()
    {
        // 未知状态按熄灭处理, 首次点击即点亮
        bool target = !(_deviceState.LatestLedOn ?? false);
        await _coordinator.SetLedAsync(target);
    }
}
