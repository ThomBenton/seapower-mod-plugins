// Strf 90 Dismount - BepInEx 5 plugin for Sea Power 0.9.3 (own code, written against the game's Seapower-Scripts.dll)
// The Strf 9040B carries a squad of seven (swe_skgr7), the Strf 9040C a squad of six (swe_skgr6), soldiers of about 2000. In missions
// from 2025 on they carry the soldiers of 2025 instead (swe_skgr7_25, swe_skgr6_25; 0.3.0). On the order the vehicle stops,
// opens its rear door (hinged on the starboard edge), the men climb out one after another over the sill and run to their places
// behind the vehicle; then the door shuts and the vehicle can drive on. The squad is an ordinary land unit under the player's orders.
// Built on the ways of the Helicopter Troop Landing plugin (Walker, Figures, save keys), as a plugin of its own so the two never meet.
// Saved with the game: StrfDismount_Troops (men still inside, 0 = empty) and StrfDismount_Auto. A mission can set either in the unit's
// section: StrfDismount_Auto=True dismounts at the last waypoint (or at once, if the vehicle has none); StrfDismount_Troops=0 starts empty.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using SeaPower;

namespace StrfDismount
{
    internal enum St { Idle, Stopping, Opening, Out, Closing }

    // the door and the way out of one type, metres in the vehicle's frame (x to starboard, y above the ground it stands on, z ahead)
    internal class Spec
    {
        public string Squad; public int Men;
        public string Door = "strf_reardoor"; public Vector3 Axis; public float Turn = -100f, Seconds = 2.2f;
        public Vector3 In, Edge, Step;       // inside the troop compartment, on the sill, first step on the ground
        public float[] Files = { -0.22f, 0.22f };
        public Vector2[] Spots;              // where the squad may gather (x to starboard, y ahead), first good one is used
        static readonly Vector2[] spots = { new Vector2(0, -16), new Vector2(-9, -14), new Vector2(9, -14), new Vector2(-13, -4), new Vector2(13, -4), new Vector2(0, -26) };
        // door cut and hinge: Documents\Sea Power\Strf 90\door\door_cut.py (door_b.json, door_c.json)
        internal static readonly Spec B = new Spec
        {
            Squad = "swe_skgr7", Men = 7, Axis = new Vector3(0f, 0.974292f, -0.225289f),
            In = new Vector3(0.275f, 0.45f, -1.70f), Edge = new Vector3(0.275f, 0.42f, -3.08f), Step = new Vector3(0.275f, 0f, -3.85f), Spots = spots
        };
        internal static readonly Spec C = new Spec
        {
            Squad = "swe_skgr6", Men = 6, Axis = new Vector3(0f, 0.992500f, -0.122246f),
            In = new Vector3(0.24f, 0.65f, -1.70f), Edge = new Vector3(0.24f, 0.62f, -3.05f), Step = new Vector3(0.24f, 0f, -3.85f), Spots = spots
        };
        internal static Spec Of(string id) { return id == "swe_strf9040b" ? B : id == "swe_strf9040c" ? C : null; }
    }

    internal class Hinge { public Transform T; public Quaternion Shut; }

    internal class Ifv
    {
        public LandUnit V; public Spec S;
        public int Troops; public bool Seeded, Auto, AutoDone;
        public St Phase; public double Since; public float DoorAt;
        public Hinge[] Doors;
        public readonly List<Walker> Walkers = new List<Walker>();
        public string Status = "";
        public LandUnit Squad;
    }

    internal class Walker
    {
        public LandUnit Unit; public Transform T, Car;
        public readonly List<Transform> Far = new List<Transform>();
        public Vector3 RestPos, Scale; public Quaternion RestRot;
        public Vector3 InLocal, EdgeLocal, StepLocal, In, Edge, Step, Face;
        public Figures Men; public int No;
        public float Delay, Gone;
        public bool Started, Done;
    }

