// Capture - taking an airfield (part of the Paradrop plugin since 0.7.0; own code, written against the game's Seapower-Scripts.dll 0.9.3).
// The game lets an aircraft use a base of its own side only. When enough of our armed ground units have stood by a hostile or neutral airfield for a while with no
// armed enemy ground unit near it, the player may take it: the game's own ObjectBase.TransferToTaskforce, the same call the mission trigger
// Action_UnitTransferToTaskforce makes. How the units came there (helicopter, parachute, ship, road) does not matter.
// Airfield_Auto=True in the airfield's section of a mission lets it change hands by itself, to and from any side.
using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using SeaPower;
using SeapowerUI.ViewModels;
using UnityEngine;

namespace Paradrop
{
    internal class Siege { public LandUnit Field; public Taskforce By; public Grip Grip = new Grip(); public bool Told, Later; }

    public partial class Plugin
    {
        internal const string KeyField = "Airfield_Auto";
        static readonly List<Siege> sieges = new List<Siege>();
        internal static readonly HashSet<LandUnit> OpenFields = new HashSet<LandUnit>();      // Airfield_Auto=True
        static readonly List<LandUnit> fields = new List<LandUnit>(), armed = new List<LandUnit>();
        static double nextSiege, lastSiege = -1; static Siege siegeShown; static Siege take;
        static BepInEx.Configuration.ConfigEntry<int> cUnits; static BepInEx.Configuration.ConfigEntry<float> cNear, cClear, cHold, cSpare;
        Rect siegeWindow = new Rect(340, 380, 320, 10);

        void CaptureAwake(Harmony h)
        {
            cUnits = Config.Bind("Airfield", "UnitsToTake", 2, "How many of our armed ground units have to be by an airfield to take it.");
            cNear = Config.Bind("Airfield", "OwnUnitsWithinMetres", 1500f, "How near they have to be, from the nearest runway or taxiway.");
            cClear = Config.Bind("Airfield", "NoEnemyWithinMetres", 2000f, "No armed enemy ground unit may be this near.");
            cHold = Config.Bind("Airfield", "SecondsToHold", 60f, "How long that has to last, seconds of game time.");
            cSpare = Config.Bind("Airfield", "SpareAirfieldWithinMetres", 3000f, "Ground units this near to an airfield that is not theirs do not open fire on it by themselves (a direct order still works). 0 = off.");
            Patch(h, AccessTools.Method(typeof(AI), "GetPossibleTargetsList"), nameof(Hooks.TargetsPostfix));
            var gun = AccessTools.Method(typeof(WeaponSystemCIWS), "AquireTarget");
            if (gun == null) Log.LogWarning("Game function WeaponSystemCIWS.AquireTarget not found (new game version?): machine guns may fire at the airfield they are to take.");
            else h.Patch(gun, new HarmonyMethod(typeof(Hooks), nameof(Hooks.GunPrefix)), null, null, new HarmonyMethod(typeof(Hooks), nameof(Hooks.GunFinalizer)), null);
            var bid = AccessTools.Method(typeof(AI), "BidOnEngagement");
            if (bid == null) Log.LogWarning("Game function AI.BidOnEngagement not found (new game version?): ground units may fire at the airfield they are to take.");
            else h.Patch(bid, new HarmonyMethod(typeof(Hooks), nameof(Hooks.BidPrefix)));
        }

        static void SiegeReset() { if (OpenFields.Count > 0) OpenFields.RemoveWhere(f => f == null); if (sieges.Count == 0 && fields.Count == 0 && armed.Count == 0 && won == null) return; sieges.Clear(); won = null; waiting.Clear(); sendIn = null; fields.Clear(); armed.Clear(); nextSiege = 0; lastSiege = -1; siegeShown = take = null; }

        internal static bool IsField(ObjectBase o)
        {
            var u = o as LandUnit;
            return u != null && u._obp != null && u._obp._flightDeck != null && u.LandUnitParams != null && u.LandUnitParams._landUnitSubType == LandUnitParameters.LandUnitSubType.AirBase;
        }

