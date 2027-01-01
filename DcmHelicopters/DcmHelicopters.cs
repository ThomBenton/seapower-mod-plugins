// Campaign Helicopters: an add-on for the Dynamic Campaign Mod (DCM), started by Keel / Anchor Chain.
// DCM writes every flyer with a base on land as [TaskforceNAircraftM]. The game then loads a helicopter as an aeroplane and its position
// becomes NaN. This add-on corrects the battle file right after DCM has written it, before the game loads it:
//   - each helicopter's section becomes [TaskforceNHelicopterM], the aeroplanes left are numbered again from 1;
//   - every reference to them (formations, triggers, names) and the two counts follow;
//   - helicopters start and fly at 500 ft instead of a jet's height.
// Whether a type is a helicopter is DCM's own answer (its catalogue, read from the game). A battle without one is left as written.
// One Harmony patch: a postfix on DCM's MissionWriter.Write. On any error DCM's file stays as it was.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using AnchorChain;
using HarmonyLib;
using UnityEngine;

namespace DcmHelicopters
{
    [ACPlugin(Guid, Name, Version)]
    public class Plugin : IAnchorChainMod
    {
        public const string Guid = "garbo.dcmhelicopters";
        public const string Name = "Campaign Helicopters (DCM)";
        public const string Version = "0.1.0";

        public void TriggerEntryPoint()
        {
            var host = new GameObject("DcmHelicopters");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<Binder>();
            Debug.Log("[" + Name + "] " + Version + " loaded.");
        }
    }