    [BepInPlugin(Id, "Strf 90 Dismount", "0.3.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Id = "se.thomas.strfdismount";
        internal const float M = 67.2f;                 // metres per game unit
        internal const string KeyTroops = "StrfDismount_Troops", KeyAuto = "StrfDismount_Auto";
        internal static ManualLogSource Log;
        internal static readonly Dictionary<LandUnit, Ifv> Cars = new Dictionary<LandUnit, Ifv>();
        static ConfigEntry<float> cRun, cInterval;
        static ConfigEntry<KeyboardShortcut> cKey;
        static double nextScan;
        Ifv shown;
        Rect window = new Rect(20, 380, 280, 10);
        bool guiBroken;
        static bool broken;

        internal static ConfigEntry<bool> cShellFix, cDiag;
        void Awake()
        {
            Log = Logger;
            if (AppDomain.CurrentDomain.GetData(Id) != null) { broken = guiBroken = true; Log.LogInfo("Already running from another mod, this copy stays off."); return; }
            AppDomain.CurrentDomain.SetData(Id, "running");
            cRun = Config.Bind("Troops", "RunMetresPerSecond", 2.6f, "How fast the men run from the vehicle.");
            cInterval = Config.Bind("Troops", "SecondsBetweenMen", 0.9f, "Time between two men in the door.");
            cShellFix = Config.Bind("Fixes", "LandUnitShellsPassOtherShells", true, "Shells, rockets and bullets fired by land units get no collider of their own, so no other round can hit them in flight. Without this, a squad's Grg m/86 round hit another round 15 m out and burst next to the squad.");
            cDiag = Config.Bind("Debug", "Diagnostics", false, "Write the hit, burst, pass and collision diagnostics to LogOutput.log.");
            cKey = Config.Bind("Controls", "DismountKey", new KeyboardShortcut(KeyCode.L, KeyCode.LeftControl), "Same as the button of the panel (the Helicopter Troop Landing plugin uses the same key only for its helicopters).");
            var h = new Harmony(Id);
            Patch(h, AccessTools.Method(typeof(LandUnit), "OnFixedUpdate"), nameof(Hooks.SquadPostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "WriteUnitData"), nameof(Hooks.WritePostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "LoadAdditionalUnitData"), nameof(Hooks.LoadPostfix));
            // 0.2.0: shells fired by land units no longer collide with other shells (see ShellFix)
            var mv = AccessTools.Method(typeof(Projectile), "MoveProjectile");
            if (mv != null && cShellFix.Value) h.Patch(mv, new HarmonyMethod(typeof(ShellFix), nameof(ShellFix.Pre)));
            Diag.On = cDiag.Value;
            if (Diag.On) PatchDiag(h);
            Log.LogInfo("Strf 90 Dismount 0.3.0 loaded: swe_strf9040b (7 men), swe_strf9040c (6 men); land-unit shells pass other shells: " + (mv != null && cShellFix.Value) + "; diagnostics " + (Diag.On ? "ON" : "off"));
        }

        // the 0.1.x diagnostics (LogOutput.log): hits on squads, bursts, shell passes and collisions. Off unless Diagnostics=true.
        static void PatchDiag(Harmony h)
        {
            var hit = AccessTools.Method(typeof(Blastzone), "OnHitUnit");
            if (hit != null) h.Patch(hit, new HarmonyMethod(typeof(Diag), nameof(Diag.Pre)), new HarmonyMethod(typeof(Diag), nameof(Diag.Post)));
            var boom = AccessTools.Method(typeof(Blastzone), "CreateExplosion");
            if (boom != null) h.Patch(boom, new HarmonyMethod(typeof(Diag), nameof(Diag.Boom)));
            var move = AccessTools.Method(typeof(Projectile), "MoveProjectile");
            if (move != null) h.Patch(move, postfix: new HarmonyMethod(typeof(Diag), nameof(Diag.Pass)));
            var pc = AccessTools.Method(typeof(Projectile), "ProcessCollision");
            if (pc != null) h.Patch(pc, new HarmonyMethod(typeof(Diag), nameof(Diag.Coll)));
        }

        static void Patch(Harmony h, MethodInfo m, string post)
        {
            if (m == null) { Log.LogError("Game function for " + post + " not found (new game version?)"); return; }
            h.Patch(m, null, new HarmonyMethod(typeof(Hooks), post));
        }

        internal static Ifv StateOf(ObjectBase o)
        {
            var v = o as LandUnit;
            if (v == null || v._obp == null || v._obp._objectIniName == null) return null;
            Ifv s;
            if (Cars.TryGetValue(v, out s)) return s;
            var spec = Spec.Of(v._obp._objectIniName);
            if (spec == null) return null;
            s = new Ifv { V = v, S = spec, Troops = spec.Men };
            Cars[v] = s;
            return s;
        }

        static bool InMission()
        {
            return Singleton<SceneCreator>.InstanceExists() && Singleton<ObjectsManager>.InstanceExists()
                && Singleton<RenderPosition>.InstanceExists() && Singleton<SceneCreator>.Instance.IsLoadingDone;
        }

        static void Scan()
        {
            double now = GameTime.missionElapsedTime;
            if (now >= nextScan - 10 && now < nextScan) return;
            nextScan = now + 1;
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects)
            {
                if (Diag.On) Diag.Describe(o as LandUnit);
                Figures.Of(o as LandUnit);
                var s = o == null || o.IsDestroyed ? null : StateOf(o);
                if (s == null) continue;
                if (!s.Seeded) { s.Seeded = true; Log.LogInfo(o.getUIDAndDisplayName() + ": " + s.Troops + " men inside" + (s.Auto ? ", dismounts at its last waypoint" : "")); }
                // by itself: once at the end of its waypoints (a mission key)
                if (s.Auto && !s.AutoDone && s.Phase == St.Idle && now > 3 && s.Troops > 0 && !s.V.HasWaypoints() && Mathf.Abs(s.V.getVelocityInKnots()) < 0.5f)
                {
                    s.AutoDone = true;
                    Order(s);
                }
            }
        }

        void Update()
        {
            if (broken) return;
            try
            {
                if (!InMission()) { shown = null; Prune(); return; }
                var sel = Singleton<RenderPosition>.Instance.getSelectedObject();
                var st = sel != null && sel.IsPlayerUnit ? StateOf(sel) : null;
                if (st != null) shown = st; else if (sel != null) shown = null;
                if (shown != null && (shown.V == null || shown.V.IsDestroyed)) shown = null;
                if (shown != null && cKey.Value.IsDown()) Order(shown);
                if (GameTime.IsPaused()) return;
                Scan();
                foreach (var s in Cars.Values) if (s.V != null && s.Phase != St.Idle) Step(s);
            }
            catch (Exception e) { broken = true; Log.LogError("Stopped after an error: " + e); }
        }

        void LateUpdate()
        {
            if (broken || GameTime.IsPaused()) return;
            try
            {
                float dt = GameTime.deltaTime;
                foreach (var s in Cars.Values)
                {
                    if (s.V != null) Doors(s, dt);
                    if (s.Walkers.Count > 0) Walk(s, dt);
                }
                Figures.March(dt);
            }
            catch (Exception e) { broken = true; Log.LogError("Stopped after an error: " + e); }
        }

        static void Prune()
        {
            foreach (var k in new List<LandUnit>(Cars.Keys)) if (k == null) Cars.Remove(k);
            Figures.Prune();
        }

        // ---------------------------------------------------------------- the order
        static void Order(Ifv s)
        {
            if (s.Phase != St.Idle || s.Troops <= 0 || s.V.IsDestroyed) return;
            s.Phase = St.Stopping; s.Since = GameTime.missionElapsedTime; s.Status = "Stopping to dismount.";
            s.V.RemoveWaypoints();
            s.V.setTelegraph(0);
            Log.LogInfo("Dismount ordered: " + s.V.getUIDAndDisplayName() + ", " + s.Troops + " men inside");
        }

        static void Step(Ifv s)
        {
            var v = s.V;
            if (v.IsDestroyed) { s.Phase = St.Idle; s.Troops = 0; s.Status = ""; return; }
            double t = GameTime.missionElapsedTime - s.Since;
            switch (s.Phase)
            {
                case St.Stopping:
                    if (v.HasWaypoints()) v.RemoveWaypoints();
                    if (Mathf.Abs(v.getVelocityInKnots()) > 0.3f && t < 25) return;
                    v._isMobileAndCanMove = false;
                    s.Phase = St.Opening; s.Since = GameTime.missionElapsedTime; s.Status = "Rear door opening.";
                    return;
                case St.Opening:
                    if (s.DoorAt < 1f) return;
                    if (!Unload(s)) { s.Phase = St.Closing; s.Since = GameTime.missionElapsedTime; }
                    else { s.Phase = St.Out; s.Status = "The squad is getting out."; }
                    return;
                case St.Out:
                    if (s.Walkers.Count > 0 && t < 90) return;
                    s.Phase = St.Closing; s.Since = GameTime.missionElapsedTime;
                    return;
                case St.Closing:
                    if (s.DoorAt > 0f) return;
                    v._isMobileAndCanMove = true;
                    s.Phase = St.Idle;
                    if (s.Status.StartsWith("The squad", StringComparison.Ordinal)) s.Status = "";
                    Log.LogInfo(v.getUIDAndDisplayName() + ": rear door shut, ready to drive on");
                    return;
            }
        }

        static void Doors(Ifv s, float dt)
        {
            float want = s.Phase == St.Opening || s.Phase == St.Out ? 1 : 0;
            if (s.DoorAt == want) return;
            if (s.Doors == null)
            {
                // the game names a part after its mesh and makes one object for each level of detail; a part whose parent already turns is left alone
                var list = new List<Transform>();
                foreach (var t in s.V.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith(s.S.Door, StringComparison.Ordinal)) list.Add(t);
                var all = new List<Hinge>();
                foreach (var t in list)
                {
                    bool child = false;
                    for (var p = t.parent; p != null && p != s.V.transform; p = p.parent) if (list.Contains(p)) child = true;
                    if (!child) all.Add(new Hinge { T = t, Shut = t.localRotation });
                }
                s.Doors = all.ToArray();
                Log.LogInfo(s.V.getUIDAndDisplayName() + ": " + s.Doors.Length + " door parts");
            }
            s.DoorAt = s.Doors.Length == 0 ? want : Mathf.MoveTowards(s.DoorAt, want, dt / s.S.Seconds);
            float k = Mathf.SmoothStep(0, 1, s.DoorAt);
            foreach (var d in s.Doors) if (d.T != null) d.T.localRotation = d.Shut * Quaternion.AngleAxis(s.S.Turn * k, s.S.Axis);
        }

        // the men of the mission's year: from 2025 the soldiers of 2025, where their files are in a mod that is switched on
        static string SquadOf(Spec sp)
        {
            string late = sp.Squad + "_25";
            return MissionYear() >= 2025 && Has("land_units/" + late + ".ini") && Has(Figures.DataOf(late)) ? late : sp.Squad;
        }

        static bool Has(string file) { try { var p = Singleton<FileManager>.Instance.GetFile(file); return !string.IsNullOrEmpty(p) && File.Exists(p); } catch (Exception) { return false; } }

        // the year of the mission, from its own file ("Date=2025,6,14" under [Environment]); 0 if it can't be read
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

        // the squad comes into being behind the vehicle; its men are hidden and walk out to their places one after another
        static bool Unload(Ifv s)
        {
            var v = s.V; var sp = s.S;
            Vector3 c = v.transform.position; c.y = 0;
            Vector3 right = Flat(v.transform.right).normalized, ahead = Flat(v.transform.forward).normalized;
            GeoPosition at = default(GeoPosition); bool ok = false; Vector2 spot = Vector2.zero;
            foreach (var q in sp.Spots)
            {
                Vector3 p = c + (right * q.x + ahead * q.y) / M, half = c + (right * q.x + ahead * q.y) * 0.5f / M;
                if (HeightM(Geo(p)) < 1.0f || HeightM(Geo(half)) < 1.0f) continue;
                at = Geo(p); ok = true; spot = q; break;
            }
            if (!ok) { s.Status = "No dry ground behind the vehicle to get out on."; Log.LogInfo(v.getUIDAndDisplayName() + ": " + s.Status); return false; }
            at._height = 0;
            string squadId = SquadOf(sp);
            var om = Singleton<ObjectsManager>.Instance;
            LandUnit u = om.createLandUnit("Variant1", "Default", squadId, om._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, at, 0, Vector3.zero, v._taskforce, "", "", true);
            if (u == null) { s.Status = "The game could not create " + squadId + ". See LogOutput.log."; Log.LogError("createLandUnit returned nothing for " + squadId); return false; }
            int men = s.Troops; s.Troops = 0; s.Squad = u;
            u._performAutoFlatten = false;
            if (v._crew != null && u._crew != null) u._crew.SetCrewSkill(v._crew.OverallSkill);
            Vector3 away = Flat(u.transform.position - v.transform.position);
            u.transform.rotation = Quaternion.LookRotation(away.sqrMagnitude > 1e-10f ? away.normalized : -ahead, Vector3.up);
            u._isMobileAndCanMove = false;
            s.Walkers.Clear();
            var found = new Dictionary<string, Transform>();
            foreach (var t in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
            var squad = new List<Transform>();
            for (int i = 1; i <= 12; i++) { Transform t; if (found.TryGetValue(Figures.PrefixOf(squadId) + i, out t)) squad.Add(t); }
            // the men nearest the vehicle's door get out last, so nobody runs through another
            var order = new List<Transform>(squad);
            Vector3 door = v.transform.TransformPoint(sp.Step / 68f);
            order.Sort((p, q) => Flat(q.position - door).sqrMagnitude.CompareTo(Flat(p.position - door).sqrMagnitude));
            var figures = Figures.Of(u);
            if (figures != null) figures.Busy = true;
            foreach (var t in squad)
            {
                int k = order.IndexOf(t);
                float file = sp.Files[k % sp.Files.Length];
                var w = new Walker
                {
                    Unit = u, T = t, Car = v.transform, RestPos = t.localPosition, RestRot = t.localRotation, Scale = t.localScale, Delay = 0.2f + k * cInterval.Value,
                    InLocal = sp.In + new Vector3(file, 0, 0), EdgeLocal = sp.Edge + new Vector3(file, 0, 0), StepLocal = sp.Step + new Vector3(file * 1.5f, 0, 0)
                };
                foreach (var lod in new[] { "_lod1", "_lod2" }) { Transform q; if (found.TryGetValue(t.name + lod, out q)) w.Far.Add(q); }
                if (figures != null) { w.Men = figures; w.No = figures.Number(t); if (w.No < 0) w.Men = null; }
                s.Walkers.Add(w);
                t.localScale = Vector3.zero;
                Same(w);
            }
            if (s.Walkers.Count == 0) u._isMobileAndCanMove = true;
            Log.LogInfo(v.getUIDAndDisplayName() + ": " + men + " men out (" + squadId + ") to " + Text(at) + string.Format(CultureInfo.InvariantCulture, " ({0:0} m to starboard, {1:0} m ahead), {2} figures", spot.x, spot.y, s.Walkers.Count));
            return true;
        }

        static void Walk(Ifv s, float dt)
        {
            bool all = true; LandUnit u = null;
            foreach (var w in s.Walkers)
            {
                if (w.Unit == null || w.T == null) continue;
                u = w.Unit;
                if (u.IsDestroyed) { w.Done = true; if (w.Men != null) { w.Men.Show(w.No, -1); w.Men.Busy = false; } w.T.localScale = w.Scale; Same(w); continue; }
                if (w.Done) continue;
                all = false;
                if ((w.Delay -= dt) > 0) continue;
                if (!w.Started)
                {
                    w.Started = true;
                    if (w.Car == null) { Finish(w); continue; }
                    w.In = w.Car.TransformPoint(w.InLocal / 68f); w.Edge = w.Car.TransformPoint(w.EdgeLocal / 68f); w.Step = w.Car.TransformPoint(w.StepLocal / 68f);
                    w.Face = Flat(w.Edge - w.In).normalized;
                    w.T.localScale = w.Scale;
                }
                Vector3 goal = w.T.parent.TransformPoint(w.RestPos), p, dir;
                float sill = (w.Edge - w.In).magnitude * M, first = sill + (w.Step - w.Edge).magnitude * M, second = Flat(goal - w.Step).magnitude * M;
                w.Gone += cRun.Value * (w.Gone < sill ? 0.55f : 1f) * dt;
                float bent = 0;
                if (w.Gone < sill) { p = Vector3.Lerp(w.In, w.Edge, w.Gone / sill); dir = Flat(w.Edge - w.In); bent = 1; }   // stooping through the compartment
                else if (w.Gone < first)
                {
                    float k = (w.Gone - sill) / (first - sill);                 // a step down from the sill
                    p = Vector3.Lerp(w.Edge, w.Step, k); p.y = Mathf.Lerp(w.Edge.y, Ground(w.Step), k * k);
                    dir = Flat(w.Step - w.Edge); bent = 1 - Mathf.SmoothStep(0, 1, k);
                }
                else if (w.Gone < first + second) { p = Vector3.Lerp(w.Step, goal, (w.Gone - first) / Mathf.Max(0.01f, second)); p.y = Ground(p); dir = Flat(goal - w.Step); }
                else { Finish(w); continue; }
                w.T.position = p;
                if (dir.sqrMagnitude > 1e-12f) w.Face = Vector3.RotateTowards(w.Face, dir.normalized, 5f * dt, 0f);
                if (w.Men != null)
                {
                    w.Men.Show(w.No, w.Gone < sill + 0.3f * (first - sill) ? w.Men.Door(Mathf.Min(w.Gone, sill)) : w.Gone < first ? w.Men.Jump : w.Men.Run(w.Gone - first + w.No * 0.7f));
                    w.T.localScale = w.Scale * w.Men.Tall(w.No);
                    bent = 0;
                }
                else w.T.localScale = Vector3.Scale(w.Scale, new Vector3(1, 1 - 0.22f * bent, 1));
                Quaternion q = Quaternion.LookRotation(w.Face.sqrMagnitude > 0.01f ? w.Face : u.transform.forward, Vector3.up) * Quaternion.Euler(40f * bent, 0, 0);
                w.T.rotation = Quaternion.Slerp(w.T.parent.rotation * w.RestRot, q, Mathf.Clamp01((first + second - w.Gone) / 1.5f));
                Same(w);
            }
            if (!all) return;
            foreach (var w in s.Walkers) if (w.Men != null) w.Men.Busy = false;
            s.Walkers.Clear();
            if (u != null)
            {
                u._isMobileAndCanMove = true;
                if (!u.IsDestroyed) Log.LogInfo(u.getUIDAndDisplayName() + " is ready for orders.");
            }
        }

        static void Finish(Walker w) { w.Done = true; if (w.Men != null) w.Men.Show(w.No, -1); w.T.localPosition = w.RestPos; var at = w.T.position; at.y = Ground(at); w.T.position = at; w.T.localRotation = w.RestRot; w.T.localScale = w.Scale; Same(w); }
        static void Same(Walker w) { foreach (var q in w.Far) if (q != null) { q.localPosition = w.T.localPosition; q.localRotation = w.T.localRotation; q.localScale = w.T.localScale; } }

        internal static float Ground(Vector3 p) { return HeightM(Geo(p)) / M; }
        internal static GeoPosition Geo(Vector3 p) { return Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile); }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static float HeightM(GeoPosition g) { return TerrainUtils.GetRealHeightInMetersAt(g); }
        static string Text(GeoPosition g) { return string.Format(CultureInfo.InvariantCulture, "{0:0.00000},{1:0.00000}", g._latitude, g._longitude); }

        // ---------------------------------------------------------------- panel
        void OnGUI()
        {
            if (guiBroken || shown == null || shown.V == null) return;
            try
            {
                float k = Mathf.Max(1f, Screen.height / 1080f);
                var old = GUI.matrix;
                GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
                window.x = Mathf.Clamp(window.x, 0, Screen.width / k - 100);
                window.y = Mathf.Clamp(window.y, 0, Screen.height / k - 60);
                window = GUILayout.Window(0x53393044, window, Draw, "Dismount", GUILayout.Width(280));
                GUI.matrix = old;
            }
            catch (Exception e)
            {
                if (e is ExitGUIException) throw;
                guiBroken = true;
                Log.LogError("Panel switched off after an error (the key still works): " + e);
            }
        }

        void Draw(int id)
        {
            var s = shown;
            if (s == null || s.V == null) return;
            GUILayout.Label(s.V.DisplayNameFull);
            GUILayout.Label("Men inside: " + s.Troops + (s.Troops > 0 ? " (" + (s.S.Men == 7 ? "Skyttegrupp of seven" : "Skyttegrupp of six") + ")" : ""));
            if (s.Status.Length > 0) GUILayout.Label(s.Status);
            GUI.enabled = s.Phase == St.Idle && s.Troops > 0;
            if (GUILayout.Button(s.Phase == St.Idle ? "Dismount the squad" : "Dismounting...")) Order(s);
            GUI.enabled = true;
            GUI.DragWindow();
        }
    }

