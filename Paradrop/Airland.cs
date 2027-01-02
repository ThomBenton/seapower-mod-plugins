// Airland - landing with a load (part of the Paradrop plugin since 0.6.0; own code, written against the game's Seapower-Scripts.dll 0.9.3).
// The Il-76 lands at an airfield the game's own way: approach, rollout, taxi to its parking place. There the game would turn it round and take it into the
// hangar. This holds it before that turn (its tail still points back along the taxiway), lowers the ramp, lets the load out, raises the ramp and lets the game go on.
// Vehicles stand facing the ramp and drive out forwards; the men stand beside and ahead of them (Deck, in DropMath.cs), walk out when they are gone and gather by squads. Places are chosen clear of the taxiways,
// of buildings and of other units. All metres here are in the aircraft's own frame (+Z forward, 68 per game unit) unless said otherwise.
// Since 0.10.0 every load is filled until the floor is full or the official number of 145 soldiers is reached.
using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using SeaPower;
using UnityEngine;

namespace Paradrop
{
    internal class Wheels { public string Id, Name; public int Crew; public bool Radar; public float Back, Nose, Over, Half, Stern, Low; public bool Backs, Slim; public float Lead, Trail, Belly; }                       // Back, Nose: its ends from its zero point, metres, until it has been measured; Over: gun ahead of the hull; Half: half its wheelbase. Backs: goes out tail first (Nose is then its tail); Lead, Trail: from its zero point to the outermost wheels towards the exit and away from it; Belly: room under it; Slim: men can stand beside it
    internal class Haul { public string Title; public Wheels[] Veh = new Wheels[0]; public int Squads, Gunners; public bool Sa7; public int People { get { int n = Squads * 8 + (Sa7 ? 1 : 0); foreach (var v in Veh) n += v.Crew; return n; } } }

    internal class Rider { public Yard Y; public Wheels D; public LandUnit U; public Item Key; public float Back, Nose, Z0, Gone, Speed; public bool Going, Done; public Vector2 Spot; public float Curve = -26f; public Vector2[] Bend; public float[] Far; }

    // the aircraft on the ground, metres in its own frame. Wheel: the ground under it; Foot: from here each man goes his own way; Tail: a vehicle may turn from here; Edge: where the ramp meets the ground;
    // Ramp: the hold's floor with the ramp down (Ramp_Down at its end), measured in the aircraft's OBJ
    internal class Yard
    {
        public Room Space; public Bay Ramp; public float Wheel, Foot, Tail, Edge;
        public static readonly Yard Il76 = new Yard { Space = Room.Il76, Wheel = -4.05f, Foot = -16.5f, Tail = -18f, Edge = -12.3f, Ramp = new Bay { Path = new[] { 11f, -1.52f, -3.4f, -1.52f, -7f, -1.92f, -9.1f, -2.47f, -11.75f, -3.90f, -12.3f, -4.05f } } };
        // ramp 13.2 degrees down, its two toe plates on to the ground
        public static readonly Yard C130H = new Yard { Space = Room.C130H, Wheel = -2.45f, Foot = -13f, Tail = -14.5f, Edge = -9.55f, Ramp = new Bay { Path = new[] { 7.7f, -1.37f, -4.47f, -1.37f, -8.0f, -2.20f, -9.55f, -2.45f } } };
        public static Yard Of(string id) { return id == Room.C130H.Id ? C130H : Il76; }
    }

    internal class Landing
    {
        public Yard Y; public string Rifle;                                       // Rifle: the squad that is on board
        public Aircraft A; public Haul L; public Stick S; public FlightDeck Deck;
        public bool Seeded, Auto, Sent, Homeless;
        public int Step;                                                          // 0 not down yet, 1 parked, 2 load made ready, 3 ramp going down, 4 unloading, 5 ramp going up, 6 empty
        public float Clock, Next, Rear; public string Status = "";
        public List<Rider> Cars = new List<Rider>(); public List<Item> Men = new List<Item>(); public List<Team> Teams = new List<Team>(); public int Squad, Car, Squads; public List<GeoPosition> Mine = new List<GeoPosition>();
        public bool Walking;
    }

    public partial class Plugin
    {
        internal const string KeyLand = "Airland_Auto";
        const float RampTime = 8.5f, CarOnRamp = 2.2f, CarFree = 4.5f, CarBack = 2.6f, SpotsFrom = -18f;
        static readonly Dictionary<string, Haul> Hauls = new Dictionary<string, Haul>
        {
            { "sov_il76/AirlandTroops", new Haul { Title = "18 rifle squads, 3 with an anti-aircraft gunner", Squads = 18, Gunners = 3 } },
            { "sov_il76/AirlandAA", new Haul { Title = "3 SA-9, an SA-7 team and 7 rifle squads", Squads = 7, Gunners = 1, Sa7 = true, Veh = new[] { Sa9(), Sa9(), Sa9() } } },
            { "sov_il76/AirlandRadar", new Haul { Title = "a PPRU-1 Dog Ear, an SA-9, an SA-7 team and 5 rifle squads", Squads = 5, Gunners = 1, Sa7 = true, Veh = new[] { DogEar(), Sa9() } } },
            { "sov_il76/AirlandSupply", new Haul { Title = "2 Ural supply trucks and 9 rifle squads", Squads = 9, Gunners = 1, Veh = new[] { Ural(), Ural() } } },
            { "sov_il76/AirlandPT76", new Haul { Title = "2 PT-76 and 3 rifle squads, 1 with an anti-aircraft gunner", Squads = 3, Gunners = 1, Veh = new[] { Pt76(), Pt76() } } },
            { "sov_il76/AirlandBMD4M", new Haul { Title = "2 BMD-4M and 4 rifle squads, 1 with an anti-aircraft gunner", Squads = 4, Gunners = 1, Veh = new[] { Bmd4m(), Bmd4m() } } },
            { "sov_il76/AirlandBMP1", new Haul { Title = "2 BMP-1 with their squads and 3 more", Squads = 3, Gunners = 1, Veh = new[] { Bmp1(), Bmp1() } } },
            { "sov_il76/AirlandBMP2", new Haul { Title = "2 BMP-2 with their squads and 3 more", Squads = 3, Gunners = 1, Veh = new[] { Bmp2(), Bmp2() } } },
            { "sov_il76/AirlandBTR90", new Haul { Title = "2 BTR-90 with their squads and 1 more", Squads = 1, Veh = new[] { Btr90(), Btr90() } } },
        };
        static Wheels Sa9() { return new Wheels { Id = "sov_sa9", Name = "SA-9 Gaskin and crew", Crew = 3, Slim = true, Back = -2.5f, Nose = 3.15f, Half = 1.55f }; }
        static Wheels DogEar() { return new Wheels { Id = "sov_ppru1", Name = "PPRU-1 Dog Ear and crew", Crew = 5, Back = -4.9f, Nose = 3.6f, Half = 2.3f, Stern = 4.95f, Low = 0.96f, Radar = true }; }     // 8.5 m long, antenna folded: its radar is off until it has parked
        // the base game's supply truck, measured in its own model: 7.51 x 2.62 m, 2.94 m to the top of the tilt. Forwards the tilt meets the roof over the ramp as the truck tips down, so it backs out
        static Wheels Ural() { return new Wheels { Id = "wp_car_ural", Name = "Ural supply truck and crew", Crew = 2, Slim = true, Backs = true, Back = -3.87f, Nose = 3.63f, Lead = 2.5f, Trail = 2.7f, Belly = 0.1f }; }
        static Wheels Pt76() { return new Wheels { Id = "wp_lt_pt-76", Name = "PT-76 and crew", Crew = 3, Back = -3.45f, Nose = 4.2f, Over = 0.9f, Half = 2.2f }; }

