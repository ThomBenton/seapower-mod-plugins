// Illumination Rockets - BepInEx 5 plugin for Sea Power 0.9.3 (own code, written against the game's Seapower-Scripts.dll)
// Fires 10.3 cm illumination rockets from the rails on the 12 cm turrets of HMS Oland and HMS Uppland. The rockets burst high up behind the
// target and sink burning under a parachute. While they burn, everything near them can be seen and aimed at almost as in daylight.
// The game has no illumination round, so rockets, light and glow are drawn here. The effect on the fighting goes through the game's own
// night rules: the light level its lookouts and gun directors use is raised for targets near a burning light, for both sides alike.
// Positions are kept in degrees, because the game moves its map origin.
// 0.1.1: the window folds to a small button, which is how it starts, and takes clicks over the maximised map (Shared/FoldWindow.cs).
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

namespace IlluminationRockets
{
    // plain arithmetic, tested outside the game
    internal static class Path
    {
        // a curve that leaves along the rail and ends at the burst point
        internal static Vector3 At(Vector3 a, Vector3 b, Vector3 c, float t) { float s = 1 - t; return a * (s * s) + b * (2 * s * t) + c * (t * t); }
        // fast off the rail, slower towards the end
        internal static float Ease(float t) { t = Mathf.Clamp01(t); return 1 - (1 - t) * (1 - t * 0.35f); }
        internal static float Seconds(float metres) { return 2f + metres / 260f; }
        // light at a distance (m, over the sea) from under the flare: full to 45% of the radius, nothing beyond it
        internal static float Light(float metres, float radius)
        {
            float x = Mathf.Clamp01((metres / radius - 0.45f) / 0.55f);
            return 1 - x * x * (3 - 2 * x);
        }
        // strength over its life: quick rise, dies away in the last five seconds
        internal static float Life(float age, float burn) { return age < 0 || age > burn ? 0 : Mathf.Clamp01(age / 0.8f) * Mathf.Clamp01((burn - age) / 5f); }
    }

    internal class Ship
    {
        public ObjectBase O;
        public int Left;
        public readonly List<Transform> Turrets = new List<Transform>();
        public double Ready = -1, LitUntil = -1, NextTry = -1;
        public bool Looked;
        public bool Keep;
        public string Status = "";
    }

    internal class Shot { public Ship S; public Transform Turret; public int Rail; public GeoPosition To; public float Height; public double When; }

    internal class Rocket
    {
        public GeoPosition A, B, C;
        public float Ya, Yb, Yc;
        public double T0;
        public float Seconds;
        public GameObject Go;
        public Transform Glow;
        public TrailRenderer Trail;
    }

    internal class Flare
    {
        public GeoPosition G;
        public float Height, Power, Seed;    // metres, 0..1
        public double T0;
        public Vector3 Pos;                  // where it is now, game units
        public GameObject Go;
        public Light L;
        public Transform Glow, Core, Sea;
        public Material GlowMat, SeaMat;
    }

