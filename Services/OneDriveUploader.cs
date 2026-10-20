using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

namespace RestaurantERP.Services;

public class OneDriveUploader
{
    private readonly HttpClient _http;
    private readonly string? _apiBaseUrl;

    public OneDriveUploader(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _apiBaseUrl = configuration["OneDrive:ApiBaseUrl"]?.Trim().TrimEnd('/');
    }

    public string BuildFileName(int storeId, DateTime eodDate, string reportType, string originalFileName, int existingCount)
    {
        var extension = Path.GetExtension(originalFileName);
        var dateToken = eodDate.ToString("d-MMM-yyyy", CultureInfo.InvariantCulture);
        var stamp = DateTime.Now.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture);
        var reportName = FileToken(reportType);
        var suffix = existingCount == 0 ? string.Empty : (existingCount + 1).ToString(CultureInfo.InvariantCulture);
        return $"{storeId}/{dateToken}_{stamp}_{reportName}{suffix}{extension}";
    }

    private static string FileToken(string reportType)
    {
        var chars = reportType.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
        var token = new string(chars);
        while (token.Contains("__", StringComparison.Ordinal))
        {
            token = token.Replace("__", "_", StringComparison.Ordinal);
        }

        return token.Trim('_');
    }

    public async Task<string> UploadAsync(Stream fileStream, string contentType, string generatedFileName, CancellationToken cancellationToken = default)
    {
        var baseUrl = RequireBaseUrl();
        using var form = new MultipartFormDataContent();
        var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        form.Add(fileContent, "file", generatedFileName);
        form.Add(new StringContent("FileUpload"), "FileUrl");

        using var response = await _http.PostAsync($"{baseUrl}/api/OneDrive/upload", form, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"OneDrive upload failed ({(int)response.StatusCode}). {Trim(body)}");
        }

        var webUrl = ReadUrl(body);
        if (string.IsNullOrWhiteSpace(webUrl))
        {
            throw new InvalidOperationException("OneDrive upload did not return a file URL.");
        }

        return webUrl;
    }

    public async Task<(MemoryStream Content, string ContentType, string? FileName)> DownloadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var baseUrl = RequireBaseUrl();
        var url = $"{baseUrl}/api/OneDrive/download?filePath={Uri.EscapeDataString(filePath)}";
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"OneDrive download failed ({(int)response.StatusCode}). {Trim(error)}");
        }

        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"');
        var stream = new MemoryStream();
        await response.Content.CopyToAsync(stream, cancellationToken);
        stream.Position = 0;
        return (stream, contentType, fileName);
    }

    private string RequireBaseUrl()
    {
        if (string.IsNullOrWhiteSpace(_apiBaseUrl))
        {
            throw new InvalidOperationException("OneDrive:ApiBaseUrl is not configured.");
        }

        return _apiBaseUrl;
    }

    private static string? ReadUrl(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.String)
            {
                return doc.RootElement.GetString();
            }

            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var name in new[] { "webUrl", "fileUrl", "url", "fileName", "FileName" })
            {
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.String
                        && prop.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    {
                        var value = prop.Value.GetString();
                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            return value;
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
            return string.IsNullOrWhiteSpace(json) ? null : json.Trim();
        }

        return null;
    }

    private static string Trim(string value)
    {
        var text = value.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return text.Length <= 240 ? text : text[..240];
    }
}
