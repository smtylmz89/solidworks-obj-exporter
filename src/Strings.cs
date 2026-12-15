using System.Globalization;

namespace SwObjExporter
{
    /// <summary>
    /// UI strings. Turkish when the Windows display language is Turkish, English otherwise.
    /// </summary>
    internal static class L
    {
        public static readonly bool Tr =
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";

        private static string T(string en, string tr) { return Tr ? tr : en; }

        // Add-in / command manager
        public static string AddinTitle { get { return "OBJ Exporter"; } }
        public static string AddinDescription { get { return "Exports SOLIDWORKS parts and assemblies to Wavefront OBJ"; } }
        public static string MenuGroup { get { return "OBJ"; } }
        public static string MenuItem { get { return T("Save as OBJ...", "OBJ olarak kaydet..."); } }
        public static string MenuTooltip { get { return T("Save as OBJ", "OBJ olarak kaydet"); } }
        public static string MenuHint { get { return T("Saves the active part or assembly as a Wavefront OBJ file", "Aktif parçayı veya montajı Wavefront OBJ dosyasına kaydeder"); } }

        // Messages
        public static string NoDoc { get { return T("No part or assembly is open.", "Açık bir parça veya montaj yok."); } }
        public static string WrongDocType { get { return T("Only parts and assemblies can be exported to OBJ.", "Yalnızca parça ve montaj dosyaları OBJ'ye aktarılabilir."); } }
        public static string SaveDialogTitle { get { return T("Save as OBJ", "OBJ olarak kaydet"); } }
        public static string ExportFailed { get { return T("Export failed:", "Dışa aktarma başarısız:"); } }
        public static string Warnings { get { return T("Warnings:", "Uyarılar:"); } }

        public static string Summary(string path, int objects, int verts, int tris, int mats)
        {
            return Tr
                ? string.Format("OBJ kaydedildi:\n{0}\n\nNesne: {1}\nKöşe: {2}\nÜçgen: {3}\nMalzeme: {4}", path, objects, verts, tris, mats)
                : string.Format("OBJ saved:\n{0}\n\nObjects: {1}\nVertices: {2}\nTriangles: {3}\nMaterials: {4}", path, objects, verts, tris, mats);
        }

        // Exporter warnings
        public static string NoBodies { get { return T("No visible bodies found to export.", "Aktarılacak görünür gövde bulunamadı."); } }
        public static string Lightweight(string name) { return name + T(": lightweight, skipped.", ": hafif modda, atlandı."); }
        public static string MissingTess(string name)
        {
            return name + T(": some faces have no tessellation (the body may never have been displayed).",
                            ": bazı yüzlerin tesselasyonu alınamadı (gövde hiç görüntülenmemiş olabilir).");
        }

        // Options dialog
        public static string OptionsTitle { get { return T("OBJ Export Options", "OBJ Dışa Aktarma Seçenekleri"); } }
        public static string UnitLabel { get { return T("Output units:", "Çıktı birimi:"); } }
        public static string[] UnitItems
        {
            get
            {
                return Tr
                    ? new[] { "Milimetre (mm)", "Santimetre (cm)", "Metre (m)", "İnç (inch)" }
                    : new[] { "Millimeters (mm)", "Centimeters (cm)", "Meters (m)", "Inches (in)" };
            }
        }
        public static string WriteMtl { get { return T("Write colors to an MTL file", "Renkleri MTL dosyasına yaz"); } }
        public static string IncludeSurfaces { get { return T("Include surface bodies", "Yüzey gövdelerini dahil et"); } }
        public static string IncludeHidden { get { return T("Include hidden bodies/components", "Gizli gövde/bileşenleri dahil et"); } }
        public static string Continue { get { return T("Continue", "Devam"); } }
        public static string Cancel { get { return T("Cancel", "İptal"); } }
    }
}