        // these carry eight men each inside (Mi24aTroopLanding lets them out, Ctrl+L)
        static Wheels Bmd4m() { return new Wheels { Id = "sov_bmd4m", Name = "BMD-4M, crew and five paratroopers", Crew = 7, Back = -3.13f, Nose = 3.8f, Over = 0.79f, Half = 1.85f }; }     // five men inside
        static Wheels Bmp1() { return new Wheels { Id = "sov_bmp1", Name = "BMP-1, crew and squad", Crew = 11, Back = -3.42f, Nose = 3.39f, Half = 2.0f }; }
        static Wheels Bmp2() { return new Wheels { Id = "sov_bmp2", Name = "BMP-2, crew and squad", Crew = 11, Back = -3.36f, Nose = 3.36f, Half = 2.0f }; }
        static Wheels Btr90() { return new Wheels { Id = "sov_btr90", Name = "BTR-90, crew and squad", Crew = 11, Back = -3.84f, Nose = 3.96f, Half = 2.6f }; }

        internal static readonly Dictionary<Aircraft, Landing> Landings = new Dictionary<Aircraft, Landing>();
        static readonly List<GeoPosition> taken = new List<GeoPosition>();
        static double nextLand; static Landing landShown;

        static void LandAwake(Harmony h)
        {
            var m = AccessTools.Method(typeof(StateMachine), "getTransition");
            if (m == null) { Log.LogError("Game function StateMachine.getTransition not found (new game version?): the Il-76 lands but does not unload."); return; }
            h.Patch(m, new HarmonyMethod(typeof(LandHooks), nameof(LandHooks.TransitionPrefix)));
            var taxi = AccessTools.Method(typeof(ClearRunway), "onFixedUpdate");
            if (taxi != null) h.Patch(taxi, null, new HarmonyMethod(typeof(LandHooks), nameof(LandHooks.TaxiPostfix)));
            Log.LogInfo("Landing loads: " + string.Join(", ", new List<string>(Hauls.Keys).ToArray()) + ", and those written in the mods' files");
        }

        internal static Landing LandOf(ObjectBase o)
        {
            var a = o as Aircraft;
            if (a == null || a._obp == null || a._obp._objectIniName == null) return null;
            Landing g; Haul l;
            if (Landings.TryGetValue(a, out g)) return g;
            if (!HaulOf(a._obp._objectIniName, a._obp._loadoutVariant, out l)) return null;
            var y = Yard.Of(a._obp._objectIniName);
            g = new Landing { A = a, L = l, Y = y, Rifle = y.Space == Room.Il76 ? Rifles() : Swedish(a) ? SweRifles() : UsRifles(), S = new Stick { A = a, H = y.Ramp, Dir = Vector3.forward } };
            Keys k; if (Loaded.TryGetValue(a, out k)) g.Auto = k.Land;
            string lack = null; g.Squads = l.Squads;
            if (l.Squads > 0 && !Have(g.Rifle))
            {
                if (l.Veh.Length == 0) lack = "the rifle squad";
                else { g.Squads = 0; Log.LogWarning(a.getUIDAndDisplayName() + ": no rifle squads are in any mod that is switched on, only the vehicles are on board."); }
            }
            foreach (var v in l.Veh) if (!Have(v.Id)) lack = v.Name.Split(',')[0].Replace(" and crew", "");
            if (lack != null) { g.Step = 6; g.Seeded = true; g.Status = Tell(a, lack); }          // step 6: empty, the game does as it likes with it
            return Landings[a] = g;
        }

        static void LandReset() { LandHooks.Speeds.Clear(); written.Clear(); writtenDrops.Clear(); if (Landings.Count == 0) return; foreach (var g in Landings.Values) foreach (var i in g.Men) if (i.Fig != null) Destroy(i.Fig.gameObject); Landings.Clear(); taken.Clear(); nextLand = 0; landShown = null; }

