# Project İstanbul 1 — Aşama 1: Şehir Blokout'u

Hedef: Unity 6 (6000.x, tercihen 6.3 LTS), **Universal 3D (URP)** şablonu.

## 1. Klasör yapısı
```
Assets/_Project/
  Scenes/              Istanbul_Blockout.unity (otomatik kaydedilir)
  Scripts/City/        IstanbulCityGenerator, StreetLamp, StreetLightCuller
  Scripts/Lighting/    DayNightLighting
  Scripts/Weather/     RainController
  Scripts/Environment/ WaterScroller
  Scripts/CameraRig/   FreeFlyCamera
  Scripts/Editor/      IstanbulSceneSetup (klasör adı "Editor" kalmalı)
  Materials/  Textures/  Settings/   (script doldurur)
  Prefabs/    Lighting/              (sonraki aşamalar için)
```

## 2. Kurulum (tek tık)
1. Unity Hub > New Project > **Universal 3D**.
2. Zip içindeki `Assets/_Project` klasörünü projenin `Assets` klasörüne kopyalayın.
3. Derleme bitsin; Console'da kırmızı hata olmadığını kontrol edin.
4. **File > New Scene > Basic (URP)**.
5. Menü: **Tools > Istanbul > Tek Tıkla Sahneyi Kur**.
6. **Play**.

Script hiçbir bileşeni elle bağlamanızı istemez. Oluşan hiyerarşi:

| GameObject | Bileşenler |
|---|---|
| IstanbulCity | IstanbulCityGenerator, StreetLightCuller |
| Environment_Lighting | DayNightLighting |
| ├ PostProcess_Volume | Volume (global) |
| ├ Reflection_Probe | Reflection Probe |
| └ Rain | Particle System, RainController |
| Sun | Directional Light |
| Main Camera | FreeFlyCamera |

Elle kurmak isterseniz aynı tabloyu izleyin ve DayNightLighting referanslarını Inspector'dan bağlayın.

**Haritayı değiştirmek:** IstanbulCity > `seed` veya `hillSlope` değerini değiştirin, sonra bileşenin ⋮ menüsünden **Şehri Üret**. Üretilen nesneler her seferinde silinip yeniden kurulduğundan elle yaptığınız eklemeleri `_GeneratedCity` dışında tutun.

## 3. Kontroller
| Tuş | İşlev |
|---|---|
| Sağ tık + fare | Bakış |
| W A S D | Hareket |
| E / Q | Yüksel / alçal |
| Shift | Hızlı |
| Tekerlek | Temel hız |
| L | Gündüz ↔ yağmurlu gece |
| R | Yalnızca yağmur aç/kapat |

Inspector: `DayNightLighting` > ⋮ > **Gece / Gündüz Değiştir** veya **Tools > Istanbul** menüsü. Kutuları elle işaretlerseniz ardından **Ayarları Uygula** seçin.

## 4. URP ayarları (elle yapılacaklar)
Aktif URP Asset'i bulun: **Project Settings > Quality** (seçili seviyenin Render Pipeline Asset'i; boşsa **Graphics** altındaki).

**URP Asset**
1. Quality > HDR: açık.
2. Lighting > Main Light Shadows: açık, çözünürlük 4096 (orta donanımda 2048).
3. Lighting > Additional Lights: Per Pixel. Additional light gölgeleri kapalı.
4. Shadows > Max Distance 150, Cascade Count 4, Soft Shadows açık.
5. Reflection Probes > Probe Blending ve Box Projection açılabilir.

**Universal Renderer (URP Asset'in Renderer List'i)**
1. Rendering Path: **Forward+** (çok sayıda lamba için önemli).
2. Add Renderer Feature > **Screen Space Ambient Occlusion**: Intensity 1, Radius 0.5.

**Project Settings > Quality:** Realtime Reflection Probes açık.

**Project Settings > Player:** Color Space **Linear**.

