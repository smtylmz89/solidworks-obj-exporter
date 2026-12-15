# SOLIDWORKS OBJ Exporter

SOLIDWORKS add-in that saves the active part or assembly as Wavefront **OBJ** + **MTL**.

Aktif parçayı (.SLDPRT) veya montajı (.SLDASM) Wavefront **OBJ** + **MTL** olarak kaydeden SOLIDWORKS eklentisi.

## Özellikler
- Parça ve montaj desteği (alt montajlar dahil, bileşen konumları uygulanır)
- Köşe normalleri (`vn`), tekrarlanan köşeler birleştirilir
- Yüz / gövde / bileşen / parça renkleri MTL'ye aktarılır (şeffaflık dahil)
- Birim seçimi: mm, cm, m, inç
- Gizli, bastırılmış ve zarf bileşenler atlanır (isteğe bağlı gizliler dahil edilebilir)
- Aynalı bileşenlerde üçgen yönü otomatik düzeltilir
- Türkçe Windows'ta ondalık ayırıcı sorunu yok (her zaman nokta yazar)

## Hızlı kurulum (Visual Studio gerekmez)
1. Depoyu indirin: **Code > Download ZIP** ya da `git clone`.
2. `kur.bat` dosyasına çift tıklayın ve yönetici iznini onaylayın.
3. SOLIDWORKS'ü yeniden başlatın.

`kur.bat` SOLIDWORKS kurulum klasörünü kayıt defterinden bulur, eklentiyi Windows ile gelen
.NET Framework 4 derleyicisiyle (`csc.exe`) derler ve `RegAsm` ile kaydeder.

Kaldırmak için `unregister.bat` (yönetici olarak).

## Visual Studio ile derleme (isteğe bağlı)
1. `SwObjExporter.csproj` dosyasını Visual Studio 2019/2022 ile açın.
2. SOLIDWORKS varsayılan klasörde değilse csproj'daki `SolidWorksApiDir` yolunu düzeltin
   (varsayılan: `C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\api\redist`).
3. **Release | x64** ile derleyin, ardından `register.bat` dosyasını yönetici olarak çalıştırın.

## Kullanım
Parça ya da montaj açıkken menü çubuğunda **OBJ > OBJ olarak kaydet...** komutunu seçin,
seçenekleri belirleyip dosya adını verin. OBJ dosyasının yanına aynı isimle `.mtl` dosyası oluşturulur.

Eklenti görünmüyorsa: **Araçlar > Eklentiler** listesinde "OBJ Exporter" için "Etkin" ve "Başlangıç" kutularını işaretleyin.

## Notlar
- **Ağ kalitesi**, belgenin görüntü kalitesine bağlıdır: *Araçlar > Seçenekler > Belge Özellikleri > Görüntü Kalitesi*.
  Daha pürüzsüz bir OBJ için kaydırıcıyı "Yüksek" tarafına çekin.
- Montajda hafif (lightweight) bileşenler otomatik olarak çözümlenir.
- Eksenler SOLIDWORKS ile aynıdır (Y yukarı).
- Renk önceliği: yüz → gövde → bileşen → parça belgesi → varsayılan gri.
  Montaj düzeyinde yüze uygulanan görünümler bu sürümde okunmaz.

## Gereksinimler
- Windows 10/11, 64 bit SOLIDWORKS (2018 veya üzeri)
- .NET Framework 4.8 (Windows ile birlikte gelir)

## Dosyalar
| Dosya | Açıklama |
|---|---|
| `src/SwAddin.cs` | Eklenti girişi, menü komutu, COM kaydı |
| `src/ObjExporter.cs` | Tesselasyon okuma, OBJ/MTL yazma |
| `src/OptionsForm.cs` | Seçenek penceresi |
| `kur.bat` / `kur.ps1` | Tek tıkla derleme + kurulum |
| `register.bat` / `unregister.bat` | Visual Studio çıktısını kaydetme / kaydı silme |

## Lisans
MIT
