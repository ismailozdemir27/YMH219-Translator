# YMH219 - Çok Dilli Sözlük ve Çeviri Uygulaması (API)
> **Kocaeli Üniversitesi — Bilgisayar / Yazılım Mühendisliği**  
> **Ders:** YMH 219 - Nesne Tabanlı Programlama  
> **Ödev:** 8. Ek Uygulama Ödevi — Çok Dilli Sözlük & Çeviri (API)  
> **Öğrenci Adı Soyadı:** İsmail Özdemir  
> **Öğrenci Numarası:** 250541109  
> **Depo Adı:** `YMH219-Translator`  

---

## 1. Proje Amacı

Bu proje; asenkron HTTP istemcisi (`HttpClient` ve `async/await`) aracılığıyla harici bir çeviri web servisine (**MyMemory Translated API**) bağlanan, dönen JSON yanıtlarını `System.Text.Json` ile çözümleyen ve kullanıcı dostu bir arayüzde çok dilli çeviri, sözlük anlamları, geçmiş kaydı ve sesli okuma sunan Windows Forms masaüstü uygulamasıdır.

---

## 2. Kullanılan Teknolojiler ve Paketler

* **Dil / Çatı:** C# / .NET 8.0 (`net8.0-windows`)
* **Arayüz:** Windows Forms (WinForms)
* **Ağ & JSON:** `System.Net.Http.HttpClient`, `System.Text.Json`
* **Çeviri API:** MyMemory Translated API (Ücretsiz / Anahtarsız REST API)
* **Ses Sentezi (TTS):** `System.Speech` (`8.0.0`)

---

## 3. Aşamalı Geliştirme Süreci

* [x] **1. Aşama:** Proje iskeleti, `.gitignore`, `System.Speech` NuGet kurulumu, 16 dilli `LanguageOption` modeli, `TranslationResult` / `DictionaryMatch` ve `TranslationHistoryItem` veri modellerinin oluşturulması.
* [x] **2. Aşama:** Asenkron API çeviri servisi (`CeviriServisi`), sözlük anlamları ayrıştırıcı, çevrimdışı/ağ hatası yönetimi, atomik JSON geçmiş/dışa aktarma servisi (`HistoryStorageService`) ve çok dilli sesli okuma servisinin (`SpeechService`) geliştirilmesi.
* [ ] **3. Aşama:** Modern WinForms kullanıcı arayüzü, dil değiştirme (`⇄`), sözlük tablosu, geçmiş/dışa aktarma paneli, açık/koyu tema, çevrimdışı hata ve çeviri ekran görüntüleri, final dokümantasyon ve sürüm paketi.

---

## 4. Öğrenci Bilgileri

* **Adı Soyadı:** İsmail Özdemir
* **Öğrenci No:** 250541109
* **Depo:** `YMH219-Translator`