        // once a second: the load is entered in the aircraft's list, and those with Airland_Auto=True are sent to land
        static void LandScan()
        {
            double now = GameTime.missionElapsedTime;
            if (now >= nextLand - 10 && now < nextLand) return;
            nextLand = now + 1;
            foreach (var o in new List<ObjectBase>(Singleton<ObjectsManager>.Instance._listOfAllObjects))
            {
                var g = o == null || o.IsDestroyed ? null : LandOf(o);
                if (g == null) continue;
                if (!g.Seeded)
                {
                    g.Seeded = true;
                    if (Aboard(g.S) == 0)
                    {
                        if (o._obp._transportCapacity < g.L.People) o._obp._transportCapacity = g.L.People;
                        foreach (var v in g.L.Veh) Enter(g, v.Id, v.Name, v.Crew);
                        if (g.L.Sa7) Enter(g, "wp_sa-7_launcher", "SA-7 team", 1);
                        for (int i = 0; i < g.Squads; i++) { string q = Of(g, g.Squads - i); Enter(g, q, SquadName(q), 8); }
                    }
                    Log.LogInfo(o.getUIDAndDisplayName() + ": to land with " + g.L.Title + (g.Squads > 0 ? " (" + g.Rifle + ")" : "") + (g.Auto ? ", goes in by itself" : ""));
                }
                if (g.Sent && g.Step == 0 && g.A._homeBase == null) { g.Sent = false; g.Status = "Its airfield is lost."; Log.LogInfo(o.getUIDAndDisplayName() + " has lost its airfield"); }
                if (!g.Sent && g.Step == 0 && g.A._homeBase != null && Returning(g.A)) { g.Sent = true; g.Status = "On its way in."; Log.LogInfo(o.getUIDAndDisplayName() + ": ordered back to " + g.A._homeBase.getUIDAndDisplayName() + " with the game's own order"); }
                if (g.Auto && !g.Sent && g.Step == 0 && g.A.HasControl) Send(g, null);
            }
            foreach (var g in Landings.Values) foreach (var t in g.Teams) if (!t.Closed) Unseen(t.U, true);
        }

        static string Of(Landing g, int left) { return g.L.Gunners > 0 && left <= g.L.Gunners ? AaSquad() ?? g.Rifle : g.Rifle; }      // the last ones have an anti-aircraft gunner

        static bool Returning(Aircraft a) { return a.StateMachine != null && a.StateMachine.CurrentStateName == "ReturnToBase"; }

        static void Enter(Landing g, string id, string name, int n)
        {
            g.A.GroundCargoManifest.Add(new GroundCargoManifestEntry { GroundUnitId = id, DisplayName = name, Personnel = n });
            g.A._obp.CurrentTransportedOnBoard.Value += n;
        }

        // the game's own order to return to base; to: the airfield, or null for its home and else the nearest that takes it
        static void Send(Landing g, LandUnit to)
        {
            if (to == null && (g.A._homeBase == null || g.A._homeBase._taskforce != g.A._taskforce)) { var all = Open(g); if (all.Count > 0) to = all[0]; }
            if (to != null && to != g.A._homeBase) { g.A.Rebase(to); Log.LogInfo(g.A.getUIDAndDisplayName() + ": new home airfield " + to.getUIDAndDisplayName()); }
            var b = g.A._homeBase;
            if (b == null || b._obp == null || b._obp._flightDeck == null) { if (!g.Homeless) Log.LogInfo(g.A.getUIDAndDisplayName() + " has no airfield to land at yet."); g.Homeless = true; g.Status = "No airfield to land at. Take one first."; return; }
            g.Sent = true; g.Status = "On its way in.";
            g.A.setOrder(SeaPower.Order.Type.ReturnToBase, b, true);
            Log.LogInfo(g.A.getUIDAndDisplayName() + ": sent to land at " + b.getUIDAndDisplayName());
        }

        // called while the game waits to go on from the taxi step: true keeps the aircraft where it is
        internal static bool Keep(FlightDeckTask task)
        {
            if (broken || task == null) return false;
            var g = LandOf(task.Vehicle);
            if (g == null || g.Step == 6) return false;
            if (g.Step == 0)
            {
                g.Step = 1; g.Clock = 0; g.Deck = task._flightDeck; g.Status = "Parking.";
                Log.LogInfo(g.A.getUIDAndDisplayName() + " is at its parking place, kept there to unload " + g.L.Title);
            }
            return true;
        }

        static void LandStep(Landing g, float dt)
        {
            if (g.Step == 0 || g.Step == 6) return;
            if (g.A == null || g.A.IsDestroyed) { Wrecked(g); return; }
            g.Clock += dt;
            if (g.Step == 1) { if (g.Clock > 3f) { g.Step = 2; g.Clock = 0; g.Next = 0; g.Squad = 0; } return; }
            if (g.Step == 2)
            {
                // one squad at a time, so that the game does not stop to make them all at once; the vehicles are measured meanwhile
                if (g.Car < g.L.Veh.Length) { if (g.Clock >= g.Next) { g.Next = g.Clock + 0.4f; LoadCar(g, g.L.Veh[g.Car++]); } }
                else if (g.Squad < g.Squads + (g.L.Sa7 ? 1 : 0)) { if (g.Clock >= g.Next) { g.Next = g.Clock + 0.2f; LandTeam(g, g.Squad++); } }
                else if (g.Clock > 1.5f) { Stow(g); g.Step = 3; g.Clock = 0; g.A.PlayCodeAnim("Ramp_Down", true); g.Status = "Ramp going down."; }
                foreach (var c in g.Cars) Drive(g, c, 0);
                return;
            }
            bool busy = false;
            Rider before = null; bool clear = true;
            foreach (var c in g.Cars)
            {
                if (g.Step == 4 && !c.Going && !c.Done && (before == null || before.Done || before.Gone > 9f)) c.Going = true;
                Drive(g, c, g.Step == 4 ? dt : 0);
                if (!c.Done) { busy = true; if (c.Z0 - c.Gone > g.Y.Tail) clear = false; }
                before = c;
            }
            if (g.Step == 4 && clear && !g.Walking) { g.Walking = true; if (g.Men.Count > 0) Log.LogInfo(g.A.getUIDAndDisplayName() + ": " + g.Men.Count + " men start walking"); }
            foreach (var i in g.Men) { if (i.Stage < 5) { busy = true; Walk(g, i, g.Walking ? dt : 0); } }
            foreach (var t in g.Teams) if (!t.Closed) GatherIn(g, t);
            if (g.Step == 3 && g.Clock > RampTime) { g.Step = 4; g.Clock = 0; g.Status = "Unloading."; Log.LogInfo(g.A.getUIDAndDisplayName() + ": ramp down, unloading"); }
            else if (g.Step == 4 && !busy)
            {
                g.Step = 5; g.Clock = 0; g.A.PlayCodeAnim("Ramp_Up", true); g.Status = "Ramp going up.";
                g.A.GroundCargoManifest.Clear(); g.A._obp.CurrentTransportedOnBoard.Value = 0;
            }
            else if (g.Step == 5 && g.Clock > RampTime) { g.Step = 6; g.Status = "Empty."; foreach (var t in g.Mine) taken.Remove(t); g.Mine.Clear();      // what still stands there is found by itself (Free)
                Log.LogInfo(g.A.getUIDAndDisplayName() + " is empty and goes on to its hangar"); }
        }

