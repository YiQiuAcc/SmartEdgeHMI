using SmartEdgeHMI.Common;
using SmartEdgeHMI.Core.Domain.MachineState;
using SmartEdgeHMI.Core.Services;
using SmartEdgeHMI.Protocols.Parsers.Modbus;

namespace SmartEdgeHMI.Tests.Communication.Protocols;

/// <summary>FC03 响应回读: 5 寄存器遥测 + LED, 1 寄存器阈值, 旧固件短响应保持未知</summary>
public class ModbusReadbackTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public async Task 五寄存器响应_回读LED状态(int ledRaw, bool expected)
    {
        using var temp = new TempSettingsDirectory();
        var settings = temp.CreateSettingsService();
        var state = new DeviceStateContainer();
        using var parser = CreateParser(state, settings);

        await parser.OnDataReceivedAsync("COM_TEST", ModbusResponseBuilder.ReadResponse(253, 452, 1, 0, (ushort)ledRaw));

        Assert.True(await TestAsync.WaitUntilAsync(() => state.LatestLedOn is not null, TimeSpan.FromSeconds(3)));
        Assert.Equal(expected, state.LatestLedOn);
        Assert.Equal(25.3, state.LatestTemperature.Celsius, precision: 1);
        Assert.Equal(45.2, state.LatestHumidity.Percent, precision: 1);
    }

    [Fact]
    public async Task 四寄存器响应_保持LED与阈值未知()
    {
        using var temp = new TempSettingsDirectory();
        var settings = temp.CreateSettingsService();
        var state = new DeviceStateContainer();
        using var parser = CreateParser(state, settings);

        await parser.OnDataReceivedAsync("COM_TEST", ModbusResponseBuilder.ReadResponse(253, 452, 1, 0));

        Assert.True(await TestAsync.WaitUntilAsync(() => state.LatestTemperature.Celsius > 25.0, TimeSpan.FromSeconds(3)));
        Assert.Null(state.LatestLedOn);
        Assert.Null(state.LatestDeviceThreshold);
    }

    [Fact]
    public async Task 单寄存器响应_回读阈值()
    {
        using var temp = new TempSettingsDirectory();
        var settings = temp.CreateSettingsService();
        var state = new DeviceStateContainer();
        using var parser = CreateParser(state, settings);

        // 600 = 60.0 °C, 与遥测帧的 5 寄存器长度区分
        await parser.OnDataReceivedAsync("COM_TEST", ModbusResponseBuilder.ReadResponse(600));

        Assert.True(await TestAsync.WaitUntilAsync(
            () => state.LatestDeviceThreshold.HasValue, TimeSpan.FromSeconds(3)));
        Assert.Equal(60.0, state.LatestDeviceThreshold!.Value.Celsius, precision: 1);

        // 单寄存器响应只更新阈值, 不应污染遥测
        Assert.Equal(25.0, state.LatestTemperature.Celsius, precision: 1);
    }

    private static ModbusProtocolParser CreateParser(IDeviceStateContainer state, ISettingsService settings)
        => new(new NoopTransport(), new FakeProtocolConfig(CommunicationProtocol.Modbus),
            state, new AlarmStateMachine(settings), settings);
}
