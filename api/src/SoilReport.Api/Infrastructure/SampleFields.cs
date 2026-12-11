using System.Text.Json;
using SoilReport.Application;

namespace SoilReport.Api.Infrastructure;

/// <summary>Synthetic example requests shipped with the API (file name without extension is the key). Loaded once at startup.</summary>
public sealed class SampleFields
{
    private readonly IReadOnlyDictionary<string, ReportRequest> _byName;

    public SampleFields(string directory)
    {
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException($"Sample fields directory not found: {directory}");
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        _byName = Directory.GetFiles(directory, "*.json").ToDictionary(
            f => Path.GetFileNameWithoutExtension(f),
            f => JsonSerializer.Deserialize<ReportRequest>(File.ReadAllText(f), options)
                ?? throw new InvalidOperationException($"Sample field '{f}' is empty."),
            StringComparer.OrdinalIgnoreCase);
        if (_byName.Count == 0) throw new InvalidOperationException($"No sample fields found in {directory}.");
    }

    public bool TryGet(string name, out ReportRequest request) => _byName.TryGetValue(name, out request!);
}
