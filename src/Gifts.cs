using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

// Moves MC between two players. Everybody's MC lives in their own game, so the two games have to agree:
// the giver sends a gift, the receiver adds it and answers, and only then does the giver pay.
public class Gifts : IOnEventCallback
{
    const byte EventCode = 143;
    const string GiveTag = "GiveMC.give", GotTag = "GiveMC.got", HasMod = "GiveMC";
    public const float AnswerTime = 8f;

    readonly HashSet<string> received = new HashSet<string>();
    string waitingFor;
    int waitingAmount, waitingActor;
    float sentAt;
    // Gifts without an answer in time. If the answer still comes, they are paid after all.
    readonly Dictionary<string, int> late = new Dictionary<string, int>();

    public static int Mine { get { return RetrievableSingleton<MetaProgressionHandler>.Instance.MetaCoins; } }
    public bool Waiting { get { return waitingFor != null; } }

    public static bool CanReceive(Photon.Realtime.Player p) { return p != null && p.CustomProperties.ContainsKey(HasMod); }

    // Lets the others see that this player has the mod.
    public static void ShowMod()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(HasMod)) return;
        Hashtable h = new Hashtable();
        h[HasMod] = 1;
        PhotonNetwork.LocalPlayer.SetCustomProperties(h);
    }

    static string NameOf(int actor)
    {
        Photon.Realtime.Player p = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.GetPlayer(actor) : null;
        return p == null ? "SOMEONE" : p.NickName;
    }

    static bool Send(int actor, string tag, string id, int amount)
    {
        RaiseEventOptions to = new RaiseEventOptions();
        to.TargetActors = new[] { actor };
        return PhotonNetwork.RaiseEvent(EventCode, new object[] { tag, id, amount }, to, SendOptions.SendReliable);
    }

    public bool Give(int actor, int amount)
    {
        if (Waiting || amount <= 0 || amount > Mine || !PhotonNetwork.InRoom) return false;
        string id = Guid.NewGuid().ToString("N");
        if (!Send(actor, GiveTag, id, amount)) return false;
        waitingFor = id;
        waitingAmount = amount;
        waitingActor = actor;
        sentAt = Time.unscaledTime;
        return true;
    }

    public void Update()
    {
        ShowMod();
        if (!Waiting || Time.unscaledTime - sentAt < AnswerTime) return;
        late[waitingFor] = waitingAmount;
        waitingFor = null;
        GiverManager.Say("THE MC DIDN'T ARRIVE, YOU KEEP IT");
    }

    public void OnEvent(EventData e)
    {
        if (e.Code != EventCode) return;
        object[] d = e.CustomData as object[];
        if (d == null || d.Length != 3 || !(d[0] is string) || !(d[1] is string) || !(d[2] is int)) return;
        string tag = (string)d[0], id = (string)d[1];
        int amount = (int)d[2];
        try
        {
            if (tag == GiveTag) Receive(e.Sender, id, amount);
            else if (tag == GotTag) Pay(e.Sender, id);
        }
        catch (Exception x) { Debug.LogException(x); }
    }

    void Receive(int from, string id, int amount)
    {
        if (amount <= 0 || amount > int.MaxValue - Mine) return;
        if (received.Add(from + ":" + id))
        {
            MetaProgressionHandler.AddMetaCoins(amount); // saves, and shows the game's own message
            GiverManager.Say(NameOf(from).ToUpper() + " GAVE YOU " + amount + " MC");
            Debug.Log("[GiveMC] Received " + amount + " MC");
        }
        Send(from, GotTag, id, amount);
    }

    void Pay(int from, string id)
    {
        int amount;
        if (id == waitingFor && from == waitingActor) { amount = waitingAmount; waitingFor = null; }
        else if (late.TryGetValue(id, out amount)) late.Remove(id);
        else return;
        MetaProgressionHandler.RemoveMetaCoins(Mathf.Min(amount, Mine));
        GiverManager.Say("YOU GAVE " + NameOf(from).ToUpper() + " " + amount + " MC");
        Debug.Log("[GiveMC] Gave " + amount + " MC, " + Mine + " left");
    }
}
