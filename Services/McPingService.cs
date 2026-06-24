using System.Buffers.Binary;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace EchoCL.Services;

public interface IMcPingService : IDisposable
{
    Task<McPingResult?> PingAsync(CancellationToken cancellationToken = default);
    IPEndPoint Endpoint { get; }
    string Host { get; }
    int Timeout { get; }
}

public class McPingService : IMcPingService
{
    private readonly IPEndPoint _endpoint;
    private readonly string _host;
    private const int DefaultTimeout = 10000;
    private readonly int _timeout;
    private bool _disposed;

    public IPEndPoint Endpoint => _endpoint;
    public string Host => _host;
    public int Timeout => _timeout;

    public McPingService(IPEndPoint endpoint, int timeout = DefaultTimeout)
    {
        _endpoint = endpoint;
        _host = _endpoint.Address.ToString();
        _timeout = timeout;
    }

    public McPingService(string ip, int port = 25565, int timeout = DefaultTimeout)
    {
        _endpoint = IPAddress.TryParse(ip, out var ipAddress)
            ? new IPEndPoint(ipAddress, port)
            : new IPEndPoint(Dns.GetHostAddresses(ip).First(), port);
        _host = ip;
        _timeout = timeout;
    }

    public McPingService(string host, IPEndPoint endpoint, int timeout = DefaultTimeout)
    {
        _endpoint = endpoint;
        _host = host;
        _timeout = timeout;
    }

