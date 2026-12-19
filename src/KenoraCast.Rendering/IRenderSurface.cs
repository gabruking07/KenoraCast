namespace KenoraCast.Rendering;

/// <summary>Contract for a D3D11-backed presentation surface. Implementations must never block the UI thread.</summary>
public interface IRenderSurface : IAsyncDisposable
{
    Task PresentAsync(nint d3d11Texture, int width, int height, CancellationToken cancellationToken);
}
