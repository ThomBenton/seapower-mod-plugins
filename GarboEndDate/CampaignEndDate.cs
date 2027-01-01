// Campaign End Date: a Dynamic Campaign Mod (DCM) add-on, started by Keel / Anchor Chain.
// 1. Ends chosen campaigns on a set date and lets the war-will meters decide: the side ahead by `margin` points or more wins on terms,
//    closer than that it is an armistice. DCM's own rules (a meter at 0, a side without land) still end a war before that.
// 2. Hands chosen fleets (`aiFleets`) and every base with its aircraft of chosen nations (`aiNations`) on the player's side to the AI when a
//    Theatre Commander campaign starts: the Finnish forces. Only what has no setting of its own: set it to Manual in the command tree and it
//    stays yours.
// No Harmony patch: once a second it looks at DCM's running campaign by reflection and calls DCM's own methods.
// Settings: campaign_ends.json beside this DLL, keyed by the campaign's id.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AnchorChain;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace CampaignEndDate
{
    [ACPlugin(Guid, Name, Version)]
    public class Plugin : IAnchorChainMod
    {
        public const string Guid = "garbo.campaignenddate";
        public const string Name = "Campaign End Date (DCM)";
        public const string Version = "0.2.1";

        public void TriggerEntryPoint()
        {
            var host = new GameObject("CampaignEndDate");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<EndWatcher>();
            Debug.Log("[" + Name + "] " + Version + " loaded.");
        }
    }

    internal sealed class EndRule
    {
        public DateTime EndUtc;
        public double Margin = 10;
        public string Note;
        public List<string> AiFleets = new List<string>(), AiNations = new List<string>();
    }

    public class EndWatcher : MonoBehaviour
    {
        private const string Tag = "[Campaign End Date (DCM)] ";
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private readonly Dictionary<string, EndRule> _rules = new Dictionary<string, EndRule>(StringComparer.OrdinalIgnoreCase);
        private float _next;
        private bool _bound, _broken, _handed;
        private object _seen;

        private PropertyInfo _sim, _decided, _hasPost;
        private FieldInfo _state, _definition, _now, _newRules, _id, _sides, _sideId, _sideName, _player, _command, _fleetId, _sectorId, _setting, _baseId, _nodes, _bases, _baseDefId, _baseNation;
        private MethodInfo _willOf, _end, _tell, _set;
        private Type _endKind, _msgKind, _msgLevel, _automation;

        private void Awake()
        {
            try
            {
                string file = Path.Combine(Path.GetDirectoryName(typeof(EndWatcher).Assembly.Location) ?? ".", "campaign_ends.json");
                if (!File.Exists(file))
                {
                    Debug.LogWarning(Tag + "no campaign_ends.json beside the DLL: nothing to do.");
                    return;
                }
                foreach (JProperty p in ((JObject)JObject.Parse(File.ReadAllText(file))["campaigns"]).Properties())
                {
                    var o = (JObject)p.Value;
                    // (Newtonsoft may hand the time over as a date already: read either way as UTC.)
                    JToken end = o["endUtc"];
                    DateTime at = end.Type == JTokenType.Date
                        ? ((DateTime)end).ToUniversalTime()
                        : DateTime.Parse((string)end, System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
                    var rule = new EndRule { EndUtc = at, Margin = o["margin"] != null ? (double)o["margin"] : 10, Note = (string)o["note"] };
                    if (o["aiFleets"] is JArray fleets)
                        rule.AiFleets.AddRange(fleets.Select(f => (string)f));
                    if (o["aiNations"] is JArray nations)
                        rule.AiNations.AddRange(nations.Select(n => (string)n));
                    _rules[p.Name] = rule;
                    Debug.Log(Tag + p.Name + ": ends " + at.ToString("yyyy-MM-dd HH:mm") + " UTC, margin " + rule.Margin + ", run by the AI: " + string.Join(", ", rule.AiFleets.Concat(rule.AiNations).ToArray()) + ".");
                }
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + "campaign_ends.json can't be read: " + e.Message);
            }
        }

        private bool Bind()
        {
            if (_bound)
                return true;
            Assembly dcm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "DynamicCampaignMod");
            if (dcm == null)
                return false;
            string missing = BindTo(dcm);
            if (missing != null)
            {
                Fail(missing + " was not found in DCM " + dcm.GetName().Version + " (DCM changed?)");
                return false;
            }
            _bound = true;
            Debug.Log(Tag + "bound to the Dynamic Campaign Mod " + dcm.GetName().Version + ".");
            return true;
        }

        // Finds DCM's types and members; the first one missing by name, or null when all are there.
        internal string BindTo(Assembly dcm)
        {
            var types = new Dictionary<string, Type>();
            foreach (string n in new[] { "Game.Session.CampaignSession", "Core.Sim.CampaignSim", "Core.State.CampaignState", "Core.Data.CampaignDefinition", "Core.Data.SideDefinition", "Core.Data.BaseDefinition",
                "Core.Sim.WarWill", "Core.Sim.WarEnding", "Core.State.WarEndKind", "Core.State.MessageKind", "Core.State.MessageLevel", "Core.State.CommandTree",
                "Core.State.CommandNode", "Core.State.Automation" })
                if ((types[n.Substring(n.LastIndexOf('.') + 1)] = dcm.GetType("DynamicCampaignMod." + n)) == null)
                    return n;
            Type state = types["CampaignState"], tree = types["CommandTree"], node = types["CommandNode"];
            _endKind = types["WarEndKind"]; _msgKind = types["MessageKind"]; _msgLevel = types["MessageLevel"]; _automation = types["Automation"];
            _sim = types["CampaignSession"].GetProperty("Sim", Any);
            _state = types["CampaignSim"].GetField("State", Any);
            _definition = state.GetField("Definition", Any);
            _now = state.GetField("Now", Any);
            _newRules = state.GetField("NewRules", Any);
            _player = state.GetField("PlayerSideId", Any);
            _command = state.GetField("Command", Any);
            _decided = state.GetProperty("Decided", Any);
            _id = types["CampaignDefinition"].GetField("id", Any);
            _sides = types["CampaignDefinition"].GetField("sides", Any);
            _sideId = types["SideDefinition"].GetField("id", Any);
            _sideName = types["SideDefinition"].GetField("name", Any);
            _willOf = types["WarWill"].GetMethod("Of", Any, null, new[] { state, typeof(string) }, null);
            _end = types["WarEnding"].GetMethod("End", Any, null, new[] { state, typeof(string), _endKind }, null);
            _tell = state.GetMethods(Any).FirstOrDefault(m => m.Name == "Tell" && m.GetParameters().Length >= 4);
            _hasPost = tree.GetProperty("HasPost", Any);
            _nodes = tree.GetField("Nodes", Any);
            _baseId = node.GetField("BaseId", Any);
            _bases = types["CampaignDefinition"].GetField("bases", Any);
            _baseDefId = types["BaseDefinition"].GetField("id", Any);
            _baseNation = types["BaseDefinition"].GetField("nation", Any);
            _set = tree.GetMethod("Set", Any, null, new[] { node, _automation }, null);
            _fleetId = node.GetField("FleetId", Any);
            _setting = node.GetField("Setting", Any);
            _sectorId = node.GetField("SectorId", Any);
            var members = new Dictionary<string, object>
            {
                { "CampaignSession.Sim", _sim }, { "CampaignSim.State", _state }, { "CampaignState.Definition", _definition }, { "CampaignState.Now", _now },
                { "CampaignState.NewRules", _newRules }, { "CampaignState.PlayerSideId", _player }, { "CampaignState.Command", _command }, { "CampaignState.Decided", _decided },
                { "CampaignDefinition.id", _id }, { "CampaignDefinition.sides", _sides }, { "SideDefinition.id", _sideId }, { "SideDefinition.name", _sideName },
                { "WarWill.Of", _willOf }, { "WarEnding.End", _end }, { "CommandTree.HasPost", _hasPost }, { "CommandTree.Nodes", _nodes }, { "CommandTree.Set", _set },
                { "CommandNode.FleetId", _fleetId }, { "CommandNode.Setting", _setting }, { "CommandNode.BaseId", _baseId }, { "CommandNode.SectorId", _sectorId },
                { "CampaignDefinition.bases", _bases }, { "BaseDefinition.id", _baseDefId }, { "BaseDefinition.nation", _baseNation },
            };
            return members.Where(m => m.Value == null).Select(m => m.Key).FirstOrDefault();
        }

        private void Fail(string why)
        {
            _broken = true;
            Debug.LogError(Tag + "off: " + why);
        }

        private void Update()
        {
            if (_broken || _rules.Count == 0 || Time.unscaledTime < _next)
                return;
            _next = Time.unscaledTime + 1f;
            try
            {
                if (!Bind())
                    return;
                object sim = _sim.GetValue(null, null);
                if (sim != null)
                    Check(_state.GetValue(sim));
            }
            catch (Exception e)
            {
                Fail(e.ToString());
            }
        }

        internal void Check(object state)
        {
            object def = state == null ? null : _definition.GetValue(state);
            string id = def == null ? null : (string)_id.GetValue(def);
            EndRule rule;
            if (id == null || !_rules.TryGetValue(id, out rule))
                return;
            if (!ReferenceEquals(_seen, state))
            {
                _seen = state;
                _handed = false;
                Debug.Log(Tag + "watching " + id + ": ends " + rule.EndUtc.ToString("yyyy-MM-dd HH:mm") + " UTC.");
            }
            if (!_handed)
                _handed = HandOver(state, def, rule);
            if (!(bool)_newRules.GetValue(state) || (bool)_decided.GetValue(state, null))
                return;
            var now = (DateTime)_now.GetValue(state);
            if (now >= rule.EndUtc)
                End(state, def, id, rule, now);
        }

        // Theatre Commander: the named fleets and nations' bases to the AI, unless they have a setting already (a save carried on, or the
        // player's own choice).
        private bool HandOver(object state, object def, EndRule rule)
        {
            object tree = _command.GetValue(state);
            if (tree == null || rule.AiFleets.Count + rule.AiNations.Count == 0)
                return tree != null;
            // (Career: everything outside the player's own post is the AI's already.)
            if ((bool)_hasPost.GetValue(tree, null))
                return true;
            List<object> nodes = ((IEnumerable)_nodes.GetValue(tree)).Cast<object>().ToList();
            if (!nodes.Any(n => _fleetId.GetValue(n) != null))
                return false;
            var bases = new HashSet<string>(((IEnumerable)_bases.GetValue(def)).Cast<object>()
                .Where(b => rule.AiNations.Contains((string)_baseNation.GetValue(b))).Select(b => (string)_baseDefId.GetValue(b)));
            var given = new List<string>();
            foreach (object node in nodes)
            {
                // (A sector carries its fleet's id too: it follows the fleet, so only the fleet itself is set.)
                string fleet = _sectorId.GetValue(node) == null ? (string)_fleetId.GetValue(node) : null, at = (string)_baseId.GetValue(node);
                if ((fleet == null || !rule.AiFleets.Contains(fleet)) && (at == null || !bases.Contains(at)) || _setting.GetValue(node).ToString() != "Inherit")
                    continue;
                _set.Invoke(tree, new[] { node, Enum.Parse(_automation, "Automatic") });
                given.Add(fleet ?? at);
            }
            Debug.Log(Tag + "handed to the AI: " + string.Join(", ", given.ToArray()) + ".");
            return true;
        }

        private void End(object state, object def, string id, EndRule rule, DateTime now)
        {
            List<object> sides = ((IEnumerable)_sides.GetValue(def)).Cast<object>().ToList();
            if (sides.Count < 2)
                return;
            string a = (string)_sideId.GetValue(sides[0]), b = (string)_sideId.GetValue(sides[1]);
            string an = (string)_sideName.GetValue(sides[0]) ?? a, bn = (string)_sideName.GetValue(sides[1]) ?? b;
            double wa = (double)_willOf.Invoke(null, new[] { state, a }), wb = (double)_willOf.Invoke(null, new[] { state, b });
            string winner = Math.Abs(wa - wb) < rule.Margin ? null : wa > wb ? a : b;
            string score = (rule.Note ?? "The war is over") + ". War will: " + an + " " + wa.ToString("0") + ", " + bn + " " + wb.ToString("0") + ". "
                           + (winner == null ? "Less than " + rule.Margin.ToString("0") + " points apart: an armistice."
                               : "Ahead by " + Math.Abs(wa - wb).ToString("0") + ": " + (winner == a ? an : bn) + ", who dictate the peace.");
            if (_tell != null)
            {
                ParameterInfo[] ps = _tell.GetParameters();
                var args = new object[ps.Length];
                args[0] = (string)_player.GetValue(state);
                args[1] = score;
                args[2] = Enum.Parse(_msgKind, "Other");
                args[3] = Enum.Parse(_msgLevel, "Alert");
                for (int i = 4; i < ps.Length; i++)
                    args[i] = ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
                _tell.Invoke(state, args);
            }
            _end.Invoke(null, new[] { state, winner, Enum.Parse(_endKind, winner == null ? "Armistice" : "Terms") });
            Debug.Log(Tag + id + " ended at " + now.ToString("yyyy-MM-dd HH:mm") + " UTC. " + score);
        }
    }
}
