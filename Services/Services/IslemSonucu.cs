using VetKlinik.Models;

namespace VetKlinik.Services;

// Servis işlemlerinin sonucu: başarılı mı, değilse nedeni ne?
public class IslemSonucu
{
    public bool Basarili { get; private set; }
    public string? Hata { get; private set; }
    public Randevu? Randevu { get; private set; }

    public static IslemSonucu Tamam(Randevu? randevu = null) =>
        new() { Basarili = true, Randevu = randevu };

    public static IslemSonucu Hatali(string mesaj) =>
        new() { Basarili = false, Hata = mesaj };
}