        // a unit that can hold ground: it has a weapon and is no building
        static bool Armed(LandUnit u)
        {
            if (!u.HasControl || u._obp == null || u.LandUnitParams == null || u._obp._weaponSystems == null || u._obp._weaponSystems.Count == 0) return false;
            var t = u.LandUnitParams._landUnitSubType;
            return t == LandUnitParameters.LandUnitSubType.MobileUnit || t == LandUnitParameters.LandUnitSubType.AAA || t == LandUnitParameters.LandUnitSubType.SAM || t == LandUnitParameters.LandUnitSubType.MissileSite || u._isMobile;
        }

        // metres from a place to the nearest runway or taxiway of an airfield
        static float ToField(FlightDeck d, Vector3 p)
        {
            var b = d._baseObject.transform; float straight = Flat(p - b.position).magnitude * M;
            return straight > 12000f ? straight : ToLines(d, p, straight);
        }

        // once a second
        static void SiegeScan()
        {
            double now = GameTime.missionElapsedTime;
            if (now >= nextSiege - 10 && now < nextSiege) return;
            nextSiege = now + 1;
            float dt = lastSiege < 0 || now < lastSiege ? 0 : (float)Math.Min(5, now - lastSiege); lastSiege = now;
            fields.Clear(); armed.Clear();
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllUnits)
            {
                var u = o as LandUnit;
                if (u == null || u.IsDestroyed || u._taskforce == null) continue;
                if (IsField(u)) fields.Add(u); else if (Armed(u)) armed.Add(u);
            }
            for (int i = sieges.Count - 1; i >= 0; i--) if (sieges[i].Field == null || sieges[i].Field.IsDestroyed || sieges[i].By == sieges[i].Field._taskforce) sieges.RemoveAt(i);
            foreach (var f in fields)
            {
                bool open = OpenFields.Contains(f);
                if (open) { foreach (var t in Singleton<TaskforceManager>.Instance._taskForces) Look(f, t, dt); }
                else Look(f, Globals._playerTaskforce, dt);
            }
            Wait();
            foreach (var s in new List<Siege>(sieges)) if (s.Grip.Ready && OpenFields.Contains(s.Field) && s.By != s.Field._taskforce) Take(s);
        }

        static void Look(LandUnit f, Taskforce t, float dt)
        {
            if (t == null || t == f._taskforce || t.RelationshipTo(f._taskforce) == RelationsState.Friendly) { sieges.RemoveAll(x => x.Field == f && x.By == t); return; }
            int ours = 0, theirs = 0;
            foreach (var u in armed)
            {
                bool own = u._taskforce == t;
                if (!own && t.RelationshipTo(u._taskforce) != RelationsState.Hostile) continue;
                float d = ToField(f._obp._flightDeck, u.transform.position);
                if (own) { if (d <= cNear.Value) ours++; } else if (d <= cClear.Value) theirs++;
            }
            var s = sieges.Find(x => x.Field == f && x.By == t);
            if (s == null) { if (ours == 0) return; sieges.Add(s = new Siege { Field = f, By = t }); }
            else if (ours == 0) { sieges.Remove(s); return; }
            bool was = s.Grip.Ready; int n = s.Grip.Ours, e = s.Grip.Theirs;
            s.Grip.Need = Math.Max(1, cUnits.Value); s.Grip.Hold = Math.Max(0f, cHold.Value);
            s.Grip.Step(ours, theirs, dt);
            if (n != ours || e != theirs) Log.LogInfo(f.getUIDAndDisplayName() + ": " + ours + " armed ground units of " + t._nameInMissionFile + " by it, " + theirs + " hostile");
            if (s.Grip.Ready && !was) { s.Later = false; if (!s.Told) { s.Told = true; if (t == Globals._playerTaskforce && !OpenFields.Contains(f)) Say(f, f.DisplayNameFull + " can be taken."); } Log.LogInfo(f.getUIDAndDisplayName() + " can be taken by " + t._nameInMissionFile); }
        }

