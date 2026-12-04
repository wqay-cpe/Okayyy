// StyleMod - ModCore.cs  (Unity 4.6 / Mono 2.x, C# 3 compatible, tanpa LINQ)
// Folder mod (BUKAN /data):  /sdcard/StyleMeMod/
//   textures/<kategori>/nama.png  (+ nama_thumb.png opsional)   -> ganti tekstur wajah/skin/baju
//   models/<kategori>/nama.glb    (+ nama.png thumbnail opsional) -> ganti/tambah model
// Pemakaian: pilih bagian karakter di kolom kiri, lalu tap thumbnail di kanan.
// Tombol "MOD" kecil di pojok kiri atas membuka/menutup menu.
// Titik masuk: StyleMod.ModCore.Boot()  (dipanggil satu kali dari Awake script game manapun)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace StyleMod
{
    public static class ModCore
    {
        public const string Root = "/sdcard/StyleMeMod/";
        static GameObject go;
        public static void Boot()
        {
            if (go != null) return;
            try { Directory.CreateDirectory(Root + "textures/skin"); Directory.CreateDirectory(Root + "textures/face");
                  Directory.CreateDirectory(Root + "textures/clothes"); Directory.CreateDirectory(Root + "models/clothes"); } catch (Exception) { }
            go = new GameObject("StyleModMenu");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<ModMenu>();
        }
    }

    public class ModItem
    {
        public string path, name, category; public bool isModel; public Texture2D thumb;
    }

    public class ModMenu : MonoBehaviour
    {
        List<ModItem> items = new List<ModItem>();
        List<string> cats = new List<string>();
        SkinnedMeshRenderer[] targets = new SkinnedMeshRenderer[0];
        SkinnedMeshRenderer sel;
        int catIdx = 0; bool open = false;
        Vector2 scrollT, scrollC, scrollI; string status = "";
        float nextRefresh = 0f;
        Texture2D bg;
        Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        List<GameObject> spawned = new List<GameObject>();
        List<SkinnedMeshRenderer> hidden = new List<SkinnedMeshRenderer>();

        void Start()
        {
            bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.07f, 0.07f, 0.10f, 1f)); bg.Apply();
            StartCoroutine(Scan());
        }

        void Update()
        {
            if (open && Time.realtimeSinceStartup > nextRefresh) { nextRefresh = Time.realtimeSinceStartup + 1f; RefreshTargets(); }
        }

        List<ModItem> ListItems()
        {
            List<ModItem> list = new List<ModItem>();
            cats.Clear();
            string[] kinds = { "textures", "models" };
            for (int k = 0; k < 2; k++)
            {
                string kd = ModCore.Root + kinds[k];
                try
                {
                    if (!Directory.Exists(kd)) continue;
                    foreach (string cd in Directory.GetDirectories(kd))
                    {
                        string cat = Path.GetFileName(cd);
                        if (!cats.Contains(cat)) cats.Add(cat);
                        foreach (string f in Directory.GetFiles(cd))
                        {
                            string ext = Path.GetExtension(f).ToLower();
                            string nm = Path.GetFileNameWithoutExtension(f);
                            if (nm.EndsWith("_thumb")) continue;
                            bool model = ext == ".glb";
                            if (!(model || ext == ".png" || ext == ".jpg" || ext == ".jpeg")) continue;
                            if (model != (k == 1)) continue;
                            ModItem it = new ModItem(); it.path = f; it.name = nm; it.category = cat; it.isModel = model;
                            list.Add(it);
                        }
                    }
                }
                catch (Exception e) { status = "Folder tidak bisa dibaca: " + e.Message; }
            }
            return list;
        }

        IEnumerator Scan()
        {
            List<ModItem> list = ListItems();
            foreach (ModItem it in list)
            {
                string dir = Path.GetDirectoryName(it.path);
                string tp = Path.Combine(dir, it.name + (it.isModel ? ".png" : "_thumb.png"));
                string src = File.Exists(tp) ? tp : (it.isModel ? null : it.path);
                if (src != null)
                {
                    WWW w = new WWW("file://" + src);
                    yield return w;
                    if (string.IsNullOrEmpty(w.error)) it.thumb = w.texture;
                }
            }
            items = list;
            if (catIdx >= cats.Count) catIdx = 0;
            if (status == "" || status.StartsWith("Folder tidak")) { if (!status.StartsWith("Folder tidak")) status = "Siap"; }
        }

        void RefreshTargets()
        {
            targets = (SkinnedMeshRenderer[])FindObjectsOfType(typeof(SkinnedMeshRenderer));
            if (sel == null && targets.Length > 0) sel = targets[0];
        }

        void OnGUI()
        {
            if (bg == null) return;
            float s = Mathf.Min(Screen.width, Screen.height) / 400f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float W = Screen.width / s, H = Screen.height / s;
            if (GUI.Button(new Rect(4, 4, 56, 34), "MOD")) { open = !open; if (open) { RefreshTargets(); StartCoroutine(Scan()); } }
            if (!open) return;

            Rect p = new Rect(4, 42, W - 8, H - 48);
            GUI.DrawTexture(p, bg);
            float x = p.x + 6, w = p.width - 12, y = p.y + 4;
            GUI.Label(new Rect(x, y, w, 40), status + "  [" + targets.Length + " bagian, " + items.Count + " item]"); y += 40;

            GUI.Label(new Rect(x, y, w, 20), "1) Pilih bagian karakter:"); y += 22;
            float lh = 130;
            scrollT = GUI.BeginScrollView(new Rect(x, y, w, lh), scrollT, new Rect(0, 0, w - 20, targets.Length * 34));
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                GUI.color = targets[i] == sel ? Color.yellow : Color.white;
                if (GUI.Button(new Rect(0, i * 34, w - 20, 32), targets[i].name)) sel = targets[i];
            }
            GUI.color = Color.white; GUI.EndScrollView(); y += lh + 6;

            GUI.Label(new Rect(x, y, w, 20), "2) Pilih kategori:"); y += 22;
            scrollC = GUI.BeginScrollView(new Rect(x, y, w, 46), scrollC, new Rect(0, 0, Mathf.Max(w, cats.Count * 100), 34));
            for (int c = 0; c < cats.Count; c++)
            {
                GUI.color = c == catIdx ? Color.yellow : Color.white;
                if (GUI.Button(new Rect(c * 100, 0, 96, 32), cats[c])) catIdx = c;
            }
            GUI.color = Color.white; GUI.EndScrollView(); y += 50;

            GUI.Label(new Rect(x, y, w, 20), "3) Tap item untuk memakai:"); y += 22;
            float bh = 40;
            float gh = p.yMax - y - bh - 10;
            List<ModItem> vis = new List<ModItem>();
            foreach (ModItem it in items) if (catIdx < cats.Count && it.category == cats[catIdx]) vis.Add(it);
            int cols = 3; float tw = (w - 20 - 12) / cols, th = tw + 22;
            int rows = (vis.Count + cols - 1) / cols;
            scrollI = GUI.BeginScrollView(new Rect(x, y, w, gh), scrollI, new Rect(0, 0, w - 20, rows * (th + 6)));
            for (int i = 0; i < vis.Count; i++)
            {
                Rect r = new Rect((i % cols) * (tw + 6), (i / cols) * (th + 6), tw, th);
                Rect br = new Rect(r.x, r.y, tw, tw);
                if (GUI.Button(br, GUIContent.none)) Apply(vis[i]);
                if (vis[i].thumb != null) GUI.DrawTexture(new Rect(br.x + 3, br.y + 3, tw - 6, tw - 6), vis[i].thumb, ScaleMode.ScaleToFit);
                else GUI.Label(new Rect(br.x + 3, br.y + 3, tw - 6, tw - 6), vis[i].isModel ? "GLB" : "IMG");
                GUI.Label(new Rect(r.x, r.y + tw, tw, 22), vis[i].name);
            }
            GUI.EndScrollView();

            float by = p.yMax - bh - 4, bw = (w - 12) / 3;
            if (GUI.Button(new Rect(x, by, bw, bh), "Muat ulang")) { RefreshTargets(); StartCoroutine(Scan()); }
            if (GUI.Button(new Rect(x + bw + 6, by, bw, bh), "Reset GLB")) { foreach (GameObject g in spawned) if (g) Destroy(g); spawned.Clear(); foreach (SkinnedMeshRenderer h in hidden) if (h) h.enabled = true; hidden.Clear(); status = "GLB dihapus"; }
            if (GUI.Button(new Rect(x + 2 * (bw + 6), by, bw, bh), "Tutup")) open = false;
        }

        void Apply(ModItem it)
        {
            try
            {
                SkinnedMeshRenderer t = sel;
                if (t == null && targets.Length > 0) t = targets[0];
                if (t == null) { status = "Belum ada karakter. Buka layar dandan dulu"; return; }
                if (!it.isModel)
                {
                    Texture2D tex;
                    if (!texCache.TryGetValue(it.path, out tex)) { tex = new Texture2D(4, 4); tex.LoadImage(File.ReadAllBytes(it.path)); texCache[it.path] = tex; }
                    foreach (Material m in t.materials) m.mainTexture = tex;
                    status = "Tekstur " + it.name + " -> " + t.name;
                }
                else
                {
                    string info;
                    GameObject g = GlbLoader.Load(it.path, t, it.name, out info);
                    spawned.Add(g); t.enabled = false; if (!hidden.Contains(t)) hidden.Add(t);
                    status = it.name + " -> " + t.name + ": " + info;
                }
            }
            catch (Exception e) { status = "Gagal: " + e.Message; }
        }
    }

    // ---------------- JSON mini ----------------
    public static class Json
    {
        public static object Parse(string s) { int i = 0; return Val(s, ref i); }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Val(string s, ref int i)
        {
            Ws(s, ref i); char c = s[i];
            if (c == '{') { Dictionary<string, object> d = new Dictionary<string, object>(); i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true) { Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); i++; d[k] = Val(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; } i++; return d; } }
            if (c == '[') { List<object> l = new List<object>(); i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true) { l.Add(Val(s, ref i)); Ws(s, ref i); if (s[i] == ',') { i++; continue; } i++; return l; } }
            if (c == '"') return Str(s, ref i);
            if (s.Substring(i, 4) == "true") { i += 4; return true; }
            if (s.Substring(i, 5) == "false") { i += 5; return false; }
            if (s.Substring(i, 4) == "null") { i += 4; return null; }
            int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), System.Globalization.CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i)
        {
            StringBuilder sb = new StringBuilder(); i++;
            while (s[i] != '"') { if (s[i] == '\\') { i++; char e = s[i];
                    if (e == 'n') sb.Append('\n'); else if (e == 't') sb.Append('\t'); else if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; } else sb.Append(e); }
                else sb.Append(s[i]); i++; }
            i++; return sb.ToString();
        }
    }

    // ---------------- GLB loader ----------------
    public static class GlbLoader
    {
        static Dictionary<string, object> D(object o) { return (Dictionary<string, object>)o; }
        static List<object> L(object o) { return (List<object>)o; }
        static int I(object o) { return (int)(double)o; }

        public static GameObject Load(string path, SkinnedMeshRenderer target, string name, out string info)
        {
            byte[] b = File.ReadAllBytes(path);
            if (b.Length < 20 || BitConverter.ToUInt32(b, 0) != 0x46546C67) throw new Exception("bukan file GLB");
            int jl = (int)BitConverter.ToUInt32(b, 12);
            Dictionary<string, object> j = D(Json.Parse(Encoding.UTF8.GetString(b, 20, jl)));
            int binOff = 20 + jl + 8;
            List<object> nodes = j.ContainsKey("nodes") ? L(j["nodes"]) : new List<object>();
            int meshNode = -1; for (int n = 0; n < nodes.Count; n++) if (D(nodes[n]).ContainsKey("mesh")) { meshNode = n; break; }
            int meshIdx = meshNode >= 0 ? I(D(nodes[meshNode])["mesh"]) : 0;
            Dictionary<string, object> prim = D(L(D(L(j["meshes"])[meshIdx])["primitives"])[0]);
            Dictionary<string, object> at = D(prim["attributes"]);

            Vector3[] pos = V3(j, b, binOff, I(at["POSITION"]));
            Vector3[] nor = at.ContainsKey("NORMAL") ? V3(j, b, binOff, I(at["NORMAL"])) : null;
            Vector2[] uv = at.ContainsKey("TEXCOORD_0") ? V2(j, b, binOff, I(at["TEXCOORD_0"])) : null;
            int[] idx = Idx(j, b, binOff, I(prim["indices"]));
            if (pos.Length > 65000) throw new Exception("vertex terlalu banyak: " + pos.Length);
            for (int i = 0; i < pos.Length; i++) pos[i].x = -pos[i].x;               // glTF (kanan) -> Unity (kiri)
            if (nor != null) for (int i = 0; i < nor.Length; i++) nor[i].x = -nor[i].x;
            if (uv != null) for (int i = 0; i < uv.Length; i++) uv[i].y = 1f - uv[i].y;
            for (int i = 0; i < idx.Length; i += 3) { int t = idx[i]; idx[i] = idx[i + 2]; idx[i + 2] = t; }

            // --- sesuaikan ukuran dan posisi GLB ke bagian karakter yang dipilih ---
            Mesh tm = target.sharedMesh;
            Vector3 gmin = pos[0], gmax = pos[0];
            for (int i = 1; i < pos.Length; i++)
            {
                gmin = new Vector3(Mathf.Min(gmin.x, pos[i].x), Mathf.Min(gmin.y, pos[i].y), Mathf.Min(gmin.z, pos[i].z));
                gmax = new Vector3(Mathf.Max(gmax.x, pos[i].x), Mathf.Max(gmax.y, pos[i].y), Mathf.Max(gmax.z, pos[i].z));
            }
            Vector3 gsize = gmax - gmin, gcen = (gmax + gmin) * 0.5f;
            float k = 1f; Vector3 tcen = gcen;
            if (tm != null)
            {
                Bounds tb = tm.bounds;
                float te = Mathf.Max(tb.size.x, Mathf.Max(tb.size.y, tb.size.z));
                float ge = Mathf.Max(0.0001f, Mathf.Max(gsize.x, Mathf.Max(gsize.y, gsize.z)));
                if (te > 0f) k = te / ge;
                tcen = tb.center;
            }
            for (int i = 0; i < pos.Length; i++) pos[i] = (pos[i] - gcen) * k + tcen;

            Mesh m = new Mesh(); m.name = name; m.vertices = pos; if (nor != null) m.normals = nor; if (uv != null) m.uv = uv; m.triangles = idx;
            if (nor == null) m.RecalculateNormals();

            GameObject g = new GameObject("mod_" + name);
            g.layer = target.gameObject.layer;                                        // kamera game hanya menggambar layer tertentu
            g.transform.parent = target.transform.parent; g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            SkinnedMeshRenderer smr = g.AddComponent<SkinnedMeshRenderer>();

            Transform[] tbones = target.bones != null ? target.bones : new Transform[0];
            Matrix4x4[] tbind = (tm != null && tm.bindposes != null) ? tm.bindposes : new Matrix4x4[0];
            Dictionary<string, int> tIdx = new Dictionary<string, int>();
            for (int i = 0; i < tbones.Length; i++) if (tbones[i] != null) tIdx[tbones[i].name] = i;
            Transform fb = tbones.Length > 0 && tbones[0] != null ? tbones[0] : (target.rootBone != null ? target.rootBone : target.transform);
            Matrix4x4 fbind = tbind.Length > 0 ? tbind[0] : Matrix4x4.identity;

            bool skinned = at.ContainsKey("JOINTS_0") && at.ContainsKey("WEIGHTS_0") && j.ContainsKey("skins");
            int found = 0, total = 0;
            if (skinned)
            {
                List<object> joints = L(D(L(j["skins"])[0])["joints"]);
                total = joints.Count;
                Transform[] bones = new Transform[total]; Matrix4x4[] bind = new Matrix4x4[total];
                for (int q = 0; q < total; q++)
                {
                    Dictionary<string, object> jn = D(nodes[I(joints[q])]); int ti;
                    string nm = jn.ContainsKey("name") ? (string)jn["name"] : "";
                    if (tIdx.TryGetValue(nm, out ti) && ti < tbind.Length) { bones[q] = tbones[ti]; bind[q] = tbind[ti]; found++; }
                    else { bones[q] = fb; bind[q] = fbind; }
                }
                Vector4[] jw = F4(j, b, binOff, I(at["JOINTS_0"])); Vector4[] wt = F4(j, b, binOff, I(at["WEIGHTS_0"]));
                BoneWeight[] bw = new BoneWeight[pos.Length];
                for (int i = 0; i < bw.Length; i++) { bw[i].boneIndex0 = (int)jw[i].x; bw[i].boneIndex1 = (int)jw[i].y; bw[i].boneIndex2 = (int)jw[i].z; bw[i].boneIndex3 = (int)jw[i].w;
                    bw[i].weight0 = wt[i].x; bw[i].weight1 = wt[i].y; bw[i].weight2 = wt[i].z; bw[i].weight3 = wt[i].w; }
                m.boneWeights = bw; m.bindposes = bind; smr.bones = bones;
            }
            else
            {   // GLB tanpa skin: tempel kaku ke tulang pertama karakter
                BoneWeight[] bw = new BoneWeight[pos.Length];
                for (int i = 0; i < bw.Length; i++) { bw[i].boneIndex0 = 0; bw[i].weight0 = 1f; }
                m.boneWeights = bw; m.bindposes = new Matrix4x4[] { fbind }; smr.bones = new Transform[] { fb };
            }
            smr.rootBone = target.rootBone != null ? target.rootBone : fb;
            m.RecalculateBounds(); smr.sharedMesh = m; smr.updateWhenOffscreen = true;

            Material mat = target.sharedMaterial != null ? new Material(target.sharedMaterial) : new Material(Shader.Find("Diffuse"));
            Texture2D tex = BaseColor(j, b, binOff, prim);
            if (tex != null) mat.mainTexture = tex;
            smr.sharedMaterial = mat;
            info = "v=" + pos.Length + (skinned ? " tulang " + found + "/" + total : " statis") + " skala " + k.ToString("F3") + " layer " + g.layer + (tex != null ? " tekstur ada" : " tanpa tekstur");
            return g;
        }

        static Texture2D BaseColor(Dictionary<string, object> j, byte[] b, int binOff, Dictionary<string, object> prim)
        {
            if (!prim.ContainsKey("material") || !j.ContainsKey("materials") || !j.ContainsKey("textures")) return null;
            Dictionary<string, object> mt = D(L(j["materials"])[I(prim["material"])]);
            if (!mt.ContainsKey("pbrMetallicRoughness")) return null;
            Dictionary<string, object> pbr = D(mt["pbrMetallicRoughness"]); if (!pbr.ContainsKey("baseColorTexture")) return null;
            int ti = I(D(pbr["baseColorTexture"])["index"]); int src = I(D(L(j["textures"])[ti])["source"]);
            Dictionary<string, object> im = D(L(j["images"])[src]); if (!im.ContainsKey("bufferView")) return null;
            Dictionary<string, object> bv = D(L(j["bufferViews"])[I(im["bufferView"])]);
            int off = binOff + (bv.ContainsKey("byteOffset") ? I(bv["byteOffset"]) : 0), len = I(bv["byteLength"]);
            byte[] png = new byte[len]; Buffer.BlockCopy(b, off, png, 0, len);
            Texture2D t = new Texture2D(4, 4); t.LoadImage(png); return t;
        }

        // ---- accessor readers ----
        static float[] F(Dictionary<string, object> j, byte[] b, int binOff, int acc, int comps)
        {
            Dictionary<string, object> a = D(L(j["accessors"])[acc]); Dictionary<string, object> bv = D(L(j["bufferViews"])[I(a["bufferView"])]);
            int off = binOff + (bv.ContainsKey("byteOffset") ? I(bv["byteOffset"]) : 0) + (a.ContainsKey("byteOffset") ? I(a["byteOffset"]) : 0);
            int cnt = I(a["count"]), ct = I(a["componentType"]), sz = ct == 5126 ? 4 : (ct == 5123 ? 2 : 1);
            int stride = bv.ContainsKey("byteStride") ? I(bv["byteStride"]) : comps * sz;
            bool norm = a.ContainsKey("normalized") && (bool)a["normalized"];
            float[] r = new float[cnt * comps];
            for (int i = 0; i < cnt; i++) for (int c = 0; c < comps; c++)
            {
                int p = off + i * stride + c * sz; float v;
                if (ct == 5126) v = BitConverter.ToSingle(b, p);
                else if (ct == 5123) { v = BitConverter.ToUInt16(b, p); if (norm) v /= 65535f; }
                else { v = b[p]; if (norm) v /= 255f; }
                r[i * comps + c] = v;
            }
            return r;
        }
        static Vector3[] V3(Dictionary<string, object> j, byte[] b, int o, int a) { float[] f = F(j, b, o, a, 3); Vector3[] r = new Vector3[f.Length / 3]; for (int i = 0; i < r.Length; i++) r[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return r; }
        static Vector2[] V2(Dictionary<string, object> j, byte[] b, int o, int a) { float[] f = F(j, b, o, a, 2); Vector2[] r = new Vector2[f.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(f[i * 2], f[i * 2 + 1]); return r; }
        static Vector4[] F4(Dictionary<string, object> j, byte[] b, int o, int a) { float[] f = F(j, b, o, a, 4); Vector4[] r = new Vector4[f.Length / 4]; for (int i = 0; i < r.Length; i++) r[i] = new Vector4(f[i * 4], f[i * 4 + 1], f[i * 4 + 2], f[i * 4 + 3]); return r; }
        static int[] Idx(Dictionary<string, object> j, byte[] b, int binOff, int acc)
        {
            Dictionary<string, object> a = D(L(j["accessors"])[acc]); Dictionary<string, object> bv = D(L(j["bufferViews"])[I(a["bufferView"])]);
            int off = binOff + (bv.ContainsKey("byteOffset") ? I(bv["byteOffset"]) : 0) + (a.ContainsKey("byteOffset") ? I(a["byteOffset"]) : 0);
            int cnt = I(a["count"]), ct = I(a["componentType"]); int[] r = new int[cnt];
            for (int i = 0; i < cnt; i++) r[i] = ct == 5125 ? (int)BitConverter.ToUInt32(b, off + i * 4) : (ct == 5123 ? BitConverter.ToUInt16(b, off + i * 2) : b[off + i]);
            return r;
        }
    }
}
