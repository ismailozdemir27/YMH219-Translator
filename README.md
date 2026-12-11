# YMH219 - Çok Dilli Sözlük ve Çeviri Uygulaması (API)
> **Kocaeli Üniversitesi — Bilgisayar / Yazılım Mühendisliği**  
> **Ders:** YMH 219 - Nesne Tabanlı Programlama  
> **Ödev:** 8. Ek Uygulama Ödevi — Çok Dilli Sözlük & Çeviri (API)  
> **Öğrenci Adı Soyadı:** İsmail Özdemir  
> **Öğrenci Numarası:** 250541109  
> **Depo Adı:** `YMH219-Translator`  

---

## 1. Proje Adı ve Kısa Açıklama

**YMH219 Translator**, asenkron HTTP istemcisi (`HttpClient` + `async/await`) ile harici bir çeviri web servisine (**MyMemory Translated API**) bağlanan, dönen JSON yanıtını `System.Text.Json` ile çözümleyen bir Windows Forms masaüstü uygulamasıdır. Kullanıcı kaynak ve hedef dili seçip metin girer; uygulama çeviriyi, sözlük/alternatif anlamları ve eşleşme oranlarını gösterir. Çeviriler geçmişe kaydedilir, dışa aktarılabilir ve sesli okunabilir.

---

## 2. Kullanılan Teknolojiler ve NuGet Paketleri

| Bileşen | Açıklama |
|---|---|
| **C# / .NET 8.0** (`net8.0-windows`) | Dil ve çalışma ortamı |
| **Windows Forms** | Masaüstü arayüz |
| `System.Net.Http.HttpClient` | Web API'ye asenkron GET isteği |
| `System.Text.Json` (`JsonDocument`, `JsonSerializer`) | API yanıtının çözümlenmesi, geçmişin JSON olarak saklanması |
| **MyMemory Translated API** | Ücretsiz, **anahtarsız** çeviri servisi — `https://api.mymemory.translated.net/get?q=...&langpair=tr|en` |
| **`System.Speech` 8.0.0** (NuGet) | Çevrilen metnin sesli okunması (TTS) |

> **API tercihi:** Anahtar gerektirmeyen **MyMemory** API'si seçildi. Bu sayede depoda gizli tutulması gereken bir API anahtarı yoktur. (Yine de `.gitignore` dosyasında `apikeys.json`, `secrets.json`, `.env` hariç tutulmuştur.)

---

## 3. Kurulum ve Çalıştırma

**Gereksinimler:** Windows 10/11, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (veya üstü) ya da Visual Studio 2022 (".NET masaüstü geliştirme" iş yükü), internet bağlantısı.

**Visual Studio ile:**
1. Depoyu klonlayın: `git clone https://github.com/ismailozdemir27/YMH219-Translator.git`
2. `TranslatorApp.csproj` dosyasını Visual Studio ile açın (NuGet paketleri otomatik geri yüklenir).
3. **F5** ile derleyip çalıştırın.

**Komut satırı ile:**
```bash
git clone https://github.com/ismailozdemir27/YMH219-Translator.git
cd YMH219-Translator
dotnet run
```

---

## 4. Uygulamanın Temel Özellikleri

* **Dil seçimi:** 16 dilden oluşan hazır menü (Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, Rusça, Arapça, Japonca, Çince ...). `⇄` düğmesi kaynak/hedef dili ve metinleri yer değiştirir.
* **Asenkron çeviri:** İstek `await` ile gönderilir, arayüz donmaz; durum çubuğunda ilerleme göstergesi ve yanıt süresi (ms) görünür. İstek sürerken **Çevir** düğmesi **İptal** düğmesine dönüşür (`Esc` ile de iptal edilir). Kısayol: **Ctrl+Enter**.
* **Sözlük / alternatif anlamlar:** API'nin döndürdüğü `matches` dizisi tabloda eşleşme yüzdesiyle listelenir; bir satıra çift tıklayınca o anlam çeviri olarak kullanılır.
* **Hata yönetimi:**
  * Girdi hataları (boş metin, 500 karakter sınırı, aynı dil seçimi) istek atılmadan `ErrorProvider` ve durum çubuğuyla bildirilir; canlı karakter sayacı vardır.
  * Ağ yok / sunucuya ulaşılamıyor / zaman aşımı (15 sn) / HTTP hata kodu / günlük kota doldu / bozuk JSON durumlarında anlaşılır Türkçe mesaj gösterilir, **uygulama kapanmaz**.
  * `Program.cs` içinde genel `ThreadException` yakalayıcısı bulunur.
* **Çeviri geçmişi:** Başarılı çeviriler `%LocalAppData%\YMH219-Translator\translation_history.json` dosyasına kaydedilir; uygulama açılınca yüklenir. Arama, favori (★) işaretleme, yalnızca favorileri gösterme, silme, tümünü silme, çift tıklayarak yeniden yükleme.
* **Dışa aktarma:** Geçmiş (filtrelenmiş hâliyle) **TXT** veya **CSV (Excel uyumlu, UTF-8 BOM)** olarak kaydedilir.
* **Sesli okuma:** Çeviri, hedef dile uygun yüklü Windows sesiyle okunur; uygun ses yoksa varsayılan sesle okunur ve kullanıcı bilgilendirilir. **Durdur** düğmesiyle kesilebilir.
* **Panoya kopyalama**, **temizleme**, **açık/koyu tema**.

### Föydeki isteğe bağlı geliştirmeler

| İsteğe bağlı geliştirme | Durum |
|---|---|
| Çeviri geçmişini tutma ve listeleme | ✅ |
| Geçmişi dosyaya kaydetme | ✅ (JSON + TXT/CSV dışa aktarma) |
| Hazır dil listesi (menü) ile kolay seçim | ✅ (16 dil) |
| Çevrilen metni sesli okutma | ✅ (`System.Speech`) |

