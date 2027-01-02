// Paradrop 0.12.0 - BepInEx 5 plugin for Sea Power 0.9.3 (own code, written against the game's Seapower-Scripts.dll).
// 0.1.0: first version. 0.1.1: the game's own smoke for the braking rockets.
// 0.2.0: our own Il-76 (sov_il76, loadouts Paradrop and ParadropBMD): its measured hold floor and ramp (class Bay); the men wait in the hold and walk out in two files.
// 0.3.0: three BTR-D with troops as well (loadout ParadropBTRD of sov_il76, needs the BTR-D mod sov_btrd). The panel names the vehicle on board.
// 0.3.1: a vehicle keeps the slope of the ramp as it leaves it. It went level at once before, and its nose dipped through the ramp.
// 0.4.0: three 2S9 Nona-S (loadout ParadropNona of sov_il76, needs the mod sov_2s9).
// 0.5.0: two BTR-ZD (loadout ParadropBTRZD of sov_il76, in the BTR-D mod sov_btrd). Men who sit in the open on a vehicle (Load.Riders) are not drawn until it has landed.
// 0.6.0: landings (Airland.cs, a second source file): sov_il76 with AirlandTroops, AirlandAA or AirlandPT76 lands at an airfield, lowers its ramp and unloads.
// 0.6.1: three BMD-2 (loadout ParadropBMD2, needs the mod sov_bmd2) and three BMD-3 (loadout ParadropBMD3, needs sov_bmd3) of sov_il76.
// 0.6.2: landings: no idle wait of 5-9 s before the ramp when vehicles are on board (Next was used for a time and a place); places tried nearest first; vehicles made one at a time, times in the log.
// 0.6.3: the Il-76 taxis in at 20 knots (8 before corners, soft brakes) instead of the airfield's 10.
// 0.6.4: landing loads AirlandBMP2 (two BMP-2, mod sov_bmp2) and AirlandBTR90 (two BTR-90, mod sov_btr90), each with its squad inside.
// 0.6.5: two BMP-1 (mod sov_bmp1), by parachute (ParadropBMP1) or to land with (AirlandBMP1).
// 0.6.6: empty if the mod with the vehicle is off. 0.6.7: AirlandRadar (PPRU-1 and SA-9). 0.6.8: the vehicle mod is called Desant.
// 0.6.9: AirlandSupply (two Ural supply trucks of the base game, they back out) and ParadropRadar (a 1V119 and two 2S9; Load.First).
// 0.6.10: the SA-7 team of a landing stood at sea level under the land (ToGround); the gunners of the BTR-ZD were not hidden during the drop (Named).
// 0.6.11: rifle squads with an SA-7 gunner (sov_sa7_squad): one of the six in Paradrop, two of the twelve in AirlandTroops, one of the two in AirlandPT76.
// 0.7.0: hostile and neutral airfields can be taken by our ground units (Capture.cs, a third source file) and landed at; the landing panel lists our airfields.
// 0.7.1: Paradrop_Auto, Airland_Auto and the saved state of a drop were read while the mission loads and wiped again before it began (class Keys keeps them);
// after an airfield is taken the panel offers to send in the Il-76 that wait; machine guns that choose their own targets leave the airfield alone too.
// 0.7.2: when an airfield is taken, all our aircraft without a base look for one (the game's own search), so that its return-to-base order works at once; own window for the panel Landing.
// 0.7.3: works on sov_il76 only; the loads for another aircraft that the first tests were flown with are gone.
// 0.7.4: rifle squads of the mission's own time: Soviet of about 1970 (sov_1970_squad) before 1994, Russian of about 2000 (rus_2000_squad) before 2018, modern Russian (rus_squad)
// from then on. Where those soldiers are not switched on: sov_squad as before (Rifles). The squads with an SA-7 gunner are the same in every year.
// 0.8.0: the squads with an anti-aircraft gunner follow the year too (AaSquad): SA-7 before 1994, Igla after that. Three BMD-4 or two BMD-4M by parachute, two BMD-4M with two squads to land with.
// 0.9.0: side doors (Bay.Side), first on the base game's C-130 (usaf_c-130, loadout ParadropUS, added by a small mod with #!extend): eight US squads of the mission's own time
// (UsRifles), 64 men, by both paratroop doors. The doors are painted on the game's model; the plugin lays a dark opening over them while the men leave (Cloths.Doorway).
// 0.10.0: full loads for the Il-76. By parachute 15 squads (the official number is 126 men); rifle squads beside and ahead of the vehicles, who follow them out (Deck, in DropMath.cs).
// A third vehicle in ParadropBTRZD (a BTR-D). The men stand closer and leave in five files; the squads are made one after the other while the ramp opens. Airland.cs: see there.
// 0.10.1: the windows fold to a small button, which is how they start, and take clicks over the maximised map too (Shared/FoldWindow.cs).
// 0.11.0: landing loads can be written in the mods' own files (Written.cs): another mod can give the Il-76 a loadout with its own vehicle, without a new plugin.
// 0.11.1: landings: vehicles drive round troops and vehicles that stand on the field already, such as those of the aircraft before, and men walk round the vehicles.
// 0.12.0: parachute loads can be written in the mods' own files too (Written.cs), for the Il-76 with vehicles and for the C-130 with squads.
// 0.13.0: our own C-130H (usaf_c130h): men by its opening side doors, vehicles over its ramp, landings to unload. What was fixed to the Il-76's hold is now per aircraft (Room, in DropMath.cs;
// Bay here; Yard in Airland.cs). Soldiers of the aircraft's own country: US, or Swedish for a Tp 84 (SweRifles).
// A transport flies over the drop point, opens its ramp and lets out squads or vehicles under parachutes. They come down as real land units.
// The game flies the aircraft all the time. The plugin orders its height and speed for the run-in, holds its heading while the load leaves, and moves
// what has left. A squad's own unit is made on the ground where its men will gather, unseen and out of play (HasControl off) until they are all there;
// the men in the air are figures of the plugin's own. A vehicle is its own unit from the hold to the ground, moved by the plugin and out of play until it lands.
// The falling itself is in DropMath.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace Paradrop
{
    internal enum Phase { Idle, Armed, Run, After }

    internal class Car                                                        // a vehicle of a parachute load
    {
        public string Id, Name, Short, Riders; public int Crew; public float Long, Nose; public bool Slim, Radar;      // Long: metres; Nose: from its zero point to its foremost end, gun included; Slim: men can stand beside it in the hold; Riders: part of the name of the meshes of men sitting in the open
    }

    internal class Load                                                       // the vehicles go out first, in this order; then the squads
    {
        public Car[] Cars = new Car[0]; public float Gap = 0.15f; public string Short;    // Gap: metres between two vehicles in the hold; Short: what the panel calls them
        public int Squads, Sa7; public bool US; public string Squad;                                // Squad: another squad than the riflemen of the time; Sa7: how many of the squads have an anti-aircraft gunner (they are the last ones out)
        public const int Men = 8;
    }

    internal class Slot { public Car C; public double Out, Start; public float StandX, X, Z, Yaw = 180; }      // one vehicle (C) or man of a drop: when and where

    // where things are in the aircraft, metres in its own frame (+Z forward), measured from the model
    internal class Bay
    {
        public float[] Path;                                                  // the floor and the open ramp as z, y pairs, from the front to the edge
        public float FirstZ, FileX, QueueZ, FrontZ, Lead;         // middle of the first vehicle; where the first man waits; the last place at the front; seconds from the order to open until the first one is out
        public float LipZ { get { return Path[Path.Length - 2]; } }
        public float Y(float z)
        {
            for (int i = 2; i < Path.Length; i += 2)
                if (z >= Path[i]) return Mathf.Lerp(Path[i + 1], Path[i - 1], (z - Path[i]) / (Path[i - 2] - Path[i]));
            return Path[Path.Length - 1];
        }
        // sov_il76: measured in its OBJ with Bay_Open at its end (8 s)
        public static Bay Of(string id, bool cars)
        {
            if (id == Room.C130H.Id) return cars ? HRamp() : HSide();
            if (id == "usaf_c-130") return C130();
            return new Bay { Path = new[] { 11f, -1.52f, -3.4f, -1.52f, -7f, -1.92f, -9.2f, -1.87f, -11.7f, -2.39f }, FirstZ = -4.2f, QueueZ = -6.3f, FrontZ = 11.3f, Lead = 11.5f };
        }
        // usaf_c130h: measured in its OBJ with Bay_Open at its end (8 s), the ramp level with the floor; 130 knots for everything that leaves it
        static Bay HRamp() { return new Bay { Space = Room.C130H, Path = new[] { 7.7f, -1.37f, -4.47f, -1.37f, -8.08f, -1.37f }, FirstZ = -1.95f, QueueZ = -4.1f, FrontZ = 7.45f, Lead = 10.5f, Kmh = 260f }; }
        // its side doors, opened by Side_Open (5 s): 0.96 x 1.74 m, sill level with the floor, middle at z -3.9
        static Bay HSide() { return new Bay { Space = Room.C130H, Side = true, Open = "Side_Open", Close = "Side_Close", Path = new[] { 7.7f, -1.37f, -3.91f, -1.37f }, FileX = 1.05f, LipX = 2.6f, Lead = 7f, Kmh = 240f }; }
        public Room Space = Room.Il76;
        public string Open = "Bay_Open", Close = "Bay_Close";                  // the aircraft's own animations; null when it has none

        // men leave by a door on each side. FileX: the files inside; LipX: how far out a man is when the air takes him; the last point of Path is the middle of the door
        public bool Side; public float LipX, Kmh = 1000f, DoorFront, DoorBack;
        public float[] Skin;                                                  // the doorway as y, x pairs on the outside of the fuselage, from the sill up
        // the base game's C-130, measured on its own mesh and paint: door 0.82 x 1.64 m, sill at y -0.78. 130 knots is the usual speed for a static line drop
        static Bay C130()
        {
            return new Bay { Side = true, Open = null, Close = null, Path = new[] { 11f, -0.78f, -4.33f, -0.78f }, FileX = 1.35f, LipX = 2.55f, Lead = 4f, Kmh = 240f, DoorBack = -4.74f, DoorFront = -3.92f,
                Skin = new[] { -0.78f, 1.662f, -0.70f, 1.711f, -0.55f, 1.824f, -0.40f, 1.921f, -0.25f, 1.969f, -0.10f, 2.012f, 0.05f, 2.060f, 0.20f, 2.102f, 0.35f, 2.137f, 0.50f, 2.160f, 0.65f, 2.180f, 0.86f, 2.184f } };
        }
        public float Turn { get { return LipX - FileX; } }                      // metres from the file inside to the open air
    }

    internal class Team { public string Id = "sov_squad"; public LandUnit U; public int Out, Lost, Total; public bool Made, Closed; public Transform[] Man; public Material Mat; public int Layer; public Vector3 Scale; }

    internal class Item
    {
        // StandX, SlotZ, Yaw: where he stands and how he is turned; X: the file he leaves by
        public int No, Man; public Car C; public float X, SlotZ, StandX, Yaw = 180; public double Out, Start;      // seconds on the drop's clock: past the edge of the ramp, first step
        public int Stage;                                                         // 0 in the hold, 1 on his way out, 2 falling, 3 on the ground, 4 running to his place, 5 done, 6 lost
        public Team T; public LandUnit V; public Body B;
        public Vector3 Exit, Dir, Pos, Side; public float Ground, NextGround, Since, Gone, Lod, Lean;   // Exit, Pos: from the drop's anchor, game units (Pos.y above the sea)
        public Transform Fig, Chute, Straps, Pallet; public MeshFilter Mesh; public int Pic = -99; public bool Puffed, Veiled; public float NextVeil;
    }

    internal class Cloth { public GeoPosition At; public Transform T; public float Age, Life; public Quaternion From; public Vector3 Scale; public bool Rigid; }

    internal class Stick
    {
        public Aircraft A; public Load L; public Bay H;
        public bool Seeded, Auto, AutoDone;
        public Phase P; public string Status = "", Lack;                          // Lack: the unit file that was not found, the hold is then empty
        public GeoPosition Zone; public bool Here;
        public float SavedAlt; public int SavedTele; public bool Ordered;
        public double Clock, Close, TeamAt, TeamBy; public int TeamNo; public float Walk; public bool NoMen; public float Speed; public Vector3 Dir; public double NextLook, NextOrder;
        public List<Item> Items = new List<Item>(); public List<Team> Teams = new List<Team>();
        public Transform Doors; public GeoPosition Anchor; public bool Flying;                            // Flying: something of it is still between the hold and its place on the ground
    }

    [BepInPlugin(Id, "Paradrop", "0.13.0")]
    public partial class Plugin : BaseUnityPlugin                               // the landings are in Airland.cs
    {
        public const string Id = "se.thomas.paradrop";
        internal const float M = 67.2f;                                           // metres per game unit
        internal const string KeyKnown = "Paradrop_Known", KeyAuto = "Paradrop_Auto";
        const float TeamPause = 0.3f, CloseRows = 0.6f, JogSpeed = 3f, RunSpeed = 3.2f, FileSpeed = 1.8f, Pull = 2.5f;       // FileSpeed: the files walk out, m/s; JogSpeed: after vehicles; CloseRows: metres between two men; TeamPause: seconds between making two squads; Pull: how hard the pilot chute pulls a vehicle, m/s2
        internal static ManualLogSource Log;
        static readonly Dictionary<string, Load> Types = new Dictionary<string, Load>();
        internal static readonly Dictionary<Aircraft, Stick> Sticks = new Dictionary<Aircraft, Stick>();
        static readonly List<Stick> air = new List<Stick>();                      // drops with something still coming down (the aircraft may be gone)
        static readonly List<Cloth> cloths = new List<Cloth>();
        internal static readonly Dictionary<LandUnit, Item> Carried = new Dictionary<LandUnit, Item>();
        static ConfigEntry<float> cHeight, cSpeed, cMen, cVeh;
        static ConfigEntry<KeyboardShortcut> cKey;
        static double nextScan;
        static bool broken; bool guiBroken;
        Stick shown; Folding.FoldWindow dropWindow, landWindow, siegeWindow;

        void Awake()
        {
            Log = Logger;
            if (AppDomain.CurrentDomain.GetData(Id) != null) { broken = guiBroken = true; Log.LogInfo("Already running from another mod, this copy stays off."); return; }
            AppDomain.CurrentDomain.SetData(Id, "running");
            cHeight = Config.Bind("Drop", "HeightMetres", 600f, "Height above the ground for the drop.");
            cSpeed = Config.Bind("Drop", "SpeedKmh", 350f, "Speed for the drop, km/h.");
            cMen = Config.Bind("Drop", "SecondsBetweenMen", 0.4f, "Time between two men in the same file.");
            cVeh = Config.Bind("Drop", "SecondsBetweenVehicles", 3f, "Time between two vehicles.");
            cKey = Config.Bind("Controls", "DropKey", new KeyboardShortcut(KeyCode.L, KeyCode.LeftControl), "Same as the main button of the panel.");
            dropWindow = new Folding.FoldWindow(Config, "Panel", 0x504452, 300, 20, 380);
            landWindow = new Folding.FoldWindow(Config, "Panel", 0x504453, 300, 20, 380);
            siegeWindow = new Folding.FoldWindow(Config, "PanelAirfield", 0x504454, 320, 340, 380);
            // widths and lengths measured in the models
            var bmd1 = new Car { Id = "sov_bmd1", Name = "BMD-1 with five paratroopers", Short = "BMD-1", Crew = 7, Long = 5.4f, Nose = 2.72f, Slim = true };
            var bmd2 = new Car { Id = "sov_bmd2", Name = "BMD-2 with five paratroopers", Short = "BMD-2", Crew = 7, Long = 5.41f, Nose = 3.28f, Slim = true };
            var bmd3 = new Car { Id = "sov_bmd3", Name = "BMD-3 with five paratroopers", Short = "BMD-3", Crew = 7, Long = 5.92f, Nose = 2.95f };
            var bmd4 = new Car { Id = "sov_bmd4", Name = "BMD-4 with five paratroopers", Short = "BMD-4", Crew = 7, Long = 5.92f, Nose = 3.8f };
            var bmd4m = new Car { Id = "sov_bmd4m", Name = "BMD-4M with five paratroopers", Short = "BMD-4M", Crew = 7, Long = 6.16f, Nose = 3.8f };
            var bmp1 = new Car { Id = "sov_bmp1", Name = "BMP-1 with a squad of eight", Short = "BMP-1", Crew = 11, Long = 6.75f, Nose = 3.39f };
            var btrd = new Car { Id = "sov_btrd", Name = "BTR-D with eight paratroopers", Short = "BTR-D", Crew = 11, Long = 5.88f, Nose = 2.93f, Slim = true };
            var nona = new Car { Id = "sov_2s9", Name = "2S9 Nona-S with its crew", Short = "2S9 Nona", Crew = 4, Long = 6.02f, Nose = 3.01f, Slim = true };
            var btrzd = new Car { Id = "sov_btrzd", Name = "BTR-ZD with its crew", Short = "BTR-ZD", Crew = 6, Long = 5.88f, Nose = 2.93f, Slim = true, Riders = "_crew" };
            var reo = new Car { Id = "sov_1v119", Name = "1V119 Reostat with its crew", Short = "1V119", Crew = 4, Long = 6.02f, Nose = 3.01f, Slim = true, Radar = true };
            // filled until something stops it: 126 paratroopers (the official number), the floor of the hold, or 48 tonnes
            Types["sov_il76/Paradrop"] = new Load { Squads = 15, Sa7 = 2 };
            Types["usaf_c-130/ParadropUS"] = new Load { Squads = 8, US = true };
            Types["sov_il76/ParadropBMD"] = new Load { Cars = new[] { bmd1, bmd1, bmd1 }, Short = "BMD-1", Gap = 0.4f, Squads = 8, Sa7 = 1 };
            Types["sov_il76/ParadropBMD2"] = new Load { Cars = new[] { bmd2, bmd2, bmd2 }, Short = "BMD-2", Gap = 0.4f, Squads = 7, Sa7 = 1 };
            Types["sov_il76/ParadropBMD3"] = new Load { Cars = new[] { bmd3, bmd3, bmd3 }, Short = "BMD-3" };      // full: nobody fits beside or ahead of them
            Types["sov_il76/ParadropBMD4"] = new Load { Cars = new[] { bmd4, bmd4, bmd4 }, Short = "BMD-4" };
            Types["sov_il76/ParadropBMD4M"] = new Load { Cars = new[] { bmd4m, bmd4m }, Short = "BMD-4M", Squads = 5, Sa7 = 1 };     // the turret of a third would touch the lower ceiling at the front
            Types["sov_il76/ParadropBMP1"] = new Load { Cars = new[] { bmp1, bmp1 }, Short = "BMP-1", Squads = 5, Sa7 = 1 };     // a third is too long for the hold
            Types["sov_il76/ParadropBTRD"] = new Load { Cars = new[] { btrd, btrd, btrd }, Short = "BTR-D", Squads = 7, Sa7 = 1 };
            Types["sov_il76/ParadropNona"] = new Load { Cars = new[] { nona, nona, nona }, Short = "2S9 Nona", Squads = 7, Sa7 = 1 };
            Types["sov_il76/ParadropBTRZD"] = new Load { Cars = new[] { btrzd, btrzd, btrd }, Short = "BTR-ZD and BTR-D", Squads = 7, Sa7 = 1 };     // the gun of a third BTR-ZD would touch the lower ceiling at the front, a BTR-D goes under it
            Types["sov_il76/ParadropRadar"] = new Load { Cars = new[] { reo, nona, nona }, Short = "1V119 and 2S9 Nona", Squads = 7, Sa7 = 1 };
            var h = new Harmony(Id);
            Patch(h, AccessTools.Method(typeof(LandUnit), "OnFixedUpdate"), nameof(Hooks.UnitPostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "WriteUnitData"), nameof(Hooks.WritePostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "LoadAdditionalUnitData"), nameof(Hooks.LoadPostfix));
            Log.LogInfo("Paradrop 0.13.0 loaded. Aircraft and loadouts: " + string.Join(", ", new List<string>(Types.Keys).ToArray()) + ", and those written in the mods' files");
            LandAwake(h);
            CaptureAwake(h);
        }

        static void Patch(Harmony h, MethodInfo m, string post)
        {
            if (m == null) { Log.LogError("Game function for " + post + " not found (new game version?)"); return; }
            h.Patch(m, null, new HarmonyMethod(typeof(Hooks), post));
        }

        // what the mission file says about an aircraft. It is read while the mission loads; Reset runs all through the loading, so it must not be kept in Sticks or Landings
        internal class Keys { public bool Known, Auto, Done, Land; }
        internal static readonly Dictionary<ObjectBase, Keys> Loaded = new Dictionary<ObjectBase, Keys>();
        static void Forget()                                                      // those of a mission that has been left
        {
            List<ObjectBase> gone = null;
            foreach (var o in Loaded.Keys) if (o == null) (gone ?? (gone = new List<ObjectBase>())).Add(o);
            if (gone != null) foreach (var o in gone) Loaded.Remove(o);
        }

        // ---------------------------------------------------------------- which aircraft
        internal static Stick StateOf(ObjectBase o)
        {
            var a = o as Aircraft;
            if (a == null || a._obp == null || a._obp._objectIniName == null) return null;
            Stick s;
            if (Sticks.TryGetValue(a, out s)) return s;
            Load l;
            if (!LoadOf(a._obp._objectIniName, a._obp._loadoutVariant, out l)) return null;
            var n = new Stick { A = a, L = l, H = Bay.Of(a._obp._objectIniName, l.Cars.Length > 0) };
            if (l.US && l.Squad == null && Swedish(a)) n.L = l = new Load { Cars = l.Cars, Gap = l.Gap, Short = l.Short, Squads = l.Squads, US = true, Squad = SweRifles() };
            Keys k; if (Loaded.TryGetValue(a, out k)) { n.Seeded = k.Known; n.Auto = k.Auto; n.AutoDone = k.Done; }
            foreach (var c in l.Cars) if (!Have(c.Id)) { n.Lack = c.Short; break; }
            if (l.Squads > 0 && !Have(Men(l)))
            {
                if (l.Cars.Length == 0) n.Lack = "the rifle squad";
                else if (n.Lack == null) { n.NoMen = true; Log.LogWarning(a.getUIDAndDisplayName() + ": no rifle squads are in any mod that is switched on, only the vehicles are on board."); }
            }
            if (n.Lack != null) n.Status = Tell(a, n.Lack);
            return Sticks[a] = n;
        }

        // the vehicles are in other mods, which can be switched off: without its file a load stays at home
        static bool Have(string unit) { return Singleton<FileManager>.Instance.FileExists("land_units/" + unit + ".ini"); }
        static string Tell(ObjectBase o, string what)
        {
            bool us = o._obp._objectIniName.StartsWith("usa"); string who = us && Swedish(o) ? "Swedish" : "US";
            Log.LogWarning(o._obp._objectIniName + "/" + o._obp._loadoutVariant + ": empty, " + what + " is not in any mod that is switched on. It is in " + (us ? "the mods with " + who + " infantry." : "the latest Desant: Soviet Airborne and Air-Landed Forces."));
            return "Empty: " + what + " was not found. Switch on " + (us ? "a mod with " + who + " infantry." : "Desant, or update it.");
        }

        static bool InMission()
        {
            return Singleton<SceneCreator>.InstanceExists() && Singleton<ObjectsManager>.InstanceExists()
                && Singleton<RenderPosition>.InstanceExists() && Singleton<SceneCreator>.Instance.IsLoadingDone;
        }

        static int Aboard(Stick s) { return s.A == null ? 0 : s.A.EmbarkedGroundPersonnel; }

        static void Seed(Stick s)
        {
            if (s.Seeded) return;
            s.Seeded = true;
            if (Aboard(s) > 0 || s.Lack != null) return;
            int squads = s.NoMen ? 0 : s.L.Squads, all = squads * Load.Men;
            foreach (var c in s.L.Cars) all += c.Crew;
            if (s.A._obp._transportCapacity < all) s.A._obp._transportCapacity = all;
            foreach (var c in s.L.Cars) s.A.GroundCargoManifest.Add(new GroundCargoManifestEntry { GroundUnitId = c.Id, DisplayName = c.Name, Personnel = c.Crew });
            for (int i = squads; i > 0; i--) { string q = SquadOf(s.L, i); s.A.GroundCargoManifest.Add(new GroundCargoManifestEntry { GroundUnitId = q, DisplayName = SquadName(q), Personnel = Load.Men }); }
            s.A._obp.CurrentTransportedOnBoard.Value += all;
        }

        static bool IsCar(Stick s, string id) { foreach (var c in s.L.Cars) if (c.Id == id) return true; return false; }
        // what is still on board, from the aircraft's own list (the game saves it)
        static int CarsLeft(Stick s) { int n = 0; if (s.A != null) foreach (var e in s.A.GroundCargoManifest) if (e.Personnel > 0 && IsCar(s, e.GroundUnitId)) n++; return Mathf.Min(n, s.L.Cars.Length); }
        static int MenLeft(Stick s) { int n = 0; if (s.A != null) foreach (var e in s.A.GroundCargoManifest) if (!IsCar(s, e.GroundUnitId)) n += e.Personnel; return n; }

        // left: how many squads there are from this one on; the last ones have an anti-aircraft gunner
        static string SquadOf(Load l, int left) { return left <= l.Sa7 ? AaSquad() ?? Men(l) : Men(l); }
        static string Men(Load l) { return l.Squad != null && Have(l.Squad) ? l.Squad : l.US ? UsRifles() : Rifles(); }
        static string SquadOf(int left, int sa7) { return left <= sa7 ? AaSquad() ?? Rifles() : Rifles(); }      // for the landings of the Il-76

        static string SquadName(string id) { return id.Contains("_igla_") ? "Rifle squad with Igla" : id.Contains("_sa7_") ? "Rifle squad with SA-7" : "Rifle squad"; }

        // the squad with an anti-aircraft gunner that goes with Rifles(), or the older sov_sa7_squad; null when neither is in a mod that is switched on: that squad is then an ordinary one
        static string AaSquad()
        {
            string r = Rifles(), own = r == "rus_squad" ? "rus_igla_squad" : r == "rus_2000_squad" ? "rus_2000_igla_squad" : r == "sov_1970_squad" ? "sov_1970_sa7_squad" : null;
            if (own != null && Have(own)) return own;
            return Have("sov_sa7_squad") ? "sov_sa7_squad" : null;
        }

        // the riflemen of the mission's own time, or the older sov_squad when their mod is not switched on
        internal static string Rifles()
        {
            int y = MissionYear();
            if (y >= 2018 && Have("rus_squad")) return "rus_squad";
            if (y >= 1994 && Have("rus_2000_squad")) return "rus_2000_squad";
            return y < 1994 && Have("sov_1970_squad") ? "sov_1970_squad" : "sov_squad";
        }

        // US soldiers: of Vietnam until the new helmet and camouflage of the early 1980s, of about 2000 until the camouflage of 2015, then those of 2025. The nearest others when that mod is off
        static string UsRifles()
        {
            int y = MissionYear();
            var order = y >= 2015 ? new[] { "us_2025_squad", "us_2000_squad", "us_cav_squad" } : y >= 1983 ? new[] { "us_2000_squad", "us_2025_squad", "us_cav_squad" } : new[] { "us_cav_squad", "us_2000_squad", "us_2025_squad" };
            foreach (var id in order) if (Have(id)) return id;
            return order[0];
        }

        // a Tp 84 takes Swedish soldiers: of about 1970 until 1999, of about 2000 until 2014, then those of 2025. The nearest others when that mod is off
        static string SweRifles()
        {
            int y = MissionYear();
            var order = y >= 2015 ? new[] { "swe_2025_squad", "swe_2000_squad", "swe_squad" } : y >= 2000 ? new[] { "swe_2000_squad", "swe_2025_squad", "swe_squad" } : new[] { "swe_squad", "swe_2000_squad", "swe_2025_squad" };
            foreach (var id in order) if (Have(id)) return id;
            return order[0];
        }
        internal static bool Swedish(ObjectBase o)
        {
            string n = null;
            try { n = o.Nation != null && !string.IsNullOrEmpty(o.Nation.Value) ? o.Nation.Value : o._obp._nation; } catch (Exception) { }
            return n != null && n.StartsWith("Swed", StringComparison.OrdinalIgnoreCase);
        }

        // from the mission's own file ("Date=1985,6,14" under [Environment]); 0 if it can't be read
        static int MissionYear()
        {
            try
            {
                var ini = Singleton<SceneCreator>.Instance.MissionIni;
                int y;
                return ini != null && ini.doesKeyExist("Environment", "Date") && int.TryParse(ini.readValue("Environment", "Date", "", false).Split(',')[0].Trim(), out y) ? y : 0;
            }
            catch (Exception) { return 0; }
        }

        static void TakeOff(Stick s, int n, bool? car = null)                     // car: only from the vehicles, or only from the squads, on its list
        {
            if (s.A == null) return;
            var on = s.A._obp.CurrentTransportedOnBoard;
            on.Value = Mathf.Max(0, on.Value - n);
            foreach (var e in s.A.GroundCargoManifest) { if (car != null && IsCar(s, e.GroundUnitId) != car) continue; int k = Mathf.Min(n, e.Personnel); e.Personnel -= k; n -= k; }
            s.A.GroundCargoManifest.RemoveAll(e => e.Personnel <= 0);
        }

        static void Scan()
        {
            double now = GameTime.missionElapsedTime;
            if (now >= nextScan - 10 && now < nextScan) return;
            nextScan = now + 1;
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects)
            {
                var s = o == null || o.IsDestroyed ? null : StateOf(o);
                if (s == null) continue;
                if (!s.Seeded)
                {
                    Seed(s);
                    Log.LogInfo(o.getUIDAndDisplayName() + ": " + Aboard(s) + " people on board, " + CarsLeft(s) + " vehicles, " + MenLeft(s) + " men in squads" + (s.L.Squads > 0 ? " (" + Men(s.L) + ")" : "") + (s.Auto ? ", drops by itself at its next waypoint" : ""));
                }
                if (s.Auto && !s.AutoDone && s.P == Phase.Idle && s.A.HasControl && Aboard(s) > 0) { s.AutoDone = true; Arm(s); }
            }
            foreach (var s in air) foreach (var t in s.Teams) if (t.Made && !t.Closed) Unseen(t.U, true);     // parts loaded late are hidden too
        }

        void Update()
        {
            var bad = Folding.FoldWindow.Hover(); if (bad != null) Log.LogWarning(bad);
            if (broken) return;
            try
            {
                if (!InMission()) { shown = null; Forget(); Reset(); LandReset(); SiegeReset(); return; }
                var sel = Singleton<RenderPosition>.Instance.getSelectedObject();
                var st = sel != null && sel.IsPlayerUnit ? StateOf(sel) : null;
                if (st != null) shown = st; else if (sel != null) shown = null;
                if (shown != null && (shown.A == null || shown.A.IsDestroyed || !shown.A.HasControl)) shown = null;
                if (shown != null && cKey.Value.IsDown()) Button(shown);
                var was = landShown;
                landShown = sel != null && sel.IsPlayerUnit && !sel.IsDestroyed ? LandOf(sel) : null;
                if (landShown != null && landShown != was) Log.LogInfo("Panel Landing open for " + landShown.A.getUIDAndDisplayName() + ": " + Open(landShown).Count + " airfields to choose from" + (landShown.Sent ? ", already on its way" : "") + (landShown.Step > 0 ? ", has landed" : ""));
                if (landShown != null && cKey.Value.IsDown()) LandButton(landShown);
                SiegePick(sel);
                if (!GameTime.IsPaused()) { Scan(); SiegeScan(); LandScan(); }
            }
            catch (Exception e) { broken = true; Log.LogError("Stopped after an error: " + e); }
        }

        void LateUpdate()
        {
            if (broken || GameTime.IsPaused() || !InMission()) return;
            try
            {
                float dt = GameTime.deltaTime;
                foreach (var s in new List<Stick>(Sticks.Values)) Fly(s, dt);
                for (int i = air.Count - 1; i >= 0; i--) { Fall(air[i], dt); if (!air[i].Flying) air.RemoveAt(i); }
                Lay(dt);
                foreach (var g in new List<Landing>(Landings.Values)) LandStep(g, dt);
            }
            catch (Exception e) { broken = true; Log.LogError("Stopped after an error: " + e); }
        }

        static void Reset()
        {
            if (Sticks.Count == 0 && air.Count == 0 && cloths.Count == 0) return;
            foreach (var c in cloths) if (c.T != null) Destroy(c.T.gameObject);
            foreach (var s in air) Shut(s);
            foreach (var s in air) foreach (var i in s.Items) foreach (var t in new[] { i.Fig, i.Chute, i.Straps, i.Pallet }) if (t != null) Destroy(t.gameObject);
            Sticks.Clear(); air.Clear(); cloths.Clear(); Carried.Clear(); nextScan = 0;
        }

        // ---------------------------------------------------------------- orders and run-in
        static void Button(Stick s)
        {
            if (s.P == Phase.Idle) { if (Aboard(s) > 0) Arm(s); return; }
            if (s.P == Phase.Armed) { End(s); s.Status = ""; Log.LogInfo("Drop cancelled: " + s.A.getUIDAndDisplayName()); }
        }

        static void Arm(Stick s)
        {
            if (s.Lack != null) return;
            if (air.Contains(s)) { s.Status = "Wait until the last load is down."; return; }
            s.P = Phase.Armed; s.Ordered = false; s.NextLook = 0; s.NextOrder = 0;
            s.Here = !s.A.HasWaypoints();
            if (s.Here)
            {
                // no waypoint: straight ahead, as soon as the ramp is open
                s.Dir = Flat(s.A.transform.forward).normalized;
                double len, green; Line(PlanOf(s), Speed(s), cHeight.Value, out len, out green);
                float far = (float)green + Speed(s) * (s.H.Lead + 1f);
                s.Zone = Geo(s.A.transform.position + s.Dir * far / M);
            }
            Map.Ready(s.Here ? s.Zone : Next(s));
            Log.LogInfo("Drop ordered: " + s.A.getUIDAndDisplayName() + ", " + Aboard(s) + " on board, " + (s.Here ? "straight ahead" : "at its next waypoint"));
        }

        static GeoPosition Next(Stick s)
        {
            var all = s.A.GetAllWaypointsGeoPositions(false);
            return all != null && all.Count > 0 ? all[0].Item1 : s.Zone;
        }

        static float Speed(Stick s) { return Mathf.Max(60f, s.A.getVelocityInKnots() * 0.514444f); }

        // who leaves when and from where: first the vehicles, one by one, then the men
        static List<Slot> PlanOf(Stick s)
        {
            var all = new List<Slot>();
            int cars = CarsLeft(s), men = MenLeft(s), skip = s.L.Cars.Length - cars;
            float z = s.H.FirstZ, block = s.H.QueueZ; double last = 0;
            var beside = new List<double[]>();
            for (int i = 0; i < cars; i++)
            {
                var c = s.L.Cars[skip + i];
                if (i > 0) z += (s.L.Cars[skip + i - 1].Long + c.Long) / 2 + s.L.Gap;
                last = i * cVeh.Value;
                all.Add(new Slot { C = c, Z = z, Out = last, Start = last - Math.Sqrt(2 * (z - s.H.LipZ) / Pull) });
                if (c.Slim) beside.Add(new double[] { z - c.Long / 2, z + c.Nose });
                block = z + c.Nose + 0.5f;
            }
            s.Walk = cars > 0 ? JogSpeed : FileSpeed;
            if (s.H.Side)
            {
                for (int i = 0; i < men; i++)
                {
                    double at = Drop.ExitTime(i, 2, cMen.Value);
                    all.Add(new Slot { X = (i % 2 == 0 ? -1 : 1) * s.H.FileX, Out = at, Start = at - (s.H.Turn + 1f) / FileSpeed });      // from his start on he can be seen through the door (InHold)
                }
                return all;
            }
            if (men == 0) return all;
            var p = Deck.Places(men, s.H.QueueZ, block, s.H.FrontZ, CloseRows, beside, s.H.Space);
            var dist = new double[men]; var lane = new int[men];
            for (int i = 0; i < men; i++) { dist[i] = p[i].Z - s.H.LipZ; lane[i] = p[i].Lane; }
            // without vehicles the first man leaves at 0; else they start when the last vehicle is out
            var outs = Drop.Exits(dist, lane, cars > 0 ? last : -dist[0] / s.Walk, s.Walk, cMen.Value, cMen.Value / 5);
            for (int i = 0; i < men; i++) all.Add(new Slot { StandX = (float)p[i].X, X = (float)p[i].LaneX, Z = (float)p[i].Z, Yaw = (float)Deck.Yaw, Out = outs[i], Start = outs[i] - dist[i] / s.Walk });
            return all;
        }

        // the line on the ground: its length, and how far its middle is from where the first one leaves
        static void Line(List<Slot> plan, float v, float height, out double length, out double middle)
        {
            var o = new double[plan.Count]; var c = new bool[plan.Count];
            for (int i = 0; i < o.Length; i++) { o[i] = plan[i].Out; c[i] = plan[i].C != null; }
            Drop.Line(o, c, v, height, out length, out middle);
        }

        static void Order(Stick s)
        {
            if (!s.Ordered) { s.Ordered = true; s.SavedAlt = s.A.DesiredAltitude.Value; s.SavedTele = s.A._telegraph + 1; }
            float g = 0;                                                          // the highest ground under the run
            for (int i = -4; i <= 4; i++) g = Mathf.Max(g, HeightM(Geo(Local(s.Zone) + s.Dir * (i * 250f / M))));
            s.A.DesiredAltitude.Value = (g + cHeight.Value) / M;
            var o = new ConstantSpeed(Mathf.Min(cSpeed.Value, s.H.Kmh) / 1.852f, s.A);
            s.A.SetSpeedCommand(ref o);
        }

        // height, speed and heading are the game's again
        static void End(Stick s)
        {
            bool ordered = s.Ordered;
            s.P = Phase.Idle; s.Ordered = false;
            if (s.A == null || s.A.IsDestroyed) return;
            var mc = s.A.Motioncontroller;
            if (mc != null) mc.commandPositionOverride = false;
            if (!ordered) return;
            s.A.DesiredAltitude.Value = s.SavedAlt;
            if (s.A.HasWaypoints()) s.A.SetDesiredAltitudeToCurrentWaypoint();
            s.A.setTelegraph(s.SavedTele);
        }

        static void Refuse(Stick s, string why) { Log.LogInfo(s.A.getUIDAndDisplayName() + ": no drop: " + why); End(s); s.Status = "No drop: " + why; }

        static void Fly(Stick s, float dt)
        {
            if (s.P == Phase.Idle) return;
            if (s.A == null || s.A.IsDestroyed || !s.A.HasControl) { Lose(s); return; }
            Vector3 p = s.A.transform.position;
            if (s.P == Phase.Armed)
            {
                double now = GameTime.missionElapsedTime;
                float v = Speed(s);
                if (now < s.NextLook && s.NextLook - now < 5) return;
                s.NextLook = now + 0.1;
                if (!s.Here)
                {
                    if (!s.A.HasWaypoints()) { Refuse(s, "the drop point has been passed."); return; }
                    s.Zone = Next(s);
                }
                Vector3 to = Flat(Local(s.Zone) - p); float far = to.magnitude * M;
                if (!s.Here && to.sqrMagnitude > 1e-6f) s.Dir = to.normalized;
                if (far < 30000f && (now >= s.NextOrder || s.NextOrder - now > 5)) { s.NextOrder = now + 1; Order(s); }
                float hz = p.y * M - HeightM(s.Zone);
                double len, green; var plan = PlanOf(s); Line(plan, v, Mathf.Clamp(hz, 50f, 3000f), out len, out green);
                Vector3 nose = Flat(s.A.transform.forward).normalized;
                float along = Vector3.Dot(to, nose) * M;
                s.Status = "Drop point " + (far >= 1000 ? (far / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " km" : far.ToString("0") + " m") + " ahead, " + hz.ToString("0") + " m above it.";
                if (along > green + v * s.H.Lead) return;
                // the ramp has to open now
                if (Vector3.Angle(nose, s.Dir) > 12f || along < green + v * (s.H.Lead - 2f)) { Refuse(s, "too close to line up. Put the waypoint further ahead."); return; }
                if (hz < 200f) { Refuse(s, "too low (" + hz.ToString("0") + " m)."); return; }
                if (hz > 2500f) { Refuse(s, "too high (" + hz.ToString("0") + " m). Give it more distance to come down."); return; }
                if (!Map.Ready(s.Zone)) Log.LogInfo("The map of forests, towns and lakes is not read yet; only heights are checked.");
                string wrong = Wrong(s, nose, plan, v, hz, (float)len, (float)green);
                if (wrong != null) { Refuse(s, wrong); return; }
                Begin(s, plan, nose, v, (along - green) / v);
                return;
            }
            // Run: straight ahead whatever waypoint comes next
            s.Clock += dt;
            while (s.TeamNo < s.Teams.Count && (s.Clock >= s.TeamAt || s.Clock >= s.TeamBy)) { s.TeamAt += TeamPause; Raise(s, s.Teams[s.TeamNo++]); }
            var mc = s.A.Motioncontroller;
            if (mc != null) { mc.commandPositionOverride = true; mc.commandPosition = p + s.Dir * (20000f / M); }
            if (GameTime.missionElapsedTime >= s.NextOrder) { s.NextOrder = GameTime.missionElapsedTime + 1; Order(s); }
            if (s.Clock > s.Close)
            {
                if (s.H.Close != null) s.A.PlayCodeAnim(s.H.Close, true);
                Shut(s);
                Log.LogInfo(s.A.getUIDAndDisplayName() + ": the drop is over, " + Aboard(s) + " still on board");
                End(s);
                s.Status = Aboard(s) > 0 ? "Part of the load is still on board." : "The load is out.";
            }
        }

        // null when the ground is good
        static string Wrong(Stick s, Vector3 dir, List<Slot> plan, float v, float height, float len, float middle)
        {
            Vector3 c = Local(s.Zone), side = Vector3.Cross(Vector3.up, dir);
            for (float a = -len / 2 - 60; a <= len / 2 + 60; a += 40)
                foreach (float b in new[] { -60f, 0f, 60f })
                {
                    var g = Geo(c + (dir * a + side * b) / M);
                    if (HeightM(g) < 1.5f) return "water in the drop zone.";
                    if (Map.Cover(g) == "a lake") return "a lake in the drop zone.";
                }
            float thrown = (float)Drop.Throw(Kind.Vehicle, v, height);
            foreach (var t in plan)
            {
                if (t.C == null) continue;
                float a = (float)t.Out * v + thrown - middle;
                var g = Geo(c + dir * a / M);
                string k = Map.Cover(g);
                if (k != null) return k + " where a vehicle would land.";
                foreach (var d in new[] { dir, side })
                    if (Mathf.Abs(HeightM(Geo(c + (dir * a + d * 15f) / M)) - HeightM(Geo(c + (dir * a - d * 15f) / M))) > 5.3f) return "too steep where a vehicle would land.";
            }
            return null;
        }

        static void Begin(Stick s, List<Slot> plan, Vector3 dir, float v, double wait)
        {
            s.P = Phase.Run; s.Dir = dir; s.Speed = v; s.Clock = -wait; s.Items.Clear(); s.Teams.Clear();
            s.Anchor = Geo(s.A.transform.position); s.Anchor._height = 0;
            int men = MenLeft(s), no = 0; double first = 0, last = 0;
            foreach (var t in plan)
            {
                var it = new Item { No = s.Items.Count, C = t.C, Out = t.Out, Start = t.Start, SlotZ = t.Z, StandX = t.StandX, X = t.X, Yaw = t.Yaw };
                if (t.C == null)
                {
                    if (no % Load.Men == 0) s.Teams.Add(new Team { Total = Mathf.Min(Load.Men, men - no), Id = SquadOf(s.L, (men - no + Load.Men - 1) / Load.Men) });
                    if (no == 0) first = t.Start;
                    it.T = s.Teams[s.Teams.Count - 1]; it.Man = no++ % Load.Men;
                    first = Math.Min(first, t.Start);
                }
                last = Math.Max(last, t.Out);
                s.Items.Add(it);
            }
            s.Close = last + 3;
            s.Flying = true; if (!air.Contains(s)) air.Add(s);
            if (s.H.Open != null) s.A.PlayCodeAnim(s.H.Open, true);
            s.Status = s.H.Side ? "Doors open." : "Ramp open.";
            foreach (var it in s.Items) if (it.C != null) MakeVehicle(s, it);
            // the squads one after the other while the ramp opens (Fly), all of them before the first man moves
            s.TeamNo = 0; s.TeamAt = s.Clock + TeamPause; s.TeamBy = first - 0.5;
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: " + (s.H.Side ? "doors" : "ramp") + " opening, first one out in {1:0.0} s, {2} vehicles and {3} men to leave over {4:0} m, {5:0} km/h, {6:0} m above the drop point",
                s.A.getUIDAndDisplayName(), wait, s.Items.Count - no, no, last * v, v * 3.6f, s.A.transform.position.y * M - HeightM(s.Zone)));
        }

        // a squad and the figures of its men in the hold
        static void Raise(Stick s, Team t)
        {
            MakeTeam(s, t);
            if (s.H.Side && s.H.Skin != null && s.Doors == null && t.U != null) { s.Doors = Thing("doors", Cloths.Doorway(s.H), Cloths.Mat(t.U), 0); s.Doors.SetParent(s.A.transform, false); s.Doors.localPosition = Vector3.zero; s.Doors.localRotation = Quaternion.identity; s.Doors.localScale = Vector3.one / 68f; }
            foreach (var it in s.Items)
            {
                if (it.T != t) continue;
                if (t.U == null) { it.Stage = 6; t.Lost++; continue; }
                if (!Figures.Ready(t.Id)) continue;
                it.Fig = Thing("man", null, t.Mat, t.Layer); it.Mesh = it.Fig.GetComponent<MeshFilter>();
                it.Fig.localScale = t.Scale * Figures.Tall(t.Id, it.Man);
                InHold(s, it);
            }
        }

        static void Shut(Stick s) { if (s.Doors != null) Destroy(s.Doors.gameObject); s.Doors = null; }

        // the aircraft is gone: what is out keeps falling, the rest is lost with it
        static void Lose(Stick s)
        {
            int lost = 0;
            Shut(s);
            if (s.P == Phase.Run)
                foreach (var i in s.Items)
                {
                    if (i.Stage > 1) continue;
                    lost++; i.Stage = 6;
                    if (i.Fig != null) Destroy(i.Fig.gameObject);
                    if (i.Pallet != null) Destroy(i.Pallet.gameObject);
                    if (i.Chute != null) Destroy(i.Chute.gameObject);
                    if (i.T != null) i.T.Lost++;
                    if (i.V != null) { Carried.Remove(i.V); Remove(i.V); i.V = null; }
                }
            Log.LogInfo("The aircraft is lost or out of control during a drop order; " + lost + " of its load went with it.");
            End(s);
            if (s.A == null) { Stick old; foreach (var k in new List<Aircraft>(Sticks.Keys)) if (k == null || (Sticks.TryGetValue(k, out old) && old == s)) Sticks.Remove(k); }
        }

        static void Remove(LandUnit u)
        {
            if (u == null) return;
            try { u.destroyObject(false, false, TacView.TCEvent.None); } catch (Exception e) { Log.LogWarning("Could not remove a unit: " + e.Message); }
        }

        // ---------------------------------------------------------------- the units
        static LandUnit Make(Stick s, string id, Vector3 at)
        {
            var om = Singleton<ObjectsManager>.Instance;
            GeoPosition g = Geo(at); g._height = 0;
            LandUnit u = null;
            try { u = om.createLandUnit("Variant1", "Default", id, om._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, g, 0, Vector3.zero, s.A._taskforce, "", "", true); }
            catch (Exception e) { Log.LogError("createLandUnit failed for " + id + ": " + e.Message); }
            if (u == null) { Log.LogError("The game could not make " + id + " (is its mod switched on?); it stays on board."); return null; }
            u._performAutoFlatten = false;
            u.HasControl = false;
            u._isMobileAndCanMove = false;
            if (s.A._crew != null && u._crew != null) u._crew.SetCrewSkill(s.A._crew.OverallSkill);
            u._weaponStatus = s.A._weaponStatus;
            u.transform.rotation = Quaternion.LookRotation(s.Dir, Vector3.up);
            return u;
        }

        static void Unseen(LandUnit u, bool on) { if (u != null) foreach (var r in u.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = on; }

        // men sitting in the open on the vehicle: out of sight from the hold to the ground
        static bool Riders(Car c, LandUnit u, bool off)
        {
            if (string.IsNullOrEmpty(c.Riders)) return true;
            int n = 0;
            foreach (var r in u.GetComponentsInChildren<Renderer>(true)) if (Named(r.transform, u.transform, c.Riders)) { r.forceRenderingOff = off; n++; }
            if (off && n > 0) Log.LogInfo(c.Short + ": crew out of sight for the drop (" + n + " meshes)");
            return n > 0;
        }

        // part: in the name of the mesh's own object or of one above it (0 of them were found by the name of the ini section alone)
        static bool Named(Transform t, Transform top, string part) { for (; t != null && t != top; t = t.parent) if (t.name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }

        static void MakeVehicle(Stick s, Item i)
        {
            var u = Make(s, i.C.Id, s.A.transform.position);
            if (u == null) { i.Stage = 6; return; }
            u._correctAltitudeOnSpawn = false;
            try { u.DisableColliders(); } catch (Exception) { }
            i.V = u; Carried[u] = i;
            i.Veiled = Riders(i.C, u, true);
            i.Pallet = Thing("pallet", Cloths.Pallet, Cloths.Mat(u), 0);
            InHold(s, i);
        }

        // the squad's own unit, where its men will come down
        static void MakeTeam(Stick s, Team t)
        {
            t.Made = true;
            double mid = 0; int n = 0;
            foreach (var i in s.Items) if (i.T == t) { mid += i.Out; n++; }
            float ahead = (float)((mid / n - s.Clock) * s.Speed + Drop.Throw(Kind.Man, s.Speed, Mathf.Max(100f, s.A.transform.position.y * M - HeightM(s.Zone))));
            var u = Make(s, t.Id, s.A.transform.position + s.Dir * ahead / M);
            t.U = u;
            if (u == null) return;
            Unseen(u, true);
            t.Man = new Transform[t.Total];
            var found = new Dictionary<string, Transform>();
            foreach (var q in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(q.name)) found[q.name] = q;
            for (int k = 0; k < t.Total; k++) found.TryGetValue(t.Id + "_man" + (k + 1), out t.Man[k]);
            var like = t.Man[0] != null ? t.Man[0].GetComponent<MeshRenderer>() : u.GetComponentInChildren<MeshRenderer>(true);
            if (like != null) { t.Mat = like.sharedMaterial; t.Layer = like.gameObject.layer; }
            t.Scale = t.Man[0] != null ? t.Man[0].lossyScale : Vector3.one;
        }

        static Transform Thing(string name, Mesh mesh, Material mat, int layer)
        {
            var g = new GameObject("paradrop_" + name); g.layer = layer;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            g.transform.localScale = Vector3.one * (68f / M) / 68f;                // the plugin's own meshes are in metres
            return g.transform;
        }

        // ---------------------------------------------------------------- out of the hold and down
        static Vector3 Floor(Stick s, float x, float z) { return s.A.transform.TransformPoint(new Vector3(x, s.H.Y(z), z) / 68f); }

        static void InHold(Stick s, Item i)
        {
            float t = Mathf.Max(0f, (float)(s.Clock - i.Start));
            if (i.V != null)
            {
                float z = i.SlotZ - 0.5f * Pull * t * t, half = i.C.Long * 0.3f;
                Vector3 back = Floor(s, 0, z - half), front = Floor(s, 0, z + half);
                Quaternion q = Quaternion.LookRotation((front - back).normalized, s.A.transform.up);
                Vector3 mid = (back + front) / 2 + s.A.transform.up * (Mathf.Max(0f, s.H.Y(z) - (s.H.Y(z - half) + s.H.Y(z + half)) / 2) / M);       // rides over the top of the ramp, not through it
                Pose(i, mid, q);
                if (i.Pallet != null) { i.Pallet.position = mid; i.Pallet.rotation = q; }
                return;
            }
            if (i.Fig == null) return;
            if (s.H.Side)
            {
                // along the file to the door, a turn, and out. left: metres he still has to walk; further in he can't be seen and is not drawn
                float left = Mathf.Max(0f, (float)(i.Out - s.Clock) * FileSpeed), sign = i.X < 0 ? -1f : 1f, k = Mathf.Clamp01((s.H.Turn + 0.4f - left) / 0.8f);
                bool seen = left < s.H.Turn + 1f;
                if (i.Fig.gameObject.activeSelf != seen) i.Fig.gameObject.SetActive(seen);
                if (!seen) return;
                i.Fig.position = Floor(s, sign * Mathf.Max(s.H.FileX, s.H.LipX - left), s.H.LipZ + Mathf.Max(0f, left - s.H.Turn));
                i.Fig.rotation = Quaternion.Slerp(Quaternion.LookRotation(-s.A.transform.forward, s.A.transform.up), Quaternion.LookRotation(s.A.transform.right * sign, s.A.transform.up), k);
                Show(i, left < 0.35f ? Figures.Jump : Figures.Run(left + i.No * 0.7f), GameTime.deltaTime);
                return;
            }
            float gone = s.Walk * t;
            i.Fig.position = Floor(s, Mathf.Lerp(i.StandX, i.X, gone / 3f), i.SlotZ - gone);      // into his file as he goes
            i.Fig.rotation = s.A.transform.rotation * Quaternion.Euler(0, Mathf.Lerp(i.Yaw, 180f, gone / 0.8f), 0);
            Show(i, gone > 0 ? Figures.Run(gone + i.No * 0.7f) : Figures.Run(0), GameTime.deltaTime);
        }

        // vehicle, its body and what is drawn of it, all three at once (the game copies the last only in its own Update)
        internal static void Pose(Item i, Vector3 at, Quaternion q)
        {
            var u = i.V;
            if (u == null) return;
            at += q * Vector3.up * (0.2f / M) + Vector3.up * u._groundOffset;       // on the pallet
            u.transform.position = at; u.transform.rotation = q;
            Hold(u);
        }

        internal static void Hold(LandUnit u)
        {
            var b = u.RigidBody;
            if (b != null)
            {
                if (!b.isKinematic) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; b.isKinematic = true; }
                b.position = u.transform.position; b.rotation = u.transform.rotation;
            }
            var lp = u.LandUnitParams; var root = lp != null ? lp._objectResourcesRoot : null;
            if (root != null) { root.transform.position = u.transform.position; root.transform.rotation = u.transform.rotation; }
        }

        static void Show(Item i, int pic, float dt)
        {
            if (i.Mesh == null) return;
            i.Lod -= dt;
            if (pic == i.Pic && i.Lod > 0) return;
            i.Pic = pic; i.Lod = 0.5f;
            var cam = Camera.main;
            bool near = cam == null || (cam.transform.position - i.Fig.position).magnitude * M < 90f;
            var m = Figures.Picture(i.T.Id, i.Man, near ? 0 : 1, pic);
            if (m != null) i.Mesh.sharedMesh = m;
        }

        static void Fall(Stick s, float dt)
        {
            Vector3 origin = Local(s.Anchor); origin.y = 0;
            bool busy = false;
            foreach (var i in s.Items)
            {
                if (i.Stage >= 5) continue;
                busy = true;
                float d = dt;
                if (i.V != null && !i.Veiled && (i.NextVeil -= dt) <= 0) { i.NextVeil = 0.5f; i.Veiled = Riders(i.C, i.V, true); }     // parts can be loaded late
                if (i.V != null && i.V.IsDestroyed) { Carried.Remove(i.V); Drop3(i); i.Stage = 6; continue; }
                if (i.Stage == 0)
                {
                    if (s.P != Phase.Run) { i.Stage = 6; if (i.T != null) i.T.Lost++; continue; }
                    if (i.V != null) { InHold(s, i); if (s.Clock >= i.Start) i.Stage = 1; continue; }
                    if (s.Clock < i.Start) { InHold(s, i); continue; }
                    i.Stage = 1;
                }
                if (i.Stage == 1)
                {
                    InHold(s, i);
                    if (s.Clock < i.Out) continue;
                    Leave(s, i, origin);
                    d = 0f;                                                 // Leave has already moved him on by the part of this step that was left
                }
                if (i.Stage == 2) Falling(s, i, origin, d);
                else if (i.Stage == 3) { if ((i.Since += dt) > 4f) { i.Stage = i.T != null ? 4 : 5; i.Exit = i.Pos; i.Gone = 0; } }
                else if (i.Stage == 4) Gather(s, i, origin, dt);
                if (i.Fig != null && (i.Stage == 3)) { i.Fig.position = origin + i.Pos; Show(i, Figures.Run(0), dt); }
            }
            foreach (var t in s.Teams) if (t.Made && !t.Closed) CloseTeam(s, t);
            s.Flying = busy;
        }

        static void Leave(Stick s, Item i, Vector3 origin)
        {
            i.Stage = 2;
            float late = (float)(s.Clock - i.Out), rel = i.V != null ? Mathf.Sqrt(2 * Pull * (i.SlotZ - s.H.LipZ)) : s.H.Side ? 0f : s.Walk, v = Speed(s) - rel;
            i.Dir = s.Dir;
            if (i.Fig != null && !i.Fig.gameObject.activeSelf) i.Fig.gameObject.SetActive(true);      // a long step under time compression
            Vector3 p = Floor(s, s.H.Side ? (i.X < 0 ? -s.H.LipX : s.H.LipX) : i.X, s.H.LipZ) - s.Dir * (Speed(s) * late / M);     // where the ramp was when he left it (late is long under time compression)
            i.Exit = p - origin; i.Pos = i.Exit;
            i.B = new Body(i.V != null ? Kind.Vehicle : Kind.Man, v, p.y * M);
            if (i.V != null) i.Lean = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(i.V.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg, 0f, 22f);
            i.Ground = Mathf.Max(0f, HeightM(Geo(p)));
            i.Side = Vector3.Cross(Vector3.up, i.Dir) * (i.V != null ? 0f : s.H.Side ? (i.X < 0 ? -1f : 1f) * (1.2f + (i.No * 37 % 10) * 0.12f) : i.X * 1.7f + (i.No * 37 % 10 - 4.5f) * 0.1f);   // the files drift apart a little, m/s
            if (late > 0.01f) i.B.Step(late, i.B.Height - i.Ground);
            TakeOff(s, i.C != null ? i.C.Crew : 1, i.C != null);
            if (i.T != null) i.T.Out++;
            var mat = Cloths.Mat(i.V != null ? (ObjectBase)i.V : i.T.U);
            i.Chute = Thing("canopy", i.V != null ? Cloths.Big : Cloths.Small, mat, 0);
            i.Chute.gameObject.SetActive(i.V != null);                              // the vehicle's pilot chute is out from the start
            if (i.V != null) Log.LogInfo(i.V.getUIDAndDisplayName() + " is out of the aircraft at " + (p.y * M - i.Ground).ToString("0") + " m above the ground");
        }

        static void Falling(Stick s, Item i, Vector3 origin, float dt)
        {
            var b = i.B;
            float above = (float)b.Height - i.Ground;
            if ((i.NextGround -= dt) <= 0 || above < 40f + 60f * dt) { i.NextGround = 0.5f; i.Ground = Mathf.Max(0f, HeightM(Geo(origin + i.Pos))); above = (float)b.Height - i.Ground; }
            b.Step(dt, above);
            Vector3 pos = i.Exit + (i.Dir * (float)b.Ahead + i.Side * (float)Math.Min(b.Time, 12)) / M;
            pos.y = (float)b.Height / M;
            if (b.Down) pos.y = i.Ground / M;
            i.Pos = pos;
            Vector3 at = origin + pos;
            float open = (float)b.Canopy;
            // the canopy trails behind the way he moves; under the open canopy he swings a little
            Vector3 trail = -(i.Dir * (float)b.Vx + Vector3.up * (float)b.Vy).normalized;
            float sway = (i.V != null ? 2.5f : 5f) * open;
            Quaternion swing = Quaternion.Euler(sway * Mathf.Sin((float)b.Time * 1.3f + i.No), 0, sway * Mathf.Cos((float)b.Time * 1.1f + i.No * 2));
            Vector3 axis = swing * trail;
            Quaternion face = Quaternion.LookRotation(i.Dir, Vector3.up);
            if (s.H.Side && b.Time < 1.5) face = Quaternion.Slerp(Quaternion.LookRotation(i.Side.normalized, Vector3.up), face, Mathf.SmoothStep(0, 1, (float)b.Time / 1.5f));      // he left facing outwards
            if (i.V != null)
            {
                float tip = b.Time < b.OpenAt ? -Mathf.Lerp(i.Lean, 22f, Mathf.Sin((float)(b.Time / b.OpenAt) * Mathf.PI * 0.5f)) : -22f * (1 - open);   // the tail leaves first, so the nose comes up from the slope it had on the ramp
                Quaternion q = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, axis), open * 0.8f) * face * Quaternion.Euler(tip, 0, 0);
                if (above < 6f) q = Quaternion.Slerp(Level(origin + pos, i.Dir), q, Mathf.Clamp01(above / 6f));
                Pose(i, at, q);
                if (i.Pallet != null) { i.Pallet.position = at; i.Pallet.rotation = q; }
                if (open > 0.02f && i.Straps == null) i.Straps = Thing("straps", Cloths.Straps, i.Chute.GetComponent<MeshRenderer>().sharedMaterial, 0);
                Vector3 top = at + q * Vector3.up * (Cloths.StrapTop / M);
                if (i.Straps != null) { i.Straps.position = at; i.Straps.rotation = q; }
                i.Chute.position = i.Straps != null ? top : at + q * new Vector3(0, 1.5f, -2.7f) / M;
                i.Chute.rotation = Quaternion.FromToRotation(Vector3.up, axis);
                float w = Mathf.Lerp(0.10f, 1f, open), h = Mathf.Lerp(0.45f, 1f, open);
                i.Chute.localScale = new Vector3(w, h, w) / M;
                if (b.Rocket && !i.Puffed) { i.Puffed = true; Vector3 under = at; under.y = i.Ground / M; Puff.At(i.V, under, i.Dir); }
                if (b.Down) Landed(s, i, origin);
                return;
            }
            if (i.Fig != null)
            {
                Quaternion q = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, axis), open) * face;
                i.Fig.rotation = q; i.Fig.position = at;
                Show(i, Figures.Jump, dt);
                if (open > 0.01f && !i.Chute.gameObject.activeSelf) i.Chute.gameObject.SetActive(true);
                i.Chute.position = at + q * Vector3.up * (1.45f / M);
                i.Chute.rotation = Quaternion.FromToRotation(Vector3.up, axis);
                float w = Mathf.Lerp(0.08f, 1f, open);
                i.Chute.localScale = new Vector3(w, Mathf.Lerp(0.8f, 1f, open), w) / M;
            }
            if (b.Down) { i.Stage = 3; i.Since = 0; Settle(i, origin); if (i.Fig != null) i.Fig.rotation = face; }
        }

        // lying on the slope of the ground
        static Quaternion Level(Vector3 at, Vector3 dir)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir); float d = 2f / M;
            Vector3 f = dir * 2 * d; f.y = Ground(at + dir * d) - Ground(at - dir * d);
            Vector3 r = side * 2 * d; r.y = Ground(at + side * d) - Ground(at - side * d);
            return Quaternion.LookRotation(f.normalized, Vector3.Cross(f, r).normalized);
        }

        // the canopy falls together and stays on the ground for a while
        static void Settle(Item i, Vector3 origin)
        {
            if (i.Chute != null) { cloths.Add(new Cloth { At = Geo(origin + i.Pos), T = i.Chute, From = i.Chute.rotation, Scale = i.Chute.localScale, Life = 120 }); i.Chute = null; }
            if (i.Pallet != null) { cloths.Add(new Cloth { At = Geo(origin + i.Pos), T = i.Pallet, From = i.Pallet.rotation, Scale = i.Pallet.localScale, Life = 180, Rigid = true }); i.Pallet = null; }
            if (i.Straps != null) { Destroy(i.Straps.gameObject); i.Straps = null; }
        }

        static void Drop3(Item i) { foreach (var t in new[] { i.Fig, i.Chute, i.Straps, i.Pallet }) if (t != null) Destroy(t.gameObject); }

        static void Landed(Stick s, Item i, Vector3 origin)
        {
            var u = i.V;
            i.Stage = 5; Carried.Remove(u);
            Settle(i, origin);
            Vector3 p = origin + i.Pos; p.y = Ground(p) + u._groundOffset + 0.05f / M;
            u.transform.position = p; u.transform.rotation = Level(p, i.Dir);
            Hold(u);
            try { u.EnableColliders(); } catch (Exception) { }
            var b = u.RigidBody; if (b != null) b.isKinematic = false;
            u.HasControl = true; u._isMobileAndCanMove = true;
            Riders(i.C, u, false);
            if (i.C.Radar) u.EnableAllRadars(false);      // on the ground: its radar comes on by itself
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0} has landed at {1:0.0} m/s, {2:0} m from the drop point; ready for orders", u.getUIDAndDisplayName(), i.B.Touch, Flat(p - Local(s.Zone)).magnitude * M));
        }

        static void Gather(Stick s, Item i, Vector3 origin, float dt)
        {
            if (i.T.U == null || i.T.U.IsDestroyed) { Drop3(i); i.Stage = 6; i.T.Lost++; return; }
            Vector3 goal = i.T.Man[i.Man] != null ? i.T.Man[i.Man].position : i.T.U.transform.position;
            Vector3 from = origin + i.Exit, way = Flat(goal - from); float len = way.magnitude * M;
            i.Gone += RunSpeed * dt;
            if (i.Gone >= len || i.Fig == null) { i.Gone = len; i.Stage = 5; }
            Vector3 p = from + way * (len < 0.01f ? 1f : i.Gone / len); p.y = Ground(p);
            i.Pos = p - origin;
            if (i.Fig == null) return;
            i.Fig.position = p;
            if (i.Stage == 5) { i.Fig.rotation = i.T.U.transform.rotation; Show(i, Figures.Run(0), 1f); return; }
            if (way.sqrMagnitude > 1e-10f) i.Fig.rotation = Quaternion.RotateTowards(i.Fig.rotation, Quaternion.LookRotation(way.normalized, Vector3.up), 300f * dt);
            Show(i, Figures.Run(i.Gone + i.Man * 0.7f), dt);
        }

        // all there (or lost): the figures go and the real squad takes over
        static void CloseTeam(Stick s, Team t)
        {
            int there = 0;
            foreach (var i in s.Items) if (i.T == t) { if (i.Stage < 5) return; if (i.Stage == 5) there++; }
            t.Closed = true;
            foreach (var i in s.Items) if (i.T == t) Drop3(i);
            if (t.U == null) return;
            if (there == 0) { Remove(t.U); return; }
            Unseen(t.U, false);
            t.U.HasControl = true; t.U._isMobileAndCanMove = true;
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1} men gathered, {2:0} m from the drop point; ready for orders", t.U.getUIDAndDisplayName(), there, Flat(t.U.transform.position - Local(s.Zone)).magnitude * M));
        }

        static void Lay(float dt)
        {
            for (int k = cloths.Count - 1; k >= 0; k--)
            {
                var c = cloths[k];
                c.Age += dt;
                if (c.T == null || c.Age > c.Life) { if (c.T != null) Destroy(c.T.gameObject); cloths.RemoveAt(k); continue; }
                Vector3 p = Local(c.At); p.y = Ground(p) + (c.Rigid ? 0f : 0.1f / M);
                if (!c.Rigid)
                {
                    float f = Mathf.SmoothStep(0, 1, c.Age / 4f);
                    c.T.localScale = new Vector3(c.Scale.x * (1 - 0.2f * f), Mathf.Lerp(c.Scale.y, c.Scale.y * 0.05f, f), c.Scale.z * (1 - 0.35f * f));
                    c.T.rotation = Quaternion.Slerp(c.From, Quaternion.Euler(0, c.From.eulerAngles.y, 0), f);
                }
                c.T.position = p;
            }
        }

        // ---------------------------------------------------------------- panel
        void OnGUI()
        {
            if (guiBroken) return;
            try
            {
                LandGUI(); SiegeGUI();
                if (shown == null || shown.A == null) return;
                dropWindow.Show("Paradrop", "Paradrop: " + Aboard(shown) + (shown.P == Phase.Idle ? "" : " ..."), Draw);
            }
            catch (Exception e) { if (e is ExitGUIException) throw; guiBroken = true; Log.LogError("Panel switched off after an error (the key still works): " + e); }
        }

        void Draw()
        {
            var s = shown;
            if (s == null || s.A == null) return;
            GUILayout.Label(s.A.DisplayNameFull);
            int cars = CarsLeft(s), men = MenLeft(s);
            GUILayout.Label("On board: " + (cars + men == 0 ? "nothing" : (cars > 0 ? cars + " " + s.L.Short : "") + (cars > 0 && men > 0 ? " and " : "") + (men > 0 ? men + " paratroopers" : "")));
            if (s.Status.Length > 0) GUILayout.Label(s.Status);
            else GUILayout.Label(s.A.HasWaypoints() ? "It drops at the next waypoint, from " + cHeight.Value.ToString("0") + " m." : "No waypoint: it drops straight ahead.");
            GUI.enabled = s.P == Phase.Armed || (s.P == Phase.Idle && Aboard(s) > 0 && s.Lack == null);
            if (GUILayout.Button(s.P == Phase.Armed ? "Cancel the drop" : s.P == Phase.Idle ? (s.A.HasWaypoints() ? "Drop at the next waypoint" : "Drop ahead") : "Dropping")) Button(s);
            GUI.enabled = true;
        }

        // ---------------------------------------------------------------- small helpers
        internal static GeoPosition Geo(Vector3 p) { return Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile); }
        internal static Vector3 Local(GeoPosition g) { var v = Utils.longLatToLocalV3(g, Globals._currentCenterTile); v.y = 0; return v; }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static float HeightM(GeoPosition g) { return TerrainUtils.GetRealHeightInMetersAt(g); }
        static float Ground(Vector3 p) { return Mathf.Max(0f, HeightM(Geo(p))) / M; }
    }

    // the men's pictures (sov_squad_run.bin, the file the troop landing plugin uses too): the run, and the jump for the men in the air
    internal static class Figures
    {
        class K { public Vector2[] UV; public int[][] Tris; public Vector3[][] P, N; public Mesh[][] M; }
        class Set { public K[] Kinds; public int[] ManKind; public float[] ManTall; }
        static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>(); static int runs; static float cycle = 1.8f;      // each kind of squad has its own pictures, the run is the same
        internal static int Jump { get { return runs + 2; } }
        internal static int Run(float metres) { return runs == 0 ? 0 : (int)(Mathf.Repeat(metres / cycle, 1f) * runs) % runs; }
        internal static float Tall(string id, int i) { Set s; return sets.TryGetValue(id, out s) && s != null ? s.ManTall[i % 8] : 1f; }

        internal static bool Ready(string id)
        {
            Set got;
            if (sets.TryGetValue(id, out got)) return got != null;
            sets[id] = null;
            string rel = "assets/" + id + "/models/" + id + "_run.bin", path = null;
            try { var p = Singleton<FileManager>.Instance.GetFile(rel); if (!string.IsNullOrEmpty(p) && File.Exists(p)) path = p; } catch (Exception) { }
            if (path == null) foreach (var m in new[] { "sov_ground_forces", "warpac_air_power", "sov_bmd1", "sov_mi26", "sov_mi24a" }) { var p = Path.Combine(Application.streamingAssetsPath, m + "/" + rel); if (File.Exists(p)) { path = p; break; } }
            if (path == null) { Plugin.Log.LogWarning(rel + " not found: the men will not be seen in the air."); return false; }
            try
            {
                using (var b = new BinaryReader(new MemoryStream(File.ReadAllBytes(path))))
                {
                    if (b.ReadInt32() != 0x31525153) throw new Exception("wrong file");
                    int nk = b.ReadInt32(); runs = b.ReadInt32(); int np = b.ReadInt32(); cycle = b.ReadSingle();
                    got = new Set { ManKind = new int[8], ManTall = new float[8] };
                    for (int i = 0; i < 8; i++) { got.ManKind[i] = b.ReadInt32(); got.ManTall[i] = b.ReadSingle(); }
                    var all = new K[nk];
                    for (int j = 0; j < nk; j++)
                    {
                        int nv = b.ReadInt32(), a = b.ReadInt32(), c = b.ReadInt32();
                        var k = new K { UV = new Vector2[nv], Tris = new[] { new int[a], new int[c] }, P = new Vector3[np][], N = new Vector3[np][], M = new[] { new Mesh[np], new Mesh[np] } };
                        for (int i = 0; i < nv; i++) k.UV[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
                        foreach (var t in k.Tris) for (int i = 0; i < t.Length; i++) t[i] = b.ReadUInt16();
                        for (int p = 0; p < np; p++)
                        {
                            k.P[p] = new Vector3[nv]; k.N[p] = new Vector3[nv];
                            for (int i = 0; i < nv; i++) k.P[p][i] = new Vector3(b.ReadInt16(), b.ReadInt16(), b.ReadInt16()) * (0.0001f / 68f);
                            for (int i = 0; i < nv; i++) k.N[p][i] = new Vector3(b.ReadSByte(), b.ReadSByte(), b.ReadSByte()).normalized;
                        }
                        all[j] = k;
                    }
                    got.Kinds = all; sets[id] = got;
                }
                Plugin.Log.LogInfo("Figures read from " + path + ": " + got.Kinds.Length + " kinds, " + runs + " pictures of the run");
            }
            catch (Exception e) { sets[id] = null; Plugin.Log.LogWarning("Could not read " + path + ": " + e.Message); }
            return sets[id] != null;
        }

        internal static Mesh Picture(string id, int man, int lod, int p)
        {
            Set s;
            if (!sets.TryGetValue(id, out s) || s == null) return null;
            var k = s.Kinds[s.ManKind[man % 8]];
            if (p < 0 || p >= k.P.Length) p = 0;
            var m = k.M[lod][p];
            if (m != null) return m;
            m = new Mesh { name = "paradrop_pose" + p, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.vertices = k.P[p]; m.normals = k.N[p]; m.uv = k.UV; m.triangles = k.Tris[lod];
            m.RecalculateBounds(); m.RecalculateTangents();
            return k.M[lod][p] = m;
        }
    }

    // canopies, straps and pallet, made here; metres
    internal static class Cloths
    {
        internal const float StrapTop = 7f;
        static Mesh small, big, straps, pallet; static Material mat;
        internal static Mesh Small { get { return small != null ? small : small = Canopy(3.3f, 2.3f, 6.5f, 14); } }       // round, about 6.6 m across when open (estimate)
        internal static Mesh Big { get { return big != null ? big : big = Canopy(9.5f, 6.5f, 20f, 24); } }                // the BMD's single canopy, about 19 m across (estimate)
        static readonly Color[] cols = { new Color(0.80f, 0.79f, 0.73f), new Color(0.72f, 0.71f, 0.64f), new Color(0.42f, 0.42f, 0.38f), new Color(0.30f, 0.32f, 0.22f), new Color(0.35f, 0.29f, 0.20f), new Color(0.25f, 0.25f, 0.25f), Color.black, Color.white };

        internal static Material Mat(ObjectBase like)
        {
            if (mat != null) return mat;
            MeshRenderer r0 = null;
            foreach (var r in like.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainTex")) { r0 = r; break; }
            var tex = new Texture2D(8, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            tex.SetPixels(cols); tex.Apply();
            mat = r0 != null ? new Material(r0.sharedMaterial) : new Material(Shader.Find("Standard"));
            mat.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            foreach (var k in new[] { "_BumpMap", "_SpecTex" }) if (mat.HasProperty(k)) mat.SetTexture(k, null);
            if (mat.HasProperty("_SpecInt")) mat.SetFloat("_SpecInt", 0f);
            return mat;
        }

        class Maker
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<int> t = new List<int>();
            void P(Vector3 p, Vector3 q, int c) { v.Add(p); n.Add(q); u.Add(new Vector2((c + 0.5f) / 8f, 0.5f)); }
            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int col, bool both)
            {
                Vector3 q = Vector3.Cross(b - a, c - a); if (q.sqrMagnitude < 1e-12f) q = Vector3.Cross(c - a, d - a); q.Normalize();
                int i = v.Count; P(a, q, col); P(b, q, col); P(c, q, col); P(d, q, col); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                if (!both) return;
                i = v.Count; P(a, -q, col); P(b, -q, col); P(c, -q, col); P(d, -q, col); t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            internal void Line(Vector3 a, Vector3 b, float w, int col)
            {
                Vector3 d = (b - a).normalized, x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * w / 2, y = Vector3.Cross(d, x).normalized * w / 2;
                Quad(a - x, a + x, b + x, b - x, col, true); Quad(a - y, a + y, b + y, b - y, col, true);
            }
            internal void Box(Vector3 c, Vector3 s, int col)
            {
                Vector3 x = Vector3.right * s.x / 2, y = Vector3.up * s.y / 2, z = Vector3.forward * s.z / 2;
                Quad(c - x + y - z, c - x + y + z, c + x + y + z, c + x + y - z, col, false); Quad(c - x - y - z, c + x - y - z, c + x - y + z, c - x - y + z, col, false);
                Quad(c - x - y - z, c - x + y - z, c + x + y - z, c + x - y - z, col, false); Quad(c - x - y + z, c + x - y + z, c + x + y + z, c - x + y + z, col, false);
                Quad(c - x - y - z, c - x - y + z, c - x + y + z, c - x + y - z, col, false); Quad(c + x - y - z, c + x + y - z, c + x + y + z, c + x - y + z, col, false);
            }
#if TEST
            internal Mesh Done(string name) { using (var f = new StreamWriter(name + "_" + v.Count + ".obj")) { foreach (var p in v) f.WriteLine(string.Format(CultureInfo.InvariantCulture, "v {0} {1} {2}", p.x, p.y, p.z)); for (int i = 0; i < t.Count; i += 3) f.WriteLine("f " + (t[i] + 1) + " " + (t[i + 1] + 1) + " " + (t[i + 2] + 1)); } return null; }
        }
        internal static void All() { Canopy(3.3f, 2.3f, 6.5f, 14); Canopy(9.5f, 6.5f, 20f, 24); var a = Straps; a = Pallet; }
        class Unused {
            readonly List<Vector3> v = null, n = null; readonly List<Vector2> u = null; readonly List<int> t = null;
#endif
            internal Mesh Done(string name) { var m = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents(); return m; }
        }

        // a dark opening on each side, 35 mm outside the painted doors, in the aircraft's own frame
        static Mesh doorway;
        internal static Mesh Doorway(Bay b)
        {
            if (doorway != null) return doorway;
            var k = new Maker();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 2; i < b.Skin.Length; i += 2)
                {
                    float x0 = side * (b.Skin[i - 1] + 0.035f), x1 = side * (b.Skin[i + 1] + 0.035f), y0 = b.Skin[i - 2], y1 = b.Skin[i];
                    k.Quad(new Vector3(x0, y0, b.DoorBack), new Vector3(x1, y1, b.DoorBack), new Vector3(x1, y1, b.DoorFront), new Vector3(x0, y0, b.DoorFront), 6, true);
                }
            return doorway = k.Done("paradrop_doorway");
        }

        // the lines meet at the origin; the skirt is `lines` above it
        static Mesh Canopy(float radius, float tall, float lines, int gores)
        {
            var k = new Maker(); const int rings = 6;
            Func<int, int, Vector3> at = (r, g) =>
            {
                float f = Mathf.Lerp(0.06f, 1f, (float)r / rings) * Mathf.PI * 0.55f, a = g * Mathf.PI / gores;       // a little past the widest point: the skirt draws in
                float w = radius * Mathf.Sin(f) * (g % 2 == 0 ? 0.965f : 1f), y = lines + tall * (Mathf.Cos(f) - Mathf.Cos(Mathf.PI * 0.55f)) / (1 - Mathf.Cos(Mathf.PI * 0.55f));
                return new Vector3(Mathf.Cos(a) * w, y, Mathf.Sin(a) * w);
            };
            for (int g = 0; g < gores * 2; g++) for (int r = 0; r < rings; r++) k.Quad(at(r, g), at(r, g + 1), at(r + 1, g + 1), at(r + 1, g), g / 2 % 2, true);
            float thick = radius > 5 ? 0.05f : 0.025f;
            for (int g = 0; g < gores; g++) k.Line(Vector3.zero, at(rings, g * 2), thick, 2);
            return k.Done("paradrop_canopy");
        }

        internal static Mesh Straps
        {
            get
            {
                if (straps != null) return straps;
                var k = new Maker(); var top = new Vector3(0, StrapTop, 0);
                foreach (var x in new[] { -1.15f, 1.15f }) foreach (var z in new[] { -2.2f, 2.2f }) k.Line(new Vector3(x, 0.3f, z), top, 0.06f, 2);
                k.Box(top, new Vector3(0.5f, 0.9f, 0.5f), 3);                       // the braking rockets hang where the straps meet
                foreach (var x in new[] { -1.2f, 1.2f }) k.Line(new Vector3(x, 0.1f, 0), new Vector3(x, -(float)Body.RocketHeight, 0), 0.05f, 5);   // probes that light the rockets when they touch the ground
                return straps = k.Done("paradrop_straps");
            }
        }

        internal static Mesh Pallet
        {
            get
            {
                if (pallet != null) return pallet;
                var k = new Maker();
                k.Box(new Vector3(0, 0.10f, 0), new Vector3(2.5f, 0.16f, 5.0f), 4);
                foreach (var x in new[] { -1.15f, 1.15f }) k.Box(new Vector3(x, 0.10f, 0), new Vector3(0.16f, 0.2f, 5.2f), 3);
                return pallet = k.Done("paradrop_pallet");
            }
        }
    }

    // smoke and dust from the braking rockets: the game's own effects for launchers on the ground, spawned the way WeaponSystemLauncher.launch does it.
    // 0.1.0 built a particle system of its own with the first particle material found on the aircraft; nothing was seen.
    internal static class Puff
    {
        static readonly string[] Names = { "effects/weapons/emitters/LauncherSmoke_Dusty", "effects/weapons/emitters/medium_artillery_firing_dust" };

        internal static void At(LandUnit u, Vector3 ground, Vector3 dir)
        {
            foreach (var name in Names)
            {
                try
                {
                    var prefab = Singleton<ResourceLoader>.Instance.getGameObjectResource(name, true);
                    if (prefab == null) { Plugin.Log.LogWarning("Rocket smoke: the game has no " + name); continue; }
                    var em = Singleton<EffectsManager>.Instance;
                    var q = Quaternion.LookRotation(dir, Vector3.up);
                    var g = em.SpawnEffectObject(prefab, ground, q, u.transform, true);
                    if (g == null) { Plugin.Log.LogWarning("Rocket smoke: " + name + " was not spawned"); continue; }
                    g.transform.position = ground; g.transform.rotation = q;
                    em._spawnedEffects.Add(g);
                    ParticleUtils.SetAutoDestroyAndCustomWorldSpace(g, true, null);
                    int n = 0; foreach (var p in g.GetComponentsInChildren<ParticleSystem>(true)) { n++; if (!p.isPlaying) p.Play(false); }
                    em.PlayEffectAudio(g, prefab);
                    Plugin.Log.LogInfo("Rocket smoke under " + u.getUIDAndDisplayName() + ": " + name.Substring(name.LastIndexOf('/') + 1) + ", " + n + " particle systems");
                }
                catch (Exception e) { Plugin.Log.LogWarning("Rocket smoke failed (" + name + "): " + e.Message); }
            }
        }
    }

    // forest, town and lakes from the game's own map files, read once per 20 degree tile in the background
    internal static class Map
    {
        const int N = 2400;
        class Tile { public byte[] Kind; public bool Done; }
        static readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();

        static string Name(GeoPosition g, out int r, out int c)
        {
            int y = Mathf.Clamp((int)Math.Floor((90 - g._latitude) / 20), 0, 8), x = Mathf.Clamp((int)Math.Floor((g._longitude + 180) / 20), 0, 17);
            r = Mathf.Clamp((int)Math.Round((90 - 20 * y - g._latitude) * 120), 0, N - 1);
            c = Mathf.Clamp((int)Math.Round((g._longitude - (20 * x - 180)) * 120), 0, N - 1);
            return "y" + (y + 1) + "x" + (x + 1).ToString("00");
        }

        internal static bool Ready(GeoPosition g)
        {
            int r, c;
            string n = Name(g, out r, out c);
            Tile t;
            if (tiles.TryGetValue(n, out t)) return t.Done;
            t = tiles[n] = new Tile();
            string a = Find(n + "-splat.lz4"), b = Find(n + "-splat2.lz4");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    byte[] s = Unpack(File.ReadAllBytes(a)), q = Unpack(File.ReadAllBytes(b)), k = new byte[N * N];
                    // as the game: trees from vegetation 32 up, none in lakes; towns from urban density
                    for (int i = 0; i < k.Length; i++) k[i] = (byte)(q[i * 4 + 1] > 80 ? 3 : q[i * 4] >= 64 ? 2 : s[i * 4 + 1] > 32 ? 1 : 0);
                    t.Kind = k;
                }
                catch (Exception e) { Plugin.Log.LogWarning("Map tile " + n + " could not be read, forest and towns are not checked there: " + e.Message); }
                t.Done = true;
            });
            return false;
        }

        static string Find(string file)
        {
            try { string p = Singleton<FileManager>.Instance.GetTerrainFile(file); if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p; }
            catch (Exception) { }
            return Path.Combine(Application.streamingAssetsPath, "original/terrain/data/" + file);
        }

        internal static string Cover(GeoPosition g)
        {
            int r, c;
            Tile t;
            if (!tiles.TryGetValue(Name(g, out r, out c), out t) || t.Kind == null) return null;
            byte k = t.Kind[r * N + c];
            return k == 0 ? null : k == 1 ? "forest" : k == 2 ? "a town" : "a lake";
        }

        // a raw LZ4 block followed by its unpacked size (4 bytes)
        internal static byte[] Unpack(byte[] d)
        {
            int end = d.Length - 4, o = 0, i = 0;
            var u = new byte[BitConverter.ToInt32(d, end)];
            while (i < end)
            {
                int tok = d[i++], n = tok >> 4, b;
                if (n == 15) do { b = d[i++]; n += b; } while (b == 255);
                Buffer.BlockCopy(d, i, u, o, n); i += n; o += n;
                if (i >= end) break;
                int back = d[i] | d[i + 1] << 8; i += 2;
                n = tok & 15;
                if (n == 15) do { b = d[i++]; n += b; } while (b == 255);
                n += 4;
                if (back >= n) { Buffer.BlockCopy(u, o - back, u, o, n); o += n; }
                else for (int e = o + n; o < e; o++) u[o] = u[o - back];
            }
            return u;
        }
    }

    internal static class Hooks
    {
        static bool complained;
        static void Complain(string what, Exception e) { if (complained) return; complained = true; Plugin.Log.LogError(what + ": " + e); }

        // a vehicle on its way down keeps the pose it was given, whatever the game's own step did to it
        public static void UnitPostfix(LandUnit __instance)
        {
            if (Plugin.Carried.Count == 0 || !Plugin.Carried.ContainsKey(__instance)) return;
            try { Plugin.Hold(__instance); } catch (Exception e) { Complain("Holding a vehicle failed", e); }
        }

        // ground units do not shell the airfield they are to take
        public static void TargetsPostfix(AI __instance, ObjectBase ____baseObject)
        {
            try
            {
                var me = ____baseObject; var all = __instance._possibleTargetsWithPriorities;
                if (!(me is LandUnit) || all == null || all.Count == 0) return;
                List<ObjectBase> spared = null;
                foreach (var k in all.Keys) if (Plugin.Spares(me, k)) (spared ?? (spared = new List<ObjectBase>())).Add(k);
                if (spared != null) foreach (var k in spared) all.Remove(k);
            }
            catch (Exception e) { Complain("Sparing the airfield failed", e); }
        }

        public static bool BidPrefix(ObjectBase ____baseObject, Vehicle toEngage)          // false: no bid
        {
            try { return toEngage == null || !(____baseObject is LandUnit) || !Plugin.Spares(____baseObject, toEngage.BaseObject); }
            catch (Exception e) { Complain("Sparing the airfield failed", e); return true; }
        }

        // machine guns of the kind "CIWS" (all the coaxial ones) choose their targets themselves: the airfield is no target while they look for one, everything else is
        public static void GunPrefix(ObjectBase ____baseObject, out LandUnit __state)
        {
            __state = null;
            try { if (____baseObject is LandUnit) { __state = Plugin.SparedBy(____baseObject); if (__state != null) __state._isUndetectable = true; } }
            catch (Exception e) { Complain("Sparing the airfield failed", e); }
        }

        public static void GunFinalizer(LandUnit __state) { if ((object)__state != null) __state._isUndetectable = false; }

        public static void WritePostfix(IniHandler ini, List<ObjectBase> units)
        {
            try
            {
                foreach (var u in units)
                {
                    var a = u as Aircraft; Stick s; var f = u as LandUnit;
                    if (f != null && Plugin.OpenFields.Contains(f) && !string.IsNullOrEmpty(u._sectionName)) ini.writeValue(u._sectionName, Plugin.KeyField, "True");
                    if (a == null || string.IsNullOrEmpty(u._sectionName)) continue;
                    Landing g;
                    if (Plugin.Landings.TryGetValue(a, out g) && g.Auto && g.Step == 0) ini.writeValue(u._sectionName, Plugin.KeyLand, "True");
                    if (!Plugin.Sticks.TryGetValue(a, out s)) continue;
                    if (s.Seeded) ini.writeValue(u._sectionName, Plugin.KeyKnown, "True");
                    if (s.Auto) ini.writeValue(u._sectionName, Plugin.KeyAuto, s.AutoDone && s.P != Phase.Armed ? "Done" : "True");
                }
            }
            catch (Exception e) { Complain("Saving the drop failed", e); }
        }

        static string Value(IniHandler ini, string section, string key) { return ini.doesKeyExist(section, key) ? ini.readValue(section, key, "", false).Trim().ToLowerInvariant() : ""; }

        public static void LoadPostfix(ObjectBase obj, string pvKey)
        {
            try
            {
                var ini = Singleton<SceneCreator>.Instance.MissionIni;
                var f = obj as LandUnit;
                if (f != null && ini != null && Value(ini, pvKey, Plugin.KeyField) == "true") Plugin.OpenFields.Add(f);
                if (!(obj is Aircraft)) return;
                if (ini == null) return;
                var k = new Plugin.Keys { Known = ini.doesKeyExist(pvKey, Plugin.KeyKnown), Land = Value(ini, pvKey, Plugin.KeyLand) == "true" };
                string v = Value(ini, pvKey, Plugin.KeyAuto);
                k.Auto = v == "true" || v == "done"; k.Done = v == "done";
                if (k.Known || k.Auto || k.Land) Plugin.Loaded[obj] = k;
            }
            catch (Exception e) { Complain("Loading the drop failed", e); }
        }
    }
}
