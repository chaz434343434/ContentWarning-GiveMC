using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

// Turns GiverModel into a Unity mesh and swaps it in for the borrowed gadget's model.
public static class GiverView
{
    // A mesh and its materials, built once and shared by every copy.
    class Shape
    {
        readonly GiverModel model;
        readonly int[] used; // paint numbers that have triangles, one submesh each
        Mesh mesh;
        Material[] materials;

        public Shape(GiverModel m)
        {
            model = m;
            used = Enumerable.Range(0, m.Triangles.Length).Where(i => m.Triangles[i].Count > 0).ToArray();
        }

        public GameObject Create(string name, Transform parent, int layer, Material source)
        {
            if (mesh == null) BuildMesh(name);
            if (materials == null || materials[0] == null) materials = used.Select(i => Painted(source, GiverModel.Paints[i])).ToArray();
            GameObject o = new GameObject(name);
            o.layer = layer;
            o.transform.SetParent(parent, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            o.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return o;
        }

        void BuildMesh(string name)
        {
            int n = model.Vertices.Count / 3;
            Vector3[] vertices = new Vector3[n], normals = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                vertices[i] = new Vector3(model.Vertices[i * 3], model.Vertices[i * 3 + 1], model.Vertices[i * 3 + 2]);
                normals[i] = new Vector3(model.Normals[i * 3], model.Normals[i * 3 + 1], model.Normals[i * 3 + 2]);
            }
            mesh = new Mesh();
            mesh.name = name;
            mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = new Vector2[n];
            mesh.subMeshCount = used.Length;
            for (int i = 0; i < used.Length; i++) mesh.SetTriangles(model.Triangles[used[i]].ToArray(), i);
            mesh.RecalculateBounds();
        }
    }

    static readonly Shape Terminal = new Shape(new GiverModel());

    // A copy of the borrowed gadget's material, so our parts are lit like the rest of the game.
    static Material Painted(Material source, GiverModel.Paint p)
    {
        Material m = new Material(source);
        m.hideFlags = HideFlags.DontUnloadUnusedAsset;
        Color c = new Color(p.R, p.G, p.B, 1f);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (p.Glow > 0f && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * p.Glow);
        return m;
    }

    // What the gadget shows, without the hand helper that is only there for posing.
    static Renderer[] ModelRenderers(GameObject item)
    {
        return item.GetComponentsInChildren<Renderer>(true).Where(r => r.GetComponentInParent<HandGizmo>(true) == null).ToArray();
    }

    public static void Dress(ItemInstance item)
    {
        Renderer[] old = ModelRenderers(item.gameObject);
        Renderer source = old.FirstOrDefault(r => r.sharedMaterial != null);
        if (source == null || item.transform.Find("GiverModel") != null) return;

        GameObject model = Terminal.Create("GiverModel", item.transform, source.gameObject.layer, source.sharedMaterial);

        Collider[] colliders = item.GetComponentsInChildren<Collider>(true);
        PhysicsMaterial surface = colliders.Length > 0 ? colliders[0].sharedMaterial : null;
        foreach (float[] b in GiverModel.Boxes)
        {
            BoxCollider box = model.AddComponent<BoxCollider>();
            box.center = new Vector3(b[0], b[1], b[2]);
            box.size = new Vector3(b[3], b[4], b[5]);
            box.sharedMaterial = surface;
        }
        foreach (Collider c in colliders) UnityEngine.Object.DestroyImmediate(c);
        foreach (Renderer r in old) UnityEngine.Object.DestroyImmediate(r);
    }

    public static Sprite LoadIcon(string file)
    {
        string path = Path.Combine(Path.GetDirectoryName(typeof(GiverView).Assembly.Location), file);
        if (!File.Exists(path)) return null;
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(t, File.ReadAllBytes(path))) return null;
        t.wrapMode = TextureWrapMode.Clamp;
        t.hideFlags = HideFlags.DontUnloadUnusedAsset;
        Sprite s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
        s.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return s;
    }
}

[HarmonyPatch(typeof(ItemInstance), "InitItem")]
public static class GiverModelPatch
{
    static void Prefix(ItemInstance __instance, Item __0)
    {
        if (GiveMC.Item == null || __0 != GiveMC.Item) return;
        try { Change(__instance); }
        catch (Exception e) { Debug.LogException(e); }
    }

    public static void Change(ItemInstance item)
    {
        // Remove whatever the borrowed gadget did, including the reporter mic's voice boost.
        foreach (ItemInstanceBehaviour b in item.GetComponents<ItemInstanceBehaviour>()) UnityEngine.Object.DestroyImmediate(b);
        foreach (SoundBooster b in item.GetComponentsInChildren<SoundBooster>(true)) UnityEngine.Object.DestroyImmediate(b);
        GiverView.Dress(item);
    }
}

// Finished copies of our gadgets' models, made ahead of time. The drone drops its goods in the middle of a physics step,
// where Unity does not allow taking the borrowed gadget's model away, so it would stick out of ours.
public static class ReadyModels
{
    static readonly Dictionary<Item, GameObject> models = new Dictionary<Item, GameObject>();
    static Transform shelf;

    public static void Make(Item item)
    {
        if (shelf == null)
        {
            GameObject o = new GameObject("GiverModels");
            o.SetActive(false); // nothing on it comes to life
            UnityEngine.Object.DontDestroyOnLoad(o);
            shelf = o.transform;
        }
        GameObject model = UnityEngine.Object.Instantiate(item.itemObject, shelf);
        GiverModelPatch.Change(model.GetComponent<ItemInstance>());
        models[item] = model;
    }

    public static GameObject Of(Item item)
    {
        GameObject model;
        return item != null && models.TryGetValue(item, out model) ? model : null;
    }
}

// The name must differ from the same patch in our other mods: Harmony shares __state between classes of the same name.
// Only while the game makes the thing on the ground; it needs the borrowed one to work out how a hand holds it.
[HarmonyPatch(typeof(Pickup), "RPC_ConfigurePickup")]
public static class ReadyGiverModelPatch
{
    static void Prefix(byte __0, out KeyValuePair<Item, GameObject> __state)
    {
        __state = new KeyValuePair<Item, GameObject>();
        Item item;
        if (!ItemDatabase.TryGetItemFromID(__0, out item)) return;
        GameObject ready = ReadyModels.Of(item);
        if (ready == null) return;
        __state = new KeyValuePair<Item, GameObject>(item, item.itemObject);
        item.itemObject = ready;
    }
    static void Finalizer(KeyValuePair<Item, GameObject> __state) { if (__state.Key != null) __state.Key.itemObject = __state.Value; }
}
