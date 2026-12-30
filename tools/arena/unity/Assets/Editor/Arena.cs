using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Turns what the builder wrote (out) and the sounds (sounds\out) into the curling hall's asset bundle. Run by unity.ps1.</summary>
public static class Arena
{
    const string Out = "../out/", Home = "Assets/Curling/", Made = "Assets/Curling/Made/";

    [Serializable] class Zone { public string name; public int width, height; }
    [Serializable] class Room { public int pixels; public Vector3 from, min, max; }
    [Serializable] class Part { public string name, zone, mat, own; public int corners, triangles; public Vector3 pivot; }
    [Serializable] class Place { public string name; public Vector3 at, towards; public Vector4 size; }
    [Serializable] class Glyph { public string letter; public float left, bottom, right, top, lead, drop, width, height, advance; }
    [Serializable] class Info { public Room mirror; public Zone[] zones; public Part[] parts; public Place[] places; public Glyph[] glyphs; }

    static Info info;
    static bool best;
    /// <summary>
    /// What the hall is made of lies in files of its own, about the same size each: the game unpacks them side by side,
    /// and so the hall is there in a fraction of the time. The mod's Bundle.cs has to know how many.
    /// </summary>
    const int ShapeFiles = 3, PictureFiles = 4;

    /// <summary>The files the shapes lie in, and how much there is in each. A file for every shape would take Unity ten times as long.</summary>
    static readonly List<(Mesh file, long bytes)> shapes = new List<(Mesh, long)>();

    /// <summary>For trying things out: quicker, coarser compression, and a bundle three times as large.</summary>
    public static void Quick() { best = false; All(); }

    /// <summary>For what goes out.</summary>
    public static void Build() { best = true; All(); }

