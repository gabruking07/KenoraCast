namespace KenoraCast.Audio;

/// <summary>WASAPI output abstraction. Backend adapters provide decoded PCM frames without UI affinity.</summary>
public interface IAudioOutput : IAsyncDisposable
{
    Task StartAsync(string deviceId, CancellationToken cancellationToken);
    ValueTask WriteAsync(ReadOnlyMemory<byte> pcm, CancellationToken cancellationToken);
}