    [BepInPlugin(Id, "Illumination Rockets", "0.1.1")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Id = "se.thomas.illuminationrockets";
        internal const float M = 67.2f;                  // metres per game unit
        internal const string KeyLeft = "IllumRockets_Left";
        internal static ManualLogSource Log;
        internal static readonly Dictionary<ObjectBase, Ship> Ships = new Dictionary<ObjectBase, Ship>();
        internal static readonly List<Flare> Flares = new List<Flare>();
        static readonly List<Rocket> rockets = new List<Rocket>();
        static readonly List<Shot> shots = new List<Shot>();
        static readonly HashSet<string> types = new HashSet<string>();

        static ConfigEntry<string> cShips;
        static ConfigEntry<int> cStock, cSalvo;
        static ConfigEntry<float> cRange, cReload, cHeight, cSink, cBurn, cRadius, cStrength, cBright, cReach, cSea, cSound;
        static ConfigEntry<bool> cDay;
        static ConfigEntry<KeyboardShortcut> cKey;
        internal static float Radius, Strength;

        static Shader shader;
        static Texture2D soft;
        static Mesh quad;
        static AudioClip whoosh;
        static Vector2 tile;
        Ship shown;
        ObjectBase picked;                               // the contact the player clicked last
        Folding.FoldWindow window;
        bool guiBroken, updateBroken;

        void Awake()
        {
            Log = Logger;
            cShips = Config.Bind("Ships", "Ships", "swe_oland,swe_uppland", "Ships that carry the rockets, separated by commas.");
            cStock = Config.Bind("Ships", "Rockets", 36, "Rockets on board at the start of a mission.");
            cSalvo = Config.Bind("Ships", "RocketsPerSalvo", 3, "1 to 6.");
            cReload = Config.Bind("Ships", "SecondsBetweenSalvoes", 25f, "");
            cRange = Config.Bind("Ships", "MaxRangeMetres", 7000f, "Longest distance to the target. An assumption: no source for the real range was found.");
            cHeight = Config.Bind("Light", "BurstHeightMetres", 500f, "");
            cSink = Config.Bind("Light", "SinkMetresPerSecond", 5f, "");
            cBurn = Config.Bind("Light", "BurnSeconds", 40f, "");
            cRadius = Config.Bind("Light", "RadiusMetres", 1500f, "A target farther than this from every light is not lit.");
            cStrength = Config.Bind("Light", "Strength", 0.85f, "How close to daylight it gets for lookouts and gunners, 0 to 1.");
            cBright = Config.Bind("Looks", "Brightness", 1.3f, "Brightness of the light on ships and land.");
            cReach = Config.Bind("Looks", "ReachMetres", 3000f, "How far the light shines on ships and land.");
            cSea = Config.Bind("Looks", "SeaGlow", 0.10f, "Strength of the lit patch on the water, 0 turns it off.");
            cSound = Config.Bind("Looks", "Volume", 0.5f, "Volume of the launch, 0 turns it off.");
            cDay = Config.Bind("Controls", "PanelInDaylight", false, "Show the panel by day too.");
            window = new Folding.FoldWindow(Config, "Panel", 0x494C52, 310, 20, 380);
            cKey = Config.Bind("Controls", "FireKey", new KeyboardShortcut(KeyCode.K, KeyCode.LeftControl), "Same as the main button of the panel.");
            foreach (var t in cShips.Value.Split(',')) if (t.Trim().Length > 0) types.Add(t.Trim());
            Radius = Mathf.Max(100f, cRadius.Value);
            Strength = Mathf.Clamp01(cStrength.Value);

            var h = new Harmony(Id);
            int n = 0;
            n += Patch(h, AccessTools.Method(typeof(SensorUtils), "CalculateVisualRangeFromPosition"), nameof(Hooks.RangePrefix), null);
            n += Patch(h, AccessTools.Method(typeof(SensorSystemVisual), "GetFireControlLightFactor"), null, nameof(Hooks.DirectorPostfix));
            n += Patch(h, AccessTools.Method(typeof(WeaponSystemGun), "CurrentFcState"), null, nameof(Hooks.GunPostfix));
            n += Patch(h, AccessTools.Method(typeof(WeaponSystemGun), "CanObserveFallOfShot"), null, nameof(Hooks.SplashPostfix));
            n += Patch(h, AccessTools.Method(typeof(SaveLoadManager), "WriteUnitData"), null, nameof(Hooks.WritePostfix));
            n += Patch(h, AccessTools.Method(typeof(SaveLoadManager), "LoadAdditionalUnitData"), null, nameof(Hooks.LoadPostfix));
            Log.LogInfo("Illumination Rockets 0.1.1 loaded, " + n + " of 6 hooks active. Ships: " + cShips.Value + ". Key: " + cKey.Value);
        }

        static int Patch(Harmony h, MethodInfo m, string pre, string post)
        {
            if (m == null) { Log.LogError("Game function for " + (pre ?? post) + " not found (new game version?)"); return 0; }
            try { h.Patch(m, pre == null ? null : new HarmonyMethod(typeof(Hooks), pre), post == null ? null : new HarmonyMethod(typeof(Hooks), post)); return 1; }
            catch (Exception e) { Log.LogError("Could not hook " + m.Name + ": " + e.Message); return 0; }
        }

        // ---------------------------------------------------------------- ships
        internal static Ship StateOf(ObjectBase o)
        {
            if (o == null || o._obp == null || o._obp._objectIniName == null) return null;
            Ship s;
            if (Ships.TryGetValue(o, out s)) return s;
            if (!types.Contains(o._obp._objectIniName)) return null;
            s = new Ship { O = o, Left = Mathf.Max(0, cStock.Value) };
            Ships[o] = s;
            return s;
        }

        // the turrets are the mounts of the ship's main guns
        static void FindTurrets(Ship s)
        {
            if (s.Looked) return;
            s.Looked = true;
            string id = s.O._obp._objectIniName;
            foreach (var t in s.O.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.Replace("(Clone)", "").Trim();
                if (n == id + "_turret_a" || n == id + "_turret_y") s.Turrets.Add(t);
            }
            if (s.Turrets.Count == 0)
            {
                // named otherwise in this game version: take the mounts of the main guns
                var names = new List<string>();
                if (s.O._obp._gunWeapons != null)
                    foreach (var g in s.O._obp._gunWeapons)
                    {
                        if (g == null || g._mountObject == null) continue;
                        names.Add(g._mountObject.name);
                        if (g._mountObject.name.Contains("turret_a") || g._mountObject.name.Contains("turret_y")) s.Turrets.Add(g._mountObject.transform);
                    }
                Log.LogWarning("Turrets not found by name, gun mounts are: " + string.Join(", ", names.ToArray()));
            }
            Log.LogInfo(s.O.getUIDAndDisplayName() + ": " + s.Turrets.Count + " turrets with rocket rails, " + s.Left + " rockets");
        }

        static bool InMission()
        {
            return Singleton<SceneCreator>.InstanceExists() && Singleton<ObjectsManager>.InstanceExists()
                && Singleton<RenderPosition>.InstanceExists() && Singleton<SceneCreator>.Instance.IsLoadingDone;
        }

        static bool Dark() { return !Singleton<DynamicSky>.InstanceExists() || Singleton<DynamicSky>.Instance.getSunlightIntensity() < 0.25f; }

        // ---------------------------------------------------------------- targets, only as well as the player's side knows them
        static bool Known(ObjectBase t, out Vector3 p) { bool named; return Known(t, out p, out named); }

        static bool Known(ObjectBase t, out Vector3 p, out bool named)
        {
            p = Vector3.zero; named = false;
            var tf = Globals._playerTaskforce;
            if (t == null || tf == null || tf.PlottingTable == null) return false;
            foreach (var v in tf.PlottingTable.Vehicles)
            {
                if (v == null || v.Object != t) continue;
                var k = v.KnownUnityPosition;
                if (k.HasValue) { p = k.Value; named = v.IsClassified; return true; }
            }
            return false;
        }

        static bool Fits(ObjectBase t) { return t != null && !t.IsDestroyed && !t.IsPlayerUnit && (t is Vessel || t is LandUnit || (t is Submarine && !t.isSubmerged())); }

        ObjectBase TargetOf(Ship s, out Vector3 p)
        {
            if (Fits(picked) && Known(picked, out p)) return picked;
            if (s.O._obp != null && s.O._obp._gunWeapons != null)
                foreach (var g in s.O._obp._gunWeapons) if (g != null && Fits(g._targetObject) && Known(g._targetObject, out p)) return g._targetObject;
            ObjectBase best = null;
            float near = float.MaxValue;
            p = Vector3.zero;
            var tf = Globals._playerTaskforce;
            if (tf == null || tf.PlottingTable == null) return null;
            foreach (var v in tf.PlottingTable.Vehicles)
            {
                if (v == null || !(v.Object is Vessel) || !Fits(v.Object) || v.CurrentRelationship() != RelationsState.Hostile) continue;
                var k = v.KnownUnityPosition;
                if (!k.HasValue) continue;
                float d = Flat(k.Value - s.O.transform.position).magnitude;
                if (d < near) { near = d; best = v.Object; p = k.Value; }
            }
            return best;
        }

        // ---------------------------------------------------------------- firing
        void FireAtTarget(Ship s)
        {
            Vector3 p;
            var t = TargetOf(s, out p);
            if (t == null) { s.Status = "No target with a known position. Click a contact, or light the sea ahead."; return; }
            float d = Flat(p - s.O.transform.position).magnitude * M;
            if (d > cRange.Value) { s.Status = "Out of range: " + Nm(d) + ", the rockets reach " + Nm(cRange.Value) + "."; return; }
            Fire(s, p, 350f);
        }

        void FireAhead(Ship s)
        {
            Fire(s, s.O.transform.position + Flat(s.O.transform.forward).normalized * (Mathf.Min(5000f, cRange.Value) / M), 0f);
        }

        // beyond: metres behind the target, so that it stands dark against the light
        static void Fire(Ship s, Vector3 at, float beyond)
        {
            double now = GameTime.missionElapsedTime;
            if (s.Left <= 0) { s.Status = "No rockets left."; return; }
            if (now < s.Ready && s.Ready - now < 1000) { s.Status = "Loading the rails, " + Mathf.CeilToInt((float)(s.Ready - now)) + " s."; return; }
            FindTurrets(s);
            Vector3 to = Flat(at - s.O.transform.position);
            if (to.magnitude * M < 300f) { s.Status = "Too close."; return; }
            Vector3 dir = to.normalized, side = new Vector3(dir.z, 0, -dir.x);
            Transform turret = null;
            float best = -2;
            foreach (var t in s.Turrets)
            {
                if (t == null) continue;
                float f = Vector3.Dot(Flat(t.forward).normalized, dir);
                if (f > best) { best = f; turret = t; }
            }
            int n = Mathf.Min(Mathf.Clamp(cSalvo.Value, 1, 6), s.Left);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = at + dir * (beyond / M) + side * ((i - (n - 1) * 0.5f) * 550f / M);
                shots.Add(new Shot { S = s, Turret = turret, Rail = i, To = Geo(p), Height = cHeight.Value + 25f * (i % 2 == 0 ? 1 : -1), When = now + 0.7 * i });
            }
            s.Left -= n;
            s.Ready = now + Mathf.Max(1f, cReload.Value);
            float d = to.magnitude * M;
            s.LitUntil = now + Path.Seconds(d) + cBurn.Value;
            s.Status = n + " rockets away.";
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1} illumination rockets, {2:0} m, turret {3}, {4:0} degrees off, sunlight {5:0.00}, {6} left",
                s.O.getUIDAndDisplayName(), n, d, turret == null ? "none" : turret.name, Mathf.Acos(Mathf.Clamp(best, -1, 1)) * Mathf.Rad2Deg,
                Singleton<DynamicSky>.InstanceExists() ? Singleton<DynamicSky>.Instance.getSunlightIntensity() : -1f, s.Left));
        }

        // rails: three on each side of the turret, 43 degrees up (metres in the turret's own frame, from the model)
        static void Launch(Shot q)
        {
            const float el = 43f * Mathf.Deg2Rad;
            Vector3 from, rail;
            if (q.Turret != null)
            {
                float s = q.Rail % 2 == 0 ? 1 : -1, h = 0.46f - 0.46f * (q.Rail / 2 % 3), ce = Mathf.Cos(el), se = Mathf.Sin(el);
                from = q.Turret.TransformPoint(new Vector3(1.99f * s, 1.20f + 2.45f * se + h * ce, 0.35f + 2.45f * ce - h * se) / 68f);
                rail = q.Turret.TransformDirection(new Vector3(0, se, ce));
            }
            else
            {
                if (q.S.O == null) return;
                from = q.S.O.transform.position + Vector3.up * (12f / M);
                rail = (Flat(Local(q.To) - from).normalized + Vector3.up * Mathf.Tan(el)).normalized;
            }
            Vector3 end = Local(q.To);
            end.y = q.Height / M;
            float d = Flat(end - from).magnitude;
            Vector3 mid = from + rail * (0.5f * d / Mathf.Cos(el));
            var r = new Rocket { A = Geo(from), B = Geo(mid), C = q.To, Ya = from.y, Yb = mid.y, Yc = end.y, T0 = q.When, Seconds = Path.Seconds(d * M) };
            r.Go = new GameObject("Illumination rocket");
            r.Go.transform.position = from;
            r.Glow = Quad(r.Go.transform, Mat(new Color(3f, 1.7f, 0.7f, 1f)));
            r.Trail = r.Go.AddComponent<TrailRenderer>();
            r.Trail.sharedMaterial = Mat(Color.white);
            r.Trail.sharedMaterial.mainTexture = Texture2D.whiteTexture;
            r.Trail.time = 7f;
            r.Trail.minVertexDistance = 0.05f;
            r.Trail.startWidth = 0.02f; r.Trail.endWidth = 0.13f;
            r.Trail.startColor = new Color(0.75f, 0.70f, 0.62f, 0.30f); r.Trail.endColor = new Color(0.5f, 0.5f, 0.5f, 0f);
            r.Trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rockets.Add(r);
            Sound(from);
        }

        static void Burst(Rocket r)
        {
            var f = new Flare { G = r.C, Height = r.Yc * M, T0 = r.T0 + r.Seconds, Seed = UnityEngine.Random.value * 100f };
            f.Go = new GameObject("Illumination light");
            f.L = f.Go.AddComponent<Light>();
            f.L.type = LightType.Point;
            f.L.color = new Color(1f, 0.93f, 0.78f);
            f.L.range = cReach.Value / M;
            f.L.shadows = LightShadows.None;
            f.L.renderMode = LightRenderMode.ForcePixel;
            f.L.intensity = 0;
            f.GlowMat = Mat(new Color(1f, 0.9f, 0.7f, 1f));
            f.Glow = Quad(f.Go.transform, f.GlowMat);
            f.Core = Quad(f.Go.transform, Mat(new Color(4f, 3.8f, 3.3f, 1f)));
            if (cSea.Value > 0)
            {
                f.SeaMat = Mat(Color.clear);
                f.Sea = Quad(f.Go.transform, f.SeaMat);
                f.Sea.rotation = Quaternion.Euler(90, 0, 0);
                f.Sea.localScale = Vector3.one * (2f * Radius / M);
            }
            Flares.Add(f);
            Log.LogInfo("Light burning at " + Mathf.RoundToInt(f.Height) + " m");
        }

        // ---------------------------------------------------------------- every frame
        void Update()
        {
            var bad = Folding.FoldWindow.Hover(); if (bad != null) Log.LogWarning(bad);
            if (updateBroken) return;
            try
            {
                if (!InMission()) { shown = null; picked = null; Clear(); return; }
                var sel = Singleton<RenderPosition>.Instance.getSelectedObject();
                if (sel != null)
                {
                    // the panel stays while a contact is clicked, and goes when another own unit is chosen
                    if (sel.IsPlayerUnit) shown = StateOf(sel); else picked = sel;
                }
                if (shown != null && (shown.O == null || shown.O.IsDestroyed)) shown = null;
                if (picked != null && picked.IsDestroyed) picked = null;
                if (shown != null && cKey.Value.IsDown()) FireAtTarget(shown);
                if (GameTime.IsPaused()) return;
                double now = GameTime.missionElapsedTime;
                foreach (var s in Ships.Values)
                {
                    // keep it lit: the next salvo bursts as the last one dies
                    if (!s.Keep || s.O == null || s.O.IsDestroyed || s.Left <= 0 || now < s.Ready || now < s.LitUntil - 20) continue;
                    if (now < s.NextTry && s.NextTry - now < 10) continue;
                    s.NextTry = now + 3;
                    if (Dark()) FireAtTarget(s);
                }
                for (int i = shots.Count - 1; i >= 0; i--)
                    if (now >= shots[i].When) { var q = shots[i]; shots.RemoveAt(i); Launch(q); }
            }
            catch (Exception e) { Broken(e); }
        }

        void LateUpdate()
        {
            if (updateBroken || (rockets.Count == 0 && Flares.Count == 0)) return;
            try
            {
                double now = GameTime.missionElapsedTime;
                var cam = CameraManager.Main;
                Vector3 eye = cam == null ? Vector3.up : cam.transform.position;
                bool moved = tile != Globals._currentCenterTile;
                tile = Globals._currentCenterTile;
                for (int i = rockets.Count - 1; i >= 0; i--)
                {
                    var r = rockets[i];
                    float t = (float)(now - r.T0) / r.Seconds;
                    if (r.Go == null || t < -1) { Kill(r.Go); rockets.RemoveAt(i); continue; }
                    if (t >= 1) { r.Trail.transform.position = Path.At(Up(r.A, r.Ya), Up(r.B, r.Yb), Up(r.C, r.Yc), 1); r.Glow.gameObject.SetActive(false); Kill(r.Go, 7f); rockets.RemoveAt(i); Burst(r); continue; }
                    r.Go.transform.position = Path.At(Up(r.A, r.Ya), Up(r.B, r.Yb), Up(r.C, r.Yc), Path.Ease(t));
                    if (moved) r.Trail.Clear();
                    // the motor burns for the first part of the way
                    bool burns = t < 0.35f;
                    r.Trail.emitting = burns;
                    if (r.Glow.gameObject.activeSelf != burns) r.Glow.gameObject.SetActive(burns);
                    if (burns) Face(r.Glow, eye, 0.05f, 0.006f);
                }
                for (int i = Flares.Count - 1; i >= 0; i--)
                {
                    var f = Flares[i];
                    float age = (float)(now - f.T0), h = f.Height - cSink.Value * age;
                    if (f.Go == null || age > cBurn.Value || age < -5 || h < 2) { Kill(f.Go); Flares.RemoveAt(i); continue; }
                    f.Pos = Up(f.G, h / M);
                    f.Go.transform.position = f.Pos;
                    f.Power = Path.Life(age, cBurn.Value);
                    float p = f.Power * (0.90f + 0.10f * Mathf.PerlinNoise(f.Seed, (float)now * 6f));
                    f.L.intensity = cBright.Value * p;
                    f.GlowMat.color = new Color(1f, 0.9f, 0.7f, 0.55f * p);
                    Face(f.Glow, eye, 1.6f, 0.09f);
                    Face(f.Core, eye, 0.10f, 0.012f);
                    f.Core.localScale *= Mathf.Sqrt(p);
                    if (f.Sea != null) { f.Sea.position = new Vector3(f.Pos.x, 1.5f / M, f.Pos.z); f.SeaMat.color = new Color(1f, 0.93f, 0.78f, cSea.Value * p); }
                }
            }
            catch (Exception e) { Broken(e); }
        }

        void Broken(Exception e)
        {
            updateBroken = true;
            shown = null;
            Log.LogError("Stopped after an error, the game goes on without the rockets: " + e);
            try { Clear(); } catch { }
        }

        static void Clear()
        {
            if (Ships.Count == 0 && rockets.Count == 0 && Flares.Count == 0 && shots.Count == 0) return;
            foreach (var r in rockets) Kill(r.Go);
            foreach (var f in Flares) Kill(f.Go);
            rockets.Clear(); Flares.Clear(); shots.Clear();
            // ships read from a mission file while it loads must stay
            foreach (var k in new List<ObjectBase>(Ships.Keys)) if (k == null) Ships.Remove(k);
        }

        // ---------------------------------------------------------------- how much light falls on a point, 0..1
        internal static float LightOn(Vector3 p)
        {
            float best = 0;
            for (int i = 0; i < Flares.Count; i++)
            {
                var f = Flares[i];
                float x = p.x - f.Pos.x, z = p.z - f.Pos.z, d = Mathf.Sqrt(x * x + z * z) * M;
                if (d < Radius) best = Mathf.Max(best, f.Power * Path.Light(d, Radius));
            }
            return best * Strength;
        }

        // ---------------------------------------------------------------- drawing
        static Material Mat(Color c)
        {
            if (shader == null)
            {
                foreach (var n in new[] { "Sprites/Default", "UI/Default", "Legacy Shaders/Particles/Alpha Blended Premultiply", "Particles/Standard Unlit", "Unlit/Transparent" })
                    if ((shader = Shader.Find(n)) != null) break;
                if (shader == null) throw new Exception("no shader for the glow in this game version");
                Log.LogInfo("Glow drawn with " + shader.name);
            }
            if (soft == null)
            {
                const int n = 128;
                soft = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "illumination glow" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1, k = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * n + x] = new Color(1, 1, 1, k * k * (3 - 2 * k) * k);
                    }
                soft.SetPixels(px);
                soft.Apply();
            }
            return new Material(shader) { mainTexture = soft, color = c, renderQueue = 3100 };
        }

        static Transform Quad(Transform parent, Material m)
        {
            if (quad == null)
            {
                quad = new Mesh { name = "illumination quad" };
                quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                quad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                quad.RecalculateBounds();
            }
            var g = new GameObject("glow");
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g.transform;
        }

        // turn towards the camera; never smaller than a share of the distance, so that it can be seen from afar
        static void Face(Transform t, Vector3 eye, float size, float share)
        {
            Vector3 v = t.position - eye;
            float d = v.magnitude;
            if (d > 0.001f) t.rotation = Quaternion.LookRotation(v);
            t.localScale = Vector3.one * Mathf.Max(size, d * share);
        }

        static void Sound(Vector3 p)
        {
            if (cSound.Value <= 0) return;
            if (whoosh == null)
            {
                const int rate = 22050;
                var a = new float[rate * 5 / 2];
                var rnd = new System.Random(7);
                float low = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    float t = (float)i / rate;
                    low += ((float)rnd.NextDouble() * 2 - 1 - low) * Mathf.Lerp(0.45f, 0.08f, t / 2.5f);
                    a[i] = Mathf.Clamp(low * 1.6f * Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-1.7f * t), -1, 1);
                }
                whoosh = AudioClip.Create("illumination rocket", a.Length, 1, rate, false);
                whoosh.SetData(a, 0);
            }
            var g = new GameObject("Illumination rocket sound");
            g.transform.position = p;
            var s = g.AddComponent<AudioSource>();
            s.clip = whoosh;
            s.spatialBlend = 1;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 1.5f; s.maxDistance = 60f;
            s.dopplerLevel = 0;
            s.volume = Mathf.Clamp01(cSound.Value);
            s.Play();
            Destroy(g, 4f);
        }

        static void Kill(GameObject g, float after = 0)
        {
            if (g == null) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial != null) Destroy(r.sharedMaterial, after);
            Destroy(g, after);
        }

        // ---------------------------------------------------------------- small helpers
        internal static GeoPosition Geo(Vector3 p) { return Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile); }
        internal static Vector3 Local(GeoPosition g) { return Utils.longLatToLocalV3(g, Globals._currentCenterTile); }
        static Vector3 Up(GeoPosition g, float y) { var v = Local(g); v.y = y; return v; }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static string Nm(float m) { return (m / 1852f).ToString("0.0", CultureInfo.InvariantCulture) + " nm"; }

        // ---------------------------------------------------------------- panel
        void OnGUI()
        {
            if (guiBroken || updateBroken || shown == null || shown.O == null) return;
            try
            {
                if (!cDay.Value && !Dark()) return;
                window.Show("Illumination rockets", "Rockets: " + shown.Left, Draw);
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
            if (s == null || s.O == null) return;
            Vector3 p;
            var t = TargetOf(s, out p);
            GUILayout.Label(s.O.DisplayNameFull + ": " + s.Left + " rockets");
            Vector3 q; bool named = false;
            if (t != null) Known(t, out q, out named);
            GUILayout.Label(t == null ? "Target: none, click a contact" : "Target: " + (named ? t.DisplayNameShort : "unidentified contact") + ", " + Nm(Flat(p - s.O.transform.position).magnitude * M));
            GUILayout.Label(s.Status.Length > 0 ? s.Status : "Range " + Nm(cRange.Value));
            if (GUILayout.Button("Light up the target (" + cKey.Value + ")")) FireAtTarget(s);
            if (GUILayout.Button("Light up the sea ahead")) FireAhead(s);
            s.Keep = GUILayout.Toggle(s.Keep, " Keep the target lit");
        }
    }

    internal static class Hooks
    {
        static bool complained;
        static void Complain(string what, Exception e) { if (complained) return; complained = true; Plugin.Log.LogError(what + ": " + e); }

        static float On(ObjectBase t) { return t == null ? 0 : Plugin.LightOn(t.transform.position); }

        // lookouts: a lit target counts as seen with that much more light
        public static void RangePrefix(ObjectBase targetObject, ref float nightVisionLevel, bool useIrLevels)
        {
            if (Plugin.Flares.Count == 0 || useIrLevels) return;
            try { float l = On(targetObject); if (l > nightVisionLevel) nightVisionLevel = l; }
            catch (Exception e) { Complain("Light for lookouts failed", e); }
        }

        // optical gun directors
        public static void DirectorPostfix(SensorSystemVisual __instance, ref float __result)
        {
            if (Plugin.Flares.Count == 0) return;
            try { float l = On(__instance._targetObject); if (l > __result) __result = l; }
            catch (Exception e) { Complain("Light for gun directors failed", e); }
        }

        // guns aimed by their own crews; same rule as the game: error 1 in full light, 3 in the dark
        public static void GunPostfix(WeaponSystemGun __instance, ref GunFcState __result)
        {
            if (Plugin.Flares.Count == 0) return;
            try { float l = On(__instance._targetObject); if (l > 0) __result.Darkness = Mathf.Min(__result.Darkness, 1 + 2 * (1 - l)); }
            catch (Exception e) { Complain("Light for guns failed", e); }
        }

        public static void SplashPostfix(WeaponSystemGun __instance, ref bool __result)
        {
            if (__result || Plugin.Flares.Count == 0) return;
            try { if (On(__instance._targetObject) > 0.35f) __result = true; }
            catch (Exception e) { Complain("Light for spotting failed", e); }
        }

        public static void WritePostfix(IniHandler ini, List<ObjectBase> units)
        {
            try
            {
                foreach (var u in units)
                {
                    Ship s;
                    if (u != null && !string.IsNullOrEmpty(u._sectionName) && Plugin.Ships.TryGetValue(u, out s)) ini.writeValue(u._sectionName, Plugin.KeyLeft, s.Left.ToString(CultureInfo.InvariantCulture));
                }
            }
            catch (Exception e) { Complain("Saving the rockets failed", e); }
        }

        public static void LoadPostfix(ObjectBase obj, string pvKey)
        {
            try
            {
                var s = Plugin.StateOf(obj);
                var ini = s == null ? null : Singleton<SceneCreator>.Instance.MissionIni;
                int n;
                if (ini != null && ini.doesKeyExist(pvKey, Plugin.KeyLeft) && int.TryParse(ini.readValue(pvKey, Plugin.KeyLeft, "", false).Trim(), out n)) s.Left = Mathf.Max(0, n);
            }
            catch (Exception e) { Complain("Loading the rockets failed", e); }
        }
    }
}