    static void All()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Vulkan });
        // As text, hundreds of megabytes of shapes take their time
        if (EditorSettings.serializationMode != SerializationMode.ForceBinary) EditorSettings.serializationMode = SerializationMode.ForceBinary;
        Directory.CreateDirectory(Made); Directory.CreateDirectory(Home + "Textures");
        info = JsonUtility.FromJson<Info>(File.ReadAllText(Out + "model/arena.json"));

        Textures();
        Debug.Log($"ARENA textures after {watch.Elapsed.TotalSeconds:0.0} s");
        var hall = info.zones.First(z => z.name == "Hall");
        var light = Raw("light-Hall", hall, TextureFormat.RGBAHalf, TextureFormat.BC6H); var toward = Raw("toward-Hall", hall, TextureFormat.RGBA32, TextureFormat.BC7);
        var materials = Materials(light, toward, Cube());
        Debug.Log($"ARENA light after {watch.Elapsed.TotalSeconds:0.0} s");

        shapes.Clear(); for (int i = 1; i <= ShapeFiles; i++) shapes.Add((Keep(new Mesh { name = "Shapes " + i }, $"shapes-{i}.asset"), 0L));
        var root = new GameObject("Curling Hall"); var own = new Dictionary<string, Transform>();
        var rooms = new Dictionary<string, Transform> { ["Hall"] = Child(root.transform, "Hall", Vector3.zero), ["Outside"] = Child(root.transform, "Outside", Vector3.zero), ["Things"] = Child(root.transform, "Things", Vector3.zero) };
        foreach (var part in info.parts)
        {
            var under = rooms[part.zone];
            // Things are put where the game needs them, so here they all stand at the middle
            if (part.own != "" && !own.TryGetValue(part.own, out under)) own[part.own] = under = Child(rooms[part.zone], part.own, part.zone == "Things" ? Vector3.zero : part.pivot);
            Piece(under, Safe(part.name), Mesh(part.name, part.zone == "Things"), materials[part.zone == "Things" ? "Thing-" + part.mat : part.zone == "Outside" ? "Outside-" + part.mat : part.mat]);
        }
        // What stands around is there twice: in full for whoever comes close, and rough for everybody else. The mod sets from how far on, for the game's graphics settings
        foreach (var (name, near) in own.Where(o => o.Key.StartsWith("Near ")).ToArray())
        {
            string plain = name.Substring(5); own.TryGetValue("Far " + plain, out var far); var both = Child(near.parent, plain, near.localPosition); near.SetParent(both, true); if (far) far.SetParent(both, true);
            var group = both.gameObject.AddComponent<LODGroup>(); Renderer[] fine = near.GetComponentsInChildren<Renderer>(), rough = far ? far.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>(); group.SetLODs(new[] { new LOD(0.5f, fine), new LOD(0f, rough) }); group.RecalculateBounds(); group.SetLODs(new[] { new LOD(Mathf.Clamp(group.size / (group.size + 32f), 0.01f, 0.95f), fine), new LOD(0f, rough) });
            float K(Renderer[] of) => of.Sum(p => p.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)) / 3000f; Debug.Log($"ARENA Near {plain}: {group.size:0.0} m, {fine.Length} pieces, {K(fine):0.0}k, from afar {rough.Length} pieces, {K(rough):0.0}k");
        }
        var card = new Mesh { name = "Card", vertices = new[] { new Vector3(-1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f) }, uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, normals = Enumerable.Repeat(Vector3.up, 4).ToArray() };
        card.RecalculateBounds(); Piece(Child(rooms["Things"], "Under", Vector3.zero), "Under", Keep(card, "card.asset"), materials["Under"]);
        rooms["Things"].gameObject.SetActive(false);
        var places = Child(root.transform, "Places", Vector3.zero);
        foreach (var place in info.places)
        {
            var spot = Child(places, place.name, place.at);
            spot.localRotation = Quaternion.LookRotation(place.towards, Mathf.Abs(place.towards.y) > 0.9f ? Vector3.forward : Vector3.up);
            spot.localScale = new Vector3(Mathf.Max(0.001f, place.size.x), Mathf.Max(0.001f, place.size.y), Mathf.Max(0.001f, place.size.z));
        }
        // The letters the game puts up itself, and what they are made of
        var table = new StringBuilder(); foreach (var g in info.glyphs) table.Append(g.letter[0]).Append(' ').AppendLine(string.Join(" ", new[] { g.left, g.bottom, g.right, g.top, g.lead, g.drop, g.width, g.height, g.advance }.Select(f => f.ToString("0.######"))));
        var glyphs = new TextAsset(table.ToString()) { name = "glyphs" }; AssetDatabase.CreateAsset(Fresh(glyphs, "glyphs.asset"), Made + "glyphs.asset");
        PrefabUtility.SaveAsPrefabAsset(root, Made + "Hall.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"ARENA prefab after {watch.Elapsed.TotalSeconds:0.0} s");

        Directory.CreateDirectory("Build"); var sounds = Sounds().ToArray();
        var assets = new List<string> { Made + "Hall.prefab", Made + "glyphs.asset", Made + "Board.mat", Made + "Mirrored.mat", Made + "Mark.mat" }; assets.AddRange(sounds);
        var builds = new List<AssetBundleBuild> { new AssetBundleBuild { assetBundleName = "curling.bundle", assetNames = assets.ToArray() } }; void Apart(IEnumerable<string> what) => builds.Add(new AssetBundleBuild { assetBundleName = $"curling-{builds.Count}.bundle", assetNames = what.ToArray() });
        for (int i = 1; i <= ShapeFiles; i++) Apart(new[] { Made + $"shapes-{i}.asset" });
        // The pictures, the largest first, always to where there is least. How large their files here are says well how large they get, packed
        var pictures = AssetDatabase.GetDependencies(Made + "Hall.prefab", true).Concat(assets.SelectMany(a => AssetDatabase.GetDependencies(a, true))).Distinct().Where(p => AssetDatabase.GetMainAssetTypeAtPath(p) is Type t && typeof(Texture).IsAssignableFrom(t)).Select(p => (path: p, size: new FileInfo(p).Length)).OrderByDescending(p => p.size).ThenBy(p => p.path).ToArray();
        var piles = Enumerable.Range(0, PictureFiles).Select(_ => (names: new List<string>(), size: 0L)).ToArray(); foreach (var p in pictures) { int least = 0; for (int i = 1; i < piles.Length; i++) if (piles[i].size < piles[least].size) least = i; piles[least].names.Add(p.path); piles[least].size += p.size; }
        foreach (var pile in piles) Apart(pile.names);
        foreach (var old in Directory.GetFiles("Build", "curling*")) File.Delete(old);
        var bundle = BuildPipeline.BuildAssetBundles("Build", builds.ToArray(), (best ? BuildAssetBundleOptions.None : BuildAssetBundleOptions.ChunkBasedCompression) | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneWindows64);
        bool broken = Directory.GetFiles(Home, "*.shader").Any(f => { var s = AssetDatabase.LoadAssetAtPath<Shader>(f.Replace('\\', '/')); if (s && !ShaderUtil.ShaderHasError(s)) return false; Debug.Log("ARENA FAILED shader " + f); return true; });
        // Without the audio module among the project's packages the sounds go missing without a word
        var check = bundle ? AssetBundle.LoadFromFile("Build/curling.bundle") : null; int heard = check ? check.LoadAllAssets<AudioClip>().Length : 0; if (check) check.Unload(true);
        if (heard != sounds.Length) { Debug.Log($"ARENA FAILED {heard} sounds of {sounds.Length}"); broken = true; }
        Debug.Log($"ARENA {(bundle && !broken ? "built" : "FAILED")}, {heard} sounds, {string.Join(" + ", builds.Select(b => new FileInfo("Build/" + b.assetBundleName)).Select(f => f.Exists ? (f.Length / 1e6).ToString("0.0") : "none"))} MB, after {watch.Elapsed.TotalSeconds:0.0} s");
        if (!bundle || broken) EditorApplication.Exit(1);
    }

    /// <summary>Another mod takes everything called glass for the rink's.</summary>
    static string Safe(string name) => name.Replace("Glass", "Pane");

    static Transform Child(Transform under, string name, Vector3 at)
    {
        var made = new GameObject(name).transform; made.SetParent(under, false); made.localPosition = at; return made;
    }

    static MeshRenderer Piece(Transform under, string name, Mesh mesh, Material material)
    {
        var piece = Child(under, name, Vector3.zero).gameObject;
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        renderer.allowOcclusionWhenDynamic = false;
        return renderer;
    }

    // ---- pictures ----

    static void Textures()
    {
        var changed = new List<string>();
        foreach (var from in Directory.GetFiles(Out + "textures", "*.png"))
        {
            string to = Home + "Textures/" + Path.GetFileName(from);
            if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(from).Length && File.ReadAllBytes(to).SequenceEqual(File.ReadAllBytes(from)) && Importer(to) is TextureImporter had && Set(had, false)) continue;
            File.Copy(from, to, true);
            changed.Add(to);
        }
        AssetDatabase.Refresh();
        AssetDatabase.StartAssetEditing();
        foreach (var path in changed) { var importer = Importer(path); Set(importer, true); importer.SaveAndReimport(); }
        AssetDatabase.StopAssetEditing();
        Debug.Log("ARENA pictures new: " + string.Join(" ", changed.Select(Path.GetFileNameWithoutExtension)));
    }

    static TextureImporter Importer(string path) => AssetImporter.GetAtPath(path) as TextureImporter;

    /// <summary>The settings of a picture. Without change: says if they were like this already.</summary>
    static bool Set(TextureImporter importer, bool change)
    {
        string name = Path.GetFileNameWithoutExtension(importer.assetPath);
        bool relief = name.EndsWith("_n"), data = relief || name is "marks" or "letters" or "frost", clamp = name is "letters" or "print" or "small" or "frozen" or "leaf";
        var format = name is "letters" or "frost" ? TextureImporterFormat.BC4 : TextureImporterFormat.BC7;
        var quality = best ? 100 : 0;
        var settings = importer.GetPlatformTextureSettings("Standalone");
        if (!change) return settings.overridden && settings.format == format && settings.compressionQuality >= quality && importer.sRGBTexture == !data;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = !data;
        importer.alphaSource = relief && name != "ice_n" || name is "letters" or "print" or "small" or "frost" ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = true;
        importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = name is "carpet" or "carpet_n" or "ice_n" or "frozen" or "concrete" ? 16 : name is "marks" ? 4 : 8;
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; if (name is "frost" or "hills") importer.wrapModeV = TextureWrapMode.Clamp;
        // What is cut out keeps its size when it gets small
        importer.mipMapsPreserveCoverage = name == "leaf"; importer.alphaTestReferenceValue = 0.5f;
        importer.maxTextureSize = 4096;
        settings.overridden = true; settings.maxTextureSize = 4096; settings.format = format; settings.compressionQuality = quality;
        importer.SetPlatformTextureSettings(settings);
        return true;
    }

    static Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Home + "Textures/" + name + ".png") ?? throw new Exception("no picture " + name);
    static Texture2D Relief(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Home + "Textures/" + name + "_n.png") ?? Picture("paint_n");

    static T Fresh<T>(T thing, string file) where T : UnityEngine.Object { if (AssetDatabase.LoadMainAssetAtPath(Made + file)) AssetDatabase.DeleteAsset(Made + file); return thing; }
    static T Keep<T>(T thing, string file) where T : UnityEngine.Object { AssetDatabase.CreateAsset(Fresh(thing, file), Made + file); return thing; }

    static Texture2D Raw(string name, Zone zone, TextureFormat format, TextureFormat packed)
    {
        var texture = new Texture2D(zone.width, zone.height, format, false, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 1 };
        texture.SetPixelData(File.ReadAllBytes(Out + "model/" + name + ".bin"), 0);
        texture.Apply(false, false);
        EditorUtility.CompressTexture(texture, packed, best ? TextureCompressionQuality.Best : TextureCompressionQuality.Fast);
        texture.Apply(false, true);
        return Keep(texture, name + ".asset");
    }

    static Cubemap Cube()
    {
        int n = info.mirror.pixels;
        var bytes = File.ReadAllBytes(Out + "model/mirror.bin");
        var cube = new Cubemap(n, TextureFormat.RGBAHalf, true) { name = "mirror" };
        for (int face = 0; face < 6; face++) cube.SetPixelData(bytes, 0, (CubemapFace)face, face * n * n * 8);
        cube.Apply(true, false);
        EditorUtility.CompressCubemapTexture(cube, TextureFormat.BC6H, best ? TextureCompressionQuality.Best : TextureCompressionQuality.Fast);
        cube.filterMode = FilterMode.Trilinear; cube.wrapMode = TextureWrapMode.Clamp;
        cube.Apply(false, true);
        return Keep(cube, "mirror.asset");
    }

    // ---- sounds ----

    /// <summary>What sounds\make.mjs made. What goes on all the time stays packed in memory, the short ones have to be there at once.</summary>
    static IEnumerable<string> Sounds()
    {
        string to = Home + "Sounds/"; Directory.CreateDirectory(to);
        var from = Directory.Exists("../sounds/out") ? Directory.GetFiles("../sounds/out", "*.wav") : new string[0]; var paths = from.Select(f => to + Path.GetFileName(f)).ToArray();
        foreach (var old in Directory.GetFiles(to, "*.wav").Select(f => f.Replace('\\', '/')).Except(paths)) AssetDatabase.DeleteAsset(old);
        foreach (var f in from) { string copy = to + Path.GetFileName(f); if (!File.Exists(copy) || !File.ReadAllBytes(copy).SequenceEqual(File.ReadAllBytes(f))) File.Copy(f, copy, true); }
        AssetDatabase.Refresh();
        foreach (var path in paths)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path); bool ambience = Path.GetFileNameWithoutExtension(path).StartsWith("hall");
            var settings = importer.defaultSampleSettings;
            settings.loadType = ambience ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = ambience ? 0.45f : 0.75f; settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; settings.preloadAudioData = true;
            if (importer.defaultSampleSettings.Equals(settings) && importer.loadInBackground == ambience) continue;
            importer.defaultSampleSettings = settings; importer.loadInBackground = ambience; importer.SaveAndReimport();
        }
        return paths;
    }

    // ---- materials ----

    static Shader Find(string shader) => AssetDatabase.LoadAssetAtPath<Shader>(Home + shader + ".shader") ?? throw new Exception("no shader " + shader);

    static Dictionary<string, Material> Materials(Texture2D light, Texture2D toward, Cubemap mirror)
    {
        var made = new Dictionary<string, Material>();
        Material New(string name, string shader, string file = null)
        {
            var material = new Material(Find(shader)) { name = name, enableInstancing = false };
            foreach (var (property, texture) in new (string, Texture)[] { ("_Light", light), ("_Toward", toward), ("_Mirror", mirror), ("_Marks", Picture("marks")), ("_Pebble", Picture("ice_n")), ("_Letters", Picture("letters")), ("_Frost", Picture("frost")) }) if (material.HasProperty(property)) material.SetTexture(property, texture);
            if (material.HasProperty("_RoomFrom")) { var r = info.mirror; material.SetVector("_RoomFrom", new Vector4(r.from.x, r.from.y, r.from.z, r.pixels)); material.SetVector("_RoomMin", r.min); material.SetVector("_RoomMax", r.max); }
            made[name] = Keep(material, (file ?? name) + ".mat");
            return material;
        }
        // "own": the picture has its own colours, others are grey and get theirs from the tint
        Material Solid(string mat, string file, float smooth, float depth, bool own = false, float metal = 0f, float sheen = 0f, float grime = 0f, string shader = "Surface", string relief = null, float fine = 1f, string name = null)
        {
            var m = New(name ?? mat, shader);
            m.SetTexture("_Color", Picture(file)); m.SetTexture("_Relief", Relief(relief ?? file)); m.SetFloat("_Scale", own ? 1f : 1f / 0.6f); m.SetFloat("_Smooth", smooth);
            foreach (var (property, value) in new[] { ("_Depth", depth), ("_Metal", metal), ("_Sheen", sheen), ("_Grime", grime), ("_Fine", fine) }) if (m.HasProperty(property)) m.SetFloat(property, value);
            return m;
        }
        Solid("Carpet", "carpet", 0.5f, 1f, sheen: 0.06f, grime: 0.45f); Solid("Concrete", "concrete", 1f, 1f, grime: 0.6f); Solid("Corrugated", "corrugated", 1f, 1f, grime: 0.35f); Solid("Paint", "paint", 1f, 1f, grime: 0.15f);
        Solid("Steel", "steel", 1f, 0.6f, metal: 1f, grime: 0.2f); Solid("Cloth", "cloth", 1f, 1f, sheen: 0.10f); Solid("Rubber", "rubber", 1f, 1f); Solid("Granite", "granite", 1f, 0.3f, own: true, relief: "paint");
        Solid("Print", "print", 1f, 0.25f, own: true, relief: "paint", fine: 4f).EnableKeyword("PICTURE"); Solid("Small", "small", 1f, 0.12f, own: true, relief: "paint", fine: 4f).EnableKeyword("PICTURE"); Solid("Wood", "wood", 1f, 0.8f, grime: 0.12f);
        // What is seen through the windows. Of all this the shaders sort: the sky, flakes, the glow of lamps, and then the panes
        foreach (var (mat, depth) in new[] { ("Snow", 1f), ("Wood", 0.8f), ("Paint", 1f), ("Corrugated", 1f), ("Concrete", 1f), ("Cloth", 1f), ("Rubber", 1f), ("Steel", 0.6f), ("Granite", 0.3f) }) Solid(mat, mat.ToLowerInvariant(), 1f, depth, own: mat == "Granite", shader: "Outside", relief: mat == "Granite" ? "paint" : null, name: "Outside-" + mat);
        var leaf = New("Outside-Leaf", "Outside"); leaf.SetTexture("_Color", Picture("leaf")); leaf.EnableKeyword("LEAF"); leaf.SetFloat("_Sides", 0f); leaf.renderQueue = 2450;
        Solid("Hill", "hills", 0f, 0f, own: true, shader: "Outside", relief: "paint", name: "Outside-Hill");
        Solid("Small", "small", 1f, 0f, own: true, shader: "Outside", relief: "paint", name: "Outside-Small");
        New("Outside-Glow", "Glow"); New("Outside-Halo", "Halo").renderQueue = 2950; New("Outside-Sky", "Sky"); New("Outside-Flake", "Flakes");
        New("Ice", "Ice"); New("Frozen", "Frozen").SetTexture("_Color", Picture("frozen")); New("Letters", "Letters"); New("Board", "Letters").EnableKeyword("SHINING"); New("Glow", "Glow"); New("Halo", "Halo"); New("Glass", "Pane", "Pane");
        Solid("Granite", "granite", 1f, 0f, own: true, shader: "Thing", relief: "paint", name: "Thing-Granite").EnableKeyword("STONE"); Solid("Paint", "paint", 1f, 0f, shader: "Thing", name: "Thing-Paint");
        New("Mirrored", "Mirrored").SetTexture("_Color", Picture("granite")); New("Under", "Under"); New("Mark", "Mark");
        return made;
    }

    // ---- shapes ----

    static readonly VertexAttributeDescriptor[] Layout =
    {
        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 4),
    };
    const int Stride = 44;

    /// <summary>whole: each corner in one piece, and to be read by the mod. The others lie in four columns, as the builder wrote them, and only the graphics card gets them.</summary>
    static Mesh Mesh(string name, bool whole)
    {
        var bytes = File.ReadAllBytes(Out + "model/" + name + ".mesh");
        int corners = BitConverter.ToInt32(bytes, 0), indices = BitConverter.ToInt32(bytes, 4);
        var mesh = new Mesh { name = Safe(name) };
        if (whole) { mesh.SetVertexBufferParams(corners, Layout); mesh.SetVertexBufferData(bytes, 8, 0, corners * Stride); }
        else
        {
            mesh.SetVertexBufferParams(corners, Layout.Select((a, i) => new VertexAttributeDescriptor(a.attribute, a.format, a.dimension, i == 0 ? 0 : i < 4 ? 1 : i < 6 ? 2 : 3)).ToArray());
            int at = 8; foreach (var (column, size) in new[] { (0, 12), (1, 12), (2, 12), (3, 8) }) { mesh.SetVertexBufferData(bytes, at, 0, corners * size, column); at += corners * size; }
        }
        bool wide = corners > 65535;
        mesh.SetIndexBufferParams(indices, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
        if (wide) { var i = new uint[indices]; Buffer.BlockCopy(bytes, 8 + corners * Stride, i, 0, indices * 4); mesh.SetIndexBufferData(i, 0, 0, indices); }
        else { var i = new ushort[indices]; for (int k = 0; k < indices; k++) i[k] = (ushort)BitConverter.ToInt32(bytes, 8 + corners * Stride + k * 4); mesh.SetIndexBufferData(i, 0, 0, indices); }
        mesh.subMeshCount = 1;
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices));
        mesh.RecalculateBounds();
        // Cards get their size in the shader
        if (name.EndsWith("-Halo")) { var b = mesh.bounds; b.Expand(name.StartsWith("Outside") ? 9f : 6f); mesh.bounds = b; }
        // The sky goes along with whoever looks, and flakes fall and drift
        if (name.EndsWith("-Sky")) mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f); if (name.EndsWith("-Flake")) { var b = mesh.bounds; b.Expand(new Vector3(2f, 4f, 24f)); mesh.bounds = b; }
        mesh.UploadMeshData(false); if (!whole) { var settings = new SerializedObject(mesh); settings.FindProperty("m_IsReadable").boolValue = false; settings.ApplyModifiedPropertiesWithoutUndo(); }
        int least = 0; for (int i = 1; i < shapes.Count; i++) if (shapes[i].bytes < shapes[least].bytes) least = i;
        AssetDatabase.AddObjectToAsset(mesh, shapes[least].file); shapes[least] = (shapes[least].file, shapes[least].bytes + bytes.Length); return mesh;
    }
}
