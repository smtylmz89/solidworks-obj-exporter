# SOLIDWORKS OBJ Exporter

A free, open-source **SOLIDWORKS add-in that exports parts and assemblies to Wavefront OBJ** (with an MTL material file).
One click from the SOLIDWORKS menu gives you an `.obj` + `.mtl` pair ready for Blender, Unity, Unreal, 3ds Max, KeyShot, web viewers or 3D printing tools.

> 🇹🇷 Türkçe açıklama aşağıda: [Türkçe](#türkçe)

## Features
- **Parts and assemblies** — sub-assemblies included, every component placed at its assembly position
- **Vertex normals** (`vn`) and welded vertices for compact files
- **Colors and transparency** exported to MTL (face → body → component → part appearance)
- **Unit choice:** millimeters, centimeters, meters or inches
- Skips **hidden, suppressed and envelope** components (hidden ones can be included on request)
- Correct triangle winding for **mirrored components**
- Locale-safe output: always writes `.` as decimal separator (no broken OBJ files on Turkish, German, etc. Windows)
- UI in **English**, or **Turkish** when Windows runs in Turkish

## Requirements
- Windows 10/11, SOLIDWORKS 2018 or newer (64-bit). Tested with SOLIDWORKS 2021.
- .NET Framework 4.8 (included with Windows)
- **No Visual Studio needed** for the quick install

## Quick install
1. Download this repository: **Code → Download ZIP** and extract it (or `git clone`).
2. Close SOLIDWORKS.
3. Double-click **`install.bat`** and accept the administrator prompt.
4. Start SOLIDWORKS. The menu bar now has **OBJ → Save as OBJ...**

`install.bat` finds your SOLIDWORKS installation in the registry, compiles the add-in with the C# compiler
that ships with Windows (`csc.exe`) and registers it with `RegAsm`.

If the menu does not appear, enable **OBJ Exporter** under **Tools → Add-Ins** (tick both *Active* and *Start Up*).

**Uninstall:** run `unregister.bat` as administrator.

## Usage
1. Open a part (`.SLDPRT`) or assembly (`.SLDASM`).
2. Choose **OBJ → Save as OBJ...**
3. Pick the units and options, then a file name.

An `.mtl` file with the same name is written next to the `.obj`.

### Mesh quality
The exporter uses SOLIDWORKS' display tessellation, so mesh density follows
**Tools → Options → Document Properties → Image Quality**. Move the shaded quality slider towards *High* for smoother curved surfaces.

## Building with Visual Studio (optional)
1. Open `SwObjExporter.csproj` in Visual Studio 2019/2022.
2. If SOLIDWORKS is not in the default folder, edit `SolidWorksApiDir` in the `.csproj`
   (default: `C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\api\redist`).
3. Build **Release | x64**, then run `register.bat` as administrator.

## Notes and limitations
- Lightweight components are resolved automatically before export.
- Axes match SOLIDWORKS (Y up), which is also the OBJ convention.
- Appearances applied to individual faces at assembly level are not read yet.

## Project layout
| File | Purpose |
|---|---|
| `src/SwAddin.cs` | Add-in entry point, menu command, COM registration |
| `src/ObjExporter.cs` | Reads tessellation, writes OBJ/MTL |
| `src/OptionsForm.cs` | Export options dialog |
| `src/Strings.cs` | English / Turkish UI text |
| `install.bat` / `install.ps1` | One-click build + install |
| `register.bat` / `unregister.bat` | Register / unregister a Visual Studio build |

## Contributing
Issues and pull requests are welcome.

## License
[MIT](LICENSE)

---

## Türkçe

**SOLIDWORKS parça ve montajlarını Wavefront OBJ (+MTL) olarak dışa aktaran ücretsiz, açık kaynak eklenti.**

**Kurulum (Visual Studio gerekmez):**
1. **Code → Download ZIP** ile indirip klasöre çıkarın.
2. SOLIDWORKS'ü kapatın.
3. **`install.bat`** dosyasına çift tıklayın ve yönetici iznini onaylayın.
4. SOLIDWORKS'ü açın; menü çubuğunda **OBJ → OBJ olarak kaydet...** görünür.

Menü görünmezse **Araçlar → Eklentiler** listesinde *OBJ Exporter* için "Etkin" ve "Başlangıç" kutularını işaretleyin.
Kaldırmak için `unregister.bat` dosyasını yönetici olarak çalıştırın.

**Özellikler:** parça ve montaj desteği, köşe normalleri, MTL'de renk ve şeffaflık, mm/cm/m/inç birim seçimi,
gizli ve bastırılmış bileşenleri atlama, aynalı bileşen desteği, Türkçe Windows'ta ondalık ayırıcı sorunu yok.
Windows dili Türkçe ise eklentinin arayüzü de Türkçe görünür.

**Ağ kalitesi:** *Araçlar → Seçenekler → Belge Özellikleri → Görüntü Kalitesi* kaydırıcısını yükseltirseniz daha pürüzsüz bir OBJ elde edersiniz.
