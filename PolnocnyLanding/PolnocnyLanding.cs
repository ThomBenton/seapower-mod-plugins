// Polnocny Landing - BepInEx 5 plugin for Sea Power 0.9.3 (own code, written against the game's Seapower-Scripts.dll)
// Adds a "Landing" panel to landing ships (default: sov_polnocny_c with six PT-76). Stop close to a beach with the bow towards
// it, press "Land vehicles" (or Ctrl+L): one vehicle at a time leaves the bow, swims to the beach and becomes an ordinary
// land unit under the player's orders. Vehicles still on board go down with the ship. The number landed is kept in saved games.
// 0.2.0: the ship can run her bow up on the beach, vehicles and troops that cannot swim wade ashore from there, and the load is
// chosen in the panel. 0.3.0: bow doors, a folding ramp and vehicles that drive out over it. 0.4.0: AI ships land their load by themselves
// at the end of their route, and the player can have it done too ("Land automatically"). Beaching idea: Stan's Ropucha landing ship mod, with his permission; the code here is our own.
// 0.4.2: the window folds to a small button, which is how it starts, and takes clicks over the maximised map (Shared/FoldWindow.cs).
// 0.5.0: loads can be written in the mods' own files (section [LandingLoads] added to the ship's file), so a mod with vehicles can offer them without a new plugin.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using SeaPower;

namespace PolnocnyLanding
{
    internal class ShipState
    {
        public ObjectBase Ship;
        public List<string> Cargo;
        public int Landed;
        public bool Unloading;
        public double NextTime;
        public string Status = "";
        public Beach Beach;
        public int Load;               // index in Plugin.Loads
        public Mode Mode;
        public float Heading;          // held while running up and lying on the beach
        public Bow Bow;                // null for a ship model without bow doors
        public bool BowLooked;
        public bool WantOpen, Repose;
        public float Doors, Ramp;      // 0 shut or stowed, 1 open or lowered
        public Auto Auto;              // landing without the player: which step
        public bool AutoSeen, LoadGiven;
        public double AutoNext, AutoSince;
        public int Order = Plugin.NoOrder;   // engine order that the plugin holds against the AI's own
        public int Fails;
        public float Turn;             // heading to turn to while running in by itself
        public GeoPosition LeftFrom;
        public float RampAngle = 9f;   // degrees down from level, set when the ramp starts moving
    }

    internal enum Auto { Off, Watch, Close, Land, Leave, Done }

    internal enum Mode { Afloat, RunningIn, Beached, BackingOff }

    internal class Load { public string Name; public List<string> Units; public bool Swims; }

    // where the vehicles go ashore, in degrees so that the game may move its map origin meanwhile
    internal class Beach
    {
        public GeoPosition Shore;
        public float DistanceM;
        public Vector3 Dir, Side;      // unit vectors, flat
    }

    // the moving parts of the bow, found by name in the ship model
    internal class Bow
    {
        public Transform DoorS, DoorP, RampIn, RampOut, Hull;
    }

    internal class Swim
    {
        public LandUnit Unit;
        public GeoPosition From, Via, To;      // a curve: leaves From towards Via
        public float Fraction;
        public ShipState Deck;                 // set while the vehicle is still on the tank deck or the ramp
        public float DeckPos;                  // metres forward of midships
        public float Lift;                     // height above the surface on leaving the ramp, metres; fades out
        public bool Ghost;                     // its colliders are off, so that it does not push the ship
    }

