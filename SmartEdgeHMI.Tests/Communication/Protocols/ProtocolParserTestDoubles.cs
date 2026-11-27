using System.Buffers.Binary;
using System.ComponentModel;
using Microsoft.Extensions.Configuration;
using SmartEdgeHMI.Common;
using SmartEdgeHMI.Core.Services;
using SmartEdgeHMI.Models.Messages;
using SmartEdgeHMI.Protocols;
using SmartEdgeHMI.Protocols.Parsers.Modbus;
using SmartEdgeHMI.Protocols.Transports;

namespace SmartEdgeHMI.Tests.Communication.Protocols;

/// <summary>协议层测试共用的假传输、假配置与临时设置目录</summary>
internal sealed class FakeProtocolConfig(CommunicationProtocol protocol) : IProtocolConfig
{
#pragma warning disable CS0067
    public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore CS0067

    public CommunicationProtocol SelectedProtocol => protocol;
    public IEnumerable<string> ConnectedPorts => ["COM_TEST"];
    public string? SelectedPort => "COM_TEST";
    public byte SlaveAddress => 1;
}

/// <summary>记录写入内容的传输层替身, 供协调器用例断言报文</summary>
internal sealed class CapturingTransport : ITransportService
{
#pragma warning disable CS0067
    public event Action<string, ConnectionState>? StateChanged;
#pragma warning restore CS0067

    public List<byte[]> ByteWrites { get; } = [];
    public List<string> TextWrites { get; } = [];

    public Task WriteBytesAsync(string endpoint, byte[] data, int length)
    {
        ByteWrites.Add(data.AsSpan(0, length).ToArray());
        return Task.CompletedTask;
    }

    public Task WriteStringAsync(string endpoint, string text)
    {
        TextWrites.Add(text);
        return Task.CompletedTask;
    }
}

/// <summary>不关心写入内容的传输层替身</summary>
internal sealed class NoopTransport : ITransportService
{
#pragma warning disable CS0067
    public event Action<string, ConnectionState>? StateChanged;
#pragma warning restore CS0067

    public Task WriteBytesAsync(string endpoint, byte[] data, int length) => Task.CompletedTask;
    public Task WriteStringAsync(string endpoint, string text) => Task.CompletedTask;
}

/// <summary>在临时目录中创建真实 SettingsService, 用例结束删除目录</summary>
internal sealed class TempSettingsDirectory : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "SmartEdgeHMI.Tests", Guid.NewGuid().ToString("N"));

    public SettingsService CreateSettingsService()
        => new(new ConfigurationBuilder().Build(), _directory);

    public void Dispose()
    {
        try { Directory.Delete(_directory, recursive: true); }
        catch (Exception) { }
    }
}

/// <summary>拼装 FC03 响应帧, CRC 由生产实现计算</summary>
internal static class ModbusResponseBuilder
{
    public static byte[] ReadResponse(params ushort[] registers)
    {
        byte[] frame = new byte[3 + (registers.Length * 2) + 2];
        frame[0] = 1;
        frame[1] = 0x03;
        frame[2] = (byte)(registers.Length * 2);
        for (int i = 0; i < registers.Length; i++)
            BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(3 + (i * 2), 2), registers[i]);

        ushort crc = ModbusProtocolParser.CalcCRC16(frame.AsSpan(0, frame.Length - 2));
        BinaryPrimitives.WriteUInt16LittleEndian(frame.AsSpan(frame.Length - 2, 2), crc);
        return frame;
    }
}

internal static class TestAsync
{
    public static async Task<bool> WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition()) return true;
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        return false;
    }
}
