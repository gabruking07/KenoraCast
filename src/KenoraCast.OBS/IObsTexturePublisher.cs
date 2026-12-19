namespace KenoraCast.OBS;

/// <summary>Boundary for an OBS source plugin using a shared D3D11 texture (no Display Capture).</summary>
public interface IObsTexturePublisher : IAsyncDisposable
{
    Task PublishAsync(nint textureHandle, int width, int height, CancellationToken cancellationToken);
}
