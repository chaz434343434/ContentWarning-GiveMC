using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

// Our text on screen: a copy of the game's own caption, so font and helmet curve match.
public class GiverPrompt
{
    public const string Orange = "#FFD69C";
    static bool failed;
    public static string Highlight(string s) { return "<color=" + Orange + ">" + s + "</color>"; }
    readonly TextMeshProUGUI text;
    string shown;

    public bool Alive { get { return text != null; } }

    GiverPrompt(InteractionUI game)
    {
        TextMeshProUGUI caption = (TextMeshProUGUI)AccessTools.Field(typeof(InteractionUI), "m_text").GetValue(game);
        text = UnityEngine.Object.Instantiate(caption, game.transform.parent);
        text.name = "GiveMC text";
        text.richText = true;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize *= 0.8f;
        RectTransform t = text.rectTransform;
        t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
        t.anchoredPosition3D = new Vector3(0f, -315f, 0f); // under the CarryRevive mod's text and bar
        t.sizeDelta = new Vector2(900f, 120f);
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;
        text.gameObject.SetActive(false);
    }

    // Null while the game's own interface is not there yet.
    public static GiverPrompt Create()
    {
        InteractionUI game = failed ? null : UnityEngine.Object.FindFirstObjectByType<InteractionUI>(FindObjectsInactive.Include);
        if (game == null) return null;
        try { return new GiverPrompt(game); }
        catch (Exception e) { failed = true; Debug.LogException(e); return null; }
    }

    public void Show(string message)
    {
        if (message == shown) return;
        shown = message;
        text.text = message ?? "";
        text.gameObject.SetActive(message != null);
    }
}
