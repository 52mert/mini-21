# Mini 21 · Google AI Studio için arayüz brief’i

Mini 21 adlı küçük bir sayı oyununun **Türkçe web arayüzünü** tasarla ve çalışır statik dosyalar olarak teslim et. Oyun, yerel bir C# ASP.NET Core uygulamasına bağlanacak. Ön yüzde görsel tasarım, kullanıcı etkileşimi ve HTTP istekleri yer alsın. Oyun kurallarının gerçek uygulaması ve SQL Server kayıtları C# backend’de olacak.

## Dosya yapısı

HTML, CSS ve tarayıcının doğrudan çalıştırabildiği JavaScript kullan. Bu üç dosya birlikte indirilebilir ve ASP.NET Core’un `wwwroot/` klasörüne doğrudan kopyalanabilir olsun.

```text
wwwroot/
  index.html
  styles.css
  app.js
```

`index.html` içinden `./styles.css` ve `./app.js` göreli yollarını kullan. Arayüz dosyaları npm, derleme adımı, CDN veya özel çalışma ortamı gerektirmesin. Haricî resim veya font bağımlılığı ekleme. Yerel dosyalar ve CSS ile tasarımı tamamla.

## Ekran ve oyun akışı

- Ana başlık **Mini 21**. Altında kısa kural metni göster. “1–10 arasında sayı çek. Toplamı tam 21 yap ya da istediğin anda dur.”
- Ana oyun alanında **toplam puan**, oyun durumu ve **Yeni oyun**, **Sayı çek**, **Dur** tuşları olsun.
- **Oyun geçmişi** alanında oyun numarası, toplam ve durum göster. Bir **Yenile** tuşu ekle. Liste boşsa “Henüz kayıtlı oyun yok” yaz.
- Görsel yön olarak koyu yeşil tonlu sade bir oyun masası kullan. Büyük ve okunaklı toplam puan ekranın odağı olsun. Masaüstünde oyun ve geçmiş yan yana, telefonda alt alta yerleşsin.
- Durumları Türkçe göster. `Playing` → **Devam ediyor**, `Won` → **Kazandın**, `Lost` → **21’i geçtin**, `Stopped` → **Durduruldu**. Sonucu renk ve metinle belirt. Klavye odağı görünür olsun.
- Oyunun başında ve oyun bittikten sonra **Sayı çek** ve **Dur** pasif olsun. İstek sürerken üst üste tuş basılmasını engelle. İstek başarısız olursa son başarılı sonucu ekranda tutup kısa hata mesajı göster.
- Yeni oyun, sayı çekme ve durdurma başarılı olduğunda toplamı ve durumu dönen HTTP yanıtından güncelle. Sonra geçmişi yeniden iste. Geçmiş yenilenemezse kullanıcıya bildir, ekrandaki son başarılı oyun sonucunu koru.

## C# API sözleşmesi

Gerçek modda istekler aynı sunucuya göreli URL’lerle `fetch()` üzerinden gitsin. POST istekleri gövde gerektirmez. Her başarılı POST tek bir oyun nesnesi döndürür. Geçmiş isteği bir oyun dizisi döndürür.

| Kullanıcı işlemi | HTTP | Yol | Yanıt |
|---|---|---|---|
| Geçmişi aç veya yenile | GET | `/api/games` | `Game[]` |
| Yeni oyun | POST | `/api/games` | `Game` |
| Sayı çek | POST | `/api/games/{id}/draw` | `Game` |
| Dur | POST | `/api/games/{id}/stop` | `Game` |

`{id}` yerine seçili oyunun `gameId` değerini gönder. Oyun nesnesi örneği.

```json
{
  "gameId": 1,
  "score": 0,
  "status": "Playing"
}
```

Kodda tüm istekleri `app.js` içindeki bir API katmanından geçir. HTTP hatalarında mümkünse yanıttaki `detail` alanını göster. JSON yoksa genel bir hata mesajı kullan. Gerçek mod backend’den aldığı verileri gösterir. Oyun sonucu ve geçmiş backend yanıtından gelir.

## AI Studio önizlemesi

Varsayılan açılış gerçek API modudur. URL’ye `?demo=1` eklendiğinde önizleme modunu aç ve ekranda **Demo modu** etiketi göster. Demo için geçici bir JavaScript dizisi kullan. Bu modda yeni oyun 0 puanla başlar, sayı çekme 1–10 ekler, 21’de `Won`, 21’i aşınca `Lost`, durdurunca `Stopped` döner. Gerçek API ve demo aynı ekran kodunu ve aynı JSON biçimini kullansın. Gerçek API hata verdiğinde demo kendiliğinden devreye girmesin.

Bu teslimat yalnızca üç ön yüz dosyasını içerir. C# backend, SQL bağlantısı, Gemini, Firebase, giriş ve dağıtım işlemleri kapsam dışında. Üç dosyanın eksiksiz hâlini ve hangi dosyanın nereye kopyalanacağını ver.
