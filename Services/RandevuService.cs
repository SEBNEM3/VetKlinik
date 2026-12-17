using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>Randevu oluşturma/güncelleme isteği (MVC formu, API ve MCP aynı nesneyi doldurur).</summary>
public class RandevuIstegi
{
    public int EvcilHayvanId { get; set; }
    public int HizmetId { get; set; }
    public int VeterinerId { get; set; }
    public DateTime Baslangic { get; set; }
    public string? SahipNotu { get; set; }
}

public interface IRandevuService
{
    Task<List<UygunSaatDto>?> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null);
    Task<string?> UygunlukKontrolAsync(RandevuIstegi istek, string? sahipId, int? haricRandevuId = null);
    Task<IslemSonucu<Randevu>> OlusturAsync(RandevuIstegi istek, string? sahipId);
    Task<IslemSonucu<Randevu>> GuncelleAsync(int randevuId, RandevuIstegi istek, string? sahipId);
    Task<IslemSonucu<Randevu>> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum, ClaimsPrincipal user, string? aciklama = null);
    Task<IslemSonucu<Randevu>> MuayeneNotuKaydetAsync(int randevuId, string not, ClaimsPrincipal user);
    RandevuDto DtoyaCevir(Randevu r);
}

/// <summary>
/// RANDEVU İŞ KURALLARI. MVC sayfaları, REST API ve MCP araçları bu sınıfı kullanır.
/// </summary>
public class RandevuService : IRandevuService
{
    public const int SlotAraligiDakika = 15; // boş saatler 15'er dakikalık adımlarla listelenir

    private readonly AppDbContext _db;
    private readonly IErisimService _erisim;

    public RandevuService(AppDbContext db, IErisimService erisim)
    {
        _db = db;
        _erisim = erisim;
    }

    /// <summary>Bir hekimin (veya hayvanın) o günkü AKTİF (Bekliyor/Onaylandı) randevuları.</summary>
    private static Task<List<Randevu>> GunlukAktifRandevularAsync(IQueryable<Randevu> sorgu, DateTime gun, int? haricRandevuId)
    {
        var gunBas = gun.Date;
        var gunSon = gunBas.AddDays(1);
        return sorgu
            .Where(r => r.BaslangicZamani >= gunBas && r.BaslangicZamani < gunSon)
            .Where(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
            .Where(r => haricRandevuId == null || r.Id != haricRandevuId)
            .ToListAsync();
    }

    /// <summary>İki zaman aralığı çakışıyor mu? [a1,a2) ile [b1,b2)</summary>
    private static bool Cakisiyor(DateTime a1, DateTime a2, DateTime b1, DateTime b2) => a1 < b2 && b1 < a2;

    // ------------------------------------------------------------------
    // 1) Uygun saatler: Seçilen gün ve hizmet için her hekimin boş saatleri
    // ------------------------------------------------------------------
    public async Task<List<UygunSaatDto>?> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null)
    {
        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet == null) return null;

        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        var gun = tarih.ToDateTime(TimeOnly.MinValue);