## 5. Post-processing ve sis (script kurar)
| Efekt | Gündüz | Gece |
|---|---|---|
| Tonemapping | ACES | ACES |
| Bloom (threshold / intensity) | 1.2 / 0.2 | 0.95 / 0.8 |
| Vignette | 0.20 | 0.30 |
| Post Exposure | 0.15 | 0.35 |
| Contrast / Saturation | 10 / 4 | 14 / -6 |
| Fog (Exp²) yoğunluk, kuru | 0.0018 | 0.0028 |

Yağmurda sis yoğunluğu 0.0038 olur. Profiller `Settings/PP_Gunduz` ve `PP_Gece`.

## 6. PBR materyal değerleri
| Yüzey | Metallic | Smoothness kuru → ıslak |
|---|---|---|
| Asfalt (0.16 gri) | 0 | 0.25 → 0.82 |
| Kaldırım | 0 | 0.20 → 0.70 |
| Beton | 0 | 0.20 → 0.60 |
| Yol çizgisi | 0 | 0.30 → 0.80 |
| Deniz | 0 | 0.93 |
| Metal direk | 0.85 | 0.55 |

Islakken taban rengi %60'a koyulaşır.

## 7. Bilinen sınırlar
- Su ve ıslak zemin yansıması tek bir reflection probe'dan gelir: gökyüzü ve genel silüet yansır, keskin ayna yansıması yoktur.
- Yağmur damlaları çarpışmasızdır (performans için).
- Binalar blokouttur; cephe pencereleri prosedürel dokudur.
- Yokuş tek eğimli düzlemdir; enine sokaklar da hafif eğimlidir.
- `L` materyal asset'lerindeki renk ve smoothness değerlerini yazar; bu değerleri DayNightLighting.cs içinden ayarlayın.

## 8. Sorun giderme
- **Pembe materyal:** proje URP değil.
- **Tuşlar çalışmıyor:** Game penceresine bir kez tıklayın.
- **Düşük FPS:** `StreetLightCuller.maxActive` 32, `RainController.dropsPerSecond` 2500, SSAO kapalı. Occlusion için Window > Rendering > Occlusion Culling > Bake.

---

# Aşama 2: Karakter, Araçlar, Mobil Arayüz

## Kurulum
1. Yeni `Assets/_Project` klasörünü mevcut projenin üzerine kopyalayın.
2. `Istanbul_Blockout` sahnesini açın.
3. **Tools > Istanbul > Aşama 2: Karakter ve Araçları Kur**.
4. **Play**.

Komutu tekrar çalıştırmak `_Phase2` ve `MobileHUD` nesnelerini silip yeniden kurar; bunların içinde elle yaptığınız değişiklikler kaybolur. Komut ayrıca bu sahneyi Build listesindeki tek sahne yapar.

## Kontroller
| İşlev | Telefon | Editör |
|---|---|---|
| Yürü | Sol joystick | WASD |
| Koş | KOŞ (aç/kapa) veya joystick'i sona it | Shift |
| Kamera | Sağ yarıda kaydır | Sağ tık + fare |
| Zıpla | ZIPLA | Space |
| Bin / İn | BİN / İN | E |
| Gaz / Fren-Geri | GAZ / FREN | W / S |
| Direksiyon | SOL / SAĞ | A / D |
| El freni | EL FRENİ | Space |
| Gece / Yağmur | L / R (Aşama 3 sonrası: YAĞ) | L / R (Aşama 3 sonrası: T) |

Çoklu dokunmayı fareyle deneyemezsiniz; gerçek cihazda veya Unity Remote ile test edin. Device Simulator yerleşimi ve güvenli alanı görmek içindir.

## Araç ayarı (SimpleCarController)
- Daha hızlı kalkış: `motorTorque`.
- Daha kolay drift: `driftGrip` değerini düşürün.
- Virajda devriliyorsa: `antiRoll` artırın veya `centerOfMass.y` düşürün.
- Direksiyon sertse: `steerResponse` ve `highSpeedSteer` düşürün.

