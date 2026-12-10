namespace VetKlinik.Services;

// Boş bir randevu aralığı: hangi hekim, ne zaman başlar, ne zaman biter
public record UygunSaat(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);