        // ---------------------------------------------------------------- the load in the hold
        static Vector3 In(Landing g, float x, float y, float z) { return g.A.transform.TransformPoint(new Vector3(x, y, z) / 68f); }

        static void LoadCar(Landing g, Wheels d)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            g.S.Dir = -Flat(g.A.transform.forward).normalized;
            var u = Make(g.S, d.Id, g.A.transform.position);
            if (u == null) return;
            u._correctAltitudeOnSpawn = false;
            try { u.DisableColliders(); } catch (Exception) { }
            var c = new Rider { D = d, U = u, Back = d.Back, Nose = d.Nose, Key = new Item { V = u } };
            if (u.SupplyAllowed != null) u.SupplyAllowed.Value = false;           // a supply truck hands nothing out from inside the hold
            Carried[u] = c.Key;                                                   // held in place against the game's own physics step
            long made = w.ElapsedMilliseconds;
            c.Y = g.Y; c.Spot = new Vector2(0, -400); g.Cars.Add(c);
            c.Spot = Place(g, 5.5f, c); Bend(c);
            Line(g);
            Log.LogInfo(d.Name + ": made in " + made + " ms, place found in " + (w.ElapsedMilliseconds - made) + " ms");
        }

        // nose to the ramp, one behind the other
        static void Line(Landing g) { float z = (float)g.Y.Space.First - (g.Cars.Count > 0 ? g.Cars[0].D.Over : 0f); foreach (var c in g.Cars) { c.Z0 = z + c.Nose; z = c.Z0 - c.Back + 0.3f; } g.Rear = z; }

