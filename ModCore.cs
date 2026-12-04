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
        int catIdx = 0, tgtIdx = 0; bool open = false; Vector2 scrollT, scrollI; string status = "";
        Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        List<GameObject> spawned = new List<GameObject>();

        void Start() { StartCoroutine(Scan()); }

        IEnumerator Scan()
        {
            items.Clear(); cats.Clear();
            string[] kinds = { "textures", "models" };
            for (int k = 0; k < 2; k++)
            {
                string kd = ModCore.Root + kinds[k];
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
                        string tp = Path.Combine(cd, nm + (model ? ".png" : "_thumb.png"));
                        WWW w = new WWW("file://" + (File.Exists(tp) ? tp : (model ? null : f)));
                        if (File.Exists(tp) || !model) { yield return w; if (string.IsNullOrEmpty(w.error)) it.thumb = w.texture; }
                        items.Add(it);
                    }
                }
            }
            status = items.Count + " item dimuat dari " + ModCore.Root;
        }

        void RefreshTargets() { targets = (SkinnedMeshRenderer[])FindObjectsOfType(typeof(SkinnedMeshRenderer)); if (tgtIdx >= targets.Length) tgtIdx = 0; }

        void OnGUI()
        {
            float s = Screen.height / 480f; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float W = Screen.width / s, H = Screen.height / s;
            if (GUI.Button(new Rect(4, 4, 44, 26), "MOD")) { open = !open; if (open) { RefreshTargets(); StartCoroutine(Scan()); } }
            if (!open) return;
            GUI.Box(new Rect(4, 34, W - 8, H - 40), "StyleMod  -  " + status);
            // kolom kiri: bagian karakter (renderer)
            scrollT = GUI.BeginScrollView(new Rect(8, 56, 150, H - 64), scrollT, new Rect(0, 0, 130, targets.Length * 28));
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                GUI.color = i == tgtIdx ? Color.yellow : Color.white;
                if (GUI.Button(new Rect(0, i * 28, 130, 26), targets[i].name)) tgtIdx = i;
            }
            GUI.color = Color.white; GUI.EndScrollView();
            // kategori
            float cx = 164;
            for (int c = 0; c < cats.Count; c++)
            {
                GUI.color = c == catIdx ? Color.yellow : Color.white;
                if (GUI.Button(new Rect(cx, 56, 80, 24), cats[c])) catIdx = c; cx += 84;
            }
            GUI.color = Color.white;
            if (GUI.Button(new Rect(W - 90, 56, 80, 24), "Reset GLB")) { foreach (GameObject g in spawned) if (g) Destroy(g); spawned.Clear(); }
            // grid thumbnail
            List<ModItem> vis = new List<ModItem>();
            foreach (ModItem it in items) if (catIdx < cats.Count && it.category == cats[catIdx]) vis.Add(it);
            float tw = 84, th = 96, area = W - 176; int cols = Mathf.Max(1, (int)(area / (tw + 6)));
            int rows = (vis.Count + cols - 1) / cols;
            scrollI = GUI.BeginScrollView(new Rect(164, 86, area, H - 96), scrollI, new Rect(0, 0, cols * (tw + 6), rows * (th + 6)));
            for (int i = 0; i < vis.Count; i++)
            {
                Rect r = new Rect((i % cols) * (tw + 6), (i / cols) * (th + 6), tw, th);
                GUIContent gc = vis[i].thumb != null ? new GUIContent(vis[i].thumb) : new GUIContent(vis[i].name);
                if (GUI.Button(new Rect(r.x, r.y, tw, th - 16), gc)) Apply(vis[i]);
                GUI.Label(new Rect(r.x, r.y + th - 16, tw, 16), vis[i].name);
            }
            GUI.EndScrollView();
        }

        void Apply(ModItem it)
        {
            try
            {
                if (!it.isModel)
                {
                    if (targets.Length == 0 || targets[tgtIdx] == null) { status = "Pilih bagian karakter dulu"; return; }
                    Texture2D t;
                    if (!texCache.TryGetValue(it.path, out t)) { t = new Texture2D(4, 4); t.LoadImage(File.ReadAllBytes(it.path)); texCache[it.path] = t; }
                    foreach (Material m in targets[tgtIdx].materials) m.mainTexture = t;   // .materials = salinan per-renderer
                    status = "Tekstur " + it.name + " -> " + targets[tgtIdx].name;
                }
                else
                {
                    if (targets.Length == 0 || targets[tgtIdx] == null) { status = "Pilih karakter dulu"; return; }
                    GameObject g = GlbLoader.Load(it.path, targets[tgtIdx], it.name);
                    spawned.Add(g); status = "Model " + it.name + " terpasang";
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

        public static GameObject Load(string path, SkinnedMeshRenderer target, string name)
        {
            byte[] b = File.ReadAllBytes(path);
            if (BitConverter.ToUInt32(b, 0) != 0x46546C67) throw new Exception("bukan file GLB");
            int jl = (int)BitConverter.ToUInt32(b, 12);
            Dictionary<string, object> j = D(Json.Parse(Encoding.UTF8.GetString(b, 20, jl)));
            int binOff = 20 + jl + 8;
            List<object> nodes = j.ContainsKey("nodes") ? L(j["nodes"]) : new List<object>();
            D(L(j["meshes"])[0]); // pastikan ada mesh
            // cari node yang memuat mesh pertama
            int meshNode = -1; for (int n = 0; n < nodes.Count; n++) if (D(nodes[n]).ContainsKey("mesh")) { meshNode = n; break; }
            int meshIdx = meshNode >= 0 ? I(D(nodes[meshNode])["mesh"]) : 0;
            Dictionary<string, object> prim = D(L(D(L(j["meshes"])[meshIdx])["primitives"])[0]);
            Dictionary<string, object> at = D(prim["attributes"]);

            Vector3[] pos = V3(j, b, binOff, I(at["POSITION"]));
            Vector3[] nor = at.ContainsKey("NORMAL") ? V3(j, b, binOff, I(at["NORMAL"])) : null;
            Vector2[] uv = at.ContainsKey("TEXCOORD_0") ? V2(j, b, binOff, I(at["TEXCOORD_0"])) : null;
            int[] idx = Idx(j, b, binOff, I(prim["indices"]));
            for (int i = 0; i < pos.Length; i++) pos[i].x = -pos[i].x;               // glTF (kanan) -> Unity (kiri)
            if (nor != null) for (int i = 0; i < nor.Length; i++) nor[i].x = -nor[i].x;
            if (uv != null) for (int i = 0; i < uv.Length; i++) uv[i].y = 1f - uv[i].y;
            for (int i = 0; i < idx.Length; i += 3) { int t = idx[i]; idx[i] = idx[i + 2]; idx[i + 2] = t; }

            Mesh m = new Mesh(); m.name = name; m.vertices = pos; if (nor != null) m.normals = nor; if (uv != null) m.uv = uv; m.triangles = idx;
            if (nor == null) m.RecalculateNormals();

            GameObject g = new GameObject("mod_" + name);
            g.transform.parent = target.transform.parent; g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            SkinnedMeshRenderer smr = g.AddComponent<SkinnedMeshRenderer>();
            bool skinned = at.ContainsKey("JOINTS_0") && at.ContainsKey("WEIGHTS_0") && j.ContainsKey("skins");
            if (skinned)
            {
                Dictionary<string, object> skin = D(L(j["skins"])[0]);
                List<object> joints = L(skin["joints"]);
                Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
                if (target.bones != null) foreach (Transform t in target.bones) if (t != null) byName[t.name] = t;
                Transform[] bones = new Transform[joints.Count]; Matrix4x4[] bind = new Matrix4x4[joints.Count];
                float[] ibm = skin.ContainsKey("inverseBindMatrices") ? F(j, b, binOff, I(skin["inverseBindMatrices"]), 16) : null;
                int found = 0;
                for (int k = 0; k < joints.Count; k++)
                {
                    string jn = (string)D(nodes[I(joints[k])])["name"]; Transform t;
                    if (byName.TryGetValue(jn, out t)) { bones[k] = t; found++; } else bones[k] = target.rootBone != null ? target.rootBone : target.transform;
                    Matrix4x4 mx = Matrix4x4.identity;
                    if (ibm != null) for (int c = 0; c < 16; c++) mx[c % 4, c / 4] = ibm[k * 16 + c];
                    Matrix4x4 S = Matrix4x4.Scale(new Vector3(-1, 1, 1)); bind[k] = S * mx * S;     // mirror sumbu X
                }
                Vector4[] jw = F4(j, b, binOff, I(at["JOINTS_0"])); Vector4[] wt = F4(j, b, binOff, I(at["WEIGHTS_0"]));
                BoneWeight[] bw = new BoneWeight[pos.Length];
                for (int i = 0; i < bw.Length; i++) { bw[i].boneIndex0 = (int)jw[i].x; bw[i].boneIndex1 = (int)jw[i].y; bw[i].boneIndex2 = (int)jw[i].z; bw[i].boneIndex3 = (int)jw[i].w;
                    bw[i].weight0 = wt[i].x; bw[i].weight1 = wt[i].y; bw[i].weight2 = wt[i].z; bw[i].weight3 = wt[i].w; }
                m.boneWeights = bw; m.bindposes = bind; smr.bones = bones; smr.rootBone = target.rootBone;
                if (found == 0) Debug.LogWarning("StyleMod: nama tulang GLB tidak cocok dengan rangka karakter");
            }
            else { smr.bones = new Transform[0]; smr.rootBone = target.rootBone; }
            m.RecalculateBounds(); smr.sharedMesh = m; smr.updateWhenOffscreen = true;

            Material mat = new Material(target.sharedMaterial != null ? target.sharedMaterial.shader : Shader.Find("Diffuse"));
            Texture2D tex = BaseColor(j, b, binOff, prim);
            if (tex != null) mat.mainTexture = tex; smr.sharedMaterial = mat;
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