    // the men of one squad: the game only knows fixed models; here a man's mesh is changed for the next picture of a run as he moves
    // (swe_skgr_run.bin, written by squad/build_swe.py), and changed back to his standing or kneeling one when he stops.
    internal class Figures
    {
        static readonly string[] Units = { "swe_skgr7", "swe_skgr6", "swe_skgr7_25", "swe_skgr6_25" };
        static string Asset(string id) { return id.EndsWith("_25", StringComparison.Ordinal) ? "swe_skgr25" : "swe_skgr"; }
        internal static string PrefixOf(string id) { return Asset(id) + "_man"; }
        internal static string DataOf(string id) { return "assets/" + Asset(id) + "/models/" + Asset(id) + "_run.bin"; }
        const int Max = 12;
        class Kind { public Vector2[] UV; public int[][] Tris; public Vector3[][] P, N; public Mesh[][] M; public int[] FarV; public Vector2[] FarUV; }
        class Pics { public Kind[] Kinds; public int[] ManKind; public float[] ManTall; public int Runs; public float Cycle = 1.8f; }   // the pictures of one kind of soldier
        static readonly Dictionary<string, Pics> read = new Dictionary<string, Pics>();      // null: looked for and not found
        static readonly Dictionary<LandUnit, Figures> all = new Dictionary<LandUnit, Figures>();