    [BepInPlugin(Id, "Polnocny Landing", "0.5.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Id = "se.thomas.polnocnylanding";
        internal const float MetresPerUnit = 67.2f;          // the game: 1 knot = 0.007655409 units per second
        internal const float KnotsToUnits = 0.007655409f;
        internal const string KeyLanded = "PolnocnyLanding_Landed";
        internal const string KeyLoad = "PolnocnyLanding_Load";
        internal const string KeyMode = "PolnocnyLanding_Beached";
        internal const string KeySwim = "PolnocnyLanding_Swim";
        internal const string KeyDoors = "PolnocnyLanding_BowOpen";
        internal const string KeyAuto = "PolnocnyLanding_Auto";     // a mission may set True or False
        internal const int NoOrder = -99;

        // the bow of sov_polnocny_c, metres in the ship's own frame (model scale 68 m per unit), as in bow.py
        const float M = 68f;
        const float DeckHeight = 0.55f, DeckStart = 26f, HingeZ = 34.72f, HingeY = 0.52f, RampLength = 6.4f;
        static readonly Vector3 AxisS = new Vector3(0.2562f, 0.7903f, 0.5566f), AxisP = new Vector3(-0.2562f, 0.7903f, 0.5566f);
        const float DoorAngle = 100f, StowIn = -97f, StowOut = -172f, DoorSeconds = 9f, RampSeconds = 12f;

        internal static ManualLogSource Log;
        internal static readonly HashSet<string> ShipIds = new HashSet<string>();
        static readonly List<Load> AllLoads = new List<Load>();
        internal static List<Load> Loads;                    // those whose units are installed; null until first needed
        static readonly HashSet<string> Swimmers = new HashSet<string>();
        internal static readonly Dictionary<ObjectBase, ShipState> Ships = new Dictionary<ObjectBase, ShipState>();
        internal static readonly Dictionary<LandUnit, Swim> Swims = new Dictionary<LandUnit, Swim>();

        static ConfigEntry<string> cShips, cLoads, cSwimmers;
        static ConfigEntry<float> cInterval, cSwimKnots, cMaxSwim, cMaxShipKnots, cDraught, cSpacing, cWade, cRunIn, cBowDepth, cKeelDepth;
        static ConfigEntry<KeyboardShortcut> cKey;
        static ConfigEntry<bool> cAi;
        static ConfigEntry<float> cAiAngle, cAiSwim;
        static double nextScan;

        ShipState shown;
        float nextLook;
        Folding.FoldWindow window;
        bool guiBroken, updateBroken;

        void Awake()
        {
            Log = Logger;
            cShips = Config.Bind("Landing", "Ships", "sov_polnocny_c", "IDs of the ships that can land vehicles, separated by commas.");
            cLoads = Config.Bind("Landing", "Loads",
                "6 PT-76=wp_lt_pt-76*6; 6 T-55=wp_mbt_t-55*6; 6 BMP-1=wp_ifv_bmp-1*6; 3 T-55 + 3 PT-76=wp_lt_pt-76*3,wp_mbt_t-55*3; 4 T-55 + 2 SA-8=wp_mbt_t-55*4,wp_sa-8_launcher*2; 12 infantry squads=wp_infantry_squad_rpg7*12",
                "Loads to choose from in the panel, as name=unit*number,unit*number. Separate loads with ; (semicolon). A load is hidden when a unit in it is not installed.");
            cSwimmers = Config.Bind("Landing", "Swimmers", "wp_lt_pt-76,wp_ifv_bmp-1,wp_ifv_bmp-2,wp_sa-8_launcher", "Units that can swim ashore. All others need the ship beached.");
            cWade = Config.Bind("Beaching", "MaxWadingMetres", 1.3f, "Deepest water a unit that cannot swim will go through.");
            cRunIn = Config.Bind("Beaching", "RunInKnots", 5f, "Highest speed while running up on the beach.");
            cBowDepth = Config.Bind("Beaching", "BowDepthMetres", 0.9f, "The ship stops when the water at the bow is this shallow.");
            cKeelDepth = Config.Bind("Beaching", "KeelDepthMetres", 2.2f, "The ship also stops when the water amidships is this shallow.");
            cInterval = Config.Bind("Landing", "SecondsBetweenVehicles", 20f, "Game seconds between vehicles leaving the bow.");
            cSwimKnots = Config.Bind("Landing", "SwimSpeedKnots", 5.4f, "Speed in the water. The PT-76 swims at about 10 km/h.");
            cMaxSwim = Config.Bind("Landing", "MaxSwimMetres", 800f, "Longest distance from the bow to the beach.");
            cMaxShipKnots = Config.Bind("Landing", "MaxShipKnots", 1.5f, "The ship must be slower than this to land vehicles.");
            cDraught = Config.Bind("Landing", "SwimDraughtMetres", 1.1f, "How deep a swimming vehicle sits in the water.");
            cSpacing = Config.Bind("Landing", "BeachSpacingMetres", 18f, "Distance between vehicles on the beach.");
            window = new Folding.FoldWindow(Config, "Panel", 0x504C4E, 300, 20, 380);
            cKey = Config.Bind("Controls", "LandKey", new KeyboardShortcut(KeyCode.L, KeyCode.LeftControl), "Starts or pauses the landing for the selected ship.");
            cAi = Config.Bind("AI", "AiLandings", true, "Ships that are not the player's land their load when they reach the end of their route with a beach ahead.");
            cAiAngle = Config.Bind("AI", "MaxDegreesOffTheBow", 25f, "The beach must be this close to straight ahead for an AI landing.");
            cAiSwim = Config.Bind("AI", "SwimFromMetres", 350f, "An AI ship with only swimming vehicles stops this far from the beach and lets them swim. 0 = always run up on the beach.");
            ReadShips();

            var h = new Harmony(Id);
            Patch(h, AccessTools.Method(typeof(LandUnit), "ApplyMovement"), nameof(Hooks.MovePrefix), null);
            if (Hooks.HitTerrain == null) Log.LogError("Vessel._hasHitTerrain not found: beaching is off");
            else Patch(h, AccessTools.Method(typeof(Vessel), "applyMainThrust"), nameof(Hooks.ThrustPrefix), nameof(Hooks.ThrustPostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "WriteUnitData"), null, nameof(Hooks.WritePostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "LoadAdditionalUnitData"), null, nameof(Hooks.LoadPostfix));
            Log.LogInfo("Polnocny Landing 0.5.0 loaded. Ships: " + string.Join(", ", new List<string>(ShipIds).ToArray()));
        }

        static void Patch(Harmony h, MethodInfo m, string pre, string post)
        {
            if (m == null) { Log.LogError("Game function for " + (pre ?? post) + " not found (new game version?)"); return; }
            h.Patch(m, pre == null ? null : new HarmonyMethod(typeof(Hooks), pre), post == null ? null : new HarmonyMethod(typeof(Hooks), post));
        }

        static void ReadShips()
        {
            // 0.1.0 wrote this setting as ship=vehicle*number;... - keep only the ship's ID from such a file
            foreach (var part in cShips.Value.Split(cShips.Value.Contains("=") ? ';' : ','))
            {
                string id = part.Split('=')[0].Trim();
                if (id.Length > 0) ShipIds.Add(id);
            }
            foreach (var id in cSwimmers.Value.Split(',')) if (id.Trim().Length > 0) Swimmers.Add(id.Trim());
            foreach (var part in cLoads.Value.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq < 1) continue;
                var list = Units(part.Substring(eq + 1));
                if (list.Count > 0) AllLoads.Add(new Load { Name = part.Substring(0, eq).Trim(), Units = list, Swims = list.TrueForAll(Swimmers.Contains) });
            }
        }

        // "unit*number,unit*number"
        static List<string> Units(string text)
        {
            var list = new List<string>();
            foreach (var v in text.Split(','))
            {
                var a = v.Trim().Split('*');
                int n = 1;
                if (a[0].Trim().Length == 0) continue;
                if (a.Length > 1 && !int.TryParse(a[1].Trim(), out n)) n = 1;
                for (int i = 0; i < Mathf.Clamp(n, 0, 40); i++) list.Add(a[0].Trim());
            }
            return list;
        }

        // the mods can be switched on and off in the main menu, so this is done once per mission
        static void FindLoads()
        {
            var fm = Singleton<FileManager>.Instance;
            var all = new List<Load>(AllLoads); swimToo.Clear();
            foreach (var id in ShipIds) try { ReadLoads(id, all); } catch (Exception e) { Log.LogError("The loads in the files for " + id + " could not be read: " + e); }
            Loads = all.FindAll(l => l.Units.TrueForAll(u => fm.FileExists("land_units/" + u + ".ini")));
            Log.LogInfo("Loads available: " + string.Join(", ", Loads.ConvertAll(l => l.Name).ToArray()));
        }

        // loads that other mods add to the ship's own file: #!extend vessels/sov_polnocny_c.ini, section [LandingLoads], "6 BMP-1=sov_bmp1*6" (the name of the load, then its units).
        // Units that swim have [SeaTransport] Swims=True in their own file
        static readonly HashSet<string> swimToo = new HashSet<string>();
        static bool CanSwim(string unit) { return Swimmers.Contains(unit) || swimToo.Contains(unit); }
        static void ReadLoads(string ship, List<Load> all)
        {
            if (!Singleton<FileManager>.Instance.FileExists("vessels/" + ship + ".ini")) return;
            var ini = IniHandler.get("vessels/" + ship + ".ini");
            if (!ini.doesSectionExist("LandingLoads")) return;
            foreach (var k in ini.GetSectionKeyValues("LandingLoads"))
            {
                var list = Units(k.Value);
                if (list.Count == 0 || all.Exists(l => l.Name == k.Key)) continue;
                foreach (var u in list)
                {
                    if (CanSwim(u) || !Singleton<FileManager>.Instance.FileExists("land_units/" + u + ".ini")) continue;
                    var own = IniHandler.get("land_units/" + u + ".ini");
                    if (own.doesKeyExist("SeaTransport", "Swims") && string.Equals(own.readValue("SeaTransport", "Swims", "", false).Trim(), "True", StringComparison.OrdinalIgnoreCase)) swimToo.Add(u);
                }
                all.Add(new Load { Name = k.Key, Units = list, Swims = list.TrueForAll(CanSwim) });
                Log.LogInfo("Load read from the files: " + k.Key + " (" + list.Count + (list.TrueForAll(CanSwim) ? ", all swim)" : ")"));
            }
        }

        internal static void SetLoad(ShipState s, int i)
        {
            s.Load = i;
            s.Cargo = Loads[i].Units;
        }

        // ---------------------------------------------------------------- game loop
        internal static ShipState StateOf(ObjectBase ship)
        {
            if (ship == null || ship._obp == null || ship._obp._objectIniName == null) return null;
            ShipState s;
            if (Ships.TryGetValue(ship, out s)) return s;
            if (!(ship is Vessel) || !ShipIds.Contains(ship._obp._objectIniName)) return null;
            if (Loads == null) FindLoads();
            if (Loads.Count == 0) return null;
            s = new ShipState { Ship = ship };
            SetLoad(s, 0);
            Ships[ship] = s;
            return s;
        }

        static bool InMission()
        {
            return Singleton<SceneCreator>.InstanceExists() && Singleton<ObjectsManager>.InstanceExists()
                && Singleton<RenderPosition>.InstanceExists() && Singleton<SceneCreator>.Instance.IsLoadingDone;
        }

        static bool Sunk(ObjectBase o)
        {
            return o == null || o.IsDestroyed || (o.Compartments != null && o.Compartments._isSinking);
        }

        void Update()
        {
            var bad = Folding.FoldWindow.Hover(); if (bad != null) Log.LogWarning(bad);
            if (updateBroken) return;
            try
            {
                if (!InMission()) { shown = null; if (Ships.Count == 0) Loads = null; Prune(); return; }
                var sel = Singleton<RenderPosition>.Instance.getSelectedObject();
                var st = sel != null && sel.IsPlayerUnit ? StateOf(sel) : null;
                // keep the panel when a click on it deselects the ship, but not when another unit is chosen
                if (st != null) { if (shown != st) nextLook = 0; shown = st; }
                else if (sel != null) shown = null;
                if (shown != null && Sunk(shown.Ship)) shown = null;

                if (shown != null && (shown.Auto == Auto.Off || shown.Auto == Auto.Done) && cKey.Value.IsDown()) Toggle(shown);
                if (shown != null && !shown.Unloading && Time.unscaledTime >= nextLook)
                {
                    nextLook = Time.unscaledTime + 1.5f;
                    shown.Beach = FindBeach(shown.Ship);
                    shown.Status = Describe(shown);
                }
                if (GameTime.IsPaused()) return;
                Scan();
                foreach (var s in new List<ShipState>(Ships.Values))
                {
                    if (s.Ship == null) continue;
                    if (s.Auto != Auto.Off && s.Auto != Auto.Done) StepAuto(s);
                    if (s.Unloading) Tick(s);
                    MoveBow(s, GameTime.deltaTime);
                }
            }
            catch (Exception e)
            {
                updateBroken = true;
                Log.LogError("Stopped after an error: " + e);
            }
        }

        static void Prune()
        {
            foreach (var k in new List<ObjectBase>(Ships.Keys)) if (k == null) Ships.Remove(k);
            foreach (var k in new List<LandUnit>(Swims.Keys)) if (k == null) Swims.Remove(k);
        }

        static string Describe(ShipState s)
        {
            if (!s.WantOpen && s.Doors > 0) return OnRamp(s) ? "Waiting for the ramp to clear." : s.Ramp > 0 ? "Raising the ramp." : "Closing the bow doors.";
            if (s.Landed >= s.Cargo.Count) return s.Mode == Mode.Beached ? "All ashore. Order astern to back off." : "All ashore.";
            if (s.Mode == Mode.RunningIn) return "Running in" + (s.Beach == null ? "." : ", " + s.Beach.DistanceM.ToString("0") + " m to dry land.");
            if (s.Mode == Mode.BackingOff) return "Backing off the beach.";
            if (s.WantOpen && s.Ramp < 1f && FindBow(s) != null) return s.Doors < 1f ? "Opening the bow doors." : "Lowering the ramp.";
            if (s.Beach == null) return "No beach within " + cMaxSwim.Value.ToString("0") + " m ahead. Point the bow at the shore and move closer.";
            string d = "Dry land " + s.Beach.DistanceM.ToString("0") + " m ahead. ";
            if (CanSwim(s.Cargo[s.Landed])) return d + "Ready to swim.";
            if (s.Mode != Mode.Beached) return d + "The next unit can't swim: beach the ship first.";
            return d + "Ramp ready.";
        }

        static bool CanLand(ShipState s)
        {
            return s.Landed < s.Cargo.Count && s.Beach != null && (s.Mode == Mode.Beached || (s.Mode == Mode.Afloat && CanSwim(s.Cargo[s.Landed])));
        }

        // ---------------------------------------------------------------- landing without the player
        static void Scan()
        {
            double now = GameTime.missionElapsedTime;
            if (now >= nextScan - 10 && now < nextScan) return;      // the clock starts again in every mission
            nextScan = now + 2;
            if (!cAi.Value) return;
            foreach (var v in Singleton<ObjectsManager>.Instance._listOfAllNonPlayerVesselObjects)
            {
                if (v == null || Sunk(v) || v._taskforce == null || v.IsPlayerUnit) continue;
                var s = StateOf(v);
                if (s == null || s.AutoSeen) continue;
                s.AutoSeen = true;
                if (!s.LoadGiven && s.Landed == 0) SetLoad(s, UnityEngine.Random.Range(0, Loads.Count));
                if (s.Auto == Auto.Off) s.Auto = Auto.Watch;
                Log.LogInfo("AI landing ship " + v.getUIDAndDisplayName() + ", load " + Loads[s.Load].Name + ", step " + s.Auto);
            }
        }

        static void Step(ShipState s, Auto to)
        {
            s.Auto = to;
            s.AutoSince = GameTime.missionElapsedTime;
            s.AutoNext = 0;
            Log.LogInfo("Automatic landing, " + s.Ship.getUIDAndDisplayName() + ": " + to + (s.Beach != null ? ", " + s.Beach.DistanceM.ToString("0") + " m to dry land" : ""));
        }

        internal static void StopAuto(ShipState s)
        {
            s.Auto = s.Ship.IsPlayerUnit ? Auto.Off : Auto.Done;
            s.Order = NoOrder;
        }

        static bool AllSwim(ShipState s)
        {
            for (int i = s.Landed; i < s.Cargo.Count; i++) if (!CanSwim(s.Cargo[i])) return false;
            return true;
        }

        static void StepAuto(ShipState s)
        {
            var ship = s.Ship;
            if (Sunk(ship)) { s.Unloading = false; StopAuto(s); return; }
            double now = GameTime.missionElapsedTime;
            if (now < s.AutoNext) return;
            s.AutoNext = now + 1;
            if (s.AutoSince <= 0) s.AutoSince = now;                 // after loading a saved game
            switch (s.Auto)
            {
                case Auto.Watch:
                {
                    s.AutoNext = now + 2;
                    if (s.Landed >= s.Cargo.Count) { StopAuto(s); return; }
                    if (!ship.IsPlayerUnit && ship.GetNumberOfWaypoints() > 1) return;      // still on her way
                    var b = FindBeach(ship);
                    Vector3 f = ship.transform.forward; f.y = 0;
                    if (b == null || Vector3.Angle(f, b.Dir) > cAiAngle.Value) return;
                    ship.RemoveWaypoints();                         // the rest of the way is steered here
                    RunIn(s);
                    s.Beach = b;
                    s.Turn = Mathf.Atan2(b.Dir.x, b.Dir.z) * Mathf.Rad2Deg;
                    s.Order = 1;
                    s.Fails = 0;
                    Step(s, Auto.Close);
                    return;
                }
                case Auto.Close:
                    s.Beach = FindBeach(ship);
                    if (s.Mode == Mode.Beached) { s.Order = 0; Step(s, Auto.Land); }
                    else if (s.Beach != null && s.Beach.DistanceM <= cAiSwim.Value && AllSwim(s)) { s.Mode = Mode.Afloat; s.Order = 0; Step(s, Auto.Land); }
                    else if (now - s.AutoSince > 1200) Step(s, Auto.Leave);
                    return;
                case Auto.Land:
                    // off the beach she has to lose her way: astern until she nearly lies still (0.4.0 glided on for 290 m)
                    s.Order = s.Mode == Mode.Afloat && ship.getVelocityInKnots() > 1f ? -1 : 0;
                    if (s.Unloading) return;
                    if (s.Landed < s.Cargo.Count && s.Fails < 5)
                    {
                        s.Fails++;                                  // counted back below when a vehicle gets away
                        s.AutoNext = now + 5;
                        s.NextTime = now + (s.Fails > 1 ? 15 : 0);
                        s.Unloading = true;
                        return;
                    }
                    if (OnRamp(s)) return;
                    if (s.Landed < s.Cargo.Count) Log.LogInfo(ship.getUIDAndDisplayName() + " gives up with " + (s.Cargo.Count - s.Landed) + " on board: " + s.Status);
                    s.WantOpen = false;
                    s.Order = 0;
                    s.LeftFrom = Geo(ship.transform.position);
                    s.Heading = ship.transform.eulerAngles.y;
                    Step(s, Auto.Leave);
                    s.AutoNext = now + 10;
                    return;
                case Auto.Leave:
                    s.WantOpen = false;
                    if (s.Mode == Mode.Beached) { s.Order = -1; return; }    // she backs off when the bow is shut
                    if (s.Doors > 0f) { s.Order = 0; return; }
                    if (s.Order != -1) { s.Order = -1; if (s.Mode != Mode.BackingOff) s.Mode = Mode.BackingOff; }
                    if (s.LeftFrom._latitude == 0 && s.LeftFrom._longitude == 0) s.LeftFrom = Geo(ship.transform.position);
                    Vector3 gone = ship.transform.position - Local(s.LeftFrom); gone.y = 0;
                    if (s.Mode != Mode.Afloat || gone.magnitude * MetresPerUnit < 250f) return;
                    StopAuto(s);
                    if (ship.IsPlayerUnit) { ship.setTelegraph(0); return; }
                    Vector3 back = -ship.transform.forward; back.y = 0; back.Normalize();
                    ship.setWaypointTask(Geo(ship.transform.position + back * (6000f / MetresPerUnit)));
                    ship.setTelegraph(2);
                    Log.LogInfo(ship.getUIDAndDisplayName() + " is off the beach and heads out to sea.");
                    return;
            }
        }

        // ---------------------------------------------------------------- beaching
        // ---------------------------------------------------------------- bow doors and ramp
        internal static Bow FindBow(ShipState s)
        {
            if (s.BowLooked) return s.Bow;
            s.BowLooked = true;
            var b = new Bow();
            foreach (var t in s.Ship.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.EndsWith("_door_stbd")) b.DoorS = t;
                else if (n.EndsWith("_door_port")) b.DoorP = t;
                else if (n.EndsWith("_ramp_in")) b.RampIn = t;
                else if (n.EndsWith("_ramp_out")) b.RampOut = t;
            }
            if (b.DoorS != null && b.DoorP != null && b.RampIn != null && b.RampOut != null) { b.Hull = b.RampIn.parent; s.Bow = b; }
            Log.LogInfo((s.Bow != null ? "Bow doors and ramp found on " : "No bow doors in the model of ") + s.Ship.getUIDAndDisplayName());
            return s.Bow;
        }

