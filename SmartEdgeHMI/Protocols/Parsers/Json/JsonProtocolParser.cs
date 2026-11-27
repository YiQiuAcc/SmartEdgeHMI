using System.Buffers;
using System.Collections.Concurrent;
using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using Serilog;
using SmartEdgeHMI.Common;
using SmartEdgeHMI.Core.Domain.MachineState;
using SmartEdgeHMI.Models.Dtos;
using SmartEdgeHMI.Models.Messages;
using SmartEdgeHMI.Utils;

namespace SmartEdgeHMI.Protocols.Parsers.Json;

/// <summary>JSON 行协议解析器: 按行切分 UTF-8 报文, 反序列化为 <see cref="TelemetryPayload"/></summary>
/// <remarks>
/// 报文以 <c>\n</c> 分隔(容忍行尾 <c>\r</c>), 单行即一条遥测。每个端口一条 <see cref="Pipe"/>,
/// 读循环只负责写管道, 切行与反序列化在独立任务上执行, 避免解析耗时阻塞串口读取。
/// 单行解析失败只记日志并丢弃该行, 不影响后续报文。
/// </remarks>
public class JsonProtocolParser(IDeviceStateContainer deviceState) : IProtocolParser
{
    private readonly ConcurrentDictionary<string, PortPipeState> _pipes = new();
    private bool _disposed;

    public string Key => "JSON";

    public async ValueTask OnDataReceivedAsync(string portName, ReadOnlyMemory<byte> data)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (data.Length == 0) return;

        var state = _pipes.GetOrAdd(portName, key =>
        {
            var s = new PortPipeState();
            // 消费任务不绑定调用方 Token, 端口断开由 OnDeviceStateChanged 通过 ps.Cts 结束
            s.ProcessingTask = Task.Run(() => ProcessPipeLoopAsync(key, s))
                .ObserveAndLogAsync($"[JSON] {key} 管道处理任务");
            return s;
        });

        await state.Pipe.Writer.WriteAsync(data);
    }

    public void OnDeviceStateChanged(string portName, ConnectionState state)
    {
        if (_disposed) return;

        if ((state == ConnectionState.Disconnected || state == ConnectionState.Error)
            && _pipes.TryRemove(portName, out var ps))
        {
            ps.Pipe.Writer.Complete();
            ps.Cts.Cancel();
            ps.Dispose();
        }
    }

    private async Task ProcessPipeLoopAsync(string portName, PortPipeState ps)
    {
        var pipe = ps.Pipe;
        var ct = ps.Cts.Token;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                ReadResult result = await pipe.Reader.ReadAsync(ct);
                DrainBuffer(result.Buffer, pipe.Reader, portName);
                if (result.IsCompleted) break;
            }
        }
        catch (OperationCanceledException)
        {
            // 端口断开或 Dispose 时由 ps.Cts 取消
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[JSON] {Port} 管道处理循环异常退出", portName);
        }
        finally
        {
            await pipe.Reader.CompleteAsync();
            _pipes.TryRemove(portName, out _);
        }
    }

    private void DrainBuffer(ReadOnlySequence<byte> buffer, PipeReader reader, string portName)
    {
        var seqReader = new SequenceReader<byte>(buffer);
        while (seqReader.TryReadTo(out ReadOnlySequence<byte> line, (byte)'\n'))
        {
            ProcessLine(portName, line);
        }
        // 消费到最后一个换行, 但未读部分保留在管道中, 半个报文保留到后续读入时补齐, 不会被截断丢弃
        reader.AdvanceTo(seqReader.Position, buffer.End);
    }

    private void ProcessLine(string portName, ReadOnlySequence<byte> line)
    {
        byte[]? rented = null;
        try
        {
            ReadOnlySpan<byte> span;
            if (line.IsSingleSegment)
            {
                span = line.FirstSpan;
            }
            else
            {
                rented = ArrayPool<byte>.Shared.Rent((int)line.Length);
                line.CopyTo(rented);
                span = rented.AsSpan(0, (int)line.Length);
            }

            if (span.Length > 0 && span[^1] == (byte)'\r')
                span = span[..^1];

            if (span.Length > 0)
            {
                try
                {
                    var payload = JsonSerializer.Deserialize<TelemetryPayload>(span);
                    if (payload != null)
                    {
                        deviceState.UpdateTelemetry(portName, payload.Temperature,
                            payload.Humidity, payload.StatusCode, payload.ErrorCode, payload.QualityCode);

                        if (payload.Led is int led)
                            deviceState.UpdateLedState(led != 0);
                    }
                }
                catch (JsonException ex)
                {
                    string errorJson = Encoding.UTF8.GetString(span);
                    Log.Warning(ex, "串口 {PortName} 收到无效的 JSON 数据: {RawData}", portName, errorJson);
                }
            }
        }
        finally
        {
            if (rented != null) ArrayPool<byte>.Shared.Return(rented);
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            foreach (string portName in _pipes.Keys.ToList())
            {
                if (_pipes.TryRemove(portName, out var ps))
                {
                    try
                    {
                        ps.Pipe.Writer.Complete();
                        ps.Cts.Cancel();
                        ps.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Log.Warning(ex, "释放 JSON 协议管道 {Port} 时发生异常", portName);
                    }
                }
            }
            _pipes.Clear();
        }
        _disposed = true;
    }

    private sealed class PortPipeState : IDisposable
    {
        public Pipe Pipe { get; }
        public CancellationTokenSource Cts { get; }
        public Task ProcessingTask { get; set; } = Task.CompletedTask;

        public PortPipeState()
        {
            // pauseWriterThreshold: 0 表示不因缓冲量暂停写入, 即不做背压;
            // 串口速率远低于解析速度时无影响, 若后续接入高速链路需改为限定容量并处理等待
            Pipe = new Pipe(new PipeOptions(
                pool: MemoryPool<byte>.Shared,
                pauseWriterThreshold: 0,
                resumeWriterThreshold: 0,
                minimumSegmentSize: AppConstants.PipeMinimumSegmentSize,
                useSynchronizationContext: false
            ));
            Cts = new CancellationTokenSource();
        }

        public void Dispose()
        {
            Cts.Cancel();
            Cts.Dispose();
        }
    }
}