        LandUnit unit;
        Pics pics;
        readonly Transform[] man = new Transform[Max];
        readonly MeshFilter[][] filter = new MeshFilter[Max][];
        readonly Mesh[][] rest = new Mesh[Max][];
        readonly List<KeyValuePair<MeshFilter, Mesh>>[] arms = new List<KeyValuePair<MeshFilter, Mesh>>[Max];   // Grg and ksp are parts of their own; in the run they belong to the picture
        readonly int[] pose = new int[Max];
        readonly Vector3[] scale = new Vector3[Max];
        float way;
        bool marching, level, stood, stale;                           // 0.2.1: levels for the distance, as in the shared Troop Landing plugin 0.7.8
        Vector3 at; int idle;
        readonly List<MeshRenderer> whole = new List<MeshRenderer>();   // the squad as one or two meshes, for the greatest distance
        public bool Busy;

        internal int Jump { get { return pics.Runs + 2; } }
        internal int Door(float gone) { return pics.Runs + (gone % 0.74f < 0.37f ? 0 : 1); }
        internal int Run(float metres) { return (int)(Mathf.Repeat(metres / pics.Cycle, 1f) * pics.Runs) % pics.Runs; }
        internal float Tall(int i) { return i < pics.ManTall.Length ? pics.ManTall[i] : 1f; }
        internal int Number(Transform t) { return Array.IndexOf(man, t); }

