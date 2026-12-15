using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SwObjExporter
{
    internal sealed class ExportOptions
    {
        /// <summary>SOLIDWORKS iç birimi metredir; çıktı birimine çevirme çarpanı.</summary>
        public double Scale = 1000.0;
        public string UnitName = "mm";
        public bool WriteMtl = true;
        public bool IncludeHidden = false;
        public bool IncludeSurfaces = true;
    }

    internal sealed class ExportResult
    {
        public int Objects;
        public int Vertices;
        public int Normals;
        public int Triangles;
        public int Materials;
        public readonly List<string> Warnings = new List<string>();
    }

    internal struct VKey : IEquatable<VKey>
    {
        public readonly long X, Y, Z;
        public VKey(long x, long y, long z) { X = x; Y = y; Z = z; }
        public bool Equals(VKey o) { return X == o.X && Y == o.Y && Z == o.Z; }
        public override bool Equals(object obj) { return obj is VKey && Equals((VKey)obj); }
        public override int GetHashCode()
        {
            unchecked { return (int)(X * 73856093L ^ Y * 19349663L ^ Z * 83492791L); }
        }
    }

    /// <summary>
    /// Gövdelerin görüntü tesselasyonunu (Face2.GetTessTriangles) okuyup OBJ/MTL yazar.
    /// Tesselasyon kalitesi belgenin "Görüntü Kalitesi" ayarına bağlıdır.
    /// </summary>
    internal sealed class ObjExporter
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private sealed class MeshGroup
        {
            public string Name;
            // malzeme adı -> (v0,n0,v1,n1,v2,n2) dizisi, 0 tabanlı indeksler
            public readonly Dictionary<string, List<int>> TrisByMaterial = new Dictionary<string, List<int>>();
            public readonly List<string> MaterialOrder = new List<string>();

            public List<int> Get(string mat)
            {
                List<int> list;
                if (!TrisByMaterial.TryGetValue(mat, out list))
                {
                    list = new List<int>();
                    TrisByMaterial[mat] = list;
                    MaterialOrder.Add(mat);
                }
                return list;
            }

            public bool IsEmpty
            {
                get
                {
                    foreach (var kv in TrisByMaterial) if (kv.Value.Count > 0) return false;
                    return true;
                }
            }
        }

        private sealed class Material
        {
            public string Name;
            public double R, G, B, Ambient, Diffuse, Specular, Shininess, Transparency;
        }

        private ExportOptions _opt;
        private ExportResult _result;

        private readonly List<double> _verts = new List<double>();
        private readonly List<double> _norms = new List<double>();
        private readonly Dictionary<VKey, int> _vertIndex = new Dictionary<VKey, int>();
        private readonly Dictionary<VKey, int> _normIndex = new Dictionary<VKey, int>();
        private readonly List<MeshGroup> _groups = new List<MeshGroup>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private readonly List<string> _materialOrder = new List<string>();
        private readonly Dictionary<string, int> _nameCounter = new Dictionary<string, int>();

        private static readonly double[] DefaultColor = { 0.75, 0.75, 0.75, 1.0, 1.0, 0.3, 0.3, 0.0, 0.0 };

        public ExportResult Export(ModelDoc2 doc, string objPath, ExportOptions opt)
        {
            _opt = opt;
            _result = new ExportResult();

            int type = doc.GetType();
            if (type == (int)swDocumentTypes_e.swDocPART)
                CollectPart(doc);
            else if (type == (int)swDocumentTypes_e.swDocASSEMBLY)
                CollectAssembly(doc);
            else
                throw new InvalidOperationException("Desteklenmeyen belge türü.");

            if (_groups.Count == 0)
                _result.Warnings.Add("Aktarılacak görünür gövde bulunamadı.");

            Write(objPath, doc);

            _result.Objects = _groups.Count;
            _result.Vertices = _verts.Count / 3;
            _result.Normals = _norms.Count / 3;
            _result.Materials = _materialOrder.Count;
            return _result;
        }

        // -----------------------------------------------------------------
        // Gövde toplama
        // -----------------------------------------------------------------
        private void CollectPart(ModelDoc2 doc)
        {
            var part = (PartDoc)doc;
            bool visibleOnly = !_opt.IncludeHidden;
            double[] docColor = doc.MaterialPropertyValues as double[];
            string partName = Path.GetFileNameWithoutExtension(doc.GetTitle() ?? "Part");

            AddBodies(part.GetBodies2((int)swBodyType_e.swSolidBody, visibleOnly) as object[], partName, null, null, docColor);
            if (_opt.IncludeSurfaces)
                AddBodies(part.GetBodies2((int)swBodyType_e.swSheetBody, visibleOnly) as object[], partName, null, null, docColor);
        }

        private void CollectAssembly(ModelDoc2 doc)
        {
            var asm = (AssemblyDoc)doc;

            // Hafif (lightweight) bileşenlerin geometrisi okunamaz; çözümle.
            try { asm.ResolveAllLightWeightComponents(false); } catch { }

            object[] comps = asm.GetComponents(false) as object[];
            if (comps == null) return;

            foreach (object o in comps)
            {
                var comp = o as Component2;
                if (comp == null) continue;
                if (comp.IsSuppressed()) continue;
                if (SafeIsEnvelope(comp)) continue;
                if (!_opt.IncludeHidden && !IsEffectivelyVisible(comp)) continue;

                int supp = comp.GetSuppression();
                if (supp == (int)swComponentSuppressionState_e.swComponentLightweight ||
                    supp == (int)swComponentSuppressionState_e.swComponentFullyLightweight)
                {
                    _result.Warnings.Add(comp.Name2 + ": hafif modda, atlandı.");
                    continue;
                }

                double[] xf = null;
                MathTransform mt = comp.Transform2;
                if (mt != null) xf = mt.ArrayData as double[];

                double[] compColor = comp.MaterialPropertyValues as double[];
                if (compColor == null)
                {
                    var cdoc = comp.GetModelDoc2() as ModelDoc2;
                    if (cdoc != null) compColor = cdoc.MaterialPropertyValues as double[];
                }

                object info;
                AddBodies(comp.GetBodies3((int)swBodyType_e.swSolidBody, out info) as object[], comp.Name2, xf, comp, compColor);
                if (_opt.IncludeSurfaces)
                    AddBodies(comp.GetBodies3((int)swBodyType_e.swSheetBody, out info) as object[], comp.Name2, xf, comp, compColor);
            }
        }

        private static bool SafeIsEnvelope(Component2 comp)
        {
            try { return comp.IsEnvelope(); } catch { return false; }
        }

        private static bool IsEffectivelyVisible(Component2 comp)
        {
            Component2 c = comp;
            while (c != null)
            {
                if (c.Visible != (int)swComponentVisibilityState_e.swComponentVisible) return false;
                c = c.GetParent() as Component2;
            }
            return true;
        }

        private void AddBodies(object[] bodies, string ownerName, double[] xf, Component2 comp, double[] fallbackColor)
        {
            if (bodies == null) return;
            foreach (object o in bodies)
            {
                var body = o as Body2;
                if (body == null) continue;
                if (!_opt.IncludeHidden && comp != null && !body.Visible) continue;

                string name = ownerName + "_" + (body.Name ?? "Body");
                AddBody(body, name, xf, fallbackColor);
            }
        }

        // -----------------------------------------------------------------
        // Tesselasyon
        // -----------------------------------------------------------------
        private void AddBody(Body2 body, string name, double[] xf, double[] fallbackColor)
        {
            var group = new MeshGroup { Name = UniqueName(Sanitize(name)) };

            double[] bodyColor = body.MaterialPropertyValues2 as double[];
            double[] baseColor = bodyColor ?? fallbackColor ?? DefaultColor;

            bool hadNullTess = false;
            var p = new double[3][];
            var n = new double[3][];

            Face2 face = body.GetFirstFace() as Face2;
            while (face != null)
            {
                float[] tris = face.GetTessTriangles(true) as float[];
                float[] norms = face.GetTessNorms() as float[];

                if (tris == null || tris.Length < 9)
                {
                    hadNullTess = true;
                }
                else
                {
                    double[] color = (face.MaterialPropertyValues as double[]) ?? baseColor;
                    List<int> list = group.Get(GetMaterial(color));
                    bool hasNorms = norms != null && norms.Length == tris.Length;

                    for (int t = 0; t + 8 < tris.Length; t += 9)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            int i = t + k * 3;
                            p[k] = TransformPoint(tris[i], tris[i + 1], tris[i + 2], xf);
                            n[k] = hasNorms ? TransformNormal(norms[i], norms[i + 1], norms[i + 2], xf) : null;
                        }

                        // Geometrik normal
                        double ux = p[1][0] - p[0][0], uy = p[1][1] - p[0][1], uz = p[1][2] - p[0][2];
                        double vx = p[2][0] - p[0][0], vy = p[2][1] - p[0][1], vz = p[2][2] - p[0][2];
                        double gx = uy * vz - uz * vy, gy = uz * vx - ux * vz, gz = ux * vy - uy * vx;
                        double gl = Math.Sqrt(gx * gx + gy * gy + gz * gz);
                        if (gl < 1e-12) continue; // dejenere üçgen

                        if (!hasNorms)
                        {
                            var g = new[] { gx / gl, gy / gl, gz / gl };
                            n[0] = n[1] = n[2] = g;
                        }
                        else
                        {
                            // Sargı yönünü normallerle uyumlu hale getir (aynalı bileşenler dahil)
                            double ax = n[0][0] + n[1][0] + n[2][0];
                            double ay = n[0][1] + n[1][1] + n[2][1];
                            double az = n[0][2] + n[1][2] + n[2][2];
                            if (gx * ax + gy * ay + gz * az < 0)
                            {
                                var tp = p[1]; p[1] = p[2]; p[2] = tp;
                                var tn = n[1]; n[1] = n[2]; n[2] = tn;
                            }
                        }

                        for (int k = 0; k < 3; k++)
                        {
                            list.Add(AddVertex(p[k]));
                            list.Add(AddNormal(n[k]));
                        }
                        _result.Triangles++;
                    }
                }

                face = face.GetNextFace() as Face2;
            }

            if (hadNullTess)
                _result.Warnings.Add(group.Name + ": bazı yüzlerin tesselasyonu alınamadı (gövde hiç görüntülenmemiş olabilir).");

            if (!group.IsEmpty) _groups.Add(group);
        }

        /// <summary>
        /// MathTransform.ArrayData: [0..8] dönüşüm matrisi, [9..11] öteleme, [12] ölçek.
        /// SOLIDWORKS satır-vektör kuralı: p' = s * (p · R) + T
        /// </summary>
        private double[] TransformPoint(double x, double y, double z, double[] m)
        {
            double rx = x, ry = y, rz = z;
            if (m != null && m.Length >= 13)
            {
                double s = m[12] == 0 ? 1.0 : m[12];
                rx = (x * m[0] + y * m[3] + z * m[6]) * s + m[9];
                ry = (x * m[1] + y * m[4] + z * m[7]) * s + m[10];
                rz = (x * m[2] + y * m[5] + z * m[8]) * s + m[11];
            }
            return new[] { rx * _opt.Scale, ry * _opt.Scale, rz * _opt.Scale };
        }

        private static double[] TransformNormal(double x, double y, double z, double[] m)
        {
            double rx = x, ry = y, rz = z;
            if (m != null && m.Length >= 9)
            {
                rx = x * m[0] + y * m[3] + z * m[6];
                ry = x * m[1] + y * m[4] + z * m[7];
                rz = x * m[2] + y * m[5] + z * m[8];
            }
            double l = Math.Sqrt(rx * rx + ry * ry + rz * rz);
            if (l < 1e-12) return new[] { 0.0, 0.0, 1.0 };
            return new[] { rx / l, ry / l, rz / l };
        }

        private int AddVertex(double[] v)
        {
            // 1e-6 çıktı birimi hassasiyetinde kaynak
            var key = new VKey((long)Math.Round(v[0] * 1e6), (long)Math.Round(v[1] * 1e6), (long)Math.Round(v[2] * 1e6));
            int idx;
            if (_vertIndex.TryGetValue(key, out idx)) return idx;
            idx = _verts.Count / 3;
            _verts.Add(v[0]); _verts.Add(v[1]); _verts.Add(v[2]);
            _vertIndex[key] = idx;
            return idx;
        }

        private int AddNormal(double[] v)
        {
            var key = new VKey((long)Math.Round(v[0] * 1e5), (long)Math.Round(v[1] * 1e5), (long)Math.Round(v[2] * 1e5));
            int idx;
            if (_normIndex.TryGetValue(key, out idx)) return idx;
            idx = _norms.Count / 3;
            _norms.Add(v[0]); _norms.Add(v[1]); _norms.Add(v[2]);
            _normIndex[key] = idx;
            return idx;
        }

        // -----------------------------------------------------------------
        // Malzemeler
        // -----------------------------------------------------------------
        /// <summary>MaterialPropertyValues: R,G,B,Ambient,Diffuse,Specular,Shininess,Transparency,Emission</summary>
        private string GetMaterial(double[] c)
        {
            if (c == null || c.Length < 3) c = DefaultColor;

            double r = Clamp01(c[0]), g = Clamp01(c[1]), b = Clamp01(c[2]);
            double tr = c.Length > 7 ? Clamp01(c[7]) : 0.0;

            string name = string.Format(Inv, "mat_{0:X2}{1:X2}{2:X2}",
                (int)Math.Round(r * 255), (int)Math.Round(g * 255), (int)Math.Round(b * 255));
            if (tr > 0.001) name += string.Format(Inv, "_t{0:00}", (int)Math.Round(tr * 99));

            if (!_materials.ContainsKey(name))
            {
                _materials[name] = new Material
                {
                    Name = name,
                    R = r, G = g, B = b,
                    Ambient = c.Length > 3 ? Clamp01(c[3]) : 1.0,
                    Diffuse = c.Length > 4 ? Clamp01(c[4]) : 1.0,
                    Specular = c.Length > 5 ? Clamp01(c[5]) : 0.3,
                    Shininess = c.Length > 6 ? Clamp01(c[6]) : 0.3,
                    Transparency = tr
                };
                _materialOrder.Add(name);
            }
            return name;
        }

        private static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }

        // -----------------------------------------------------------------
        // Yazma
        // -----------------------------------------------------------------
        private void Write(string objPath, ModelDoc2 doc)
        {
            string mtlPath = Path.ChangeExtension(objPath, ".mtl");
            var utf8 = new UTF8Encoding(false);

            using (var w = new StreamWriter(objPath, false, utf8, 1 << 16))
            {
                w.NewLine = "\n";
                w.WriteLine("# SOLIDWORKS OBJ Exporter");
                w.WriteLine("# Kaynak: " + (doc.GetPathName() ?? doc.GetTitle()));
                w.WriteLine("# Birim: " + _opt.UnitName);
                w.WriteLine("# Tarih: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", Inv));
                if (_opt.WriteMtl) w.WriteLine("mtllib " + Path.GetFileName(mtlPath));
                w.WriteLine();

                for (int i = 0; i < _verts.Count; i += 3)
                    w.WriteLine("v " + F(_verts[i]) + " " + F(_verts[i + 1]) + " " + F(_verts[i + 2]));
                w.WriteLine();

                for (int i = 0; i < _norms.Count; i += 3)
                    w.WriteLine("vn " + FN(_norms[i]) + " " + FN(_norms[i + 1]) + " " + FN(_norms[i + 2]));
                w.WriteLine();

                var sb = new StringBuilder(96);
                foreach (MeshGroup g in _groups)
                {
                    w.WriteLine("o " + g.Name);
                    foreach (string mat in g.MaterialOrder)
                    {
                        List<int> t = g.TrisByMaterial[mat];
                        if (t.Count == 0) continue;
                        if (_opt.WriteMtl) w.WriteLine("usemtl " + mat);
                        w.WriteLine("s off");
                        for (int i = 0; i < t.Count; i += 6)
                        {
                            sb.Clear();
                            sb.Append("f ");
                            sb.Append(t[i] + 1).Append("//").Append(t[i + 1] + 1).Append(' ');
                            sb.Append(t[i + 2] + 1).Append("//").Append(t[i + 3] + 1).Append(' ');
                            sb.Append(t[i + 4] + 1).Append("//").Append(t[i + 5] + 1);
                            w.WriteLine(sb.ToString());
                        }
                    }
                    w.WriteLine();
                }
            }

            if (_opt.WriteMtl)
            {
                using (var w = new StreamWriter(mtlPath, false, utf8))
                {
                    w.NewLine = "\n";
                    w.WriteLine("# SOLIDWORKS OBJ Exporter malzemeleri");
                    foreach (string name in _materialOrder)
                    {
                        Material m = _materials[name];
                        w.WriteLine();
                        w.WriteLine("newmtl " + m.Name);
                        w.WriteLine("Ka " + F3(m.R * m.Ambient * 0.2) + " " + F3(m.G * m.Ambient * 0.2) + " " + F3(m.B * m.Ambient * 0.2));
                        w.WriteLine("Kd " + F3(m.R) + " " + F3(m.G) + " " + F3(m.B));
                        w.WriteLine("Ks " + F3(m.Specular) + " " + F3(m.Specular) + " " + F3(m.Specular));
                        w.WriteLine("Ns " + F3(Math.Max(1.0, m.Shininess * 1000.0)));
                        w.WriteLine("d " + F3(1.0 - m.Transparency));
                        w.WriteLine("illum 2");
                    }
                }
            }
        }

        // Türkçe yerel ayarda virgül yerine nokta yazılması için InvariantCulture şart.
        private static string F(double v) { return v.ToString("0.######", Inv); }
        private static string FN(double v) { return v.ToString("0.#####", Inv); }
        private static string F3(double v) { return v.ToString("0.###", Inv); }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Object";
            var sb = new StringBuilder(s.Length);
            foreach (char ch in s)
                sb.Append(char.IsWhiteSpace(ch) || ch == '/' || ch == '\\' || ch == '#' ? '_' : ch);
            return sb.ToString();
        }

        private string UniqueName(string name)
        {
            int count;
            if (_nameCounter.TryGetValue(name, out count))
            {
                _nameCounter[name] = count + 1;
                return name + "_" + (count + 1).ToString(Inv);
            }
            _nameCounter[name] = 1;
            return name;
        }
    }
}
