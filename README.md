# Labyrinthus

**▶ [Oyna (itch.io)](https://ismailbilgin.itch.io/labyrinthus) · 🎬 [Oynanış videosu](https://www.youtube.com/watch?v=v3q0Jb_0wwg)**

![Labirentin tamamı: 4 altın kapı, üst kapı büyücünün mor taşıyla kapatılmış](Docs/screenshot_map.png)

## Hikâye

**Roma, MS 2. yüzyıl.** Sen bir gladyatörüsün. Herkes sen arenaya çıktığında ayağa kalkıyor ve gücünün yettiği kadar ismini haykırıyor. Girdiğin her dövüşü kazanıyorsun ve kalabalık artık imparatorun değil, senin adını haykırıyor.

İmparator bunu bir tehdit olarak görüyor ve içten içe senin açığını arıyor. Seni herkesin önünde öldüremeyeceğini çok iyi biliyor. Bu yüzden arenadaki son galibiyetinin ardından oradaki herkese şu şekilde haykırıyor: *"Bu adam o kadar iyiyse, tanrılar ona özgürlüğünü versin. Onu arenanın altındaki labirente atıyorum. Çıkışlardan birini bulursa özgürdür."*

Halk arasında arenanın altındaki tünellere atılan hiçbir mahkûmun geri dönmediği dilden dile yayılıyor. Labirenti imparatorun saray büyücüsü yönetiyor. Kimse onu görmüyor ama her adımını izliyor: yolunu taşla kesiyor, ayağının altından diken çıkarıyor, peşine buzdan küreler salıyor, yönlerini ters çeviriyor.

Elinde sadece gladius'un var. Kum saati ise birer birer akmaya başladı bile. **Ve büyücü yaptığın her hareketi öğreniyor, hatta daha yapmadıklarını bile.**

## Oynanış

- Labirentin **4 çıkışından birine** ulaş. **3 canın** ve **3 dakikan** var.
- Büyücü görünmüyor, ama büyüleri görünüyor:

| Büyü | Etkisi |
|---|---|
| **Taş duvar** | Bir çıkışın önünü kapatır (aynı anda en fazla 2 kapı). Kapıya 3 kare yaklaştıysan o kapıyı kapatamaz. |
| **Diken** | Bulunduğun kareden 1 sn uyarıdan sonra diken çıkar. Hemen kaç! |
| **Buz küresi** | Arkandan gelip seni takip eder, değerse 1 can götürür ve yeri buzla kaplar. Buzda yavaşlarsın. Kılıçla kesebilirsin. |
| **Ters tuş** | 4 saniye boyunca yön tuşların ters çalışır. |

- Ana menüde rakibini seç:
  - **Çırak Büyücü:** Hiçbir şey bilmiyor, rastgele büyü yapıyor ve seninle oynadıkça öğreniyor. Öğrendikleri kaydediliyor; istersen hafızasını menüden silebilirsin.
  - **Usta Büyücü:** Senden önce yüzlerce mahkûmu izlemiş (ön eğitimli model).

| | |
|---|---|
| ![Ters tuş, diken uyarısı, buz küresi ve büyücünün silüeti](Docs/screenshot_spells.png) | ![Buz alanında açılan diken ve kılıç darbesi](Docs/screenshot_ice.jpg) |
| *Ters tuş (mor halka) aktif, aşağıda diken uyarısı ve buz küresi, solda büyücünün silüeti* | *Küre kılıçla kesildi ve yeri buzla kapladı; buzda yavaşlayan gladyatörün dibinde diken açıldı* |

### Kontroller

| Tuş | |
|---|---|
| Yön tuşları / WASD | Yürü |
| Space | Kılıç (buz küresini keser) |
| Tab (basılı tut) | Bütün haritayı gör |
| ESC / P | Duraklat |
| R | Tur bitince yeni tur |

## Yapay zekâ

Büyücü, C# ile sıfırdan yazdığımız bir **DQN** (Deep Q-Network) ajanı; hazır bir yapay zekâ kütüphanesi kullanılmadı ve model tamamen oyuncunun cihazında çalışıyor (tarayıcıda da).

- **Nasıl karar veriyor:** Her 0,5 saniyede oyunun durumunu 37 sayı olarak görüyor (oyuncunun yeri, çıkışlara uzaklığı, kapalı kapılar, cooldown'lar, can, kalan süre, en yakın diken...) ve küçük bir sinir ağı (37 → 64 → 64 → 8) 8 seçenekten birini seçiyor: 4 kapıdan birine duvar, diken, buz küresi, ters tuş ya da bekle.
- **Nasıl öğreniyor:** Oyuncuyu çıkıştan uzaklaştırınca, can aldırınca ve öldürünce ödül, oyuncu kaçınca ceza alıyor. Deneyimlerini bir bellekte biriktirip ağı her kararda güncelliyor (replay buffer, target network, Double DQN).
- **Kural yok:** Büyücünün hangi büyüyü ne zaman yapacağına sadece sinir ağı karar veriyor; aksiyon seçiminde hiçbir `if` kuralı yok. Kürenin oyuncuyu takip etmesi, buzda yavaşlama, cooldown'lar ve kapı kuralı ise oyunun (ortamın) kuralları. Ekranda ara sıra beliren büyücü silüeti de rastgele bir görsel efekt, modelle ilgisi yok.
- **Usta Büyücü'nün ön eğitimi:** Model, kural tabanlı bir oyuncu botuna karşı 3.000 tur oynadı. Büyücünün kazanma oranı ilk 100 turda %4'ten son 100 turda %45'e çıktı. Kaydedilen model, görmediği turlarda bota karşı %61 kazanıyor ve "ters tuş atıp oyuncuyu dikene düşürme" kombosunu kendi kendine öğrendi.

Kod: `Assets/Scripts/Core` (DQN, girdiler, ödüller, ön eğitim; Unity'den bağımsız saf C#). Her özelliğin testleri her PR'da GitHub Actions'ta çalışıyor.

## Kaynaklar

- **Görseller (pixel art, başlık ekranı):** Gemini ve Claude ile üretildi.
- **Ses efektleri ve müzik:** Claude ile üretildi.

## Ekip

- **İsmail** ([@Ismailblgn](https://github.com/Ismailblgn)): oyun dünyası, haritalar, arayüz, menüler, ses, müzik, pixel art
- **Yasir** ([@Yasir925](https://github.com/Yasir925)): yapay zekâ ve büyücü, ön eğitim, CI

*BTÜ BLM0364 Oyun Programlama Projesi*