        // real lengths from the drawn models, then everyone's place in the hold and on the ground
        static void Stow(Landing g)
        {
            foreach (var c in g.Cars) Measure(c);
            Line(g);
            var beside = new List<double[]>();
            foreach (var c in g.Cars) if (c.D.Slim) beside.Add(new double[] { c.Z0 - c.Nose, c.Z0 - c.Back });
            var p = Deck.Places(g.Men.Count, g.Y.Space.First, g.Cars.Count > 0 ? g.Rear + 0.2 : g.Y.Space.First, g.Y.Space.Front, CloseRows, beside, g.Y.Space);
            for (int k = 0; k < p.Count; k++)
            {
                var i = g.Men[k];
                i.StandX = (float)p[k].X; i.X = (float)p[k].LaneX; i.SlotZ = (float)p[k].Z; i.Yaw = (float)Deck.Yaw; i.Exit = Vector3.zero;
                Walk(g, i, 0);
            }
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1} vehicles and {2} men stand in the hold, the vehicles up to {3:0.0} m, the men from {4:0.0} to {5:0.0} m", g.A.getUIDAndDisplayName(), g.Cars.Count, g.Men.Count,
                g.Rear, p.Count > 0 ? p[0].Z : 0, p.Count > 0 ? p[p.Count - 1].Z : 0));
        }

        static void Measure(Rider c)
        {
            var lp = c.U.LandUnitParams; if (lp == null || lp._lod0Parent == null) return;
            Vector3 lo = Vector3.one * 1e9f, hi = -lo; int n = 0;
            foreach (var f in lp._lod0Parent.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                var b = f.sharedMesh.bounds; n++;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = c.U.transform.InverseTransformPoint(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)))) * 68f;
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            bool sane = n > 0 && hi.z - lo.z > 2.5f && hi.z - lo.z < 11f && hi.z > 0.8f && lo.z < -0.8f && hi.x - lo.x < 4.2f;
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.00} m wide, {2:0.00} m high, from {3:0.00} to {4:0.00} m along ({5} meshes){6}", c.D.Name, hi.x - lo.x, hi.y - lo.y, lo.z, hi.z, n, sane ? "" : ", not used"));
            if (sane) { c.Back = c.D.Backs ? -hi.z : lo.z; c.Nose = c.D.Backs ? -lo.z : hi.z; }
        }

        static void LandTeam(Landing g, int no)
        {
            bool sa7 = g.L.Sa7 && no == g.Squads;                               // after the squads: his figure uses their paint
            string id = sa7 ? "wp_sa-7_launcher" : Of(g, g.Squads - no); int men = sa7 ? 1 : 8;
            Vector2 at = Place(g, 5f, null);
            g.S.Dir = Flat(In(g, at.x, 0, at.y) - In(g, 0, 0, g.Y.Tail)).normalized;
            var t = new Team { Id = sa7 ? g.Rifle : id, Total = men, Made = true, U = Make(g.S, id, In(g, at.x, g.Y.Wheel, at.y)) };
            if (t.U == null) return;
            ToGround(g, t.U);
            Unseen(t.U, true);
            t.Man = new Transform[men];
            var found = new Dictionary<string, Transform>();
            foreach (var q in t.U.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(q.name)) found[q.name] = q;
            for (int k = 0; k < men; k++) found.TryGetValue(id + "_man" + (k + 1), out t.Man[k]);
            var like = t.Man[0] != null ? t.Man[0].GetComponent<MeshRenderer>() : null;
            if (like != null) { t.Mat = like.sharedMaterial; t.Layer = like.gameObject.layer; t.Scale = t.Man[0].lossyScale; }
            else if (g.Teams.Count > 0) { t.Mat = g.Teams[0].Mat; t.Layer = g.Teams[0].Layer; t.Scale = g.Teams[0].Scale; }
            else t.Scale = Vector3.one;
            bool seen = Figures.Ready(t.Id) && t.Mat != null;
            g.Teams.Add(t);
            for (int k = 0; k < men; k++)
            {
                var i = new Item { No = g.Men.Count, Man = k, T = t, Pos = new Vector3(at.x, 0, at.y) };
                if (seen)
                {
                    i.Fig = Thing("man", null, t.Mat, t.Layer); i.Mesh = i.Fig.GetComponent<MeshFilter>();
                    i.Fig.localScale = t.Scale * Figures.Tall(t.Id, k);
                    i.Fig.position = In(g, 0, -1.5f, 5f);
                }
                g.Men.Add(i);
            }
        }

        // ---------------------------------------------------------------- where to
        static readonly Collider[] near = new Collider[64];

        static bool Building(Collider c)
        {
            string n = c.name.ToLowerInvariant();
            foreach (var w in new[] { "hangar", "tower", "fuel", "build", "house", "bunker", "shelter", "wall" }) if (n.Contains(w)) return true;
            return false;
        }

        static bool Blocked(Vector3 p, float r)
        {
            int n = Physics.OverlapSphereNonAlloc(p + Vector3.up * (4f / M), r / M, near, -1, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++) if (Building(near[k])) return true;
            return false;
        }

        // metres to the nearest taxiway or runway line of the airfield
        static float ToTaxi(Landing g, Vector3 p)
        {
            return g.Deck == null || g.Deck._baseObject == null ? 1000f : ToLines(g.Deck, p, 1000f);
        }

        static float ToLines(FlightDeck deck, Vector3 p, float most)
        {
            var b = deck._baseObject.transform; Vector3 q = b.InverseTransformPoint(p); q.y = 0;
            float best = most / M;
            if (deck._taxiPaths != null) foreach (var w in deck._taxiPaths)
            {
                if (w == null || w._from == null || w._to == null) continue;
                Vector3 a = w._from._position;
                foreach (var c in w._waypoints) { best = Mathf.Min(best, ToLine(q, a, c).magnitude); a = c; }
                best = Mathf.Min(best, ToLine(q, a, w._to._position).magnitude);
            }
            if (deck._recoveryPoints != null) foreach (var r in deck._recoveryPoints) if (r != null) best = Mathf.Min(best, ToLine(q, r._position, r._exitPosition).magnitude);
            return best * M;
        }

        static Vector3 ToLine(Vector3 p, Vector3 a, Vector3 b)
        {
            a.y = b.y = p.y = 0; Vector3 d = b - a; float l = d.sqrMagnitude;
            return p - a - d * (l < 1e-9f ? 0 : Mathf.Clamp01(Vector3.Dot(p - a, d) / l));
        }

        static Vector3[] stand = new Vector3[0]; static List<Vector2> spots;
        static bool Standing(Vector3 p, float r) { foreach (var t in stand) if (Flat(t - p).magnitude * M < r) return true; return false; }

        static List<Vector2> Spots()
        {
            if (spots != null) return spots;
            spots = new List<Vector2>();
            for (float x = -132; x <= 132; x += 12) for (float z = -28; z >= -148; z -= 12) if (Mathf.Abs(x) >= 15f) spots.Add(new Vector2(x, z));
            spots.Sort((a, b) => (a.x * a.x + (a.y - SpotsFrom) * (a.y - SpotsFrom)).CompareTo(b.x * b.x + (b.y - SpotsFrom) * (b.y - SpotsFrom)));
            return spots;
        }

        static bool Free(ObjectBase field, Vector3 p, float r)
        {
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects)
            {
                if (o == null || o.IsDestroyed || o == field) continue;
                var u = o as LandUnit;
                if (u != null && Carried.ContainsKey(u)) continue;
                if (o.transform.position.y - p.y > 20f / M) continue;             // flying over
                float d = Flat(o.transform.position - p).magnitude * M;
                if (d < (o is Aircraft ? 30f : r * 2f + (u != null && !u._isMobile ? 10f : 0f))) return false;
            }
            return true;
        }

        // what already stands on the field, whoever brought it: the men of a squad stand up to 5.3 m from its middle
        static readonly List<Vector3> squadsHere = new List<Vector3>(), carsHere = new List<Vector3>();
        static void LookRound(Landing g)
        {
            squadsHere.Clear(); carsHere.Clear();
            var field = g.Deck == null ? null : g.Deck._baseObject;
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects)
            {
                var u = o as LandUnit;
                if (u == null || u == field || u.IsDestroyed || u._obp == null || Carried.ContainsKey(u) || Flat(u.transform.position - g.A.transform.position).magnitude * M > 400f) continue;
                string id = u._obp._objectIniName ?? "";
                (id.Contains("squad") || id.Contains("sa-7_launcher") ? squadsHere : carsHere).Add(u.transform.position);
            }
        }
        static bool Meets(List<Vector3> units, Vector3 p, float r) { foreach (var q in units) if (Flat(q - p).magnitude * M < r) return true; return false; }

        // the nearest good spot behind the aircraft; a vehicle's way there has to be clear of buildings and of everybody who stands there, and the men keep clear of standing vehicles.
        // If that can't be had they take the way all the same; a place near the taxiway, where the next aircraft comes, is the last choice
        static Vector2 Place(Landing g, float r, Rider car)
        {
            stand = new Vector3[taken.Count]; for (int k = 0; k < stand.Length; k++) stand[k] = Local(taken[k]);
            LookRound(g);
            for (int pass = 0; pass < 3; pass++)
                foreach (var at in Spots())                                   // nearest first: the first good one is the one
                {
                    Vector3 p = In(g, at.x, g.Y.Wheel, at.y);
                    if (pass < 2 && ToTaxi(g, p) < 24f) continue;
                    if (Standing(p, r * 2f) || !Free(g.Deck == null ? null : g.Deck._baseObject, p, r) || Blocked(p, r + 2f)) continue;
                    bool ok = true;
                    if (car != null)
                    {
                        ok = false; car.Spot = at;
                        float far = Mathf.Min(at.y, g.Y.Tail - 8f);
                        foreach (float curve in new[] { far, (far + g.Y.Tail - 8f) / 2, g.Y.Tail - 8f, Mathf.Min(at.y - 20f, g.Y.Tail - 8f) })        // a later or an earlier bend may pass where the first one does not
                        {
                            car.Curve = curve; Bend(car);
                            if (WayClear(g, car, pass == 0)) { ok = true; break; }
                        }
                    }
                    else
                    {
                        foreach (var c in g.Cars) if (ToLine(new Vector3(c.Spot.x, 0, c.Spot.y), new Vector3(0, 0, g.Y.Foot), new Vector3(at.x, 0, at.y)).magnitude < 6f) ok = false;      // the men's way does not go through a vehicle that came out before them
                        if (pass == 0) foreach (var q in carsHere) { Vector3 c = g.A.transform.InverseTransformPoint(q) * 68f; c.y = 0; if (ToLine(c, new Vector3(0, 0, g.Y.Foot), new Vector3(at.x, 0, at.y)).magnitude < 5f) ok = false; }
                    }
                    if (!ok) continue;
                    { var here = Geo(p); taken.Add(here); g.Mine.Add(here); } return at;
                }
            Log.LogWarning(g.A.getUIDAndDisplayName() + ": no good place found for a unit, it stops behind the tail");
            var last = new Vector2(0, -45 - 12 * taken.Count); if (car != null) car.Curve = g.Y.Tail - 8f;
            return last;
        }

        static bool WayClear(Landing g, Rider car, bool units)
        {
            foreach (var b in car.Bend)
            {
                Vector3 p = In(g, b.x, g.Y.Wheel, b.y);
                if (Standing(p, 7f) || (units && (Meets(squadsHere, p, 7.5f) || Meets(carsHere, p, 7f)))) return false;
            }
            for (int k = 0; k < car.Bend.Length; k += 3) if (Blocked(In(g, car.Bend[k].x, g.Y.Wheel, car.Bend[k].y), 3.5f)) return false;
            return true;
        }

        // straight aft to clear the tail, then one bend to the spot
        static void Bend(Rider c)
        {
            const int n = 40;
            Vector2 a = new Vector2(0, c.Y.Tail), b = new Vector2(0, c.Curve), e = c.Spot;
            c.Bend = new Vector2[n + 1]; c.Far = new float[n + 1];
            for (int k = 0; k <= n; k++)
            {
                float t = (float)k / n; c.Bend[k] = (1 - t) * (1 - t) * a + 2 * t * (1 - t) * b + t * t * e;
                if (k > 0) c.Far[k] = c.Far[k - 1] + (c.Bend[k] - c.Bend[k - 1]).magnitude;
            }
        }

        static float Length(Rider c) { return c.Z0 - c.Y.Tail + c.Far[c.Far.Length - 1]; }

        // a point of the vehicle's way, s metres from its place in the hold
        static Vector2 Way(Rider c, float s)
        {
            float z = c.Z0 - s;
            if (z > c.Y.Tail || c.Bend == null) return new Vector2(0, z);
            s = c.Y.Tail - z; int n = c.Far.Length - 1;
            if (s >= c.Far[n]) return c.Bend[n] + (c.Bend[n] - c.Bend[n - 1]).normalized * (s - c.Far[n]);
            int k = 1; while (c.Far[k] < s) k++;
            return Vector2.Lerp(c.Bend[k - 1], c.Bend[k], (s - c.Far[k - 1]) / Mathf.Max(1e-4f, c.Far[k] - c.Far[k - 1]));
        }

        // that point in the world: on the floor, on the ramp, or on the ground
        static Vector3 On(Landing g, Vector2 w)
        {
            bool inside = Mathf.Abs(w.x) < 3f && w.y > g.Y.Edge;
            Vector3 p = In(g, w.x, inside ? g.Y.Ramp.Y(w.y) : g.Y.Wheel, w.y);
            if (inside) return p;
            float k = Mathf.Clamp01((-w.y - 28f) / 20f);
            if (k > 0) p.y = Mathf.Lerp(p.y, Soil(p), k);
            return p;
        }

        static readonly RaycastHit[] hits = new RaycastHit[32];
        // the ground as the game's vehicles feel it; p.y is the height of the parked aircraft's wheels, which is what counts if nothing better is found
        static float Soil(Vector3 p)
        {
            float best = float.NaN; int n = Physics.RaycastNonAlloc(p + Vector3.up * (3f / M), Vector3.down, hits, 8f / M, -1, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++)
            {
                var o = hits[k].collider.GetComponentInParent<ObjectBase>();
                if (o != null && (o is Aircraft || (o as LandUnit != null && ((LandUnit)o)._isMobile))) continue;
                if (Building(hits[k].collider) || Mathf.Abs(hits[k].point.y - p.y) > 1.5f / M) continue;
                if (float.IsNaN(best) || hits[k].point.y > best) best = hits[k].point.y;
            }
            if (!float.IsNaN(best)) return best;
            float h = Ground(p);
            return Mathf.Abs(h - p.y) < 1.5f / M ? h : p.y;
        }

        // ---------------------------------------------------------------- out
        static void Drive(Landing g, Rider c, float dt)
        {
            if (c.Done || c.U == null) { c.Done = true; return; }
            if (c.U.IsDestroyed) { Carried.Remove(c.U); c.Done = true; return; }
            float all = c.Bend == null ? 0 : Length(c), left = all - c.Gone;
            if (c.Going && dt > 0)
            {
                float top = c.Z0 - c.Gone > g.Y.Tail ? CarOnRamp : c.D.Backs ? CarBack : CarFree;
                c.Speed = Mathf.Min(Mathf.MoveTowards(c.Speed, top, 1.2f * dt), Mathf.Sqrt(2f * 1.2f * Mathf.Max(0f, left)) + 0.1f);
                c.Gone = Mathf.Min(all, c.Gone + c.Speed * dt);
            }
            float half = c.D.Half, lead = c.D.Backs ? c.D.Lead : half, trail = c.D.Backs ? c.D.Trail : half;
            Vector3 f = On(g, Way(c, c.Gone + lead)), b = On(g, Way(c, c.Gone - trail)), m = On(g, Way(c, c.Gone));
            Vector3 mid = new Vector3(m.x, Mathf.Max(m.y - c.D.Belly / M, Mathf.Lerp(f.y, b.y, lead / (lead + trail))), m.z);
            mid.y += 0.1f * Mathf.Clamp01((c.Z0 - c.Gone - g.Y.Edge + 3.7f) / 3f) / M;         // keeps the tracks above the edge where the floor meets the ramp
            Vector3 fw = f - b; if (fw.sqrMagnitude < 1e-10f) fw = -g.A.transform.forward;
            Quaternion q = Quaternion.LookRotation(fw.normalized, Vector3.up);
            // what hangs out low behind the tracks (Stern, Low: metres) must not scrape the ramp while the vehicle levels out at its foot
            if (c.D.Stern > 0 && c.Bend != null)
            {
                float edge = On(g, Way(c, c.Gone - c.D.Stern)).y + 0.12f / M;
                for (int k = 0; k < 5; k++)
                {
                    float d = edge - (mid + q * new Vector3(0, c.D.Low, -c.D.Stern) / M).y;
                    if (d <= 0.001f / M) break;
                    float up = d * 2f * half / (half + c.D.Stern), was = Mathf.Max(m.y, (f.y + b.y) / 2);
                    b.y += up; mid.y += Mathf.Max(m.y, (f.y + b.y) / 2) - was;
                    q = Quaternion.LookRotation((f - b).normalized, Vector3.up);
                }
            }
            if (c.D.Backs) q *= Quaternion.Euler(0, 180f, 0);
            c.U.transform.position = mid + Vector3.up * c.U._groundOffset; c.U.transform.rotation = q;
            Hold(c.U);
            if (!c.Going || left > 0.05f) return;
            // there: the game's again
            c.Done = true; Carried.Remove(c.U);
            c.U.transform.position += Vector3.up * (0.05f / M); Hold(c.U);
            try { c.U.EnableColliders(); } catch (Exception) { }
            var body = c.U.RigidBody; if (body != null) body.isKinematic = false;
            c.U.HasControl = true; c.U._isMobileAndCanMove = true;
            if (c.U.SupplyAllowed != null) c.U.SupplyAllowed.Value = true;
            TakeOff(g.S, c.D.Crew);
            if (c.D.Radar) c.U.EnableAllRadars(false);                            // the antenna rises by itself
            Vector3 w = In(g, c.Spot.x, g.Y.Wheel, c.Spot.y);
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0} is off the aircraft, {1:0} m from it; ready for orders (ground here {2:0.00} m, height map {3:0.00} m, against the wheels)", c.U.getUIDAndDisplayName(),
                Flat(mid - g.A.transform.position).magnitude * M, (Soil(w) - w.y) * M, (Ground(w) - w.y) * M));
        }

        // a new unit is made at sea level. The game lifts the mobile ones to the ground, never those that can't move (the SA-7 team): they stay there, under the land
        static void ToGround(Landing g, LandUnit u)
        {
            if (u._isMobile) return;
            Vector3 p = u.transform.position, w = p; w.y = In(g, 0, g.Y.Wheel, 0).y;
            p.y = Soil(w) + u._groundOffset;
            if (Mathf.Abs(p.y - u.transform.position.y) * M < 0.02f) return;
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: put on the ground, {1:0.0} m above the sea (was at {2:0.0} m)", u.getUIDAndDisplayName(), p.y * M, u.transform.position.y * M));
            u.transform.position = p; Hold(u);
        }

        static void Walk(Landing g, Item i, float dt)
        {
            float ramp = i.SlotZ - g.Y.Foot;
            i.Gone += dt * (i.Gone < ramp ? FileSpeed : RunSpeed);
            if (i.Gone < ramp)
            {
                float z = i.SlotZ - i.Gone;
                if (i.Fig == null) return;
                i.Fig.position = On(g, new Vector2(Mathf.Lerp(i.StandX, i.X, i.Gone / 3f), z));
                i.Fig.rotation = Quaternion.LookRotation(Flat(g.A.transform.forward).normalized, Vector3.up) * Quaternion.Euler(0, Mathf.Lerp(i.Yaw, 180f, i.Gone / 0.8f), 0);
                Show(i, i.Gone > 0 ? Figures.Run(i.Gone + i.No * 0.7f) : Figures.Run(0), GameTime.deltaTime);
                return;
            }
            if (i.T.U == null || i.T.U.IsDestroyed) { Drop3(i); i.Stage = 6; i.T.Lost++; return; }
            Vector3 from = On(g, new Vector2(i.X, g.Y.Foot)), goal = i.T.Man[i.Man] != null ? i.T.Man[i.Man].position : i.T.U.transform.position, way = goal - from;
            if (Mathf.Abs(way.y) > 3f / M) way.y = 0;                             // the game has not put the squad on the ground yet
            float len = Flat(way).magnitude * M, k = len < 0.01f ? 1f : Mathf.Clamp01((i.Gone - ramp) / len);
            if (i.Fig != null)
            {
                i.Fig.position = from + way * k;
                Vector3 dir = Flat(way);
                if (dir.sqrMagnitude > 1e-10f) i.Fig.rotation = Quaternion.RotateTowards(i.Fig.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 300f * dt);
                Show(i, k >= 1f ? Figures.Run(0) : Figures.Run(i.Gone + i.Man * 0.7f), dt);
                if (k >= 1f) i.Fig.rotation = i.T.U.transform.rotation;
            }
            if (k >= 1f) i.Stage = 5;
        }

        static void GatherIn(Landing g, Team t)
        {
            int there = 0;
            foreach (var i in g.Men) if (i.T == t) { if (i.Stage < 5) return; if (i.Stage == 5) there++; }
            t.Closed = true;
            foreach (var i in g.Men) if (i.T == t) Drop3(i);
            if (t.U == null || t.U.IsDestroyed || there == 0) return;
            ToGround(g, t.U);
            Unseen(t.U, false);
            t.U.HasControl = true; t.U._isMobileAndCanMove = true;
            TakeOff(g.S, there);
            Log.LogInfo(t.U.getUIDAndDisplayName() + ": " + there + " men off the aircraft; ready for orders");
        }

        static void Wrecked(Landing g)
        {
            int n = 0;
            foreach (var c in g.Cars) if (!c.Done) { n++; c.Done = true; if (c.U != null) { Carried.Remove(c.U); Remove(c.U); } }
            foreach (var i in g.Men) if (i.Stage < 5) { n++; i.Stage = 6; Drop3(i); }
            foreach (var t in g.Teams) if (!t.Closed) { t.Closed = true; if (t.U != null) Remove(t.U); }
            g.Step = 6;
            Log.LogInfo("An aircraft was lost while unloading; " + n + " vehicles and men went with it.");
        }

        // ---------------------------------------------------------------- panel
        static void LandButton(Landing g) { if (g.Step == 0 && !g.Sent) Send(g, null); }

        void LandGUI()
        {
            if (landShown == null || landShown.A == null) return;
            bool done = landShown.Step == 5 || landShown.Step == 6;
            landWindow.Show("Landing", "Landing: " + (done ? "empty" : Aboard(landShown.S).ToString()) + (!done && landShown.Sent ? " ..." : ""), DrawLanding);
        }

        void DrawLanding()
        {
            var g = landShown; if (g == null || g.A == null) return;
            GUILayout.Label(g.A.DisplayNameFull);
            GUILayout.Label("On board: " + (g.Step == 6 || g.Step == 5 ? "nothing" : g.L.Title));
            var all = Open(g); bool can = g.Step == 0 && !g.Sent;
            GUILayout.Label(can && all.Count == 0 ? "No airfield to land at. Take one first." : can && g.Homeless ? "Lands and unloads by itself." : g.Status.Length > 0 ? g.Status : "Lands and unloads by itself.");
            for (int i = 0; can && i < all.Count && i < 5; i++)
                if (GUILayout.Button("Land at " + all[i].DisplayNameFull + ", " + (Far(g, all[i]) / 1000f).ToString("0") + " km")) Send(g, all[i]);
        }
    }

    internal static class LandHooks
    {
        static bool complained, taxiBroken;
        internal static readonly Dictionary<ClearRunway, float> Speeds = new Dictionary<ClearRunway, float>();
        const float Knot = 0.514444f, Cruise = 20f * Knot, Corner = 8f * Knot, Brake = 0.6f, Gain = 0.8f;

        // from the runway to the parking place, for these transports only: 20 knots on the straights, 8 before a corner, an even stop. The airfield's own figure is 10 all the way,
        // with brakes of 1.5 g. In the corner itself the game slows it further.
        public static void TaxiPostfix(ClearRunway __instance)
        {
            if (taxiBroken) return;
            try
            {
                var task = __instance._flightDeckTask; var a = task == null ? null : task.Vehicle as Aircraft; var way = __instance._waypoints; var m = __instance._motionController;
                if (a == null || m == null || way.Count == 0 || (a._obp._objectIniName != "sov_il76" && a._obp._objectIniName != Room.C130H.Id) || !(task._flightDeck._baseObject is LandUnit)) return;
                float v;
                if (!Speeds.TryGetValue(__instance, out v)) { v = Mathf.Abs(m.Velocity); var soft = AccessTools.Field(m.GetType(), "linearAccelerationLimit"); if (soft != null) soft.SetValue(m, 0.2f); Plugin.Log.LogInfo(a.getUIDAndDisplayName() + ": taxiing in, " + (v / Knot).ToString("0") + " knots off the runway"); }
                const float U = 67.2f;
                var b = task._flightDeck._baseObject.transform;
                Vector3 at = b.InverseTransformPoint(a.transform.TransformPoint(a._obp._onGroundPivot)); at.y = 0;
                float far = 0, want = Cruise;
                for (int i = 0; i < way.Count; i++)
                {
                    Vector3 w = way[i]; w.y = 0; Vector3 leg = w - at; far += leg.magnitude * U;
                    if (i + 1 < way.Count)
                    {
                        Vector3 next = way[i + 1]; next.y = 0;
                        if (Vector3.Angle(leg, next - w) > 12f) want = Mathf.Min(want, Mathf.Sqrt(Corner * Corner + 2 * Brake * Mathf.Max(0f, far - 5f)));
                    }
                    else want = Mathf.Min(want, Mathf.Sqrt(2 * Brake * Mathf.Max(0f, far - 1f)) + Knot);
                    at = w;
                }
                Speeds[__instance] = v = Mathf.MoveTowards(v, want, Gain * GameTime.fixedDeltaTime);
                m.CommandVelocity = v;
            }
            catch (Exception e) { taxiBroken = true; Plugin.Log.LogError("Setting the taxi speed failed, the airfield's own speed is used: " + e); }
        }

        // the taxi step is over when it has no waypoints left; the next one would turn the aircraft and take it into the hangar
        public static bool TransitionPrefix(StateMachine __instance)                    // false: the game gets "no next step"
        {
            var c = __instance.CurrentState as ClearRunway;
            if (c == null) return true;
            try { if (c.IsFinished && Plugin.Keep(c._flightDeckTask)) return false; }
            catch (Exception e) { if (!complained) { complained = true; Plugin.Log.LogError("Keeping the aircraft at its parking place failed: " + e); } }
            return true;
        }
    }
}