        // LINQ: bu hizmeti veren (ve istenirse belirli) hekimler + müsaitlik saatleri
        var hekimler = await _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.MusaitlikSaatleri)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var sonuc = new List<UygunSaatDto>();
        foreach (var v in hekimler)
        {
            var randevular = await GunlukAktifRandevularAsync(_db.Randevular.Where(r => r.VeterinerId == v.Id), gun, haricRandevuId);
            var dto = new UygunSaatDto { VeterinerId = v.Id, VeterinerAdi = v.TamAd };

            foreach (var m in v.MusaitlikSaatleri.Where(m => m.Gun == gun.DayOfWeek).OrderBy(m => m.BaslangicSaati))
            {
                // Müsaitlik aralığını klinik çalışma saatleriyle kesiştir
                var blokBas = m.BaslangicSaati;
                var blokSon = m.BitisSaati;
                if (klinik != null)
                {
                    if (blokBas < klinik.AcilisSaati) blokBas = klinik.AcilisSaati;
                    if (blokSon > klinik.KapanisSaati) blokSon = klinik.KapanisSaati;
                }

                var basZaman = gun + blokBas.ToTimeSpan();
                var sonZaman = gun + blokSon.ToTimeSpan();

                // Hizmet süresi sığacak şekilde 15 dk adımlarla ilerle
                for (var t = basZaman; t.AddMinutes(hizmet.SureDakika) <= sonZaman; t = t.AddMinutes(SlotAraligiDakika))
                {
                    if (t <= DateTime.Now) continue; // geçmiş saatler
                    var bitis = t.AddMinutes(hizmet.SureDakika);
                    if (randevular.Any(r => Cakisiyor(t, bitis, r.BaslangicZamani, r.BitisZamani))) continue;
                    dto.Saatler.Add(t.ToString("HH:mm"));
                }
            }
            sonuc.Add(dto);
        }
        return sonuc;
    }

    // ------------------------------------------------------------------
    // 2) Uygunluk kontrolü: Uygun değilse NEDENİNİ metin olarak döndürür, uygunsa null.
    //    Hizmet süresi çakışma hesabına dahildir.
    // ------------------------------------------------------------------
    public async Task<string?> UygunlukKontrolAsync(RandevuIstegi istek, string? sahipId, int? haricRandevuId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(istek.HizmetId);
        if (hizmet == null || !hizmet.Aktif) return "Seçilen hizmet bulunamadı.";

        var vet = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);
        if (vet == null) return "Seçilen veteriner bulunamadı.";
        if (!vet.Hizmetler.Any(h => h.Id == hizmet.Id))
            return $"{vet.TamAd} '{hizmet.Ad}' hizmetini vermemektedir.";

        var hayvan = await _db.EvcilHayvanlar.FindAsync(istek.EvcilHayvanId);
        // sahipId verilmişse hayvan o kişiye ait olmalı (Admin için null gönderilir)
        if (hayvan == null || (sahipId != null && hayvan.SahipId != sahipId))
            return "Evcil hayvan bulunamadı.";

        var bas = istek.Baslangic;
        var bit = bas.AddMinutes(hizmet.SureDakika);

        if (bas <= DateTime.Now) return "Geçmiş bir tarih/saate randevu alınamaz.";
        if (bit.Date != bas.Date) return "Randevu aynı gün içinde bitmelidir.";

        var basSaat = TimeOnly.FromDateTime(bas);
        var bitSaat = TimeOnly.FromDateTime(bit);

        var klinik = await _db.Klinikler.FirstOrDefaultAsync();
        if (klinik != null && (basSaat < klinik.AcilisSaati || bitSaat > klinik.KapanisSaati))
            return $"Klinik {klinik.AcilisSaati:HH\\:mm} - {klinik.KapanisSaati:HH\\:mm} saatleri arasında hizmet vermektedir. " +
                   $"'{hizmet.Ad}' {hizmet.SureDakika} dk sürdüğü için {bas:HH:mm} başlangıcı uygun değil.";

        // Hekimin o gün, o saat aralığını TAMAMEN kapsayan bir müsaitliği olmalı
        var gunlukMusaitlik = vet.MusaitlikSaatleri.Where(m => m.Gun == bas.DayOfWeek).OrderBy(m => m.BaslangicSaati).ToList();
        if (!gunlukMusaitlik.Any())
            return $"{vet.TamAd} {bas:dddd} günleri çalışmamaktadır.";
        if (!gunlukMusaitlik.Any(m => m.BaslangicSaati <= basSaat && bitSaat <= m.BitisSaati))
        {
            var araliklar = string.Join(", ", gunlukMusaitlik.Select(m => $"{m.BaslangicSaati:HH\\:mm}-{m.BitisSaati:HH\\:mm}"));
            return $"{vet.TamAd} {bas:dddd} günü sadece şu saatlerde müsaittir: {araliklar}. " +
                   $"Seçilen {bas:HH:mm}-{bit:HH:mm} aralığı ({hizmet.SureDakika} dk) bu saatlere sığmıyor.";
        }

        // 1) Önce aynı hayvanın o saatte başka randevusu var mı? (kullanıcıya en anlaşılır mesaj)
        var hayvanRandevulari = await GunlukAktifRandevularAsync(
            _db.Randevular.Include(r => r.Hizmet).Include(r => r.Veteriner).Where(r => r.EvcilHayvanId == hayvan.Id),
            bas, haricRandevuId);
        var hayvanCakisan = hayvanRandevulari.FirstOrDefault(r => Cakisiyor(bas, bit, r.BaslangicZamani, r.BitisZamani));
        if (hayvanCakisan != null)
        {
            // Birebir aynı randevu tekrar alınmaya çalışılıyorsa
            if (hayvanCakisan.VeterinerId == vet.Id && hayvanCakisan.HizmetId == hizmet.Id && hayvanCakisan.BaslangicZamani == bas)
                return $"{hayvan.Ad} için {bas:dd.MM.yyyy HH:mm} saatinde {vet.TamAd} ile '{hizmet.Ad}' randevusu zaten oluşturulmuş " +
                       $"(durumu: {hayvanCakisan.Durum.Ad()}). 'Randevularım' sayfasından görebilirsiniz.";

            return $"{hayvan.Ad} için {hayvanCakisan.BaslangicZamani:HH:mm}-{hayvanCakisan.BitisZamani:HH:mm} arasında zaten bir randevunuz var " +
                   $"({hayvanCakisan.Hizmet?.Ad}, {hayvanCakisan.Veteriner?.TamAd}). Aynı hayvana aynı anda iki randevu alınamaz.";
        }

        // 2) Hekimin başka (başka bir hayvana ait) randevusuyla çakışma
        var hekimRandevulari = await GunlukAktifRandevularAsync(_db.Randevular.Where(r => r.VeterinerId == vet.Id), bas, haricRandevuId);
        var cakisan = hekimRandevulari.FirstOrDefault(r => Cakisiyor(bas, bit, r.BaslangicZamani, r.BitisZamani));
        if (cakisan != null)
            return $"{vet.TamAd} {cakisan.BaslangicZamani:HH:mm}-{cakisan.BitisZamani:HH:mm} arasında başka bir randevudadır. " +
                   $"'{hizmet.Ad}' {hizmet.SureDakika} dk sürdüğü için {bas:HH:mm}-{bit:HH:mm} aralığı bununla çakışıyor.";

        return null; // uygun
    }

    // ------------------------------------------------------------------
    // 3) Oluşturma: her zaman "Bekliyor" durumunda oluşur
    // ------------------------------------------------------------------
    public async Task<IslemSonucu<Randevu>> OlusturAsync(RandevuIstegi istek, string? sahipId)
    {
        var hata = await UygunlukKontrolAsync(istek, sahipId);
        if (hata != null) return IslemSonucu<Randevu>.Hatali(hata);

        var hizmet = (await _db.Hizmetler.FindAsync(istek.HizmetId))!;
        var randevu = new Randevu
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            VeterinerId = istek.VeterinerId,
            HizmetId = istek.HizmetId,
            BaslangicZamani = istek.Baslangic,
            BitisZamani = istek.Baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika, // o anki süre ve ücret kopyalanır
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = istek.SahipNotu,
            OlusturmaTarihi = DateTime.Now
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        await RandevuIliskileriniYukleAsync(randevu);
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    // ------------------------------------------------------------------
    // 4) Güncelleme: sadece "Bekliyor" durumundaki randevu değiştirilebilir
    // ------------------------------------------------------------------
    public async Task<IslemSonucu<Randevu>> GuncelleAsync(int randevuId, RandevuIstegi istek, string? sahipId)
    {
        var randevu = await _db.Randevular.Include(r => r.EvcilHayvan).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null || (sahipId != null && randevu.EvcilHayvan!.SahipId != sahipId))
            return IslemSonucu<Randevu>.Hatali("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu<Randevu>.Hatali("Sadece onay bekleyen randevular düzenlenebilir.");

        // Admin düzenliyorsa hayvan, randevunun mevcut sahibine ait olmalı
        var hata = await UygunlukKontrolAsync(istek, sahipId ?? randevu.EvcilHayvan!.SahipId, haricRandevuId: randevu.Id);
        if (hata != null) return IslemSonucu<Randevu>.Hatali(hata);

        var hizmet = (await _db.Hizmetler.FindAsync(istek.HizmetId))!;
        randevu.EvcilHayvanId = istek.EvcilHayvanId;
        randevu.VeterinerId = istek.VeterinerId;
        randevu.HizmetId = istek.HizmetId;
        randevu.BaslangicZamani = istek.Baslangic;
        randevu.BitisZamani = istek.Baslangic.AddMinutes(hizmet.SureDakika);
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        randevu.SahipNotu = istek.SahipNotu;
        randevu.GuncellemeTarihi = DateTime.Now;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    // ------------------------------------------------------------------
    // 5) Onay mekanizması / durum değişikliği
    //    Bekliyor  -> Onaylandi / Reddedildi : Admin veya randevunun hekimi
    //    Onaylandi -> Tamamlandi             : Admin veya randevunun hekimi
    //    Bekliyor/Onaylandi -> IptalEdildi   : Hayvan sahibi veya Admin
    // ------------------------------------------------------------------
    public async Task<IslemSonucu<Randevu>> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum, ClaimsPrincipal user, string? aciklama = null)
    {
        var randevu = await (await _erisim.RandevularAsync(user))
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu<Randevu>.Hatali("Randevu bulunamadı.");

        bool admin = user.IsInRole(Roller.Admin);
        bool hekim = user.IsInRole(Roller.Veteriner) && randevu.VeterinerId == await _erisim.VeterinerIdAsync(user);
        bool sahip = randevu.EvcilHayvan!.SahipId == _erisim.KullaniciId(user);

        switch (yeniDurum)
        {
            case RandevuDurumu.Onaylandi:
            case RandevuDurumu.Reddedildi:
                if (!admin && !hekim) return IslemSonucu<Randevu>.Hatali("Bu randevuyu onaylama/reddetme yetkiniz yok.");
                if (randevu.Durum != RandevuDurumu.Bekliyor) return IslemSonucu<Randevu>.Hatali("Sadece bekleyen randevular onaylanabilir/reddedilebilir.");
                if (yeniDurum == RandevuDurumu.Reddedildi)
                    randevu.RedNedeni = string.IsNullOrWhiteSpace(aciklama) ? "Belirtilmedi" : aciklama;
                break;

            case RandevuDurumu.Tamamlandi:
                if (!admin && !hekim) return IslemSonucu<Randevu>.Hatali("Bu randevuyu tamamlama yetkiniz yok.");
                if (randevu.Durum != RandevuDurumu.Onaylandi) return IslemSonucu<Randevu>.Hatali("Sadece onaylanmış randevular tamamlanabilir.");
                break;

            case RandevuDurumu.IptalEdildi:
                if (!admin && !sahip) return IslemSonucu<Randevu>.Hatali("Bu randevuyu iptal etme yetkiniz yok.");
                if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
                    return IslemSonucu<Randevu>.Hatali("Bu randevu iptal edilemez.");
                break;

            default:
                return IslemSonucu<Randevu>.Hatali("Geçersiz durum.");
        }

        randevu.Durum = yeniDurum;
        randevu.GuncellemeTarihi = DateTime.Now;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    // ------------------------------------------------------------------
    // 6) Muayene notu: Onaylanmış randevuya not girilince randevu "Tamamlandı" olur.
    //    Tamamlanmış randevunun notu güncellenebilir.
    // ------------------------------------------------------------------
    public async Task<IslemSonucu<Randevu>> MuayeneNotuKaydetAsync(int randevuId, string not, ClaimsPrincipal user)
    {
        var randevu = await (await _erisim.RandevularAsync(user)).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu<Randevu>.Hatali("Randevu bulunamadı.");

        bool admin = user.IsInRole(Roller.Admin);
        bool hekim = user.IsInRole(Roller.Veteriner) && randevu.VeterinerId == await _erisim.VeterinerIdAsync(user);
        if (!admin && !hekim) return IslemSonucu<Randevu>.Hatali("Muayene notunu sadece ilgili hekim girebilir.");
        if (string.IsNullOrWhiteSpace(not)) return IslemSonucu<Randevu>.Hatali("Muayene notu boş olamaz.");

        if (randevu.Durum == RandevuDurumu.Onaylandi)
            randevu.Durum = RandevuDurumu.Tamamlandi;
        else if (randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu<Randevu>.Hatali("Muayene notu sadece onaylanmış/tamamlanmış randevulara girilebilir.");

        randevu.MuayeneNotu = not.Trim();
        randevu.GuncellemeTarihi = DateTime.Now;
        await _db.SaveChangesAsync();
        return IslemSonucu<Randevu>.Tamam(randevu);
    }

    private async Task RandevuIliskileriniYukleAsync(Randevu r)
    {
        await _db.Entry(r).Reference(x => x.EvcilHayvan).LoadAsync();
        await _db.Entry(r).Reference(x => x.Veteriner).LoadAsync();
        await _db.Entry(r).Reference(x => x.Hizmet).LoadAsync();
    }

    public RandevuDto DtoyaCevir(Randevu r) => new()
    {
        Id = r.Id,
        EvcilHayvan = r.EvcilHayvan?.Ad ?? "",
        Veteriner = r.Veteriner?.TamAd ?? "",
        Hizmet = r.Hizmet?.Ad ?? "",
        Baslangic = r.BaslangicZamani,
        Bitis = r.BitisZamani,
        SureDakika = r.SureDakika,
        Ucret = r.Ucret,
        Durum = r.Durum.Ad(),
        RedNedeni = r.RedNedeni
    };
}
