// Modern Squads - makes the men of modern rifle squads (rus_squad, and any later <nation>_squad with its own <id>_run.bin) run when the squad moves,
// and keeps the squad level on the ground. BepInEx 5 plugin, started by Keel. Without Keel the squads work too, but the men slide in their standing poses.
// 0.1.1: a squad that the Helicopter Troop Landing plugin (0.9.14 and later) moves itself is left alone, rus_squad for one: that plugin names them in the AppDomain.
// Without that plugin, or with an older one, this one moves them as before.
// 0.2.0: small arms against squads (class SmallArms). The game gives every hit at least 0.5 points of damage and every bullet fired from an aircraft or helicopter at a mobile land unit
// at least 2, whatever its power; a squad has 4, so eight rifle bullets (two from a door gun) killed eight men. Here bullets up to 14.5 mm do the damage of their own power to a squad.
// Shells, grenades, missiles and cannon from 20 mm are as before, and so are vehicles.
// 0.3.0: a destroyed squad disappears when its fire has died down (class Fallen), instead of standing there for the rest of the mission.
// The class Figures is the one of the Helicopter Troop Landing plugin 0.9.12, without the helicopters. Own code.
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

namespace ModernSquads
{
    [BepInPlugin(Id, "Modern Squads", "0.3.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Id = "se.thomas.modernsquads";
        internal const float M = 67.2f;                 // metres per game unit
        internal static ManualLogSource Log;
        static double next;
        static bool broken;

        void Awake()
        {
            Log = Logger;
            if (AppDomain.CurrentDomain.GetData(Id) != null) { broken = true; enabled = false; Log.LogInfo("Already running from another mod, this copy stays off."); return; }
            AppDomain.CurrentDomain.SetData(Id, "running");
            var m = AccessTools.Method(typeof(LandUnit), "OnFixedUpdate");
            if (m == null) Log.LogError("LandUnit.OnFixedUpdate not found (new game version?)");
            else new Harmony(Id).Patch(m, null, new HarmonyMethod(typeof(Plugin), nameof(Fixed)));
            SmallArms.Start(Config);
            Fallen.Start(Config);
            Log.LogInfo("Modern Squads 0.3.0 loaded.");
        }

        public static void Fixed(LandUnit __instance)
        {
            if (broken) return;
            try { Figures.Level(__instance); }
            catch (Exception e) { broken = true; Log.LogError("Keeping a squad level failed: " + e); }
        }

        void Update()
        {
            if (broken) return;
            try
            {
                if (!(Singleton<SceneCreator>.InstanceExists() && Singleton<ObjectsManager>.InstanceExists()
                && Singleton<RenderPosition>.InstanceExists() && Singleton<SceneCreator>.Instance.IsLoadingDone)) { Figures.Prune(); Fallen.Clear(); return; }
                if (GameTime.IsPaused()) return;
                double now = GameTime.missionElapsedTime;
                if (now >= next - 10 && now < next) return;      // once a second; the clock starts again in every mission
                next = now + 1;
                foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects) Figures.Of(o as LandUnit);
            }
            catch (Exception e) { broken = true; Log.LogError("Stopped after an error: " + e); }
        }

        void LateUpdate()
        {
            if (broken || GameTime.IsPaused()) return;
            try { Figures.March(GameTime.deltaTime); }
            catch (Exception e) { broken = true; Log.LogError("Stopped after an error: " + e); }
        }

        internal static float Ground(Vector3 p) { return TerrainUtils.GetRealHeightInMetersAt(Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile)) / M; }
    }

    // What a bullet does to a squad. Read from Sea Power 0.9.3 (Blastzone): GetWeaponDamage sets at least 2 for a projectile from an air unit at a mobile land unit,
    // and OnHitUnit then raises whatever is left of any hit to 0.5 before BaseSystem.AddDamage.
    internal static class SmallArms
    {
        const float Rifle = 0.04f, Biggest = 0.2f;          // power of a 7.62 mm round in the squads' files; the stock 12.7 mm has 0.1, 14.5 mm 0.15, 20 mm 0.3 and more
        static ConfigEntry<bool> on, log;
        static ConfigEntry<float> bullets;
        static bool broken;
        static Blastzone now; static LandUnit target; static bool bullet;      // the hit being worked out
        static readonly Dictionary<string, bool> squads = new Dictionary<string, bool>();
        static readonly Dictionary<LandUnit, int> hits = new Dictionary<LandUnit, int>();

        static readonly System.Random dice = new System.Random();
        static FieldInfo fAmmo, fShooter, fWorked;          // private in the game
        static AmmunitionParameters Ammo(Blastzone b) { return (AmmunitionParameters)fAmmo.GetValue(b); }
        static ObjectBase Shooter(Blastzone b) { return (ObjectBase)fShooter.GetValue(b); }

        internal static void Start(ConfigFile c)
        {
            on = c.Bind("SmallArms", "Enabled", true, "Rifle and machine gun bullets do little damage each to a squad. Off: as the game has it, any eight bullets kill a squad.");
            bullets = c.Bind("SmallArms", "BulletsForASquad", 60f, new ConfigDescription("About how many 7.62 mm hits destroy a squad of eight. Heavier bullets need fewer (12.7 mm about 24, 14.5 mm about 16).", new AcceptableValueRange<float>(8f, 1000f)));
            log = c.Bind("SmallArms", "Log", true, "One line in the log when a squad is destroyed by bullets, with the number of hits.");
            try
            {
                var h = new Harmony(Plugin.Id + ".smallarms");
                MethodInfo dmg = AccessTools.Method(typeof(Blastzone), "GetWeaponDamage"), hit = AccessTools.Method(typeof(Blastzone), "OnHitUnit"), add = AccessTools.Method(typeof(BaseSystem), "AddDamage");
                fAmmo = AccessTools.Field(typeof(Blastzone), "_ap"); fShooter = AccessTools.Field(typeof(Blastzone), "_launchPlatform"); fWorked = AccessTools.Field(typeof(Blastzone), "_baseDamageData");
                if (dmg == null || hit == null || add == null || fAmmo == null || fShooter == null || fWorked == null) { Plugin.Log.LogWarning("Small arms: the game's damage code has changed, squads take damage as the game has it."); return; }
                h.Patch(add, new HarmonyMethod(typeof(SmallArms), nameof(Add)));
                h.Patch(dmg, null, new HarmonyMethod(typeof(SmallArms), nameof(Damage)));
                h.Patch(hit, new HarmonyMethod(typeof(SmallArms), nameof(Before)), finalizer: new HarmonyMethod(typeof(SmallArms), nameof(After)));
                Plugin.Log.LogInfo("Small arms: about " + bullets.Value.ToString("0", CultureInfo.InvariantCulture) + " rifle bullets for a squad" + (on.Value ? "." : " (switched off)."));
            }
            catch (Exception e) { broken = true; Plugin.Log.LogError("Small arms switched off: " + e); }
        }

        // rus_squad, sov_squad5, us_2000_squad6, swe_skgr7_25 ...
        internal static LandUnit Squad(ObjectBase o)
        {
            var u = o as LandUnit;
            if (u == null || u._obp == null) return null;
            string id = u._obp._objectIniName; bool y;
            if (string.IsNullOrEmpty(id)) return null;
            if (!squads.TryGetValue(id, out y)) squads[id] = y = System.Text.RegularExpressions.Regex.IsMatch(id, @"_(squad\d*|skgr\d+(_\d+)?)$");
            return y ? u : null;
        }

        static float Power(AmmunitionParameters a) { return a._warheadPower * a._damageMultiplier; }
        static bool IsBullet(Blastzone b) { var a = Ammo(b); return a != null && a._type == Ammunition.Type.Projectile && a._warheadPower > 0 && a._warheadPower <= Biggest; }

        // the bullet of a door gun is worth what it is worth from the ground. Only a factor, so the cover of the Land Combat mod counts whichever of the two comes first
        public static void Damage(Blastzone __instance, ObjectBase __0, ref float __result)
        {
            if (broken || !on.Value) return;
            try
            {
                if (!IsBullet(__instance) || Squad(__0) == null || !((LandUnit)__0)._isMobile) return;
                var from = Shooter(__instance);
                if (from == null || !from.IsAirUnit) return;
                float p = Power(Ammo(__instance));
                if (p > 0) __result *= p / Mathf.Max(2f, 4f * p);
            }
            catch (Exception e) { Stop(e); }
        }

        public static void Before(Blastzone __instance, ObjectBase __0)
        {
            if (broken || !on.Value) return;
            try { target = Squad(__0); now = target == null ? null : __instance; bullet = now != null && IsBullet(__instance); }
            catch (Exception e) { Stop(e); }
        }

        public static void After() { now = null; target = null; }

        public static void Add(BaseSystem __instance, ref float __0)
        {
            if (broken || now == null) return;
            try
            {
                var all = fWorked.GetValue(now) as Dictionary<ObjectBase, ValueTuple<bool, float>>;
                if (all == null || !all.ContainsKey(target)) return;
                float b = all[target].Item2;
                if (b <= 0) { __0 = 0; return; }              // the cover stopped it: nothing, instead of the game's 0.5
                if (!bullet) return;
                // a 7.62 mm hit is 0.04 x 1.1 (x 1.25 for the player's side at the usual difficulty) before the game's own spread of 0.5-1.2
                __0 = b * (0.5f + 0.7f * (float)dice.NextDouble()) * (4f / (bullets.Value * Rifle * 1.1f * 1.25f * 0.85f));
                int n; hits.TryGetValue(target, out n); hits[target] = ++n;
                if (log.Value && __instance.CurrentIntegrity > 0 && __instance.CurrentIntegrity <= __0)
                {
                    Plugin.Log.LogInfo(target.getUIDAndDisplayName() + " is destroyed after " + n + " bullets" + (Shooter(now) == null ? "" : ", the last from " + Shooter(now).getUIDAndDisplayName()));
                    hits.Remove(target);
                }
            }
            catch (Exception e) { Stop(e); }
        }

        static void Stop(Exception e) { broken = true; now = null; Plugin.Log.LogError("Small arms switched off after an error: " + e); }
    }

    // A destroyed land unit keeps its model. The game lets its fires burn for 300 s of game time and then die down over about 30 s (LandUnit.CleanupFireEffects, 0.9.3, called every frame
    // for a destroyed land unit). That suits a burnt-out vehicle, but the men of a squad have no other model than the living one. Here they are no longer drawn when the fire is going out.
    // Only the drawing and the hit boxes are switched off: the unit itself stays, so losses, points, triggers and saved games are as before.
    internal static class Fallen
    {
        static ConfigEntry<bool> on;
        static ConfigEntry<float> wait;
        static ConfigEntry<string> more;
        static string moreRead; static string[] moreIds = new string[0];
        static FieldInfo fFires;
        static bool broken;
        class Gone { public bool Ours, Hidden; public Renderer[] Parts; public float Again; }
        static readonly Dictionary<LandUnit, Gone> all = new Dictionary<LandUnit, Gone>();

        internal static void Start(ConfigFile c)
        {
            on = c.Bind("Fallen", "Disappear", true, "A destroyed squad disappears when its fire has died down. Off: the men stay standing, as the game has it.");
            wait = c.Bind("Fallen", "SecondsUntilGone", 310f, new ConfigDescription("Game seconds from the loss of the squad until it disappears. The game's fire burns for 300 s and is out at about 330 s.", new AcceptableValueRange<float>(1f, 36000f)));
            more = c.Bind("Fallen", "AlsoTheseUnits", "wp_sa-7_launcher", "Other land units of soldiers that disappear the same way, by file name without .ini, with commas between. All units named ..._squad and ..._skgr6, _skgr7 are included already.");
            try
            {
                var m = AccessTools.Method(typeof(LandUnit), "CleanupFireEffects");
                fFires = AccessTools.Field(typeof(LandUnit), "_fires");
                if (m == null) { Plugin.Log.LogWarning("Fallen squads: LandUnit.CleanupFireEffects not found (new game version?), they stay standing."); return; }
                new Harmony(Plugin.Id + ".fallen").Patch(m, null, new HarmonyMethod(typeof(Fallen), nameof(Burning)));
                Plugin.Log.LogInfo("Fallen squads disappear " + wait.Value.ToString("0", CultureInfo.InvariantCulture) + " s after their loss" + (on.Value ? "." : " (switched off)."));
            }
            catch (Exception e) { broken = true; Plugin.Log.LogError("Fallen squads stay standing: " + e); }
        }

        internal static void Clear() { if (all.Count > 0) all.Clear(); }

        static bool IsOurs(LandUnit u)
        {
            if (SmallArms.Squad(u) != null) return true;
            if (u._obp == null || string.IsNullOrEmpty(u._obp._objectIniName)) return false;
            if (moreRead != more.Value) { moreRead = more.Value; moreIds = Array.ConvertAll((moreRead ?? "").Split(','), x => x.Trim()); }
            return Array.IndexOf(moreIds, u._obp._objectIniName) >= 0;
        }

        // every frame, for every destroyed land unit
        public static void Burning(LandUnit __instance)
        {
            if (broken || !on.Value) return;
            try
            {
                Gone g;
                if (!all.TryGetValue(__instance, out g)) all[__instance] = g = new Gone { Ours = IsOurs(__instance) };
                if (!g.Ours) return;
                if (g.Hidden)
                {
                    // the game's replay gives back what it found when it began, so a squad that went away during one is hidden once more
                    if (Time.unscaledTime >= g.Again) { g.Again = Time.unscaledTime + 2f; Draw(g); }
                    return;
                }
                if (!__instance.IsDestroyed) return;
                double gone = GameTime.missionElapsedTime - __instance._destructionTime;
                if (gone < wait.Value && !(__instance._destroyedInSave && gone > 2 && NoFire(__instance))) return;
                Hide(__instance, g);
                Plugin.Log.LogInfo(__instance.getUIDAndDisplayName() + " is gone, " + gone.ToString("0", CultureInfo.InvariantCulture) + " s after its loss (" + g.Parts.Length + " parts)");
            }
            catch (Exception e) { broken = true; Plugin.Log.LogError("Fallen squads stay standing after an error: " + e); }
        }

        // lost before the game was saved, and loaded without a fire: the clock of the loss starts again at loading, so it isn't waited for
        static bool NoFire(LandUnit u)
        {
            var f = fFires == null ? null : fFires.GetValue(u) as System.Collections.ICollection;
            return f != null && f.Count == 0;
        }

        static void Hide(LandUnit u, Gone g)
        {
            var parts = new List<Renderer>();
            foreach (var r in u.GetComponentsInChildren<Renderer>(true))
                if ((r is MeshRenderer || r is SkinnedMeshRenderer) && r.GetComponentInParent<ParticleSystem>() == null) parts.Add(r);      // not what is left of the smoke
            g.Parts = parts.ToArray(); g.Hidden = true; g.Again = Time.unscaledTime + 2f;
            Draw(g);
            var body = u.GetComponent<Rigidbody>();
            if (body != null) body.isKinematic = true;          // a unit that can't move is let go by the game when destroyed; without hit boxes it would fall through the ground
            foreach (var c in u.GetComponentsInChildren<Collider>(true)) c.enabled = false;      // shells aren't stopped by men who are not there
        }

        static void Draw(Gone g) { foreach (var r in g.Parts) if (r != null && !r.forceRenderingOff) r.forceRenderingOff = true; }
    }

    // the eight figures of one squad. The game only knows fixed models; here a man's mesh is changed for the next picture of a run as he moves
    // (sov_squad_run.bin, written by squad2/build.py), and changed back to his standing or kneeling one when he stops.
    internal class Figures
    {
        // any squad with its own running pictures, assets/<id>/models/<id>_run.bin. The Soviet and Swedish squads of the helicopter and vehicle mods have their own plugins.
        static readonly Dictionary<string, bool> known = new Dictionary<string, bool> { { "sov_squad", false }, { "sov_squad5", false }, { "swe_squad", false } };
        internal static bool IsSquad(string id)
        {
            bool y;
            if (string.IsNullOrEmpty(id) || !id.EndsWith("_squad")) return false;
            if (!known.TryGetValue(id, out y))
            {
                var other = AppDomain.CurrentDomain.GetData("se.thomas.mi24atrooplanding.squads") as string;      // set when the plugins start, long before any mission
                bool taken = other != null && Array.IndexOf(other.Split(','), id) >= 0;
                if (taken) Plugin.Log.LogInfo(id + " is moved by the Helicopter Troop Landing plugin.");
                known[id] = y = !taken && FileOf(id) != null;
            }
            return y;
        }
        static string FileOf(string id)
        {
            try { var p = Singleton<FileManager>.Instance.GetFile("assets/" + id + "/models/" + id + "_run.bin"); if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p; } catch (Exception) { }
            string q = Path.Combine(Application.streamingAssetsPath, id + "/assets/" + id + "/models/" + id + "_run.bin");
            return File.Exists(q) ? q : null;
        }
        internal static string Man(string id) { return id + "_man"; }
        class Kind { public Vector2[] UV; public int[][] Tris; public Vector3[][] P, N; public Mesh[][] M; public int[] FarV; public Vector2[] FarUV; }
        class Set { public Kind[] Kinds; public int[] ManKind; public float[] ManTall; }   // the pictures of one squad type
        static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>();
        static int runs; static float cycle = 1.8f;                    // the same for every type (one rig, 20 pictures of the run)
        Set set;
        static readonly Dictionary<LandUnit, Figures> all = new Dictionary<LandUnit, Figures>();

        LandUnit unit;
        readonly Transform[] man = new Transform[8];
        readonly MeshFilter[][] filter = new MeshFilter[8][];      // near, middle and far model of each man
        readonly Mesh[][] rest = new Mesh[8][];
        readonly List<KeyValuePair<MeshFilter, Mesh>>[] arms = new List<KeyValuePair<MeshFilter, Mesh>>[8];    // the launcher and the machine gun are parts of their own; in the run they belong to the picture
        readonly int[] pose = new int[8];
        readonly Vector3[] scale = new Vector3[8];
        float way;
        bool marching, level, stood, stale;
        Vector3 at; int idle;
        MeshRenderer whole;                                        // the squad as one mesh, for the greatest distance
        public bool Busy;                                          // on the way out of the helicopter

        internal static int Jump { get { return runs + 2; } }
        internal static int Door(float gone) { return runs + (gone % 0.74f < 0.37f ? 0 : 1); }
        internal static int Run(float metres) { return (int)(Mathf.Repeat(metres / cycle, 1f) * runs) % runs; }
        internal float Tall(int i) { return set.ManTall[i]; }
        internal int Number(Transform t) { return Array.IndexOf(man, t); }

        internal static Figures Of(LandUnit u)
        {
            if (u == null || u.IsDestroyed || u._obp == null || !IsSquad(u._obp._objectIniName)) return null;
            Figures f;
            if (all.TryGetValue(u, out f)) return f;
            var found = new Dictionary<string, Transform>();
            foreach (var t in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
            var data = Load(u._obp._objectIniName);
            if (data == null) return null;
            f = new Figures { unit = u, set = data };
            for (int i = 0; i < 8; i++)
            {
                Transform t, q, q2;
                f.pose[i] = -1;
                f.arms[i] = new List<KeyValuePair<MeshFilter, Mesh>>();
                if (!found.TryGetValue(Man(u._obp._objectIniName) + (i + 1), out t)) continue;
                found.TryGetValue(t.name + "_lod1", out q);
                found.TryGetValue(t.name + "_lod2", out q2);
                f.man[i] = t; f.scale[i] = t.localScale;
                f.filter[i] = new[] { t.GetComponent<MeshFilter>(), q == null ? null : q.GetComponent<MeshFilter>(), q2 == null ? null : q2.GetComponent<MeshFilter>() };
                f.rest[i] = Array.ConvertAll(f.filter[i], x => x == null ? null : x.sharedMesh);
                foreach (var a in new[] { t, q })
                    if (a != null) foreach (var x in a.GetComponentsInChildren<MeshFilter>(true)) if (x.transform != a) f.arms[i].Add(new KeyValuePair<MeshFilter, Mesh>(x, x.sharedMesh));
            }
            Transform w;
            if (found.TryGetValue(Man(u._obp._objectIniName) + "1_lod3", out w)) f.whole = w.GetComponent<MeshRenderer>();
            if (f.whole != null) f.whole.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            all[u] = f;
            return f;
        }

        // -1 = his own model again
        internal void Show(int i, int p)
        {
            if (pose[i] == p || filter[i] == null) return;
            if ((pose[i] < 0) != (p < 0)) foreach (var a in arms[i]) if (a.Key != null) a.Key.sharedMesh = p < 0 ? a.Value : null;
            pose[i] = p;
            for (int l = 0; l < 3; l++) if (filter[i][l] != null) filter[i][l].sharedMesh = p < 0 ? rest[i][l] : Picture(set.Kinds[set.ManKind[i]], l, p) ?? rest[i][l];
        }

        // The game drives a land unit as a loose body on a collision box, which is right for a vehicle but lets a group of men topple over.
        // Here the squad stays level at the height of the ground under its middle, and every man stands on the ground where he is.
        internal static void Level(LandUnit u)
        {
            Figures f;
            if (all.Count == 0 || !all.TryGetValue(u, out f) || u.IsDestroyed || !u._isMobile) return;
            var body = u.RigidBody;
            if (body != null && !body.isKinematic) body.isKinematic = true;
            var t = u.transform;
            var p = t.position;
            // standing where it was put: looked at again twice a second only (the ground height is the costly part with many squads)
            if (f.level && (p - f.at).sqrMagnitude < 1e-8f && ++f.idle % 25 != 0) return;
            p.y = Plugin.Ground(p) + u._groundOffset;
            t.position = p;
            t.rotation = Quaternion.Euler(0, t.eulerAngles.y, 0);
            f.at = p;
            f.level = true;
        }

        void Stand()
        {
            for (int i = 0; i < 8; i++)
            {
                if (man[i] == null) continue;
                var p = man[i].position; p.y = Plugin.Ground(p); man[i].position = p;
                for (int l = 1; l < 3; l++) if (filter[i][l] != null) filter[i][l].transform.localPosition = man[i].localPosition;
            }
        }

        // is one of the three levels with single men being drawn? (further away the squad is one mesh or nothing)
        bool Single()
        {
            if (filter[0] == null || whole == null) return true;
            for (int l = 0; l < 3; l++) if (filter[0][l] != null && filter[0][l].gameObject.activeInHierarchy) return true;
            return false;
        }

        // squads that walk under the player's orders
        internal static void March(float dt)
        {
            foreach (var f in all.Values)
            {
                if (f.unit == null) continue;
                if (f.whole != null && f.whole.enabled == f.Busy) f.whole.enabled = !f.Busy;
                if (f.Busy) continue;
                float v = f.unit.IsDestroyed ? 0 : Mathf.Abs(f.unit.getVelocityInKnots()) * 0.514444f;
                bool go = v > 0.15f;
                if (!go && !f.marching && !f.stale) { if (f.level && !f.stood && !f.unit.IsDestroyed) { f.Stand(); f.stood = true; } continue; }
                f.marching = go;
                f.way += v * dt;
                if (!f.Single()) { f.stale = true; continue; }            // brought up to date when it is close enough again
                f.stale = false;
                for (int i = 0; i < 8; i++)
                {
                    if (f.man[i] == null) continue;
                    f.Show(i, go ? Run(f.way + i * 0.7f) : -1);
                    f.man[i].localScale = go ? f.scale[i] * f.set.ManTall[i] : f.scale[i];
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
            m = new Mesh { name = "squad_pose" + p, hideFlags = HideFlags.DontUnloadUnusedAsset };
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

        static Set Load(string id)
        {
            Set got;
            if (sets.TryGetValue(id, out got)) return got;
            sets[id] = null;
            string path = FileOf(id);
            if (path == null) { Plugin.Log.LogWarning(id + ": no running pictures found, the men move without running."); return null; }
            try
            {
                using (var b = new BinaryReader(new MemoryStream(File.ReadAllBytes(path))))
                {
                    if (b.ReadInt32() != 0x31525153) throw new Exception("wrong file");
                    int nk = b.ReadInt32(); runs = b.ReadInt32(); int np = b.ReadInt32(); cycle = b.ReadSingle();
                    var set = new Set { ManKind = new int[8], ManTall = new float[8] };
                    for (int i = 0; i < 8; i++) { set.ManKind[i] = b.ReadInt32(); set.ManTall[i] = b.ReadSingle(); }
                    var all = new Kind[nk];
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
                        all[j] = k;
                    }
                    // the far man, at the end so that older plugins can read the file too
                    if (b.BaseStream.Length - b.BaseStream.Position > 4 && b.ReadInt32() == 0x32524146)
                        foreach (var k in all)
                        {
                            k.FarV = new int[b.ReadInt32()]; k.FarUV = new Vector2[k.FarV.Length];
                            for (int i = 0; i < k.FarV.Length; i++) k.FarV[i] = b.ReadUInt16();
                            for (int i = 0; i < k.FarV.Length; i++) k.FarUV[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
                        }
                    set.Kinds = all;
                    sets[id] = got = set;
                }
                Plugin.Log.LogInfo("Running men loaded for " + id + " from " + path + ": " + got.Kinds.Length + " kinds, " + runs + " pictures of the run, " + cycle.ToString("0.00", CultureInfo.InvariantCulture) + " m per cycle");
            }
            catch (Exception e) { got = null; sets[id] = null; Plugin.Log.LogWarning("Could not read " + path + ": " + e.Message); }
            return got;
        }
    }
}
