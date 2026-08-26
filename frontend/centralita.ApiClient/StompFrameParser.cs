using System.Text;

namespace Centralita.ApiClient.Realtime;

public sealed record StompFrame(string Command, IReadOnlyDictionary<string, string> Headers, string Body);

/// <summary>Parser incremental STOMP 1.2 independiente del transporte y de la UI.</summary>
public sealed class StompFrameParser(int maxFrameBytes = 1024 * 1024)
{
    private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();
    private readonly StringBuilder _buffer = new();
    private int _bufferedBytes;

    public IReadOnlyList<StompFrame> Append(ReadOnlySpan<byte> bytes)
    {
        _bufferedBytes += bytes.Length;
        if (_bufferedBytes > maxFrameBytes) throw new InvalidDataException("Frame STOMP demasiado grande.");
        Span<char> chars = bytes.Length <= 4096 ? stackalloc char[Encoding.UTF8.GetMaxCharCount(bytes.Length)] : new char[Encoding.UTF8.GetMaxCharCount(bytes.Length)];
        _decoder.Convert(bytes, chars, false, out _, out int used, out _);
        _buffer.Append(chars[..used]);
        List<StompFrame> frames = [];
        while (TryTake(out string? raw))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            frames.Add(Parse(raw));
        }
        return frames;
    }

    private bool TryTake(out string? raw)
    {
        for (int i = 0; i < _buffer.Length; i++)
            if (_buffer[i] == '\0') { raw = _buffer.ToString(0, i); _buffer.Remove(0, i + 1); _bufferedBytes = Encoding.UTF8.GetByteCount(_buffer.ToString()); return true; }
        raw = null; return false;
    }

    private static StompFrame Parse(string raw)
    {
        string normalized = raw.TrimStart('\r', '\n');
        int headerEnd = normalized.IndexOf("\n\n", StringComparison.Ordinal);
        int separatorLength = 2;
        if (headerEnd < 0) { headerEnd = normalized.IndexOf("\r\n\r\n", StringComparison.Ordinal); separatorLength = 4; }
        string head = headerEnd < 0 ? normalized : normalized[..headerEnd];
        string body = headerEnd < 0 ? string.Empty : normalized[(headerEnd + separatorLength)..];
        string[] lines = head.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length == 0 || string.IsNullOrWhiteSpace(lines[0])) throw new InvalidDataException("Frame STOMP sin comando.");
        Dictionary<string, string> headers = new(StringComparer.OrdinalIgnoreCase);
        foreach (string line in lines.Skip(1)) { int colon = line.IndexOf(':'); if (colon > 0) headers[Unescape(line[..colon])] = Unescape(line[(colon + 1)..]); }
        return new StompFrame(lines[0], headers, body);
    }

    private static string Unescape(string value) => value.Replace("\\r", "\r", StringComparison.Ordinal).Replace("\\n", "\n", StringComparison.Ordinal).Replace("\\c", ":", StringComparison.Ordinal).Replace("\\\\", "\\", StringComparison.Ordinal);
}