---

## 5. Proje Yapısı ve Nesne Tabanlı Tasarım

```
YMH219-Translator/
├── Program.cs                     # Giriş noktası, genel hata yakalayıcı
├── TranslatorApp.csproj
├── Models/
│   ├── LanguageOption.cs          # Dil kodu, Türkçe adı, TTS kültür kodu + hazır dil listesi
│   ├── TranslationResult.cs       # Çeviri sonucu + DictionaryMatch (alternatif anlamlar)
│   └── TranslationHistoryItem.cs  # Geçmiş kaydı (JSON'a serileştirilir)
├── Services/
│   ├── ICeviriServisi.cs          # Çeviri sağlayıcı sözleşmesi (arayüz)
│   ├── CeviriServisi.cs           # MyMemory API: HttpClient + async + JSON çözümleme + hata yönetimi
│   ├── GecmisServisi.cs           # Geçmişi yükle/kaydet/filtrele/dışa aktar
│   └── SesliOkumaServisi.cs       # System.Speech ile sesli okuma (IDisposable)
├── UI/
│   ├── MainForm.cs                # Ana pencere (yalnızca arayüz mantığı)
│   └── Tema.cs                    # Açık / koyu tema paleti
└── docs/screenshots/              # README ekran görüntüleri
```

* **Kapsülleme:** Çeviri işlemi tamamen `CeviriServisi` sınıfındadır. Form, HTTP veya JSON ayrıntısı bilmez; yalnızca `ICeviriServisi` arayüzünü çağırır ve `TranslationResult` nesnesi alır.
* **Soyutlama / bağımlılığın tersine çevrilmesi:** `MainForm`, servisleri yapıcı metotla alır (`MainForm(ICeviriServisi, GecmisServisi, SesliOkumaServisi)`). Başka bir çeviri API'sine geçmek için yalnızca yeni bir `ICeviriServisi` uygulaması yazmak yeterlidir.
* **Hata modeli:** Servis istisna fırlatmak yerine `IsSuccess`, `ErrorMessage`, `IsNetworkError` alanlarıyla sonuç döndürür; arayüz bu bilgiyle kullanıcıya uygun mesajı gösterir.
* **Olaylar (event):** `GecmisServisi.Degisti` ve `SesliOkumaServisi.OkumaBitti` olayları ile arayüz, servislerdeki değişikliklere tepki verir.
* **Kaynak yönetimi:** `HttpClient` tek (static) örnek olarak paylaşılır; `SesliOkumaServisi` `IDisposable` uygular ve form kapanırken serbest bırakılır.

---

## 6. Ekran Görüntüleri

**1) Türkçe → İngilizce çeviri, sözlük/alternatif anlamlar tablosu ve geçmiş paneli**

![Çeviri ekranı](docs/screenshots/01-ceviri.png)

**2) Çevrimdışı durum: sunucuya ulaşılamadığında gösterilen hata mesajı (uygulama kapanmaz)**

![Çevrimdışı hata](docs/screenshots/02-cevrimdisi-hata.png)

**3) Koyu tema ve çeviri geçmişi**

![Koyu tema](docs/screenshots/03-koyu-tema-gecmis.png)

---

## 7. Bilinen Sınırlamalar / Geliştirme Notları

* **İnternet gerekir.** Çevrimdışıyken çeviri yapılamaz (uygun hata mesajı gösterilir); geçmiş ise çevrimdışı da görüntülenebilir.
* **MyMemory sınırları:** Ücretsiz kullanımda tek istekte **500 karakter**, anonim kullanımda günlük yaklaşık **5000 karakter** sınırı vardır. Kota dolunca uygulama "Günlük ücretsiz çeviri kotası doldu" mesajı verir.
* **Çeviri belleği kaynaklı hatalar:** MyMemory, insanlar tarafından girilmiş çeviri belleğini kullandığı için bazı kısa ifadelerde anlamsız sonuçlar dönebilir (ör. "merhaba dünya" için `s1_intro`). Bu durumda sözlük tablosundaki alternatif anlamlardan biri çift tıklanarak seçilebilir.
* **Sesli okuma**, yalnızca Windows'ta yüklü sesler kadar dil destekler (genellikle Türkçe ve İngilizce). Diğer dillerde varsayılan sesle okunur ve kullanıcı bilgilendirilir.
* Çevrimdışı senaryo test edilirken internet bağlantısı kesilebilir ya da ulaşılamayan bir proxy tanımlanabilir: PowerShell'de `$env:HTTPS_PROXY="http://127.0.0.1:9"; dotnet run`.

### Geliştirme Süreci

* [x] **1. Aşama:** Proje iskeleti, `.gitignore`, `System.Speech` NuGet kurulumu, 16 dilli `LanguageOption` modeli, `TranslationResult` / `DictionaryMatch` ve `TranslationHistoryItem` veri modelleri.
* [x] **2. Aşama:** Asenkron API çeviri servisi (`CeviriServisi`), sözlük anlamları ayrıştırıcı, çevrimdışı/ağ hatası yönetimi, JSON geçmiş servisi ve TTS sesli okuma servisi.
* [x] **3. Aşama:** WinForms kullanıcı arayüzü, dil değiştirme (`⇄`), sözlük tablosu, geçmiş/dışa aktarma paneli, açık/koyu tema, ekran görüntüleri ve final dokümantasyon.

---

## 8. Öğrenci Bilgileri

* **Adı Soyadı:** İsmail Özdemir
* **Öğrenci No:** 250541109
* **Depo:** `YMH219-Translator`
