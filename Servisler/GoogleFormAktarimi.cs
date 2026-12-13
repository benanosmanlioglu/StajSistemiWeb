using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Modeller;
using StajSistemi.Veri;

namespace StajSistemi.Servisler
{
    // Belge Tamamlandı olduğunda (öğrenci akışında ya da admin elle tamamladığında) Google Form'u gönderir
    // ve sonucu belgeye yazar. Aynı belge iki kez gönderilmez:
    //  - başarıyla gönderilmiş belge tekrar gönderilmez (GoogleFormGonderilebilirMi),
    //  - aynı anda gelen iki istekten yalnızca biri gönderir (işlemdeki belgeler kümesi),
    //  - göndermeden hemen önce durum veri tabanından tekrar okunur.
    public class GoogleFormAktarimi
    {
        private static readonly ConcurrentDictionary<int, byte> IslemdekiBelgeler = new();

        private readonly StajDbContext _db;
        private readonly GoogleFormServisi _servis;
        private readonly ILogger<GoogleFormAktarimi> _gunluk;

        public GoogleFormAktarimi(StajDbContext db, GoogleFormServisi servis, ILogger<GoogleFormAktarimi> gunluk)
        {
            _db = db;
            _servis = servis;
            _gunluk = gunluk;
        }

        // Gönderim yapıldıysa (başarılı ya da başarısız) sonucu döndürür; gönderilecek durumda değilse null.
        // Belge veri tabanına kaydedilmiş olmalıdır; sonuç da burada kaydedilir.
        public async Task<GoogleFormGonderimSonucu?> GonderAsync(Ek16Belgesi belge, Ogrenci ogrenci, CancellationToken iptal = default)
        {
            if (!belge.GoogleFormGonderilebilirMi) return null;
            if (!IslemdekiBelgeler.TryAdd(belge.Id, 0)) return null; // başka bir istek şu an gönderiyor

            try
            {
                var kayittaki = await _db.Ek16Belgeleri.AsNoTracking()
                    .Where(b => b.Id == belge.Id)
                    .Select(b => b.GoogleFormDurumu)
                    .FirstOrDefaultAsync(iptal);
                if (kayittaki == GoogleFormDurumu.Gonderildi) return null;

                var sonuc = await _servis.GonderAsync(belge.GoogleFormUrl, belge, ogrenci, iptal);

                belge.GoogleFormDurumu = sonuc.Basarili ? GoogleFormDurumu.Gonderildi : GoogleFormDurumu.Basarisiz;
                belge.GoogleFormGonderimZamani = sonuc.Zaman;
                belge.GoogleFormSonucMesaji = sonuc.Mesaj;
                belge.GoogleFormGonderilenler = sonuc.Gonderilenler;
                belge.GoogleFormEslesmeyenSorular = sonuc.Eslesmeyenler;
                await _db.SaveChangesAsync(iptal);

                _gunluk.LogInformation("Google Form gönderimi: belge {Id}, başarılı: {Basarili}, {Mesaj}", belge.Id, sonuc.Basarili, sonuc.Mesaj);
                return sonuc;
            }
            finally
            {
                IslemdekiBelgeler.TryRemove(belge.Id, out _);
            }
        }
    }
}