        static void Say(ObjectBase about, string text)
        {
            try { if (Globals._mainGameViewModel != null) Globals._mainGameViewModel.RaiseAlert(about, text); } catch (Exception e) { Log.LogWarning("The message could not be shown: " + e.Message); }
        }

        static void Take(Siege s)
        {
            var f = s.Field; var t = s.By; var from = f._taskforce;
            if (f == null || f.IsDestroyed || t == null || from == t) return;
            int before = f._childAircraft.Count;
            f.TransferToTaskforce(t, true, true, true);                          // the aircraft parked there come along, those in the air stay with their side
            // nobody of the new owner's goes on attacking it
            foreach (var o in new List<ObjectBase>(t._taskforceUnits))
                if (o != null && o._ai != null) { if (o._ai._objectToDestroy == f) o._ai._objectToDestroy = null; o._ai._objectsToDestroyList.Remove(f); o._ai._possibleTargetsWithPriorities.Remove(f); }
            sieges.RemoveAll(x => x.Field == f);
            if (siegeShown == s) siegeShown = null;
            bool mine = t == Globals._playerTaskforce;
            if (mine || from == Globals._playerTaskforce) Say(f, f.DisplayNameFull + (mine ? " is ours." : " has been lost."));
            int stay = 0, come = 0; foreach (var c in f._childAircraft) if (c != null) { if (c._taskforce == t) come++; else stay++; }
            Log.LogInfo(f.getUIDAndDisplayName() + " taken by " + t._nameInMissionFile + " from " + from._nameInMissionFile + "; " + before + " aircraft belonged to it: " + come + " came along, " + stay + " in the air did not. Usable: " + Usable(f));
            foreach (var g in Landings.Values) if (g.A != null && !g.A.IsDestroyed && g.A._taskforce == t && g.Step == 0) Log.LogInfo(g.A.getUIDAndDisplayName() + (g.A._homeBase == f || f.CanAcceptAircraft(g.A, false, false, false) ? " can land there" : " is not taken there (its type, or no room)"));
            openAt = -1;
            int seek = 0;
            foreach (var o in t._taskforceUnits) if (o != null && !o.IsDestroyed && o.IsAirUnit && o._homeBase == null) { o._searchForHomeBase = true; seek++; }     // the game's own search: the nearest base in range that takes it
            if (seek > 0) Log.LogInfo(seek + " aircraft without a base look for one now");
            if (mine) { won = f; Wait(); }
        }

        // ---------------------------------------------------------------- after it has been taken: the Il-76 that could come in
        static LandUnit won; static readonly List<Landing> waiting = new List<Landing>(); static Landing sendIn;

        static void Wait()
        {
            waiting.Clear();
            if (won == null) return;
            if (won.IsDestroyed || won._taskforce != Globals._playerTaskforce || !Usable(won)) { won = null; return; }
            foreach (var g in Landings.Values)
                if (g.A != null && !g.A.IsDestroyed && g.A.HasControl && g.A._taskforce == won._taskforce && g.Step == 0 && !g.Sent && !g.Auto && waiting.Count < 6 && (g.A._homeBase == won || won.CanAcceptAircraft(g.A, false, false, false))) waiting.Add(g);
            if (waiting.Count == 0) won = null;
        }

        // ---------------------------------------------------------------- which airfields an Il-76 can land at
        static bool Usable(ObjectBase f) { return !f.IsDestroyed && f._obp._flightDeck.Inoperable.Value == false && !f._obp._flightDeck.DisabledByMission; }

        static readonly List<LandUnit> open = new List<LandUnit>(); static Landing openFor; static double openAt = -1;

        // our own airfields that take this aircraft: its home first, then the nearest
        static List<LandUnit> Open(Landing g)
        {
            double now = GameTime.missionElapsedTime;
            if (openFor == g && Math.Abs(now - openAt) < 1 && openAt >= 0) { open.RemoveAll(f => f == null || f.IsDestroyed); return open; }
            openFor = g; openAt = now; open.Clear();
            foreach (var o in g.A._taskforce._taskforceUnits)
                if (o != null && !o.IsDestroyed && IsField(o) && Usable(o) && (o == g.A._homeBase || o.CanAcceptAircraft(g.A, false, false, false))) open.Add((LandUnit)o);
            open.Sort((a, b) => a == g.A._homeBase ? (b == a ? 0 : -1) : b == g.A._homeBase ? 1 : Far(g, a).CompareTo(Far(g, b)));
            return open;
        }

