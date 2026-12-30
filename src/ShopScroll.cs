using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The shop screen has room for four rows; the game puts further rows behind the order panel, where nobody can see them.
// This shows only the rows that fit and moves them with the mouse wheel. Every player scrolls their own screen.
public class ShopScroller : MonoBehaviour
{
    const float Reach = 6f;
    static readonly System.Reflection.FieldInfo GridField = AccessTools.Field(typeof(ShopViewScreen), "m_ItemsGrid"),
        CartTextField = AccessTools.Field(typeof(ShopViewScreen), "m_CartValueText"),
        CategoryTextField = AccessTools.Field(typeof(ShopViewScreen), "m_CurrentCategoryNameText");

    readonly List<GameObject> cells = new List<GameObject>();
    RectTransform screen;
    TextMeshProUGUI hint;
    RectTransform track, handle;
    ShopItemCategory shown;
    int top, columns = 2, rows = 4;
    float trackHeight;

    public int Top { get { return top; } }
    public int Hidden { get { return Mathf.Max(0, TotalRows - rows); } }
    int TotalRows { get { return (cells.Count + columns - 1) / columns; } }

    // The game has just made a cell for every item in the category. The old ones are still there until the end of the frame.
    public void Drawn(ShopViewScreen shop, int count)
    {
        Transform grid = (Transform)GridField.GetValue(shop);
        if (screen == null) Measure(shop, (RectTransform)grid);
        cells.Clear();
        for (int i = Mathf.Max(0, grid.childCount - count); i < grid.childCount; i++) cells.Add(grid.GetChild(i).gameObject);
        if (shown != shop.CurrentCategoryIndex) { shown = shop.CurrentCategoryIndex; top = 0; }
        Scroll(0);
    }

    static float Edge(RectTransform t, Transform space, int corner, int axis)
    {
        Vector3[] corners = new Vector3[4]; // bottom left, top left, top right, bottom right
        t.GetWorldCorners(corners);
        return space.InverseTransformPoint(corners[corner])[axis];
    }

    void Measure(ShopViewScreen shop, RectTransform grid)
    {
        screen = (RectTransform)shop.transform;
        GridLayoutGroup layout = grid.GetComponent<GridLayoutGroup>();
        float cellHeight = 120f, topEdge = Edge(grid, screen, 1, 1), left = Edge(grid, screen, 0, 0), right = Edge(grid, screen, 2, 0);
        if (layout != null)
        {
            columns = Mathf.Max(1, Mathf.FloorToInt((right - left - layout.padding.horizontal + layout.spacing.x + 0.01f) / (layout.cellSize.x + layout.spacing.x)));
            cellHeight = layout.cellSize.y + layout.spacing.y;
            topEdge -= layout.padding.top;
        }
        float bottomEdge = Edge((RectTransform)((Component)CartTextField.GetValue(shop)).transform.parent, screen, 1, 1); // the order panel's top
        rows = Mathf.Max(1, Mathf.FloorToInt((topEdge - bottomEdge) / cellHeight));
        trackHeight = rows * cellHeight - 8f;
        Debug.Log("[GiveMC] Shop shows " + rows + " rows of " + columns);

        track = Bar("Track", new Color(0f, 0f, 0f, 0.35f));
        handle = Bar("Handle", new Color(1f, 0.72f, 0.32f, 1f));
        float x = Mathf.Min(right + 12f, screen.rect.xMax - 10f);
        Place(track, x, topEdge - 4f, trackHeight);
        Place(handle, x, topEdge - 4f, trackHeight);

        hint = Instantiate((TextMeshProUGUI)CategoryTextField.GetValue(shop), screen);
        hint.name = "GiveMC hint";
        hint.transform.SetSiblingIndex(handle.GetSiblingIndex());
        hint.alignment = TextAlignmentOptions.Center;
        hint.textWrappingMode = TextWrappingModes.NoWrap;
        hint.enableAutoSizing = false;
        hint.fontSize = 15f;
        RectTransform t = hint.rectTransform;
        t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
        t.sizeDelta = new Vector2(right - left, 24f);
        t.localPosition = new Vector3((left + right) / 2f, (topEdge - rows * cellHeight + bottomEdge) / 2f, 0f);
    }

    RectTransform Bar(string name, Color color)
    {
        GameObject o = new GameObject("GiveMC " + name, typeof(RectTransform));
        o.layer = screen.gameObject.layer;
        o.transform.SetParent(screen, false);
        o.transform.SetSiblingIndex(Mathf.Max(0, screen.childCount - 2)); // under the game's front layer
        o.AddComponent<Image>().color = color;
        return (RectTransform)o.transform;
    }

    static void Place(RectTransform t, float x, float topEdge, float height)
    {
        t.anchorMin = t.anchorMax = new Vector2(0.5f, 0.5f);
        t.pivot = new Vector2(0.5f, 1f);
        t.sizeDelta = new Vector2(8f, height);
        t.localPosition = new Vector3(x, topEdge, 0f);
    }

    public void Scroll(int by)
    {
        top = Mathf.Clamp(top + by, 0, Hidden);
        int first = top * columns, end = Mathf.Min(first + rows * columns, cells.Count);
        // The grid closes the gaps of cells that are switched off, so the first shown row is always at the top.
        for (int i = 0; i < cells.Count; i++) if (cells[i] != null) cells[i].SetActive(i >= first && i < end);

        bool more = Hidden > 0;
        track.gameObject.SetActive(more);
        handle.gameObject.SetActive(more);
        hint.gameObject.SetActive(more);
        if (!more) return;
        float length = trackHeight * rows / TotalRows;
        handle.sizeDelta = new Vector2(8f, length);
        handle.localPosition = track.localPosition + Vector3.down * ((trackHeight - length) * top / Hidden);
        hint.text = (first + 1) + "-" + end + " OF " + cells.Count + "   SCROLL FOR MORE";
    }

    void Update()
    {
        if (screen == null || Hidden == 0) return;
        float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
        if (wheel != 0f && GlobalInputHandler.CanTakeInput() && MainCamera.instance != null && LookedAt(MainCamera.instance.transform)) Scroll(wheel > 0f ? -1 : 1);
    }

    public bool LookedAt(Transform cam)
    {
        float distance;
        if (Vector3.Dot(cam.forward, screen.forward) <= 0f) return false;
        if (!new Plane(screen.forward, screen.position).Raycast(new Ray(cam.position, cam.forward), out distance) || distance > Reach) return false;
        return screen.rect.Contains((Vector2)screen.InverseTransformPoint(cam.position + cam.forward * distance));
    }
}

[HarmonyPatch(typeof(ShopViewScreen), "DrawItems")]
public static class ShopScrollPatch
{
    static void Postfix(ShopViewScreen __instance)
    {
        try
        {
            ShopScroller scroller = __instance.GetComponent<ShopScroller>();
            if (scroller == null) scroller = __instance.gameObject.AddComponent<ShopScroller>();
            scroller.Drawn(__instance, __instance.CurrentShopItems.Length);
        }
        catch (Exception e) { Debug.LogException(e); }
    }
}