        internal static bool OnRamp(ShipState s)
        {
            foreach (var w in Swims.Values) if (w.Deck == s) return true;
            return false;
        }

        static float Soft(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        static void MoveBow(ShipState s, float dt)
        {
            // doors shut by themselves once the ship is under way
            if (s.WantOpen && !s.Unloading && s.Mode == Mode.Afloat && (Mathf.Abs(s.Ship.getVelocityInKnots()) > cMaxShipKnots.Value)) s.WantOpen = false;
            if (s.Repose) { s.Repose = false; if (FindBow(s) != null) PoseBow(s); }
            if (s.WantOpen ? s.Ramp >= 1f : s.Doors <= 0f) return;
            if (Sunk(s.Ship)) return;
            var b = FindBow(s);
            if (b == null) { s.Doors = s.Ramp = s.WantOpen ? 1f : 0f; return; }
            if (b.RampIn == null) { s.BowLooked = false; s.Bow = null; return; }
            if (s.WantOpen)
            {
                if (s.Ramp <= 0f) s.RampAngle = FindRampAngle(s);
                if (s.Doors < 1f) s.Doors = Mathf.Min(1f, s.Doors + dt / DoorSeconds);
                else s.Ramp = Mathf.Min(1f, s.Ramp + dt / RampSeconds);
            }
            else
            {
                if (OnRamp(s)) return;
                if (s.Ramp > 0f) s.Ramp = Mathf.Max(0f, s.Ramp - dt / RampSeconds);
                else s.Doors = Mathf.Max(0f, s.Doors - dt / DoorSeconds);
            }
            PoseBow(s);
        }

        internal static void PoseBow(ShipState s)
        {
            var b = s.Bow;
            if (b == null) return;
            float d = DoorAngle * Soft(s.Doors);
            b.DoorS.localRotation = Quaternion.AngleAxis(d, AxisS);
            b.DoorP.localRotation = Quaternion.AngleAxis(-d, AxisP);
            // first the whole folded ramp comes down, then the outer half swings over
            b.RampIn.localRotation = Quaternion.AngleAxis(Mathf.Lerp(StowIn, s.RampAngle, Soft(s.Ramp / 0.55f)), Vector3.right);
            b.RampOut.localRotation = Quaternion.AngleAxis(Mathf.Lerp(StowOut, 0f, Soft((s.Ramp - 0.5f) / 0.5f)), Vector3.right);
        }

        // so far down that the end meets the ground, or in deep water the depth at which the vehicles float
        internal static float FindRampAngle(ShipState s)
        {
            Vector3 f = s.Ship.transform.forward; f.y = 0; f.Normalize();
            float best = 12f, miss = float.MaxValue;
            for (float a = -6f; a <= 18f; a += 0.5f)
            {
                float r = a * Mathf.Deg2Rad;
                Vector3 p = s.Ship.transform.position + f * ((HingeZ + RampLength * Mathf.Cos(r)) / MetresPerUnit);
                float gap = Mathf.Abs(HingeY - RampLength * Mathf.Sin(r) - Mathf.Max(-cDraught.Value, HeightM(p)));
                if (gap < miss) { miss = gap; best = a; }
            }
            return best;
        }

        static float RampEnd(ShipState s) { return HingeZ + RampLength * Mathf.Cos(s.RampAngle * Mathf.Deg2Rad); }

        // world position of the driving surface, z metres forward of midships
        static Vector3 DeckPoint(ShipState s, float z)
        {
            float end = RampEnd(s), y = z <= HingeZ ? DeckHeight : HingeY - (z - HingeZ) * Mathf.Tan(s.RampAngle * Mathf.Deg2Rad);
            if (z <= end) return s.Bow.Hull.TransformPoint(new Vector3(0, y, z) / M);
            Vector3 p = s.Bow.Hull.TransformPoint(new Vector3(0, 0, z) / M);
            p.y = Surface(p);
            return p;
        }

        // where the vehicles leave the ship: the end of the ramp, or just ahead of a bow without doors
        internal static Vector3 Exit(ShipState s)
        {
            if (FindBow(s) == null) return Bow(s.Ship);
            Vector3 p = DeckPoint(s, RampEnd(s) + 0.2f);
            p.y = 0;
            return p;
        }

        static void RunIn(ShipState s)
        {
            s.WantOpen = false;
            s.Unloading = false;
            s.Heading = s.Ship.transform.eulerAngles.y;
            s.Mode = Mode.RunningIn;
            s.Ship.setTelegraph(1);
            Log.LogInfo("Running in: " + s.Ship.getUIDAndDisplayName());
        }

        static float Metres(ObjectBase ship, float forward)
        {
            Vector3 f = ship.transform.forward; f.y = 0; f.Normalize();
            return HeightM(ship.transform.position + f * (forward / MetresPerUnit));
        }

        // before the game's own engine step
        internal static void BeforeThrust(ShipState s, Vessel v)
        {
            if (s.Order != NoOrder && v.getTelegraph() != s.Order) v.setTelegraph(s.Order);
            int t = v.getTelegraph();
            if (s.Mode == Mode.RunningIn && t <= 0) { s.Mode = t < 0 ? Mode.BackingOff : Mode.Afloat; }
            if (s.Mode == Mode.Beached && t < 0)             // she stays put until ramp and doors are in
            {
                s.Unloading = false;
                s.WantOpen = false;
                if (s.Doors <= 0f) s.Mode = Mode.BackingOff;
            }
            if (s.Mode == Mode.BackingOff && t > 0) s.Mode = Mode.Afloat;
            if (s.Mode == Mode.Afloat) return;
            Hooks.HitTerrain.SetValue(v, false);             // the game's own "aground" brake; the depths below decide instead
            if (s.Mode == Mode.RunningIn)
            {
                float most = cRunIn.Value;                   // an AI ship comes at sea speed and slows down on the way in
                if (s.Auto == Auto.Close && s.Beach != null) most += Mathf.Max(0f, s.Beach.DistanceM - 120f - (AllSwim(s) ? cAiSwim.Value : 0f)) * 0.025f;
                v._velocityInKnots = Mathf.Min(v._velocityInKnots, most);
            }
            if (s.Mode == Mode.Beached) v._velocityInKnots = 0;
        }

        // after it: has the ship reached the beach, or deep water again?
        internal static void AfterThrust(ShipState s, Vessel v, Vector3 before)
        {
            var e = v.transform.eulerAngles;
            if (s.Auto == Auto.Leave && s.Mode != Mode.Beached) v.transform.eulerAngles = new Vector3(e.x, s.Heading, e.z);   // straight astern
            if (s.Mode == Mode.Afloat) return;
            if (s.Mode == Mode.BackingOff)
            {
                if (Metres(v, 40f) < -5f && Metres(v, 0) < -5f) s.Mode = Mode.Afloat;
                return;
            }
            if (s.Mode == Mode.RunningIn && s.Auto == Auto.Close) s.Heading = Mathf.MoveTowardsAngle(s.Heading, s.Turn, 1.5f * GameTime.fixedDeltaTime);
            v.transform.eulerAngles = new Vector3(e.x, s.Heading, e.z);
            if (s.Mode == Mode.Beached)
            {
                var p = v.transform.position;
                v.transform.position = new Vector3(before.x, p.y, before.z);
                v._velocityInKnots = 0; v._velocityInUnity = 0; v._velocityVecInUnity = Vector3.zero;
                return;
            }
            float half = Mathf.Clamp(v._obp._length / 2f, 5f, 200f);
            float bow = Metres(v, half), mid = Metres(v, 0);
            if (bow < -cBowDepth.Value && mid < -cKeelDepth.Value) return;
            s.Mode = Mode.Beached;
            v._velocityInKnots = 0; v._velocityInUnity = 0; v._velocityVecInUnity = Vector3.zero;
            v.setTelegraph(0);
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "Beached: {0}, ground {1:0.0} m at the bow, {2:0.0} m amidships", v.getUIDAndDisplayName(), bow, mid));
        }

        static void Toggle(ShipState s)
        {
            if (s.Unloading) { s.Unloading = false; s.Status = "Landing paused."; return; }
            if (s.Beach == null) s.Beach = FindBeach(s.Ship);
            if (!CanLand(s)) { s.Status = Describe(s); return; }
            s.Unloading = true;
            s.Beach = null;
            s.NextTime = 0;
            if (s.Mode == Mode.Afloat) s.Ship.setTelegraph(0);
            s.Status = "Stopping the ship...";
            Log.LogInfo("Landing ordered: " + s.Ship.getUIDAndDisplayName());
        }

        static void Tick(ShipState s)
        {
            if (Sunk(s.Ship))
            {
                s.Unloading = false;
                Log.LogInfo("Ship lost with " + (s.Cargo.Count - s.Landed) + " vehicles on board.");
                return;
            }
            if (Mathf.Abs(s.Ship.getVelocityInKnots()) > cMaxShipKnots.Value)
            {
                s.Status = "Waiting for the ship to stop (" + Mathf.Abs(s.Ship.getVelocityInKnots()).ToString("0.0") + " kn).";
                s.Beach = null;
                return;
            }
            double now = GameTime.missionElapsedTime;
            if (now < s.NextTime) return;
            if (!s.WantOpen)
            {
                s.WantOpen = true;
                Log.LogInfo("Opening the bow of " + s.Ship.getUIDAndDisplayName());
            }
            if (s.Ramp < 1f) { s.Status = s.Doors < 1f ? "Opening the bow doors." : "Lowering the ramp."; return; }
            s.Beach = FindBeach(s.Ship);           // again for every vehicle: the ship may drift
            if (!CanLand(s)) { s.Unloading = false; s.Status = Describe(s); return; }
            if (!LandNext(s)) { s.Unloading = false; return; }
            s.NextTime = now + cInterval.Value;
            s.Fails = 0;
            if (s.Landed >= s.Cargo.Count) { s.Unloading = false; s.Status = "The last one is on its way ashore."; if (s.Mode == Mode.Afloat) s.WantOpen = false; }
            else s.Status = "Number " + s.Landed + " of " + s.Cargo.Count + " is away.";
        }

        // ---------------------------------------------------------------- terrain
        static GeoPosition Geo(Vector3 p) { return Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile); }
        static Vector3 Local(GeoPosition g) { return Utils.longLatToLocalV3(g, Globals._currentCenterTile); }
        static float HeightM(Vector3 p) { return TerrainUtils.GetRealHeightInMetersAt(Geo(p)); }

        static Vector3 Bow(ObjectBase ship)
        {
            float len = ship._obp._length;         // the ini Length in metres; checked because the unit is not documented
            float half = len > 20f ? len / 2f / MetresPerUnit : len > 0.2f ? len / 2f : 0.6f;
            Vector3 f = ship.transform.forward; f.y = 0; f.Normalize();
            Vector3 p = ship.transform.position + f * (half + 6f / MetresPerUnit);
            p.y = 0;
            return p;
        }

        static bool Dry(Vector3 p) { float h = HeightM(p); return h >= 1.3f && h < 60f; }

        static Beach FindBeach(ObjectBase ship)
        {
            if (!Globals._isTerrainEnabled) return null;
            Vector3 bow = Bow(ship), fwd = ship.transform.forward; fwd.y = 0; fwd.Normalize();
            Beach best = null; float bestCost = float.MaxValue;
            const float step = 12f;
            for (int a = 0; a <= 50; a += 10)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    if (a == 0 && sign > 0) continue;
                    Vector3 dir = Quaternion.Euler(0, a * sign, 0) * fwd;
                    for (float d = 0; d <= cMaxSwim.Value; d += step)
                    {
                        if (d + a * 3f >= bestCost) break;
                        Vector3 p = bow + dir * (d / MetresPerUnit);
                        if (!Dry(p)) continue;
                        if (!Dry(p + dir * (30f / MetresPerUnit)) || !Dry(p + dir * (60f / MetresPerUnit))) break;   // islet or cliff
                        best = new Beach { Shore = Geo(p), DistanceM = d, Dir = dir, Side = Vector3.Cross(Vector3.up, dir) };
                        bestCost = d + a * 3f;
                        break;
                    }
                }
            return best;
        }

        static bool LandNext(ShipState s)
        {
            int i = s.Landed, n = s.Cargo.Count;
            Vector3 shore = Local(s.Beach.Shore); shore.y = 0;
            // two rows of parking places, 25 m and 45 m (and so on) in from the water's edge
            int cols = Mathf.Min((n + 1) / 2, 6);
            float side = ((i % cols) - (cols - 1) / 2f) * cSpacing.Value;
            float inland = 25f + 20f * ((n - 1) / cols - i / cols);
            Vector3 dest = shore + (s.Beach.Dir * inland + s.Beach.Side * side) / MetresPerUnit;
            for (int k = 0; k < 8 && !Dry(dest); k++) dest = Vector3.Lerp(dest, shore + s.Beach.Dir * (50f / MetresPerUnit), 0.3f);
            if (!Dry(dest)) { s.Status = "No firm ground for the next vehicle. Move the ship along the beach."; return false; }

            Vector3 bow = Exit(s);
            Vector3 ahead = s.Ship.transform.forward; ahead.y = 0; ahead.Normalize();
            Vector3 via = bow + ahead * Mathf.Min(15f / MetresPerUnit, (dest - bow).magnitude * 0.4f);
            if (!CanSwim(s.Cargo[i]))
            {
                float deepest = 0, length = (dest - bow).magnitude * MetresPerUnit;
                for (float d = 0; d < length; d += 3f) deepest = Mathf.Max(deepest, -HeightM(Curve(bow, via, dest, d / length)));
                if (deepest > cWade.Value)
                {
                    s.Status = "Too deep off the bow (" + deepest.ToString("0.0") + " m). Back off and try another spot.";
                    Log.LogInfo(s.Status);
                    return false;
                }
            }
            GeoPosition from = Geo(bow); from._height = 0;
            GeoPosition to = Geo(dest); to._height = 0;
            var om = Singleton<ObjectsManager>.Instance;
            LandUnit u = om.createLandUnit("Variant1", "Default", s.Cargo[i], om._listOfAllObjects.Count + 1,
                Singleton<SceneCreator>.Instance.GeoCenterPosition, from, 0, Vector3.zero, s.Ship._taskforce, "", "", true);
            if (u == null)
            {
                s.Status = "The game could not create " + s.Cargo[i] + ". See LogOutput.log.";
                Log.LogError("createLandUnit returned nothing for " + s.Cargo[i]);
                return false;
            }
            u._performAutoFlatten = false;
            if (s.Ship._crew != null && u._crew != null) u._crew.SetCrewSkill(s.Ship._crew.OverallSkill);
            s.Landed++;                            // counted at once, so that an error later can never give a second copy
            StartSwim(new Swim { Unit = u, From = from, Via = Geo(via), To = to, Deck = s.Bow != null ? s : null, DeckPos = DeckStart });
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2} left the bow of {3}: {4:0} m to its place ashore at {5:0.00000},{6:0.00000} ({7:0.0} m high)",
                s.Cargo[i], s.Landed, n, s.Ship.getUIDAndDisplayName(), (dest - bow).magnitude * MetresPerUnit, to._latitude, to._longitude, HeightM(dest)));
            return true;
        }

        // ---------------------------------------------------------------- swimming
        internal static void StartSwim(Swim w)
        {
            Swims[w.Unit] = w;
            w.Unit._correctAltitudeOnSpawn = false;          // otherwise the game puts the vehicle on the sea floor
            if (w.Unit.RigidBody != null) w.Unit.RigidBody.isKinematic = true;
            if (w.Deck != null) Ghost(w, true);
            Place(w, 0);
        }

        static void Ghost(Swim w, bool on)
        {
            if (w.Ghost == on) return;
            w.Ghost = on;
            try { if (on) w.Unit.DisableColliders(); else w.Unit.EnableColliders(); }
            catch (NullReferenceException) { }               // a unit without colliders
        }

        static Vector3 Curve(Vector3 a, Vector3 v, Vector3 b, float t)
        {
            return (1 - t) * (1 - t) * a + 2 * t * (1 - t) * v + t * t * b;
        }

        // down the tank deck and the ramp; returns false when the vehicle has left the ship
        static bool PlaceOnDeck(Swim w, float dt)
        {
            var s = w.Deck;
            float knots = Mathf.Min(4f, Speed(w.Unit));
            if (s.Ship == null || s.Bow == null || s.Bow.Hull == null || Sunk(s.Ship)) return false;
            w.DeckPos += knots * KnotsToUnits * MetresPerUnit * dt;
            Vector3 p = DeckPoint(s, w.DeckPos);
            if (w.DeckPos >= RampEnd(s))
            {
                // the ship may have moved a little since the vehicle set off
                GeoPosition g = Geo(p); g._height = 0;
                w.From = g;
                w.Lift = Mathf.Clamp((DeckPoint(s, RampEnd(s) - 0.01f).y - Surface(p)) * MetresPerUnit, -2f, 2f);
                return false;
            }
            Vector3 dir = DeckPoint(s, w.DeckPos + 2.5f) - DeckPoint(s, w.DeckPos - 2.5f);
            w.Unit.transform.position = p;
            w.Unit.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            w.Unit.setVelocityInKnots(knots);
            return true;
        }

        // returns true while the vehicle is still on its way
        internal static bool Place(Swim w, float dt)
        {
            if (w.Deck != null)
            {
                if (PlaceOnDeck(w, dt)) return true;
                w.Deck = null;
            }
            Vector3 a = Local(w.From), v = Local(w.Via), b = Local(w.To); a.y = v.y = b.y = 0;
            float t = w.Fraction;
            Vector3 speed = 2 * (1 - t) * (v - a) + 2 * t * (b - v);      // of the curve, per unit of t
            w.Fraction = t = Mathf.Clamp01(t + Speed(w.Unit) * KnotsToUnits * dt / Mathf.Max(speed.magnitude, 0.0001f));
            Vector3 p = Curve(a, v, b, t);
            Vector3 dir = 2 * (1 - t) * (v - a) + 2 * t * (b - v);
            dir = dir.sqrMagnitude > 1e-12f ? dir.normalized : w.Unit.transform.forward;
            float gone = (p - a).magnitude * MetresPerUnit;
            if (gone > 8f) Ghost(w, false);
            float ahead = 3f / MetresPerUnit;
            float y = Surface(p), y1 = Surface(p + dir * ahead), y0 = Surface(p - dir * ahead);
            p.y = y + Utils.heightInMeterToUnity(w.Lift * Mathf.Clamp01(1f - gone / 6f));
            w.Unit.transform.position = p;
            w.Unit.transform.rotation = Quaternion.LookRotation(new Vector3(dir.x * 2 * ahead, y1 - y0, dir.z * 2 * ahead).normalized, Vector3.up);
            w.Unit.setVelocityInKnots(w.Fraction < 1f ? Speed(w.Unit) : 0f);
            return w.Fraction < 1f;
        }

        static float Speed(LandUnit u) { return Mathf.Max(1f, Mathf.Min(cSwimKnots.Value, u.MaxForwardSpeedInKnots)); }

        // floats at its draught in deep water, drives on the bottom where that is higher
        static float Surface(Vector3 p)
        {
            return Utils.heightInMeterToUnity(Mathf.Max(-cDraught.Value, HeightM(p)));
        }

        internal static void EndSwim(Swim w)
        {
            Swims.Remove(w.Unit);
            Ghost(w, false);
            w.Unit._correctAltitudeOnSpawn = true;           // the game now seats it on the ground and turns its physics on
            Log.LogInfo(w.Unit.getUIDAndDisplayName() + " is ashore.");
        }

        // ---------------------------------------------------------------- panel
        void OnGUI()
        {
            if (guiBroken || shown == null) return;
            try
            {
                window.Show("Landing", "Landing: " + (shown.Cargo.Count - shown.Landed) + (shown.Unloading || shown.Mode == Mode.RunningIn || (shown.Auto != Auto.Off && shown.Auto != Auto.Done) ? " ..." : ""), Draw);
            }
            catch (Exception e)
            {
                if (e is ExitGUIException) throw;
                guiBroken = true;
                Log.LogError("Panel switched off after an error (the key still works): " + e);
            }
        }

        void Draw()
        {
            var s = shown;
            if (s == null || s.Ship == null) return;
            GUILayout.Label(s.Ship.DisplayNameFull);
            if (s.Auto != Auto.Off && s.Auto != Auto.Done)
            {
                GUILayout.Label("On board: " + (s.Cargo.Count - s.Landed) + " of " + s.Cargo.Count);
                GUILayout.Label("Landing automatically. " + s.Status);
                if (GUILayout.Button("Take over"))
                {
                    StopAuto(s);
                    s.Unloading = false;
                    if (s.Mode == Mode.RunningIn) s.Mode = Mode.Afloat;
                    s.Ship.setTelegraph(0);
                }
                return;
            }
            GUI.enabled = s.Landed == 0 && !s.Unloading && Loads.Count > 1;
            if (GUILayout.Button("Load: " + Loads[s.Load].Name)) { SetLoad(s, (s.Load + 1) % Loads.Count); nextLook = 0; }
            GUI.enabled = true;
            GUILayout.Label("On board: " + (s.Cargo.Count - s.Landed) + " of " + s.Cargo.Count);
            GUILayout.Label(s.Status);
            if (s.Mode == Mode.Afloat || s.Mode == Mode.RunningIn)
            {
                GUI.enabled = !s.Unloading && (s.Mode == Mode.RunningIn || s.Beach != null);
                if (GUILayout.Button(s.Mode == Mode.RunningIn ? "Stop running in" : "Run up on the beach"))
                {
                    if (s.Mode == Mode.RunningIn) { s.Mode = Mode.Afloat; s.Ship.setTelegraph(0); } else RunIn(s);
                }
            }
            else if (s.Mode == Mode.Beached)
            {
                GUI.enabled = !s.Unloading;
                if (GUILayout.Button("Back off the beach")) s.Ship.setTelegraph(-1);
            }
            if (FindBow(s) != null && s.Mode != Mode.RunningIn && s.Mode != Mode.BackingOff)
            {
                GUI.enabled = !s.Unloading && s.Ship.getTelegraph() >= 0 && Mathf.Abs(s.Ship.getVelocityInKnots()) <= cMaxShipKnots.Value;
                if (GUILayout.Button(s.WantOpen ? "Close the bow" : "Open the bow")) { s.WantOpen = !s.WantOpen; nextLook = 0; }
            }
            GUI.enabled = !s.Unloading && s.Mode == Mode.Afloat && s.Landed < s.Cargo.Count && s.Beach != null;
            if (GUILayout.Button("Land automatically")) s.Auto = Auto.Watch;
            GUI.enabled = s.Unloading || CanLand(s);
            if (GUILayout.Button(s.Unloading ? "Pause landing" : s.Landed > 0 ? "Continue landing" : "Start landing")) Toggle(s);
            GUI.enabled = true;
        }
    }

    internal static class Hooks
    {
        static bool complained;
        static void Complain(string what, Exception e)
        {
            if (complained) return;
            complained = true;
            Plugin.Log.LogError(what + ": " + e);
        }

        internal static readonly FieldInfo HitTerrain = AccessTools.Field(typeof(Vessel), "_hasHitTerrain");

        public static void ThrustPrefix(Vessel __instance, out Vector3 __state)
        {
            __state = Vector3.zero;
            ShipState s;
            if (Plugin.Ships.Count == 0 || !Plugin.Ships.TryGetValue(__instance, out s) || (s.Mode == Mode.Afloat && s.Order == Plugin.NoOrder)) return;
            try { __state = __instance.transform.position; Plugin.BeforeThrust(s, __instance); }
            catch (Exception e) { s.Mode = Mode.Afloat; Plugin.StopAuto(s); Complain("Beaching failed", e); }
        }

        public static void ThrustPostfix(Vessel __instance, Vector3 __state)
        {
            ShipState s;
            if (Plugin.Ships.Count == 0 || !Plugin.Ships.TryGetValue(__instance, out s) || (s.Mode == Mode.Afloat && s.Order == Plugin.NoOrder)) return;
            try { if (!GameTime.IsPaused()) Plugin.AfterThrust(s, __instance, __state); }
            catch (Exception e) { s.Mode = Mode.Afloat; Plugin.StopAuto(s); Complain("Beaching failed", e); }
        }

        // while a vehicle swims, the plugin moves it instead of the game
        public static bool MovePrefix(LandUnit __instance)
        {
            Swim w;
            if (Plugin.Swims.Count == 0 || !Plugin.Swims.TryGetValue(__instance, out w)) return true;
            try
            {
                if (GameTime.IsPaused()) return false;
                if (__instance.IsDestroyed) { Plugin.Swims.Remove(__instance); return true; }
                if (!Plugin.Place(w, GameTime.fixedDeltaTime)) Plugin.EndSwim(w);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Swims.Remove(__instance);
                Complain("Moving a vehicle failed", e);
                return true;
            }
        }

        public static void WritePostfix(IniHandler ini, List<ObjectBase> units)
        {
            try
            {
                foreach (var u in units)
                {
                    if (u == null || string.IsNullOrEmpty(u._sectionName)) continue;
                    ShipState s; Swim w;
                    if (Plugin.Ships.TryGetValue(u, out s))
                    {
                        ini.writeValue(u._sectionName, Plugin.KeyLoad, Plugin.Loads[s.Load].Name);
                        if (s.Landed > 0) ini.writeValue(u._sectionName, Plugin.KeyLanded, s.Landed.ToString(CultureInfo.InvariantCulture));
                        if (s.Auto != Auto.Off) ini.writeValue(u._sectionName, Plugin.KeyAuto, s.Auto.ToString());
                        if (s.Mode == Mode.Beached) ini.writeValue(u._sectionName, Plugin.KeyMode, s.Heading.ToString("R", CultureInfo.InvariantCulture));
                        if (s.WantOpen && s.Doors > 0) ini.writeValue(u._sectionName, Plugin.KeyDoors, s.RampAngle.ToString("R", CultureInfo.InvariantCulture));
                    }
                    var l = u as LandUnit;
                    if (l != null && Plugin.Swims.TryGetValue(l, out w))
                    {
                        // one still on the ramp starts from the end of it in the loaded game
                        ini.writeValue(u._sectionName, Plugin.KeySwim, string.Format(CultureInfo.InvariantCulture, "{0:R}/{1:R}/{2:R}/{3:R}/{4:R}/{5:R}/{6:R}",
                            w.From._latitude, w.From._longitude, w.To._latitude, w.To._longitude, w.Fraction, w.Via._latitude, w.Via._longitude));
                    }
                }
            }
            catch (Exception e) { Complain("Saving the landing failed", e); }
        }

        public static void LoadPostfix(ObjectBase obj, string pvKey)
        {
            try
            {
                if (obj == null) return;
                var ini = Singleton<SceneCreator>.Instance.MissionIni;
                if (ini == null) return;
                if (ini.doesKeyExist(pvKey, Plugin.KeyLoad))       // a mission can also set this to choose the load
                {
                    var s = Plugin.StateOf(obj);
                    string name = ini.readValue(pvKey, Plugin.KeyLoad, "", false).Trim();
                    int i = s == null ? -1 : Plugin.Loads.FindIndex(x => x.Name == name);
                    if (i >= 0) { Plugin.SetLoad(s, i); s.LoadGiven = true; }
                    else Plugin.Log.LogWarning("Load '" + name + "' is not available");
                }
                if (ini.doesKeyExist(pvKey, Plugin.KeyMode))
                {
                    float h;
                    var s = Plugin.StateOf(obj);
                    if (s != null && float.TryParse(ini.readValue(pvKey, Plugin.KeyMode, "0", false), NumberStyles.Float, CultureInfo.InvariantCulture, out h)) { s.Heading = h; s.Mode = Mode.Beached; }
                }
                if (ini.doesKeyExist(pvKey, Plugin.KeyAuto))
                {
                    var s = Plugin.StateOf(obj);
                    string v = ini.readValue(pvKey, Plugin.KeyAuto, "", false).Trim().ToLowerInvariant();
                    if (s != null)
                    {
                        // a ship saved on her way in looks for the beach again
                        s.Auto = v == "true" || v == "watch" || v == "close" ? Auto.Watch : v == "land" ? Auto.Land : v == "leave" ? Auto.Leave : Auto.Done;
                        if (s.Auto == Auto.Land) s.Order = 0;
                        if (s.Auto == Auto.Leave) s.Heading = obj.transform.eulerAngles.y;
                    }
                }
                if (ini.doesKeyExist(pvKey, Plugin.KeyDoors))
                {
                    float g;
                    var s = Plugin.StateOf(obj);
                    if (s != null && float.TryParse(ini.readValue(pvKey, Plugin.KeyDoors, "9", false), NumberStyles.Float, CultureInfo.InvariantCulture, out g))
                    {
                        s.RampAngle = Mathf.Clamp(g, -6f, 18f);
                        s.WantOpen = true; s.Doors = s.Ramp = 1f;
                        s.Repose = true;         // on the next frame, when the model is certainly there
                    }
                }
                if (ini.doesKeyExist(pvKey, Plugin.KeyLanded))
                {
                    int n;
                    var s = Plugin.StateOf(obj);
                    if (s != null && int.TryParse(ini.readValue(pvKey, Plugin.KeyLanded, "0", false), out n)) s.Landed = Mathf.Clamp(n, 0, s.Cargo.Count);
                }
                var l = obj as LandUnit;
                if (l != null && ini.doesKeyExist(pvKey, Plugin.KeySwim))
                {
                    var a = ini.readValue(pvKey, Plugin.KeySwim, "", false).Split('/');
                    if (a.Length != 5 && a.Length != 7) return;     // 5: saved by 0.2
                    var c = CultureInfo.InvariantCulture;
                    double la = double.Parse(a[0], c), lo = double.Parse(a[1], c), tla = double.Parse(a[2], c), tlo = double.Parse(a[3], c);
                    Plugin.StartSwim(new Swim {
                        Unit = l,
                        From = new GeoPosition(la, lo, 0),
                        Via = a.Length == 7 ? new GeoPosition(double.Parse(a[5], c), double.Parse(a[6], c), 0) : new GeoPosition((la + tla) / 2, (lo + tlo) / 2, 0),
                        To = new GeoPosition(tla, tlo, 0),
                        Fraction = float.Parse(a[4], c) });
                }
            }
            catch (Exception e) { Complain("Loading the landing failed", e); }
        }
    }
}
