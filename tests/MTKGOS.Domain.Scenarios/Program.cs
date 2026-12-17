using MTKGOS.Domain.Entities;
using MTKGOS.Domain.Exceptions;

// Harici paket gerektirmeyen iş kuralı senaryoları; başarısızlıkta çıkış kodu sıfır olmaz.
var cases = new (string Name, Action Run)[]
{
    ("10 giriş, 3 satış: stok 7 ve izlenebilir iki hareket", () =>
    {
        var part = CreatePart();
        part.ReceiveStock(10, "Sentetik alış");
        part.SellStock(3, "DEMO-001");
        Check(part.StockQuantity == 7 && part.Movements.Count == 2);
        Check(part.Movements.All(m => m.PartId == part.Id && m.Quantity > 0));
        Check(part.Movements[1].Type == StockMovementType.Sale);
    }),
    ("Yetersiz stok girişimi stok ve geçmişi değiştirmez", () =>
    {
        var part = CreatePart();
        part.ReceiveStock(7, "Demo stok");
        Reject(() => part.SellStock(8, "DEMO-002"));
        Check(part.StockQuantity == 7 && part.Movements.Count == 1);
    }),
    ("Hatalı miktar ve açıklama hareket oluşturmaz", () =>
    {
        var part = CreatePart();
        Reject(() => part.ReceiveStock(0, "Demo"));
        Reject(() => part.ReceiveStock(-1, "Demo"));
        Reject(() => part.SellStock(0, "Demo"));
        Reject(() => part.ReceiveStock(2, " "));
        Check(part.StockQuantity == 0 && part.Movements.Count == 0);
    }),
    ("Hatalı katalog girdileri reddedilir, güncelleme yarım kalmaz", () =>
    {
        Reject(() => new Part(" ", "Filtre", 100m, 2));
        Reject(() => new Part("P1", " ", 100m, 2));
        Reject(() => new Part("P1", "Filtre", -1m, 2));
        Reject(() => new Part("P1", "Filtre", 1.001m, 2));
        Reject(() => new Part("P1", "Filtre", 10m, -1));
        var part = CreatePart();
        Reject(() => part.UpdateDetails("Değişmesin", -1m, 9));
        Check(part.Name == "Yağ filtresi" && part.SalePrice == 125.50m);
    }),
    ("Eşik ve tam stok satışı doğru çalışır", () =>
    {
        var part = CreatePart();
        part.ReceiveStock(3, "Demo");
        Check(!part.IsCritical);
        part.SellStock(1, "Demo");
        Check(part.IsCritical);
        part.SellStock(2, "Demo");
        Check(part.StockQuantity == 0 && part.IsCritical);
    }),
    ("Tamsayı taşması stok ve geçmişi bozmaz", () =>
    {
        var part = CreatePart();
        part.ReceiveStock(int.MaxValue, "Sınır senaryosu");
        Reject(() => part.ReceiveStock(1, "Taşma denemesi"));
        Check(part.StockQuantity == int.MaxValue && part.Movements.Count == 1);
    })
};

var failed = 0;
foreach (var scenario in cases)
{
    try { scenario.Run(); Console.WriteLine($"PASS: {scenario.Name}"); }
    catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL: {scenario.Name}: {ex.Message}"); }
}
Console.WriteLine($"{cases.Length - failed}/{cases.Length} senaryo başarılı.");
return failed == 0 ? 0 : 1;

static Part CreatePart() => new("FLT-001", "Yağ filtresi", 125.50m, 2);
static void Check(bool condition)
{
    if (!condition) throw new InvalidOperationException("Beklenen iş kuralı sonucu oluşmadı.");
}
static void Reject(Action action)
{
    try { action(); }
    catch (BusinessRuleException) { return; }
    throw new InvalidOperationException("Geçersiz işlemin reddedilmesi bekleniyordu.");
}
