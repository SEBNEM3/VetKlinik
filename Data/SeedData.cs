using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>
/// Uygulama ilk açıldığında: migration'ları uygular, rolleri ve admin hesabını oluşturur,
/// veritabanı boşsa sunumda kullanılacak örnek verileri ekler.
/// </summary>
public static class SeedData
{
    public const string AdminEmail = "b241200379@sakarya.edu.tr";
    public const string AdminSifre = "sau";
    public const string DemoSifre = "sau";

    public static async Task BaslatAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<AppUser>>();

        // Migration dosyası hiç yoksa anlaşılır bir hata ver
        if (!db.Database.GetMigrations().Any())
            throw new InvalidOperationException(
                "Henüz migration oluşturulmamış. Package Manager Console'da 'Add-Migration InitialCreate' " +
                "(veya terminalde 'dotnet ef migrations add InitialCreate') komutunu çalıştırın.");

        // Bekleyen migration varsa uygular (veritabanı yoksa oluşturur)
        await db.Database.MigrateAsync();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));

        await KullaniciGetirVeyaOlusturAsync(userManager, AdminEmail, AdminSifre, "Sistem Yöneticisi", Roller.Admin);

        // Örnek veriler sadece bir kez eklenir
        if (await db.Hizmetler.AnyAsync()) return;

        // ---- Klinik ----
        db.Klinikler.Add(new Klinik
        {
            Ad = "ŞebVet Veteriner Kliniği",
            Adres = "Esentepe Mah. Üniversite Cad. No:1 Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            Email = "iletisim@sebvet.com",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(19, 0)
        });

        // ---- Hizmetler ----
        var muayene = new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, Aciklama = "Genel sağlık kontrolü." };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 350, Aciklama = "Karma, kuduz, parazit aşıları." };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3500, Aciklama = "Genel anestezi altında operasyon." };
        var dis = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1500, Aciklama = "Diş taşı temizliği." };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 600, Aciklama = "Tüy kesimi, tırnak, kulak temizliği." };
        var derma = new Hizmet { Ad = "Dermatoloji Kontrolü", SureDakika = 30, Ucret = 700, Aciklama = "Deri ve tüy hastalıkları." };
        db.Hizmetler.AddRange(muayene, asi, kisir, dis, tiras, derma);

        // ---- Uzmanlık alanları ----
        var kucuk = new UzmanlikAlani { Ad = "Küçük Hayvan" };
        var egzotik = new UzmanlikAlani { Ad = "Egzotik Hayvan" };
        var cerrahi = new UzmanlikAlani { Ad = "Cerrahi" };
        var dermatoloji = new UzmanlikAlani { Ad = "Dermatoloji" };
        db.UzmanlikAlanlari.AddRange(kucuk, egzotik, cerrahi, dermatoloji);

        // ---- Veterinerler (her birinin giriş hesabı var) ----
        var ayseUser = await KullaniciGetirVeyaOlusturAsync(userManager, "ayse@vetklinik.com", DemoSifre, "Ayşe Yılmaz", Roller.Veteriner);
        var mehmetUser = await KullaniciGetirVeyaOlusturAsync(userManager, "mehmet@vetklinik.com", DemoSifre, "Mehmet Kaya", Roller.Veteriner);
        var sebnemUser = await KullaniciGetirVeyaOlusturAsync(userManager, "sebnem@vetklinik.com", DemoSifre, "Şebnem Şahin", Roller.Veteriner);

        var ayse = new Veteriner
        {
            AdSoyad = "Ayşe Yılmaz", Unvan = "Uzm. Vet. Hek.", Email = "ayse@vetklinik.com", Telefon = "05550000001",
            Biyografi = "Kedi ve köpek dermatolojisi üzerine 8 yıllık deneyim.", KullaniciId = ayseUser.Id,
            Uzmanliklar = { kucuk, dermatoloji }, Hizmetler = { muayene, asi, derma, tiras }
        };
        var mehmet = new Veteriner
        {
            AdSoyad = "Mehmet Kaya", Unvan = "Op. Vet. Hek.", Email = "mehmet@vetklinik.com", Telefon = "05550000002",
            Biyografi = "Yumuşak doku cerrahisi ve diş tedavileri.", KullaniciId = mehmetUser.Id,
            Uzmanliklar = { cerrahi, kucuk }, Hizmetler = { muayene, kisir, dis }
        };
        var sebnem = new Veteriner
        {
            AdSoyad = "Şebnem Şahin", Unvan = "Vet. Hek.", Email = "sebnem@vetklinik.com", Telefon = "05550000003",
            Biyografi = "ŞebVet'in kurucusu. Kuş, tavşan ve sürüngen gibi egzotik hayvanlar ile koruyucu hekimlik.", KullaniciId = sebnemUser.Id,
            Uzmanliklar = { egzotik }, Hizmetler = { muayene, asi }
        };
        db.Veterinerler.AddRange(ayse, mehmet, sebnem);

        // ---- Müsaitlik saatleri ----
        var haftaIci = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        foreach (var g in haftaIci)
        {
            ayse.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = g, BaslangicSaati = new(9, 0), BitisSaati = new(12, 30) });
            ayse.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = g, BaslangicSaati = new(13, 30), BitisSaati = new(18, 0) });
        }
        foreach (var g in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
            mehmet.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = g, BaslangicSaati = new(9, 0), BitisSaati = new(17, 0) });
        mehmet.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = DayOfWeek.Saturday, BaslangicSaati = new(10, 0), BitisSaati = new(14, 0) });
        foreach (var g in new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday })
            sebnem.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = g, BaslangicSaati = new(10, 0), BitisSaati = new(16, 0) });

        // ---- Üyeler ve evcil hayvanlar ----
        var deniz = await KullaniciGetirVeyaOlusturAsync(userManager, "uye@vetklinik.com", DemoSifre, "Deniz Arslan", Roller.Uye);
        var ece = await KullaniciGetirVeyaOlusturAsync(userManager, "uye2@vetklinik.com", DemoSifre, "Ece Koç", Roller.Uye);

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var pamuk = new EvcilHayvan { Ad = "Pamuk", Tur = "Kedi", Irk = "Van Kedisi", Cinsiyet = "Dişi", DogumTarihi = new DateOnly(2023, 4, 12), Kilo = 4.2m, SahipId = deniz.Id };
        var karabas = new EvcilHayvan { Ad = "Karabaş", Tur = "Köpek", Irk = "Golden Retriever", Cinsiyet = "Erkek", DogumTarihi = new DateOnly(2021, 8, 1), Kilo = 28.5m, SahipId = deniz.Id };
        var boncuk = new EvcilHayvan { Ad = "Boncuk", Tur = "Kuş", Irk = "Muhabbet Kuşu", Cinsiyet = "Erkek", DogumTarihi = new DateOnly(2024, 2, 20), Kilo = 0.04m, SahipId = ece.Id };
        db.EvcilHayvanlar.AddRange(pamuk, karabas, boncuk);

        // ---- Aşı kayıtları (biri yaklaşan, biri gecikmiş) ----
        pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Karma Aşı (FVRCP)", YapilmaTarihi = bugun.AddDays(-330), SonrakiDozTarihi = bugun.AddDays(35) });
        pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddDays(-200), SonrakiDozTarihi = bugun.AddDays(165) });
        pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "İç-Dış Parazit", YapilmaTarihi = bugun.AddDays(-100), SonrakiDozTarihi = bugun.AddDays(-10), Notlar = "Dozu gecikti." });
        karabas.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Karma Aşı (DHPPi+L)", YapilmaTarihi = bugun.AddDays(-60), SonrakiDozTarihi = bugun.AddDays(305) });
        karabas.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddDays(-20), SonrakiDozTarihi = bugun.AddDays(345) });
        boncuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Parazit Kontrolü", YapilmaTarihi = bugun.AddDays(-30), SonrakiDozTarihi = bugun.AddDays(60) });

        // ---- Örnek randevular ----
        // Geçmiş, tamamlanmış ve muayene notu girilmiş bir randevu
        var gecmis = DateTime.Today.AddDays(-14).AddHours(10);
        db.Randevular.Add(new Randevu
        {
            EvcilHayvan = pamuk, Veteriner = ayse, Hizmet = muayene,
            BaslangicZamani = gecmis, BitisZamani = gecmis.AddMinutes(muayene.SureDakika),
            SureDakika = muayene.SureDakika, Ucret = muayene.Ucret, Durum = RandevuDurumu.Tamamlandi,
            MuayeneNotu = "Genel durumu iyi. Kilo ideal. Parazit aşısı hatırlatıldı.", OlusturmaTarihi = gecmis.AddDays(-3)
        });
        var gecmis2 = DateTime.Today.AddDays(-7).AddHours(14);
        db.Randevular.Add(new Randevu
        {
            EvcilHayvan = karabas, Veteriner = mehmet, Hizmet = dis,
            BaslangicZamani = gecmis2, BitisZamani = gecmis2.AddMinutes(dis.SureDakika),
            SureDakika = dis.SureDakika, Ucret = dis.Ucret, Durum = RandevuDurumu.Tamamlandi,
            MuayeneNotu = "Diş taşları temizlendi. 6 ay sonra kontrol.", OlusturmaTarihi = gecmis2.AddDays(-2)
        });

        // Gelecekte, onay bekleyen bir randevu (ilk hafta içi gününe)
        var gun = DateTime.Today.AddDays(1);
        while (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) gun = gun.AddDays(1);
        var ileri = gun.AddHours(10);
        db.Randevular.Add(new Randevu
        {
            EvcilHayvan = pamuk, Veteriner = ayse, Hizmet = asi,
            BaslangicZamani = ileri, BitisZamani = ileri.AddMinutes(asi.SureDakika),
            SureDakika = asi.SureDakika, Ucret = asi.Ucret, Durum = RandevuDurumu.Bekliyor,
            SahipNotu = "Parazit aşısı için."
        });

        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> KullaniciGetirVeyaOlusturAsync(UserManager<AppUser> um, string email, string sifre, string adSoyad, string rol)
    {
        var user = await um.FindByEmailAsync(email);
        if (user == null)
        {
            user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = adSoyad };
            var sonuc = await um.CreateAsync(user, sifre);
            if (!sonuc.Succeeded)
                throw new Exception($"{email} oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }
        if (!await um.IsInRoleAsync(user, rol))
            await um.AddToRoleAsync(user, rol);
        return user;
    }
}
