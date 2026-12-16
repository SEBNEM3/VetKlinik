namespace VetKlinik.Services;

/// <summary>
/// Servis metotlarının ortak dönüş tipi: başarılı mı, değilse neden (kullanıcıya gösterilecek mesaj).
/// MVC bunu ModelState hatasına, API 400'e, MCP ise asistana açıklama metnine çevirir.
/// </summary>
public class IslemSonucu<T>
{
    public bool Basarili { get; init; }
    public string? Hata { get; init; }
    public T? Veri { get; init; }

    public static IslemSonucu<T> Tamam(T veri) => new() { Basarili = true, Veri = veri };
    public static IslemSonucu<T> Hatali(string hata) => new() { Basarili = false, Hata = hata };
}