## Android optimizasyonu
1. **Player Settings:** Scripting Backend **IL2CPP**, Target Architectures **ARM64**, Graphics API **Vulkan** (yedek OpenGLES3).
2. **Mobil URP Asset** (Android kalite seviyesindeki; 1. Aşamadaki PC ayarlarından ayrıdır): Render Scale 0.8, Shadow Distance 40, Cascade 1, çözünürlük 1024, Additional Light gölgeleri kapalı. Renderer: Forward+, SSAO kapalı.
3. **Doku sıkıştırma:** ASTC (Build Profiles > Android). Script'in ürettiği `.asset` dokuları sıkıştırılmaz; boyutları küçüktür.
4. **Profil ölçümü:** Development Build ile gerçek cihazda Profiler bağlayın. Kare süresi 16.6 ms'yi aşıyorsa önce Render Scale, sonra Bloom, sonra `StreetLightCuller.maxActive` (16) değerini düşürün.

Kurulum komutu ayrıca yatay ekran, 60 FPS hedefi, 16 aktif lamba ve saniyede 1500 yağmur damlası ayarlar.

---

# Aşama 3: Silah, Düşman, Trafik, Aranma

## Kurulum
1. Yeni `Assets/_Project` klasörünü mevcut projenin üzerine kopyalayın (bazı Aşama 1-2 scriptleri de güncellendi).
2. Aşama 2'nin kurulu olduğu sahneyi açın.
3. **Tools > Istanbul > Aşama 3: Silah, Düşman ve Trafik Kur**.

Aşama 2 komutunu yeniden çalıştırırsanız oyuncu ve HUD sıfırlanır; ardından Aşama 3'ü de tekrar çalıştırın.

## Yeni kontroller
| İşlev | Telefon | Editör |
|---|---|---|
| Silah çek / gizle | SİLAH | Tab veya 1 |
| Nişan | NİŞAN (aç/kapa) | Sağ tık (basılı) |
| Ateş | ATEŞ (kaydırarak nişan düzeltilir) | Sol tık |
| Şarjör | ŞARJÖR | R |
| Yağmur (**tuş değişti**) | YAĞ | **T** |

## Kurallar
- Tabanca: 12 mermi, 60 yedek, 34 hasar, 1.4 sn şarjör. Ölünce mermi yenilenir.
- Oyuncu 100 HP; 6 sn hasar almazsa can yenilenir. Ölünce 3.5 sn sonra başlangıçta doğar, yıldızlar sıfırlanır.
- Düşmanlar kırmızıdır. Görünce veya 45 m içinde silah sesi duyunca saldırır. Araç içindeyken size ateş etmezler.
- Yıldız: 1'de bir, 2-3'te iki polis aracı. Görüş dışında `10 + 4 × yıldız` saniye kalırsanız ve suç işlemezseniz söner. Yıldızlar yanıp sönüyorsa polis sizi arıyordur.
- Polis bu aşamada yalnızca takip eder: ateş etmez, tutuklamaz.

## Ayar noktaları
- Düşman zorluğu: `EnemyAI.damage`, `spreadDegrees`, `detectRange`.
- Trafik yoğunluğu: `TrafficSpawner.count` (0-6).
- Polis: `PoliceCar.maxSpeed`, `WantedSystem.baseEscapeTime`.

## Mobil performans
- Algı ve sensörler 0.15-0.2 sn aralıkla çalışır, NonAlloc ışın kullanır. Mermi sayacı metni yalnızca değer değişince üretilir.
- Namlu ışığı 0.05 sn yanar ve gölgesizdir. Zayıf cihazda `ShotEffect.flashLight` atamasını kaldırıp `Alev` üzerindeki Light bileşenini silin.
- Düşman ve araçlar gölge üretmez.
- Profiler'da önce `Physics.Processing` ve `UI` satırlarına bakın.