    // Waits for DCM to be loaded, patches it once, then stops.
    public class Binder : MonoBehaviour
    {
        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next)
                return;
            _next = Time.unscaledTime + 1f;
            Assembly dcm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "DynamicCampaignMod");
            if (dcm == null)
                return;
            enabled = false;
            try
            {
                Patch.Apply(dcm);
                Debug.Log(Patch.Tag + "bound to the Dynamic Campaign Mod " + dcm.GetName().Version + ".");
            }
            catch (Exception e)
            {
                Debug.LogError(Patch.Tag + "not active, DCM changed? " + e.Message);
            }
        }
    }

    public static class Patch
    {
        public const string Tag = "[" + Plugin.Name + "] ";
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static void Apply(Assembly dcm)
        {
            Type writer = dcm.GetType("DynamicCampaignMod.Game.Battle.MissionWriter") ?? throw new MissingMemberException("MissionWriter");
            MethodInfo write = writer.GetMethods(Any).SingleOrDefault(m => m.Name == "Write" && m.ReturnType == typeof(string)
                && m.GetParameters().Any(p => p.Name == "stores")) ?? throw new MissingMemberException("MissionWriter.Write");
            Type session = dcm.GetType("DynamicCampaignMod.Game.Session.CampaignSession");
            _sim = session == null ? null : session.GetProperty("Sim", Any);
            new Harmony(Plugin.Guid).Patch(write, postfix: new HarmonyMethod(typeof(Patch).GetMethod(nameof(After), Any)));
        }

        private static PropertyInfo _sim;
        private static readonly Dictionary<string, bool> Known = new Dictionary<string, bool>();

        // `stores`: DCM's catalogue of the game's units; the running campaign's own when none was given.
        private static void After(string __result, object stores)
        {
            try
            {
                object catalog = stores;
                if (catalog == null)
                {
                    object sim = _sim == null ? null : _sim.GetValue(null, null);
                    FieldInfo field = sim == null ? null : sim.GetType().GetField("Catalog", Any);
                    PropertyInfo property = sim == null ? null : sim.GetType().GetProperty("Catalog", Any);
                    catalog = field != null ? field.GetValue(sim) : property != null ? property.GetValue(sim, null) : null;
                }
                MethodInfo find = catalog == null ? null : catalog.GetType().GetMethod("Aircraft", Any, null, new[] { typeof(string) }, null);
                if (find == null)
                {
                    Debug.LogWarning(Tag + "DCM's catalogue can't be read: the battle is left as it is.");
                    return;
                }
                List<string> moved;
                string text = MissionFile.Fix(File.ReadAllText(__result, Encoding.UTF8), type => IsHelicopter(catalog, find, type), out moved);
                if (moved.Count == 0)
                    return;
                File.WriteAllText(__result, text, new UTF8Encoding(false));
                Debug.Log(Tag + Path.GetFileName(__result) + ": " + moved.Count + " helicopter(s) written as helicopters: " + string.Join(", ", moved.ToArray()) + ".");
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + "the battle is left as DCM wrote it: " + (e.InnerException ?? e).Message);
            }
        }

        private static bool IsHelicopter(object catalog, MethodInfo find, string type)
        {
            bool known;
            if (Known.TryGetValue(type, out known))
                return known;
            object spec = find.Invoke(catalog, new object[] { type });
            FieldInfo field = spec == null ? null : spec.GetType().GetField("Helicopter", Any);
            if (field == null)
                throw new MissingMemberException("AircraftSpec.Helicopter");
            return Known[type] = (bool)field.GetValue(spec);
        }
    }

    // The battle file itself. Nothing of the game or of DCM in here.
    public static class MissionFile
    {
        public const int Feet = 500;
        private static readonly Regex Section = new Regex(@"^\[(Taskforce\d+)Aircraft(\d+)\]\s*$");
        private static readonly Regex AnyRef = new Regex(@"(Taskforce\d+)Aircraft(\d+)(?!\d)");
        private static readonly Regex Count = new Regex(@"^NumberOf(Taskforce\d+)(Aircraft|Helicopters)=(\d+)\s*$");

        public static string Fix(string text, Func<string, bool> isHelicopter, out List<string> moved)
        {
            moved = new List<string>();
            string newLine = text.Contains("\r\n") ? "\r\n" : "\n";
            List<string> lines = text.Replace("\r\n", "\n").Split('\n').ToList();

            // Who is what, in the order they stand in the file.
            var units = new List<(string Side, int Number, string Type)>();
            for (int i = 0; i < lines.Count; i++)
            {
                Match m = Section.Match(lines[i]);
                if (!m.Success)
                    continue;
                string type = lines.Skip(i + 1).TakeWhile(l => !l.StartsWith("[")).Where(l => l.StartsWith("Type=")).Select(l => l.Substring(5).Trim()).FirstOrDefault();
                units.Add((m.Groups[1].Value, int.Parse(m.Groups[2].Value), type));
            }
            var names = new Dictionary<string, string>();
            var helicopters = new Dictionary<string, int>();
            foreach (var side in units.GroupBy(u => u.Side))
            {
                // (Helicopters the file may have already keep their numbers.)
                int helos = lines.Select(l => Count.Match(l)).Where(m => m.Success && m.Groups[1].Value == side.Key && m.Groups[2].Value == "Helicopters").Select(m => int.Parse(m.Groups[3].Value)).FirstOrDefault();
                int planes = 0, more = 0;
                foreach (var unit in side.OrderBy(u => u.Number))
                {
                    string was = unit.Side + "Aircraft" + unit.Number;
                    if (!string.IsNullOrEmpty(unit.Type) && isHelicopter(unit.Type))
                    {
                        more++;
                        names[was] = unit.Side + "Helicopter" + ++helos;
                        moved.Add(names[was] + " " + unit.Type);
                    }
                    else
                        names[was] = unit.Side + "Aircraft" + ++planes;
                }
                helicopters[side.Key] = more;
            }
            if (moved.Count == 0)
                return text;

            var done = new List<string>();
            var hasCount = new HashSet<string>(lines.Select(l => Count.Match(l)).Where(m => m.Success && m.Groups[2].Value == "Helicopters").Select(m => m.Groups[1].Value));
            bool low = false;
            foreach (string line in lines)
            {
                Match count = Count.Match(line);
                if (count.Success && helicopters.TryGetValue(count.Groups[1].Value, out int n) && n > 0)
                {
                    string side = count.Groups[1].Value;
                    int was = int.Parse(count.Groups[3].Value);
                    if (count.Groups[2].Value == "Helicopters")
                        done.Add("NumberOf" + side + "Helicopters=" + (was + n));
                    else
                    {
                        done.Add("NumberOf" + side + "Aircraft=" + (was - n));
                        if (!hasCount.Contains(side))
                            done.Add("NumberOf" + side + "Helicopters=" + n);
                    }
                    continue;
                }
                string now = AnyRef.Replace(line, m => names.TryGetValue(m.Value, out string to) ? to : m.Value);
                if (now.StartsWith("["))
                    low = Regex.IsMatch(now, @"^\[Taskforce\d+Helicopter\d+\]");
                else if (now.StartsWith("Action_Units="))
                    low = now.Substring(13).Split(',').All(u => Regex.IsMatch(u.Trim(), @"^Taskforce\d+Helicopter\d+$"));
                if (low && now.StartsWith("GeoPosition="))
                    now = Lower(now, 2);
                else if (low && (now.StartsWith("Waypoints=") || now.StartsWith("WaypointsLoopData=") || now.StartsWith("Action_UnitWaypoints=")))
                    now = Lower(now, 1);
                done.Add(now);
            }
            return string.Join(newLine, done.ToArray());
        }

        // The height of each point brought down to Feet: the number at `index` of each comma list (a waypoint x,height,z; GeoPosition lat,lon,height).
        private static string Lower(string line, int index)
        {
            int at = line.IndexOf('=') + 1;
            IEnumerable<string> points = line.Substring(at).Split('|').Select(point =>
            {
                int orders = point.IndexOf('/');
                string head = orders < 0 ? point : point.Substring(0, orders), rest = orders < 0 ? "" : point.Substring(orders);
                string[] parts = head.Split(',');
                int i = parts[0].Trim() == "geo" ? 3 : index;
                if (parts.Length > i && double.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double feet) && feet > Feet)
                    parts[i] = Feet.ToString();
                return string.Join(",", parts) + rest;
            });
            return line.Substring(0, at) + string.Join("|", points.ToArray());
        }
    }
}
