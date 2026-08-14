using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

public class QrzLogbookService
{
    private static readonly HttpClient _client;
    private const string QrzApiUrl = "https://logbook.qrz.com/api";

    static QrzLogbookService()
    {
        _client = new HttpClient
        {
            // Don't let a stalled QRZ endpoint hang the UI action for the default ~100s.
            Timeout = TimeSpan.FromSeconds(20)
        };

        // QRZ requires an identifiable User-Agent: ApplicationName/Version (Callsign).
        // TODO: substitute the operator's configured callsign for "FT891" once station
        // settings expose it.
        _client.DefaultRequestHeaders.UserAgent.ParseAdd("FT891Controller/1.0 (FT891)");
    }

    /// <summary>
    /// Pushes a single QSO log entry to QRZ.com.
    /// </summary>
    /// <param name="apiKey">Your unique QRZ Logbook API Key</param>
    /// <param name="adifData">The contact data in standard ADIF format</param>
    /// <returns>The raw XML string response from QRZ</returns>
    public async Task<string> PushLogEntryAsync(string apiKey, string adifData)
    {
        // Ensure the ADIF entry ends with the End of Record tag
        if (!adifData.EndsWith("<eor>", StringComparison.OrdinalIgnoreCase))
        {
            adifData += "<eor>";
        }

        // Construct the post parameters requested by QRZ
        var postData = new Dictionary<string, string>
        {
            { "KEY", apiKey },
            { "ACTION", "INSERT" },
            { "ADIF", adifData }
        };

        // Transport failures (network/DNS/timeout/non-2xx) propagate to the caller so
        // they aren't silently conflated with a normal API payload; the caller wraps
        // this in try/catch. On success we surface the QRZ RESULT rather than raw XML.
        var content = new FormUrlEncodedContent(postData);

        HttpResponseMessage response = await _client.PostAsync(QrzApiUrl, content);
        response.EnsureSuccessStatusCode();

        string body = await response.Content.ReadAsStringAsync();

        // QRZ replies look like "RESULT=OK&LOGID=12345678" or "RESULT=FAIL&REASON=...".
        if (body.IndexOf("RESULT=OK", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Uploaded OK";
        if (body.IndexOf("RESULT=FAIL", StringComparison.OrdinalIgnoreCase) >= 0 ||
            body.IndexOf("RESULT=AUTH", StringComparison.OrdinalIgnoreCase) >= 0)
            return $"QRZ rejected: {body}";

        return body;
    }
}