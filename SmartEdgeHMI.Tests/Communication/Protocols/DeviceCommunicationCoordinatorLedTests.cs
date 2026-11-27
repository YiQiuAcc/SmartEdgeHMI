using Microsoft.Extensions.DependencyInjection;
using SmartEdgeHMI.Common;
using SmartEdgeHMI.Core.Domain.MachineState;
using SmartEdgeHMI.Protocols;
using SmartEdgeHMI.Protocols.Parsers;
using SmartEdgeHMI.Protocols.Parsers.Modbus;

namespace SmartEdgeHMI.Tests.Communication.Protocols;

/// <summary>协调器 LED 指令: JSON 走 action=6 + parameters, Modbus 走 FC06 寄存器 4</summary>
public class DeviceCommunicationCoordinatorLedTests
{
    [Fact]
    public async Task Modbus模式_写LED寄存器4()
    {
        using var temp = new TempSettingsDirectory();
        var settings = temp.CreateSettingsService();
        var transport = new CapturingTransport();
        var config = new FakeProtocolConfig(CommunicationProtocol.Modbus);
        var state = new DeviceStateContainer();
        using var parser = new ModbusProtocolParser(transport, config, state, new AlarmStateMachine(settings), settings);

        var services = new ServiceCollection();
        services.AddKeyedSingleton<IProtocolParser>("Modbus", parser);
        using var provider = services.BuildServiceProvider();
        var coordinator = new DeviceCommunicationCoordinator(provider, transport, config);

        await coordinator.SetLedAsync(true);

        byte[] frame = Assert.Single(transport.ByteWrites);
        Assert.Equal(new byte[] { 0x01, 0x06, 0x00, 0x04, 0x00, 0x01 }, frame[..6]);
    }

    [Fact]
    public async Task Json模式_发送SetLed动作()
    {
        var transport = new CapturingTransport();
        var config = new FakeProtocolConfig(CommunicationProtocol.JSON);
        using var provider = new ServiceCollection().BuildServiceProvider();
        var coordinator = new DeviceCommunicationCoordinator(provider, transport, config);

        await coordinator.SetLedAsync(false);

        string json = Assert.Single(transport.TextWrites);
        Assert.Contains("\"action\":6", json);
        Assert.Contains("\"parameters\":0", json);
    }
}