## Bilinen sınırlar
- NavMesh yoktur: düşmanlar ve polis köşelerde takılabilir. Polis görüşü kaybedince oyuncunun izini takip eder.
- Trafik tek yönlü şeritlerde düz gider, şerit değiştirmez; harita ucunda karşı uca ışınlanır.

---

# Aşama 4: Prolog, Telefon, Sinematik ve İlk 3 Görev

## Kurulum
1. Yeni `Assets/_Project` klasörünü mevcut projenin üzerine kopyalayın (bazı Aşama 2-3 scriptleri de güncellendi).
2. Aşama 3'ün kurulu olduğu sahneyi açın.
3. **Tools > Istanbul > Aşama 4: Hikaye, Telefon ve Görevleri Kur**, ardından **Play**.

Aşama 2 veya 3 komutunu yeniden çalıştırırsanız sırayla sonrakileri de çalıştırın (2 → 3 → 4). Komut `_Phase4` ve `MobileHUD/P4_Arayuz` nesnelerini silip yeniden kurar.

## Akış
| Bölüm | Ne olur |
|---|---|
| Prolog | Otel odasında uyanış. Masadaki telefon, anahtar ve kimliği **İNCELE**. Mesajı okuyup telefonu kapatınca kapı açılır. |
| Yolculuk | 200 m güneydeki siyah sedana **BİN**: dikiz aynası sinematiği, 4 replik. |
| Görev 1: İlk Adım | Park cebindeki beyaz sedanı Karaköy otoparkına götürüp dur. |
| Görev 2: Emanet | Sahildeki paketi **AL**, 75 sn içinde araçla güvenli alana gir ve yavaşla. Bir polis peşine takılır. Süre dolarsa paket yerine döner. |
| Görev 3: Refleks | Silah açılır. İki adamı etkisiz hale getir. Ölürsen görev noktasında doğarsın, adamlar yenilenir. |

Görevler bitince serbest dolaşım başlar ve Aşama 3 düşmanları geri gelir (eğitim sırasında kapalıdırlar).

## Kontroller (ek)
| İşlev | Telefon | Editör |
|---|---|---|
| Telefonu aç / kapat | TELEFON | P |

## Scriptler
| Dosya | Görev |
|---|---|
| Story/MissionManager | Görev paneli, hedef ışığı, ekran oku |
| Story/HotelPrologSequence | Uyanış, eşyalar, ilk mesaj, kapı |
| Story/IntroDriveCutscene | Sedan sinematiği |
| Story/TutorialMissions | 3 görev |
| Story/ExamineItem | Alınabilen nesne |
| UI/PhoneUI, SubtitleUI, ScreenFader | Telefon, altyazı, karartma |
| Editor/IstanbulPhase4Setup | Tek tıkla kurulum |

## Ayar noktaları
- **Bölüm atlayarak test:** `_Phase4 > MissionManager > Start Stage` (Prolog, CarRide, Mission1-3). Yayın öncesi `Prolog` yapın.
- Teslim süresi: `TutorialMissions.deliveryTime`.
- Sinematik hızı: `IntroDriveCutscene.secondsPerLine`; sonrasında gece kalsın isterseniz `dayAfterDrive` kapalı.

## Android
- Yeni mesajda cihaz titrer (`Handheld.Vibrate`).
- Dikiz aynası gerçek yansıma değil, sahte silüettir; ek kamera veya render texture kullanmaz.
- İlerleme kaydedilmez: uygulama yeniden açılınca hikaye baştan başlar.

## Cihazda kontrol listesi
1. Odada kamera duvar dışına taşmıyor, üç eşya alınabiliyor.
2. Sinematikte ayna kadrajın ortasında, altyazılar okunuyor.
3. Görev 2 süresi cihazda rahat yetişiyor mu.
4. Çentikli ekranda TELEFON butonu L/R butonlarıyla çakışmıyor.

---

# Aşama 5: Ana Menü, Kayıt, Ses, Android Finali

