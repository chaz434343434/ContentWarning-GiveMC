using System;
using System.Collections.Generic;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

// Reads the local player's buttons while the MC Giver is in hand and shows what they do.
public class GiverManager : MonoBehaviour
{
    const float Reach = 6f;
    const float HoldTime = 1f; // so nobody gives MC away with a stray click
    static readonly int[] Amounts = { 10, 50, 100, 250, 500, 1000, 5000 };

    static readonly Func<Player, Vector3> Center = AccessTools.MethodDelegate<Func<Player, Vector3>>(AccessTools.Method(typeof(Player), "Center"));
    static readonly Func<Player, bool> NoControl = AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "NoControl"));
    static readonly Func<Player, bool> AllowInput = AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "AllowInput"));
    static readonly Func<Player.PlayerData, bool> CanInteract = AccessTools.MethodDelegate<Func<Player.PlayerData, bool>>(AccessTools.Method(typeof(Player.PlayerData), "CanInteract"));

    readonly Gifts gifts = new Gifts();
    readonly List<int> choices = new List<int>();
    GiverPrompt prompt;
    int chosen = 100;
    float held;
    bool mustRelease;
    Player target;

    void Awake() { PhotonNetwork.AddCallbackTarget(gifts); }
    void OnDestroy() { PhotonNetwork.RemoveCallbackTarget(gifts); }

    public static void Say(string text)
    {
        if (HelmetText.Instance != null) HelmetText.Instance.SetHelmetText(text, 3f);
    }

    void Update()
    {
        gifts.Update();
        Player me = Player.localPlayer;
        string text = PhotonNetwork.InRoom && me != null && GiveMC.InHand(me) && !NoControl(me) && AllowInput(me)
            && CanInteract(me.data) && GlobalInputHandler.CanTakeInput() ? Control(me) : null;
        if (text == null) { held = 0f; target = null; mustRelease = true; }

        if (prompt != null && !prompt.Alive) prompt = null;
        if (prompt == null && text != null) prompt = GiverPrompt.Create();
        if (prompt != null) prompt.Show(text);
    }

    // The usual amounts the player can pay, and everything they have.
    void FillChoices(int mine)
    {
        choices.Clear();
        foreach (int a in Amounts) if (a < mine) choices.Add(a);
        if (mine > 0) choices.Add(mine);
        if (!choices.Contains(chosen)) chosen = choices.Count == 0 ? 0 : chosen > mine ? mine : choices[0];
    }

    string Control(Player me)
    {
        if (!me.input.clickIsPressed) mustRelease = false;
        int mine = Gifts.Mine;
        if (gifts.Waiting) { held = 0f; return "Sending..."; }
        if (mine <= 0) return "You have no MC to give";
        FillChoices(mine);
        if (me.input.aimWasPressed) { chosen = choices[(choices.IndexOf(chosen) + 1) % choices.Count]; held = 0f; }

        string amount = "\n" + GiverPrompt.Highlight("Right click: change amount") + "   " + (chosen == mine ? "All your MC: " + mine : chosen + " of your " + mine + " MC");
        Player aimed = Aimed(me);
        if (aimed != target) { target = aimed; held = 0f; }
        if (target == null) return "Look at a teammate to give them MC" + amount;

        Photon.Realtime.Player owner = target.refs.view.Owner;
        string name = "<noparse>" + owner.NickName + "</noparse>";
        if (!Gifts.CanReceive(owner)) return name + " needs the GiveMC mod too" + amount;
        held = me.input.clickIsPressed && !mustRelease ? held + Time.deltaTime : 0f;
        if (held >= HoldTime)
        {
            held = 0f;
            mustRelease = true;
            gifts.Give(owner.ActorNumber, chosen);
            return "Sending...";
        }
        string give = held > 0f ? "Giving " + name + " " + chosen + " MC... " + Mathf.FloorToInt(held / HoldTime * 100f) + "%" : "Hold left click: give " + name + " " + chosen + " MC";
        return GiverPrompt.Highlight(give) + amount;
    }

    // Living teammate closest to the crosshair, not behind a wall.
    static Player Aimed(Player me)
    {
        Transform cam = MainCamera.instance.transform;
        Player best = null;
        float bestOff = 0.9f;
        foreach (Player p in PlayerHandler.instance.players)
        {
            if (p == null || p == me || p.ai || p.data.dead || p.refs.view == null || p.refs.view.Owner == null) continue;
            Vector3 to = Center(p) - cam.position;
            float along = Vector3.Dot(to, cam.forward);
            if (along < 0f || along > Reach) continue;
            float off = (to - cam.forward * along).magnitude;
            if (off > bestOff || HelperFunctions.LineCheck(cam.position, Center(p), HelperFunctions.LayerType.Terrain).transform != null) continue;
            bestOff = off;
            best = p;
        }
        return best;
    }
}
