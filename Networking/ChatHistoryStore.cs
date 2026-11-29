using System.Text;
using System.Text.Json;

namespace YMH219_ChatApp.Networking;

public sealed class ChatHistoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    public ChatHistoryStore(string? filePath = null)
    {
        var defaultDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YMH219-ChatApp");

        FilePath = Path.GetFullPath(filePath ?? Path.Combine(defaultDirectory, "chat-history.jsonl"));
    }

    public string FilePath { get; }

    public async Task AppendAsync(ChatMessageEventArgs message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        await _writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var entry = new ChatHistoryEntry(message.Timestamp, message.UserName, message.Text, message.IsSystem);
            var json = JsonSerializer.Serialize(entry, JsonOptions);
            await File.AppendAllTextAsync(
                FilePath,
                json + Environment.NewLine,
                new UTF8Encoding(false),
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeGate.Release();
        }
    }

    private sealed record ChatHistoryEntry(DateTimeOffset Timestamp, string UserName, string Text, bool IsSystem);
}
