using System.Net;
using System.Text;
using System.Text.Json;
using MTKGOS.Application.AI;
using MTKGOS.Application.Catalog;
using MTKGOS.Infrastructure.AI;

internal static class AdvisorScenarios
{
    public static async Task<(int Passed, int Failed)> RunAsync()
    {
        var passed = 0;
        var failed = 0;
        var snapshot = StockAdviceSnapshot.Capture([Part("DEMO-A", 1, 5)]);
        const string key = "local-test-key-never-used-on-network";
        OpenAiAdvisorOptions Options(TimeSpan? timeout = null) => new()
        { ApiKey = key, Model = "test-model", Timeout = timeout ?? TimeSpan.FromSeconds(2) };

        await Scenario("AI veri kümesi yalnız kritik kayıtları, sayıları ve en fazla 30 satırı taşır", () =>
        {
            var parts = Enumerable.Range(1, 35).Select(i => Part($"P-{i:00}", 0, i)).Append(Part("NORMAL", 50, 2)).ToArray();
            var data = StockAdviceSnapshot.Capture(parts);
            Check(data.TotalParts == 36 && data.CriticalParts == 35 && data.Items.Count == 30);
            Check(data.Items[0].Code == "P-35" && data.Items[0].GapToThreshold == 35);
            Check(data.Items.All(x => x.Code != "NORMAL"));
            var encoded = JsonSerializer.Serialize(data);
            Check(!encoded.Contains("SalePrice") && !encoded.Contains("Category") && !encoded.Contains("CategoryId"));
            return Task.CompletedTask;
        });
        await Scenario("Responses HTTP sözleşmesi ve reasoning öncesindeki/sonrasındaki metinler doğru okunur", async () =>
        {
            using var handler = new FakeHandler(async (request, token) =>
            {
                Check(request.Method == HttpMethod.Post && request.RequestUri!.AbsoluteUri == OpenAiStockAdvisor.Endpoint);
                Check(request.Headers.Authorization?.Scheme == "Bearer" && request.Headers.Authorization.Parameter == key);
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                var root = json.RootElement;
                Check(root.GetProperty("model").GetString() == "test-model" && !root.GetProperty("store").GetBoolean());
                Check(root.GetProperty("max_output_tokens").GetInt32() == 1200);
                var data = JsonSerializer.Deserialize<StockAdviceSnapshot>(root.GetProperty("input").GetString()!)!;
                Check(data.Items.Single().Code == "DEMO-A" && data.Items.Single().Stock == 1);
                return Json("""{"status":"completed","model":"actual-model","output":[{"type":"reasoning","summary":[]},{"type":"message","content":[{"type":"output_text","text":"Birinci öneri."},{"type":"output_text","text":"İkinci öneri."}]}]}""");
            });
            using var http = new HttpClient(handler);
            var advice = await new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot);
            Check(advice.Text == "Birinci öneri." + Environment.NewLine + "İkinci öneri." && advice.Model == "actual-model");
            Check(handler.Calls == 1 && snapshot.Items.Single().Stock == 1);
        });
        await Scenario("Kullanıcının stok sorusu veriyle gönderilir; aşırı uzun soruda HTTP yapılmaz", async () =>
        {
            using var handler = new FakeHandler(async (request, token) =>
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                var data = JsonSerializer.Deserialize<StockAdviceSnapshot>(json.RootElement.GetProperty("input").GetString()!)!;
                Check(data.Question == "Hangi ürün öncelikli?" && data.Items.Count == 1);
                Check(json.RootElement.GetProperty("instructions").GetString()!.Contains("Düz metin"));
                return Json("""{"status":"completed","output":[{"type":"message","content":[{"type":"output_text","text":"REV-01 öncelikli."}]}]}""");
            });
            using var http = new HttpClient(handler);
            await new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot with { Question = "Hangi ürün öncelikli?" });
            await Reject(() => new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot with { Question = new string('x', 401) }));
            Check(handler.Calls == 1);
        });
        await Scenario("Kritik kayıt yoksa ağ isteği oluşmaz", async () =>
        {
            using var handler = new FakeHandler((_, _) => throw new InvalidOperationException("Ağ çağrılmamalı"));
            using var http = new HttpClient(handler);
            await Reject(() => new OpenAiStockAdvisor(http, Options()).AdviseAsync(StockAdviceSnapshot.Capture([])), "kritik");
            Check(handler.Calls == 0);
        });
        await Scenario("Anahtar eksikken ağ isteği oluşmaz", async () =>
        {
            using var handler = new FakeHandler((_, _) => throw new InvalidOperationException("Ağ çağrılmamalı"));
            using var http = new HttpClient(handler);
            await Reject(() => new OpenAiStockAdvisor(http, new OpenAiAdvisorOptions { ApiKey = "" }).AdviseAsync(snapshot), "OPENAI_API_KEY");
            Check(handler.Calls == 0);
        });
        foreach (var code in new[] { HttpStatusCode.BadRequest, HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden,
                     HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests, HttpStatusCode.InternalServerError })
            await Scenario($"HTTP {(int)code}: anlaşılır hata, gizli yanıtı göstermeme ve otomatik retry yapmama", async () =>
            {
                using var handler = new FakeHandler((_, _) => Task.FromResult(Json(key, code)));
                using var http = new HttpClient(handler);
                var error = await Reject(() => new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot));
                Check(!error.Contains(key) && handler.Calls == 1);
            });
        await Scenario("Bağlantı hatası anahtar veya ham hata metni sızdırmaz", async () =>
        {
            using var handler = new FakeHandler((_, _) => throw new HttpRequestException(key));
            using var http = new HttpClient(handler);
            var error = await Reject(() => new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot), "bağlanılamadı");
            Check(!error.Contains(key));
        });
        await Scenario("Bozuk JSON, boş metin ve tamamlanmamış yanıt başarılı öneri sayılmaz", async () =>
        {
            foreach (var payload in new[] { "not-json", "{}", """{"status":"completed","output":[]}""",
                         """{"status":"incomplete","output":[{"type":"message","content":[{"type":"output_text","text":"yarım öneri"}]}]}""" })
            {
                using var handler = new FakeHandler((_, _) => Task.FromResult(Json(payload)));
                using var http = new HttpClient(handler);
                await Reject(() => new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot));
            }
        });
        await Scenario("Zaman aşımı açıklayıcı hata verir", async () =>
        {
            using var handler = new FakeHandler(WaitUntilCanceled);
            using var http = new HttpClient(handler);
            await Reject(() => new OpenAiStockAdvisor(http, Options(TimeSpan.FromMilliseconds(30))).AdviseAsync(snapshot), "zaman aşımı");
            Check(handler.Calls == 1);
        });
        await Scenario("Kullanıcı iptali zaman aşımıyla karışmaz ve tekrar istek üretmez", async () =>
        {
            using var handler = new FakeHandler(WaitUntilCanceled);
            using var http = new HttpClient(handler);
            using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));
            try { await new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot, cancel.Token); }
            catch (OperationCanceledException) { Check(handler.Calls == 1); return; }
            throw new InvalidOperationException("İptal bekleniyordu.");
        });
        await Scenario("Önceden iptal edilmiş istekte HTTP başlatılmaz", async () =>
        {
            using var handler = new FakeHandler((_, _) => throw new InvalidOperationException("Ağ çağrılmamalı"));
            using var http = new HttpClient(handler);
            try { await new OpenAiStockAdvisor(http, Options()).AdviseAsync(snapshot, new CancellationToken(true)); }
            catch (OperationCanceledException) { Check(handler.Calls == 0); return; }
            throw new InvalidOperationException("İptal bekleniyordu.");
        });
        return (passed, failed);

        async Task Scenario(string title, Func<Task> test)
        {
            try { await test(); passed++; Console.WriteLine($"PASS: {title}"); }
            catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL: {title}: {ex}"); }
        }
    }

    private static PartRow Part(string code, int stock, int threshold) => new(Guid.NewGuid(), code, "Deneme parçası",
        Guid.NewGuid(), "Gönderilmeyen kategori", 999.99m, stock, threshold);
    private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) => new(code)
    { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    private static async Task<HttpResponseMessage> WaitUntilCanceled(HttpRequestMessage _, CancellationToken token)
    { await Task.Delay(Timeout.Infinite, token); throw new InvalidOperationException("İptal bekleniyordu."); }
    private static async Task<string> Reject(Func<Task> test, string? expected = null)
    {
        try { await test(); }
        catch (StockAdvisorException ex)
        {
            Check(expected is null || ex.Message.Contains(expected, StringComparison.OrdinalIgnoreCase));
            return ex.Message;
        }
        throw new InvalidOperationException("AI hatası bekleniyordu.");
    }
    private static void Check(bool value)
    { if (!value) throw new InvalidOperationException("Beklenen AI durumu oluşmadı."); }
    private sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        { Calls++; return send(request, token); }
    }
}