## Kurulum
1. Yeni `Assets/_Project` klasörünü mevcut projenin üzerine kopyalayın.
2. Aşama 4'ün kurulu olduğu sahneyi açın. (Aşama 4'ü daha önce kurduysanız yeniden çalıştırmanız gerekmez.)
3. **Tools > Istanbul > Aşama 5: Ana Menü, Ses ve Android Finalini Kur**, ardından **Play**.

Komut tekrar çalıştırılabilir. Aşama 2, 3 veya 4'ü yeniden kurarsanız sırayla 5'e kadar hepsini çalıştırın.

## Menü ve kayıt
- **OYNA / DEVAM ET:** kayıtlı aşamanın başından başlar; kayıt yoksa prolog.
- **YENİ OYUN:** kayıt varsa ikinci dokunuşta onay alır. Ses ve grafik ayarları silinmez.
- Kayıt noktaları: mesajın okunması (siyah araba), her görevin başı, eğitimin bitişi (serbest dolaşım). Görev ortasındaki ilerleme ve konum saklanmaz.
- Duraklatma: **II** butonu, Android geri tuşu veya Escape. Uygulama arka plana atılınca da duraklar.
- Kaydı sıfırlamak: YENİ OYUN veya editörde **Edit > Clear All PlayerPrefs**.
- Testte menüyü atlamak: `MobileHUD/_Phase5_UI > MainMenuUI > Skip Menu In Editor`, sonra `MissionManager > Start Stage` seçin.
- Gece/yağmur test butonları (L, R) oyunda gizlenir: `MainMenuUI > Hide Debug Buttons`.

## Grafik kalitesi
| | Düşük | Orta | Yüksek |
|---|---|---|---|
| Render Scale | 0.65 | 0.8 | 1.0 |
| Gölge mesafesi | 0 | 35 | 70 |
| Sokak lambası | 8 | 12 | 20 |
| Yağmur damlası/sn | 600 | 1200 | 2200 |
| Post-processing | kapalı | açık | açık |
| FPS hedefi | 30 | 60 | 60 |

## Ses
`_Phase5 > AudioManager` sesleri kodla üretir (motor, yağmur, ateş, şarjör, mesaj). Kendi dosyalarınızı aynı bileşendeki klip alanlarına sürükleyebilirsiniz.

## Android APK çıktısı
1. Unity Hub > **Installs** > sürümünüz > Add modules > **Android Build Support** (SDK & NDK Tools ve OpenJDK dahil).
2. **File > Build Profiles > Android > Switch Platform**.
3. Aşama 5 komutunu çalıştırın. Uygular: Product Name `Project: İstanbul`, yalnız yatay ekran, IL2CPP, ARM64, sürüm 0.5.0.
4. **Player Settings** kontrol: Package Name (`com.istanbulstudio.projectistanbul`; yayınlamadan önce kendinize ait bir adla değiştirin), Icon, Minimum API Level.
5. Scene List'te yalnızca şehir sahnesi işaretli olmalı.
6. **Build** > dosya adı `ProjectIstanbul.apk` (dosya adında `:` ve `İ` kullanmayın).
7. Telefonda Geliştirici Seçenekleri > USB hata ayıklama açın; **Build And Run** veya `adb install -r ProjectIstanbul.apk`.

### Dağıtım notları
- APK elden test dağıtımı içindir. Release için Player Settings > Publishing Settings'ten kendi **keystore** dosyanızı oluşturun ve yedekleyin.
- Google Play **AAB** ister: Build Profiles'ta *Build App Bundle* işaretleyin ve güncel Target API şartını Play Console'dan kontrol edin.

## Cihazda son kontrol
1. Menü açılıyor, kamera dönüyor, yağmur sesi geliyor.
2. Yeni oyun > prolog > görevler; uygulamayı kapatıp açınca DEVAM ET doğru görevden başlıyor.
3. Ses slider'ı ve kalite seçimi yeniden açılışta korunuyor.
4. Duraklatmada görev 2 süresi ilerlemiyor.
5. Pembe materyal veya eksik yağmur/gökyüzü yok.