        static float Far(Landing g, ObjectBase f) { return Flat(f.transform.position - g.A.transform.position).magnitude * M; }

        // ---------------------------------------------------------------- panel
        // shown when an airfield can be taken, and before that while one of the units by it, or the airfield, is selected
        static bool closeWon;
        static void SiegePick(ObjectBase sel)
        {
            if (closeWon) { closeWon = false; won = null; waiting.Clear(); }
            if (take != null) { var s = take; take = null; if (sieges.Contains(s) && s.Grip.Ready) Take(s); }
            if (sendIn != null) { var g = sendIn; sendIn = null; if (won != null && g.A != null && !g.A.IsDestroyed && g.Step == 0 && !g.Sent) Send(g, won); Wait(); }
            Siege best = null;
            foreach (var s in sieges)
            {
                if (s.By != Globals._playerTaskforce || s.Field == null || OpenFields.Contains(s.Field)) continue;
                var u = sel as LandUnit;
                bool picked = sel == s.Field || (u != null && u._taskforce == s.By && !u.IsDestroyed && ToField(s.Field._obp._flightDeck, u.transform.position) <= cNear.Value);
                if (picked) { best = s; break; }
                if (s.Grip.Ready && !s.Later && best == null) best = s;
            }
            siegeShown = best;
        }

        void SiegeGUI()
        {
            bool after = won != null && waiting.Count > 0;
            if (!after && (siegeShown == null || siegeShown.Field == null)) return;
            float k = Mathf.Max(1f, Screen.height / 1080f); var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            siegeWindow.x = Mathf.Clamp(siegeWindow.x, 0, Screen.width / k - 100); siegeWindow.y = Mathf.Clamp(siegeWindow.y, 0, Screen.height / k - 60);
            siegeWindow = GUILayout.Window(0x504454, siegeWindow, id =>
            {
                if (won != null && waiting.Count > 0)
                {
                    GUILayout.Label(won.DisplayNameFull + " is ours. Send in:");
                    foreach (var g in waiting) if (g.A != null && GUILayout.Button(g.A.DisplayNameFull)) sendIn = g;
                    if (GUILayout.Button("Close")) closeWon = true;
                    GUI.DragWindow(); return;
                }
                var s = siegeShown; if (s == null || s.Field == null) return;
                GUILayout.Label(s.Field.DisplayNameFull + (s.By.RelationshipTo(s.Field._taskforce) == RelationsState.Hostile ? " (hostile)" : " (neutral)"));
                GUILayout.Label(s.Grip.Tell(cNear.Value));
                GUI.enabled = s.Grip.Ready;
                if (GUILayout.Button("Take airfield")) take = s;                  // done in Update, not in the middle of drawing
                GUI.enabled = true;
                if (s.Grip.Ready && GUILayout.Button("Not now")) s.Later = true;
                GUI.DragWindow();
            }, "Airfield", GUILayout.Width(320));
            Seen(3, siegeWindow);
            GUI.matrix = old;
        }

        // ---------------------------------------------------------------- the troops leave the airfield whole
        // the airfield by this unit that it is not to fire at, or null
        internal static LandUnit SparedBy(ObjectBase shooter)
        {
            foreach (var f in fields) if (f != null && f._taskforce != shooter._taskforce && !f._isUndetectable && Spares(shooter, f)) return f;
            return null;
        }

        internal static bool Spares(ObjectBase shooter, ObjectBase target)
        {
            if (broken || cSpare == null || cSpare.Value <= 0 || !(shooter is LandUnit) || !IsField(target)) return false;
            if (shooter._ai != null && shooter._ai._objectToDestroy == target) return false;          // ordered
            return ToField(target._obp._flightDeck, shooter.transform.position) <= cSpare.Value;
        }
    }
}
