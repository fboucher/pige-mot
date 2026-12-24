namespace PigeMot.Web.Data;

/// <summary>Reads data through Data API Builder's REST endpoint.</summary>
public class DataApiClient(HttpClient http)
{
    public async Task<string?> GetAppInfoAsync(string key, CancellationToken cancellationToken = default)
    {
        var response = await http.GetFromJsonAsync<DataApiResponse<AppInfo>>(
            $"AppInfo/key/{Uri.EscapeDataString(key)}", cancellationToken);
        return response?.Value.FirstOrDefault()?.Value;
    }

    private record DataApiResponse<T>(List<T> Value);

    private record AppInfo(string Key, string Value);
}
