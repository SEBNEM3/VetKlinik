using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

/// <summary>
/// MCP (Model Context Protocol) ARAÇLARI.
/// Yapay zekâ asistanı (Claude Desktop, VS Code, MCP Inspector) bu metotları "araç" olarak görür ve çağırır.
/// - [McpServerTool] : metodu araç olarak yayınlar, Name = asistanın göreceği ad
/// - [Description]   : asistan aracı ve parametreleri bu açıklamalara bakarak doğru kullanır
/// - ClaimsPrincipal user : SDK, /mcp isteğindeki kimliği (Bearer anahtarın sahibi) otomatik verir;
///                          şemaya parametre olarak eklenmez. Böylece araçlar SADECE o kullanıcının verisini döndürür.
/// ÖNEMLİ: Araçlar iş kurallarını kendileri yazmaz; MVC ve REST API'nin kullandığı AYNI servisleri çağırır.
/// </summary>
[McpServerToolType]
public class VetKlinikAraclari
{
    // Araç çıktısı: Türkçe karakterler kaçışsız (İ, ş, ğ...), okunaklı girintili JSON
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonAyarlari);

    private readonly AppDbContext _db;
    private readonly IRandevuService _randevuService;
    private readonly IAsiService _asiService;
    private readonly IErisimService _erisim;

    public VetKlinikAraclari(AppDbContext db, IRandevuService randevuService, IAsiService asiService, IErisimService erisim)
    {
        _db = db;
        _randevuService = randevuService;
        _asiService = asiService;
        _erisim = erisim;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte verilen aktif hizmetleri (id, ad, süre, ücret) listeler. Randevu almadan önce hizmetId'yi bulmak için kullan.")]
    public async Task<string> HizmetleriListele()
    {
        var liste = await _db.Hizmetler
            .Where(h => h.Aktif)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetOzetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
            .ToListAsync();
        return Json(liste);
    }

    [McpServerTool(Name = "evcil_hayvanlarim")]
    [Description("Giriş yapan kullanıcının evcil hayvanlarını (id, ad, tür, ırk, yaş, kilo) listeler.")]
    public async Task<string> EvcilHayvanlarim(ClaimsPrincipal user)
    {
        var liste = await (await _erisim.HayvanlarAsync(user)).OrderBy(h => h.Ad).ToListAsync();
        return Json(liste.Select(h => new { h.Id, h.Ad, h.Tur, h.Irk, Yas = h.Yas, Kilo = h.Kilo }).ToList());
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen gün ve hizmet için boş olan veteriner hekimleri ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin id'si (hizmetleri_listele ile bulunur)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-15")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return Json(new { hata = "Tarih yyyy-MM-dd biçiminde olmalıdır." });
        if (gun < DateOnly.FromDateTime(DateTime.Today))
            return Json(new { hata = "Geçmiş bir tarih seçilemez." });

        var sonuc = await _randevuService.UygunSaatlerAsync(hizmetId, gun);
        if (sonuc == null) return Json(new { hata = "Hizmet bulunamadı." });

        var dolu = sonuc.Where(s => s.Saatler.Count > 0).ToList();
        if (dolu.Count == 0) return Json(new { mesaj = $"{gun:dd.MM.yyyy dddd} günü bu hizmet için boş saat yok." });
        return Json(dolu);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Evcil hayvanın adına göre geçmiş aşılarını, yaklaşan ve gecikmiş aşı dozlarını döner. Örn: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<string> AsiTakvimi(
        ClaimsPrincipal user,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi)
    {
        var hayvanlar = await _asiService.AdaGoreHayvanBulAsync(hayvanAdi, user);
        if (hayvanlar.Count == 0)
            return Json(new { hata = $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı." });

        var takvimler = new List<AsiTakvimiDto>();
        foreach (var h in hayvanlar)
        {
            var t = await _asiService.AsiTakvimiAsync(h.Id, user);
            if (t != null) takvimler.Add(t);
        }
        return takvimler.Count == 1 ? Json(takvimler[0]) : Json(takvimler);
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Kullanıcının randevularını (yaklaşan ve geçmiş) durumlarıyla birlikte listeler.")]
    public async Task<string> Randevularim(ClaimsPrincipal user)
    {
        var liste = await (await _erisim.RandevularAsync(user))
            .Include(r => r.EvcilHayvan).Include(r => r.Veteriner).Include(r => r.Hizmet)
            .OrderByDescending(r => r.BaslangicZamani)
            .Take(30)
            .ToListAsync();
        return Json(liste.Select(_randevuService.DtoyaCevir).ToList());
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Evcil hayvan için 'Bekliyor' durumunda yeni randevu oluşturur (VERİ YAZAR). Saat uygun değilse veya çakışma varsa nedenini açıklar. Önce uygun_saatler ile boş saat bulunması önerilir.")]
    public async Task<string> RandevuOlustur(
        ClaimsPrincipal user,
        [Description("Evcil hayvanın adı, örn: Pamuk")] string hayvanAdi,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Veteriner id'si (uygun_saatler sonucundaki VeterinerId)")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd")] string tarih,
        [Description("Saat, HH:mm. Örn: 10:30")] string saat,
        [Description("İsteğe bağlı not")] string? not = null)
    {
        if (!user.IsInRole(Roller.Uye))
            return Json(new { basarili = false, mesaj = "Randevuyu sadece hayvan sahibi (üye) oluşturabilir." });

        if (!DateTime.TryParseExact($"{tarih} {saat}", "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return Json(new { basarili = false, mesaj = "Tarih yyyy-MM-dd, saat HH:mm biçiminde olmalıdır." });

        var hayvanlar = await _asiService.AdaGoreHayvanBulAsync(hayvanAdi, user);
        if (hayvanlar.Count == 0)
            return Json(new { basarili = false, mesaj = $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı." });

        var sonuc = await _randevuService.OlusturAsync(new RandevuIstegi
        {
            EvcilHayvanId = hayvanlar[0].Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Baslangic = baslangic,
            SahipNotu = not
        }, _erisim.KullaniciId(user));

        if (!sonuc.Basarili)
            return Json(new { basarili = false, mesaj = "Randevu oluşturulamadı: " + sonuc.Hata });

        return Json(new
        {
            basarili = true,
            mesaj = "Randevu oluşturuldu ve onay bekliyor (Bekliyor). Hekim veya yönetici onayladığında kesinleşecek.",
            randevu = _randevuService.DtoyaCevir(sonuc.Veri!)
        });
    }
}