    public async Task<McPingResult?> PingAsync(CancellationToken cancellationToken = default)
    {
        using var so = new Socket(SocketType.Stream, ProtocolType.Tcp);
        using var timeoutCts = new CancellationTokenSource(_timeout);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            await so.ConnectAsync(_endpoint.Address, _endpoint.Port, linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }

        await using var stream = new NetworkStream(so, false);

        var handshakePacket = BuildHandshakePacket(_host, _endpoint.Port);
        var statusPacket = BuildStatusRequestPacket();

        byte[]? statusPayload;
        long latency = 0;
        try
        {
            await stream.WriteAsync(handshakePacket, linkedCts.Token);
            await stream.WriteAsync(statusPacket, linkedCts.Token);

            var pingTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var pingPacket = BuildPingRequestPacket(pingTimestamp);
            await stream.WriteAsync(pingPacket, linkedCts.Token);

            (statusPayload, latency) = await ReadStatusPayloadAsync(stream, linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            if (so.Connected) so.Shutdown(SocketShutdown.Both);
        }

        so.Close();

        if (statusPayload is null || statusPayload.Length == 0) return null;
        var retCtx = Encoding.UTF8.GetString(statusPayload);

        var retJson = JsonNode.Parse(retCtx) ?? throw new NullReferenceException("Invalid response");

        if (retJson["description"] is JsonObject descObj)
        {
            retJson["description"] = ConvertJNodeToMcString(descObj);
        }

        var response = JsonSerializer.Deserialize<McPingResult>(retJson);
        if (response?.Version is null) return null;

        response = response with
        {
            Latency = latency
        };

        return response;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private byte[] BuildHandshakePacket(string serverIp, int serverPort)
    {
        List<byte> handshake = [];
        handshake.AddRange(VarIntHelper.Encode(0));
        handshake.AddRange(VarIntHelper.Encode(772));
        var binaryIp = Encoding.UTF8.GetBytes(serverIp);
        handshake.AddRange(VarIntHelper.Encode((uint)binaryIp.Length));
        handshake.AddRange(binaryIp);
        var portBytes = BitConverter.GetBytes((ushort)serverPort);
        Array.Reverse(portBytes);
        handshake.AddRange(portBytes);
        handshake.AddRange(VarIntHelper.Encode(1));
        handshake.InsertRange(0, VarIntHelper.Encode((uint)handshake.Count));
        return handshake.ToArray();
    }

    private byte[] BuildStatusRequestPacket()
    {
        List<byte> statusRequest = [];
        statusRequest.AddRange(VarIntHelper.Encode(1));
        statusRequest.AddRange(VarIntHelper.Encode(0));
        return statusRequest.ToArray();
    }

    private byte[] BuildPingRequestPacket(long timestamp)
    {
        List<byte> pingRequest = [];
        pingRequest.AddRange(VarIntHelper.Encode(9));
        pingRequest.AddRange(VarIntHelper.Encode(1));
        var timestampBytes = BitConverter.GetBytes(timestamp);
        Array.Reverse(timestampBytes);
        pingRequest.AddRange(timestampBytes);
        return pingRequest.ToArray();
    }

    private async Task<(byte[] StatusPayload, long Latency)> ReadStatusPayloadAsync(Stream stream, CancellationToken cancellationToken)
    {
        byte[]? statusPayload = null;
        long? latency = null;

        while (statusPayload is null || latency is null)
        {
            var packetLength = checked((int)await VarIntHelper.ReadFromStreamAsync(stream, cancellationToken));
            if (packetLength <= 0) throw new InvalidDataException("Empty packet");

            var packetData = await ReadExactAsync(stream, packetLength, cancellationToken);
            using var packetStream = new MemoryStream(packetData, writable: false);
            var packetId = checked((int)await VarIntHelper.ReadFromStreamAsync(packetStream, cancellationToken));

            switch (packetId)
            {
                case 0:
                    var jsonLength = checked((int)await VarIntHelper.ReadFromStreamAsync(packetStream, cancellationToken));
                    statusPayload = await ReadExactAsync(packetStream, jsonLength, cancellationToken);
                    break;
                case 1:
                    var pongData = await ReadExactAsync(packetStream, 8, cancellationToken);
                    latency = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - ReadInt64BigEndian(pongData);
                    break;
            }
        }

        return (statusPayload, latency.Value);
    }

    private static long ReadInt64BigEndian(byte[] data)
    {
        return data.Length != 8
            ? throw new ArgumentException("Invalid pong data length")
            : BinaryPrimitives.ReadInt64BigEndian(data);
    }

    private static async Task<byte[]> ReadExactAsync(Stream stream, int length, CancellationToken cancellationToken)
    {
        var buffer = new byte[length];
        await stream.ReadExactlyAsync(buffer, cancellationToken);
        return buffer;
    }

    private static string ConvertJNodeToMcString(JsonNode? jsonNode)
    {
        if (jsonNode is null) return string.Empty;
        StringBuilder result = new();
        Stack<JsonNode> stack = new();
        stack.Push(jsonNode);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            switch (current.GetValueKind())
            {
                case JsonValueKind.Object:
                    {
                        var obj = current.AsObject();
                        if (obj.TryGetPropertyValue("extra", out var extraNode) && extraNode is JsonArray extraArray)
                            for (var i = extraArray.Count - 1; i >= 0; i--)
                                if (extraArray[i] is not null)
                                    stack.Push(extraArray[i]!);

                        if (obj.TryGetPropertyValue("text", out _))
                        {
                            var formatCode = GetTextStyleString(
                                obj["color"]?.ToString() ?? string.Empty,
                                bool.TryParse(obj["bold"]?.ToString(), out var bold) && bold,
                                bool.TryParse(obj["obfuscated"]?.ToString(), out var obfuscated) && obfuscated,
                                bool.TryParse(obj["strikethrough"]?.ToString(), out var strikethrough) && strikethrough,
                                bool.TryParse(obj["underline"]?.ToString(), out var underline) && underline,
                                bool.TryParse(obj["italic"]?.ToString(), out var italic) && italic
                            );
                            result.Append($"{formatCode}{obj["text"] ?? string.Empty}");
                        }
                        break;
                    }
                case JsonValueKind.String:
                    result.Append(current);
                    break;
                case JsonValueKind.Array:
                    {
                        var jArr = current.AsArray();
                        for (var i = jArr.Count - 1; i >= 0; i--)
                            if (jArr[i] is not null)
                                stack.Push(jArr[i]!);
                        break;
                    }
            }
        }

        return result.ToString();
    }

    private static readonly Dictionary<string, string> ColorMap = new()
    {
        ["black"] = "0", ["dark_blue"] = "1", ["dark_green"] = "2", ["dark_aqua"] = "3",
        ["dark_red"] = "4", ["dark_purple"] = "5", ["gold"] = "6", ["gray"] = "7",
        ["dark_gray"] = "8", ["blue"] = "9", ["green"] = "a", ["aqua"] = "b",
        ["red"] = "c", ["light_purple"] = "d", ["yellow"] = "e", ["white"] = "f"
    };

    private static string GetTextStyleString(string color, bool bold = false, bool obfuscated = false,
        bool strikethrough = false, bool underline = false, bool italic = false)
    {
        var sb = new StringBuilder();
        if (ColorMap.TryGetValue(color, out var colorCode)) sb.Append($"§{colorCode}");
        if (bold) sb.Append("§l");
        if (italic) sb.Append("§o");
        if (underline) sb.Append("§n");
        if (strikethrough) sb.Append("§m");
        if (color.StartsWith('#')) sb.Append(color);
        return sb.ToString();
    }
}

public static class VarIntHelper
{
    public static byte[] Encode(ulong value)
    {
        using var stream = new MemoryStream();
        do
        {
            var temp = (byte)(value & 0x7F);
            value >>= 7;
            if (value != 0)
                temp |= 0x80;
            stream.WriteByte(temp);
        } while (value != 0);
        return stream.ToArray();
    }

    public static byte[] Encode(uint value) => Encode((ulong)value);

    public static async Task<ulong> ReadFromStreamAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ulong result = 0;
        var shift = 0;
        var bytesRead = 0;
        const int maxBytes = 10;
        var buffer = new byte[1];
        while (true)
        {
            var readLength = await stream.ReadAsync(buffer, 0, 1, cancellationToken);
            if (readLength == 0)
                throw new EndOfStreamException();

            var b = buffer[0];
            bytesRead++;

            if (bytesRead > maxBytes)
                throw new FormatException("VarInt exceeds maximum length");

            result |= (ulong)(b & 0x7F) << shift;

            if ((b & 0x80) == 0)
                return result;

            shift += 7;
        }
    }
}

public record McPingVersionResult(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("protocol")] int Protocol);

public record McPingPlayerResult(
    [property: JsonPropertyName("max")] int Max,
    [property: JsonPropertyName("online")] int Online);

public record McPingResult(
    [property: JsonPropertyName("version")] McPingVersionResult? Version,
    [property: JsonPropertyName("players")] McPingPlayerResult? Players,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("favicon")] string? Favicon,
    [property: JsonPropertyName("latency")] long Latency);