        internal static Figures Of(LandUnit u)
        {
            if (u == null || u.IsDestroyed || u._obp == null || Array.IndexOf(Units, u._obp._objectIniName) < 0) return null;
            Figures f;
            if (all.TryGetValue(u, out f)) return f;
            string id = u._obp._objectIniName;
            var set = Load(DataOf(id));
            if (set == null) return null;
            var found = new Dictionary<string, Transform>();
            foreach (var t in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
            f = new Figures { unit = u, pics = set };
            for (int i = 0; i < Max; i++)
            {
                Transform t, q, q2, w;
                f.pose[i] = -1;
                f.arms[i] = new List<KeyValuePair<MeshFilter, Mesh>>();
                if (i >= set.ManKind.Length || !found.TryGetValue(PrefixOf(id) + (i + 1), out t)) continue;
                found.TryGetValue(t.name + "_lod1", out q);
                found.TryGetValue(t.name + "_lod2", out q2);
                if (found.TryGetValue(t.name + "_lod3", out w) && w.GetComponent<MeshRenderer>() != null) { f.whole.Add(w.GetComponent<MeshRenderer>()); f.whole[f.whole.Count - 1].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                f.man[i] = t; f.scale[i] = t.localScale;
                f.filter[i] = new[] { t.GetComponent<MeshFilter>(), q == null ? null : q.GetComponent<MeshFilter>(), q2 == null ? null : q2.GetComponent<MeshFilter>() };
                f.rest[i] = Array.ConvertAll(f.filter[i], x => x == null ? null : x.sharedMesh);
                foreach (var a in new[] { t, q })
                    if (a != null) foreach (var x in a.GetComponentsInChildren<MeshFilter>(true)) if (x.transform != a) f.arms[i].Add(new KeyValuePair<MeshFilter, Mesh>(x, x.sharedMesh));
            }
            all[u] = f;
            return f;
        }

        internal void Show(int i, int p)
        {
            if (i < 0 || i >= Max || pose[i] == p || filter[i] == null) return;
            if ((pose[i] < 0) != (p < 0)) foreach (var a in arms[i]) if (a.Key != null) a.Key.sharedMesh = p < 0 ? a.Value : null;
            pose[i] = p;
            for (int l = 0; l < 3; l++) if (filter[i][l] != null) filter[i][l].sharedMesh = p < 0 ? rest[i][l] : Picture(pics.Kinds[pics.ManKind[i]], l, p) ?? rest[i][l];
        }

        // a group of men on one collision box topples; the squad stays level on the ground under its middle and every man stands where he is
        internal static void Level(LandUnit u)
        {
            Figures f;
            if (all.Count == 0 || !all.TryGetValue(u, out f) || u.IsDestroyed || !u._isMobile) return;
            var body = u.RigidBody;
            if (body != null && !body.isKinematic) body.isKinematic = true;
            var t = u.transform;
            var p = t.position;
            // standing where it was put: looked at again twice a second only
            if (f.level && (p - f.at).sqrMagnitude < 1e-8f && ++f.idle % 25 != 0) return;
            p.y = Plugin.Ground(p) + u._groundOffset;
            t.position = p;
            t.rotation = Quaternion.Euler(0, t.eulerAngles.y, 0);
            f.at = p;
            f.level = true;
        }

        void Stand()
        {
            for (int i = 0; i < Max; i++)
            {
                if (man[i] == null) continue;
                var p = man[i].position; p.y = Plugin.Ground(p); man[i].position = p;
                for (int l = 1; l < 3; l++) if (filter[i][l] != null) filter[i][l].transform.localPosition = man[i].localPosition;
            }
        }

        // is one of the three levels with single men being drawn? (further away the squad is one mesh or nothing)
        bool Single()
        {
            if (filter[0] == null || whole.Count == 0) return true;
            for (int l = 0; l < 3; l++) if (filter[0][l] != null && filter[0][l].gameObject.activeInHierarchy) return true;
            return false;
        }

        internal static void March(float dt)
        {
            foreach (var f in all.Values)
            {
                if (f.unit == null) continue;
                foreach (var w in f.whole) if (w != null && w.enabled == f.Busy) w.enabled = !f.Busy;
                if (f.Busy) continue;
                float v = f.unit.IsDestroyed ? 0 : Mathf.Abs(f.unit.getVelocityInKnots()) * 0.514444f;
                bool go = v > 0.15f;
                if (!go && !f.marching && !f.stale) { if (f.level && !f.stood && !f.unit.IsDestroyed) { f.Stand(); f.stood = true; } continue; }
                f.marching = go;
                f.way += v * dt;
                if (!f.Single()) { f.stale = true; continue; }            // brought up to date when it is close enough again
                f.stale = false;
                for (int i = 0; i < Max; i++)
                {
                    if (f.man[i] == null) continue;
                    f.Show(i, go ? f.Run(f.way + i * 0.7f) : -1);
                    f.man[i].localScale = go ? f.scale[i] * f.Tall(i) : f.scale[i];
                    for (int l = 1; l < 3; l++) if (f.filter[i][l] != null) f.filter[i][l].transform.localScale = f.man[i].localScale;
                }
                if (f.level && !f.unit.IsDestroyed) { f.Stand(); f.stood = !go; }
            }
        }

        internal static void Prune()
        {
            if (all.Count == 0) return;
            foreach (var k in new List<LandUnit>(all.Keys)) if (k == null) all.Remove(k);
        }

        static Mesh Picture(Kind k, int lod, int p)
        {
            var m = k.M[lod][p];
            if (m != null) return m;
            if (lod == 2 && k.FarV == null) return null;
            m = new Mesh { name = "swe_skgr_pose" + p, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (lod == 2)
            {
                int n = k.FarV.Length; var v = new Vector3[n]; var o = new Vector3[n]; var t = new int[n];
                for (int i = 0; i < n; i++) { v[i] = k.P[p][k.FarV[i]]; o[i] = k.N[p][k.FarV[i]]; t[i] = i; }
                m.vertices = v; m.normals = o; m.uv = k.FarUV; m.triangles = t;
            }
            else { m.vertices = k.P[p]; m.normals = k.N[p]; m.uv = k.UV; m.triangles = k.Tris[lod]; }
            m.RecalculateBounds(); m.RecalculateTangents();
            return k.M[lod][p] = m;
        }

        static Pics Load(string data)
        {
            Pics got;
            if (read.TryGetValue(data, out got)) return got;
            read[data] = null;
            got = new Pics();
            string path = null;
            try { path = Singleton<FileManager>.Instance.GetFile(data); } catch (Exception) { }
            foreach (var mod in new[] { "swe_ground_units/", "swe_armed_forces/" })
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) path = Path.Combine(Application.streamingAssetsPath, mod + data);
            if (!File.Exists(path)) { Plugin.Log.LogWarning(data + " not found, the men move without running."); return null; }
            try
            {
                using (var b = new BinaryReader(new MemoryStream(File.ReadAllBytes(path))))
                {
                    if (b.ReadInt32() != 0x32525153) throw new Exception("wrong file");
                    int men = b.ReadInt32(), nk = b.ReadInt32(); got.Runs = b.ReadInt32(); int np = b.ReadInt32(); got.Cycle = b.ReadSingle();
                    got.ManKind = new int[men]; got.ManTall = new float[men];
                    for (int i = 0; i < men; i++) { got.ManKind[i] = b.ReadInt32(); got.ManTall[i] = b.ReadSingle(); }
                    var list = new Kind[nk];
                    for (int j = 0; j < nk; j++)
                    {
                        int nv = b.ReadInt32(), a = b.ReadInt32(), c = b.ReadInt32();
                        var k = new Kind { UV = new Vector2[nv], Tris = new[] { new int[a], new int[c] }, P = new Vector3[np][], N = new Vector3[np][], M = new[] { new Mesh[np], new Mesh[np], new Mesh[np] } };
                        for (int i = 0; i < nv; i++) k.UV[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
                        foreach (var t in k.Tris) for (int i = 0; i < t.Length; i++) t[i] = b.ReadUInt16();
                        for (int p = 0; p < np; p++)
                        {
                            k.P[p] = new Vector3[nv]; k.N[p] = new Vector3[nv];
                            for (int i = 0; i < nv; i++) k.P[p][i] = new Vector3(b.ReadInt16(), b.ReadInt16(), b.ReadInt16()) * (0.0001f / 68f);
                            for (int i = 0; i < nv; i++) k.N[p][i] = new Vector3(b.ReadSByte(), b.ReadSByte(), b.ReadSByte()).normalized;
                        }
                        list[j] = k;
                    }
                    // the far man, at the end of the file so that older plugins can read it too ("FAR2")
                    if (b.BaseStream.Length - b.BaseStream.Position > 4 && b.ReadInt32() == 0x32524146)
                        foreach (var k in list)
                        {
                            k.FarV = new int[b.ReadInt32()]; k.FarUV = new Vector2[k.FarV.Length];
                            for (int i = 0; i < k.FarV.Length; i++) k.FarV[i] = b.ReadUInt16();
                            for (int i = 0; i < k.FarV.Length; i++) k.FarUV[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
                        }
                    got.Kinds = list;
                }
                Plugin.Log.LogInfo("Running men loaded from " + path + ": " + got.ManKind.Length + " men, " + got.Kinds.Length + " kinds, " + got.Runs + " pictures of the run");
                read[data] = got;
                return got;
            }
            catch (Exception e) { Plugin.Log.LogWarning("Could not read " + path + ": " + e.Message); return null; }
        }
    }


    // 0.1.1: logs, for the infantry squads, which collider a hit came in on and what it did to each system
    // A fired round is a pooled "Shell(Clone)" object under the Scene Manager with a collider on layer 0. Other rounds' contact
    // sweeps (layer mask -131073) hit that collider, and the own-launcher check (same transform root) does not cover it, so a
    // round could burst on another round in flight (30 Dec 2026: Grg m/86 of Skyttegrupp (6) hit 'Shell(Clone)' 15.6 m out).
    // Rounds of land units get their colliders switched off while they fly. Rounds of ships and aircraft are never touched: a round
    // reused by one of them only gets back the state it had before this fix changed it.
    // (0.2.2, 1 Jan 2027) 0.2.0 and 0.2.1 switched every collider ON for ships' and aircraft's rounds. The game keeps the round's own
    // 'colliders' sphere and its 'ProximityRadius' sphere OFF on purpose, so every such shell hit itself as its fuze armed, 50 m out.
    internal static class ShellFix
    {
        internal sealed class Changed { public Collider[] Cols; public bool[] Was; }
        internal static readonly Dictionary<GameObject, Changed> off = new Dictionary<GameObject, Changed>();
        static bool broken;
        public static void Pre(Projectile __instance)
        {
            if (broken) return;
            try
            {
                var go = __instance._projectileInstance == null ? null : __instance._projectileInstance._object;
                if (go == null) return;
                bool land = __instance._launchPlatform is LandUnit;
                if (!land && off.Count == 0) return;
                Changed c;
                bool known = off.TryGetValue(go, out c);
                if (land && !known)
                {
                    c = new Changed { Cols = go.GetComponentsInChildren<Collider>(true) };
                    c.Was = new bool[c.Cols.Length];
                    for (int i = 0; i < c.Cols.Length; i++) { c.Was[i] = c.Cols[i].enabled; c.Cols[i].enabled = false; }
                    if (off.Count > 4000) Forget();
                    off[go] = c;
                }
                else if (!land && known)
                {
                    for (int i = 0; i < c.Cols.Length; i++) if (c.Cols[i] != null) c.Cols[i].enabled = c.Was[i];
                    off.Remove(go);
                }
            }
            catch (Exception e) { broken = true; Plugin.Log.LogError("Shell fix disabled after error: " + e); }
        }

        // rounds the game has destroyed (a new battle)
        static void Forget()
        {
            var gone = new List<GameObject>();
            foreach (var g in off.Keys) if (g == null) gone.Add(g);
            foreach (var g in gone) off.Remove(g);
        }
    }

    internal static class Diag
    {
        internal static bool On;
        static readonly HashSet<string> Squads = new HashSet<string> { "swe_skgr7", "swe_skgr6", "swe_skgr7_25", "swe_skgr6_25", "swe_squad", "sov_squad" };
        static readonly HashSet<string> Shooters = new HashSet<string> { "swe_skgr7", "swe_skgr6", "swe_skgr7_25", "swe_skgr6_25", "swe_squad", "sov_squad", "swe_strf9040b", "swe_strf9040c", "swe_pbv302" };
        static readonly FieldInfo fLaunch = AccessTools.Field(typeof(Blastzone), "_launchPlatform"), fPos = AccessTools.Field(typeof(Blastzone), "_blastPosition"),
            fProj = AccessTools.Field(typeof(Blastzone), "_projectile"), fAp = AccessTools.Field(typeof(Blastzone), "_ap"), fStart = AccessTools.Field(typeof(Projectile), "_startPosition");
        static int booms, passes, colls;
        // what a watched unit's shell actually collides with
        public static void Coll(Projectile __instance, RaycastHit __0)
        {
            try
            {
                if (colls >= 40) return;
                var lp = __instance._launchPlatform;
                if (lp == null || lp._obp == null || !Shooters.Contains(lp._obp._objectIniName)) return;
                colls++;
                var c = __0.collider; var p = __0.point;
                float ground = TerrainUtils.GetRealHeightInMetersAt(Plugin.Geo(p));
                Plugin.Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "DIAG collision: {0} of {1} hits collider '{2}' (layer {3}) of '{4}'{5}, {6:0.0} m from the launcher, {7:0.0} m above sea level, ground {8:0.0} m; proximity fuze {9}, flight {10:0.00} s",
                    __instance._pp == null ? "?" : __instance._pp._ammunitionFileName, lp.getUIDAndDisplayName(), c == null ? "none" : c.name, c == null ? -1 : c.gameObject.layer,
                    c == null ? "-" : c.transform.root.name, c != null && c.transform.root == lp.transform.root ? " = ITS OWN LAUNCHER" : "",
                    (p - lp.transform.position).magnitude * Plugin.M, p.y * Plugin.M, ground, __instance._proximityFuse, Projectile.FlightClock - __instance._birthTime));
            }
            catch (Exception e) { Plugin.Log.LogWarning("DIAG collision failed: " + e.Message); colls = 999; }
        }
        static readonly FieldInfo fNew = AccessTools.Field(typeof(Projectile), "_newPos");
        static readonly Dictionary<Projectile, Vector3> lastPos = new Dictionary<Projectile, Vector3>();
        // where a shell of the watched units passes its land target: height over the target's base, side offset, inside the hit box or not
        public static void Pass(Projectile __instance)
        {
            try
            {
                if (passes >= 40) return;
                var pr = __instance; var lp = pr._launchPlatform; var tg = pr._targetObject as LandUnit;
                if (lp == null || tg == null || lp._obp == null || !Shooters.Contains(lp._obp._objectIniName)) return;
                var p = (Vector3)fNew.GetValue(pr);
                if (!lastPos.TryGetValue(pr, out var q)) { lastPos[pr] = p; if (lastPos.Count > 200) lastPos.Clear(); return; }
                lastPos[pr] = p;
                var t = tg.transform.position; var d = p - q;
                if (d.sqrMagnitude < 1e-12f) return;
                // passed the target this step: the target is behind the new position and ahead of the old one
                if (Vector3.Dot(t - q, d) < 0 || Vector3.Dot(t - p, d) > 0) return;
                lastPos.Remove(pr);
                passes++;
                // closest point of this step to the target
                float k = Mathf.Clamp01(Vector3.Dot(t - q, d) / d.sqrMagnitude); var c = q + d * k;
                var side = Vector3.Cross(Vector3.up, d.normalized);
                bool inside = false; string box = "no hit box";
                foreach (var col in tg.GetComponentsInChildren<Collider>())
                    if (col.name == "coll_hitbox") { inside = col.bounds.Contains(c); var b = col.bounds; box = string.Format(CultureInfo.InvariantCulture, "hit box {0:0.0} to {1:0.0} m over the base", (b.min.y - t.y) * Plugin.M, (b.max.y - t.y) * Plugin.M); }
                float ground = TerrainUtils.GetRealHeightInMetersAt(Plugin.Geo(c));
                Plugin.Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "DIAG pass: {0} of {1} passes {2} at {3:0.0} m over its base, {4:+0.0;-0.0} m to the side, {5}, {6}; target base {7:0.0} m over the ground there ({11:0.0} m above sea level); step {8:0.0} m; flight {9:0.00} s of {10:0.00} s",
                    pr._pp == null ? "?" : pr._pp._ammunitionFileName, lp.getUIDAndDisplayName(), tg.getUIDAndDisplayName(), (c.y - t.y) * Plugin.M, Vector3.Dot(c - t, side) * Plugin.M,
                    inside ? "INSIDE the hit box" : "outside the hit box", box, t.y * Plugin.M - ground, d.magnitude * Plugin.M, Projectile.FlightClock - pr._birthTime, pr._toTargetTime, t.y * Plugin.M));
            }
            catch (Exception e) { Plugin.Log.LogWarning("DIAG pass failed: " + e.Message); passes = 999; }
        }
        // where the shells of the squads and vehicles burst, and on what (nothing = the ground or the air)
        public static void Boom(object __instance, ObjectBase __0)
        {
            try
            {
                if (booms >= 60) return;
                var lp = fLaunch.GetValue(__instance) as ObjectBase;
                if (lp == null || lp._obp == null || !Shooters.Contains(lp._obp._objectIniName)) return;
                booms++;
                var pos = (Vector3)fPos.GetValue(__instance);
                var pr = fProj.GetValue(__instance) as Projectile;
                var ap = fAp.GetValue(__instance) as AmmunitionParameters;
                float ground = TerrainUtils.GetRealHeightInMetersAt(Plugin.Geo(pos));
                string s = "DIAG burst: " + (ap == null ? "?" : ap._ammunitionFileName) + " of " + lp.getUIDAndDisplayName() + string.Format(CultureInfo.InvariantCulture, " at {0:0.0} m above sea level", pos.y * Plugin.M) + " on " + (__0 == null ? "NOTHING (ground or air)" : __0.getUIDAndDisplayName())
                    + string.Format(CultureInfo.InvariantCulture, ", {0:0.0} m from the launcher, {1:0.0} m above the ground", (pos - lp.transform.position).magnitude * Plugin.M, pos.y * Plugin.M - ground);
                if (pr != null)
                {
                    var sp = (Vector3)fStart.GetValue(pr);
                    s += string.Format(CultureInfo.InvariantCulture, ", start {0:0.0} m above the ground, flight {1:0.00} s of {2:0.00} s", sp.y * Plugin.M - TerrainUtils.GetRealHeightInMetersAt(Plugin.Geo(sp)), Projectile.FlightClock - pr._birthTime, pr._toTargetTime);
                    if (pr._targetObject != null)
                    {
                        s += string.Format(CultureInfo.InvariantCulture, ", target {0} {1:0} m from the launcher, burst {2:0.0} m from the target", pr._targetObject.getUIDAndDisplayName(), (pr._targetObject.transform.position - lp.transform.position).magnitude * Plugin.M, (pr._targetObject.transform.position - pos).magnitude * Plugin.M);
                        if (booms % 5 == 1) s += "; target colliders now:" + Cols(pr._targetObject);
                    }
                }
                Plugin.Log.LogInfo(s);
            }
            catch (Exception e) { Plugin.Log.LogWarning("DIAG burst failed: " + e.Message); booms = 999; }
        }
        static readonly HashSet<LandUnit> described = new HashSet<LandUnit>();
        static readonly Dictionary<LandUnit, double> nextLook = new Dictionary<LandUnit, double>();
        static readonly Dictionary<LandUnit, int> looks = new Dictionary<LandUnit, int>();
        static int lines;
        static bool Is(ObjectBase o) { var l = o as LandUnit; return l != null && l._obp != null && Shooters.Contains(l._obp._objectIniName); }
        // the colliders of a unit right now: enabled, active, layer, and where their bounds sit relative to the unit (metres)
        internal static string Cols(ObjectBase u)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var c in u.GetComponentsInChildren<Collider>(true))
            {
                var b = c.bounds; var d = (b.center - u.transform.position) * Plugin.M;
                sb.Append(string.Format(CultureInfo.InvariantCulture, " {0}({1}{2}, layer {3}{4}, centre {5:0.0}/{6:0.0}/{7:0.0} m, size {8:0.0}x{9:0.0}x{10:0.0} m)",
                    c.name, c.enabled ? "on" : "OFF", c.gameObject.activeInHierarchy ? "" : " INACTIVE", c.gameObject.layer, c.isTrigger ? ", trigger" : "",
                    d.x, d.y, d.z, b.size.x * Plugin.M, b.size.y * Plugin.M, b.size.z * Plugin.M));
            }
            var rb = u.GetComponent<Rigidbody>();
            if (rb != null) sb.Append(" rigidbody" + (rb.isKinematic ? " kinematic" : "") + (rb.detectCollisions ? "" : " NO COLLISIONS"));
            return sb.ToString();
        }
        static string Sys(ObjectBase o)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var s in o._obp._systems) sb.Append(" [" + s._sectionName + " " + s.CurrentIntegrity.ToString("0.00", CultureInfo.InvariantCulture) + "/" + s._maxIntegrity.ToString("0.##", CultureInfo.InvariantCulture) + (s.IsDestroyed ? " DESTROYED" : "") + (s._colliderNames != null && s._colliderNames.Count > 0 ? " on " + string.Join("+", s._colliderNames.ToArray()) : "") + "]");
            return sb.ToString();
        }
        internal static void Describe(LandUnit u)
        {
            if (u == null || !Is(u) || u.IsDestroyed) return;
            // squads once; the vehicles every 60 s, five times, to see whether their colliders change after a dismount
            double now = GameTime.missionElapsedTime;
            bool squad = Squads.Contains(u._obp._objectIniName);
            if (squad ? described.Contains(u) : (nextLook.TryGetValue(u, out var t) && (now < t || looks[u] >= 5))) return;
            described.Add(u);
            if (!squad) { nextLook[u] = now + 60; looks[u] = (looks.TryGetValue(u, out var n) ? n : 0) + 1; }
            var cols = new List<string>();
            cols.Add(Cols(u));
            var keys = u._colliderToSystemDictionary == null ? "null" : string.Join(",", new List<string>(u._colliderToSystemDictionary.Keys).ToArray());
            Plugin.Log.LogInfo("DIAG " + u.getUIDAndDisplayName() + string.Format(CultureInfo.InvariantCulture, " at {0:0} s", now) + ": total damage points " + u._totalDamagePoints.ToString("0.##", CultureInfo.InvariantCulture) + ", colliders " + string.Join(", ", cols.ToArray()) + "; collider->system keys: " + keys + ";" + Sys(u));
        }
        public static void Pre(ObjectBase __0, Collider __1, out string __state)
        {
            __state = null;
            try { if (lines < 120 && __0 != null && Is(__0)) __state = (__1 == null ? "NO COLLIDER" : __1.name) + ", before:" + Sys(__0); } catch (Exception) { }
        }
        public static void Post(ObjectBase __0, string __state)
        {
            if (__state == null) return;
            try
            {
                lines++;
                var l = __0 as LandUnit;
                Plugin.Log.LogInfo("DIAG hit " + __0.getUIDAndDisplayName() + " on " + __state + " | after:" + Sys(__0) + " | overall damage " + (l == null ? "?" : l._landUnitOverallDamage.ToString("0.##", CultureInfo.InvariantCulture)) + " of " + __0._totalDamagePoints.ToString("0.##", CultureInfo.InvariantCulture) + (__0.IsDestroyed ? ", DESTROYED" : ""));
            }
            catch (Exception e) { Plugin.Log.LogWarning("DIAG failed: " + e.Message); lines = 999; }
        }
    }

    internal static class Hooks
    {
        static bool complained;
        static void Complain(string what, Exception e) { if (complained) return; complained = true; Plugin.Log.LogError(what + ": " + e); }

        public static void SquadPostfix(LandUnit __instance)
        {
            try { Figures.Level(__instance); }
            catch (Exception e) { Complain("Keeping a squad level failed", e); }
        }

        public static void WritePostfix(IniHandler ini, List<ObjectBase> units)
        {
            try
            {
                foreach (var u in units)
                {
                    var v = u as LandUnit; Ifv s;
                    if (v == null || string.IsNullOrEmpty(u._sectionName) || !Plugin.Cars.TryGetValue(v, out s)) continue;
                    ini.writeValue(u._sectionName, Plugin.KeyTroops, s.Troops.ToString(CultureInfo.InvariantCulture));
                    if (s.Auto) ini.writeValue(u._sectionName, Plugin.KeyAuto, s.AutoDone ? "Done" : "True");
                }
            }
            catch (Exception e) { Complain("Saving the troops failed", e); }
        }

        public static void LoadPostfix(ObjectBase obj, string pvKey)
        {
            try
            {
                if (!(obj is LandUnit)) return;
                var ini = Singleton<SceneCreator>.Instance.MissionIni;
                var s = ini == null ? null : Plugin.StateOf(obj);
                if (s == null) return;
                int n;
                if (ini.doesKeyExist(pvKey, Plugin.KeyTroops) && int.TryParse(ini.readValue(pvKey, Plugin.KeyTroops, "", false).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                    s.Troops = Mathf.Clamp(n, 0, s.S.Men);
                if (ini.doesKeyExist(pvKey, Plugin.KeyAuto))
                {
                    string a = ini.readValue(pvKey, Plugin.KeyAuto, "", false).Trim().ToLowerInvariant();
                    s.Auto = a == "true" || a == "done"; s.AutoDone = a == "done";
                }
            }
            catch (Exception e) { Complain("Loading the troops failed", e); }
        }
    }
}
