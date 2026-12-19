namespace PlantPulse.Application.Common.Interfaces;

public sealed record GeneratedApiKey(string PlainKey, string Hash, string Prefix);

/// <summary>
/// Creates device API keys and hashes incoming ones. Implemented in infrastructure so the
/// application layer never touches the crypto directly.
/// </summary>
public interface IApiKeyFactory
{
    GeneratedApiKey Create();

    string Hash(string plainKey);
}
