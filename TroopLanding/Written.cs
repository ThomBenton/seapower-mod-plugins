// Written - loads, squads and doors that are written in the mods' own files instead of in this plugin (part of TroopLanding since 0.10.0).
// A mod with vehicles can give a helicopter of another mod a loadout, and a new armoured vehicle can let its squad out, without a new plugin. README.md, "Loads from your own mod", has the keys.
//   aircraft/<helicopter>.ini, added with #!extend:  [WeaponSystem1AssaultBMP1]  Assault_Vehicles=sov_bmp1   (Assault_Squads=, Assault_Squad=)
//   land_units/<vehicle>.ini:                        [AirTransport]   how it is carried (Shared/Facts.cs)
//                                                    [TroopDismount]  who rides in it, and its doors and way out (class VLayout)
using System;
using System.Collections.Generic;
using SeaPower;
using UnityEngine;
using Written;

namespace Mi24aTroopLanding
{
    public partial class Plugin
    {
        static readonly Dictionary<string, Load> writtenLoads = new Dictionary<string, Load>();   // by helicopter/loadout; null: nothing is written for it
        static readonly Dictionary<string, KeyValuePair<Load, VLayout>> writtenDoors = new Dictionary<string, KeyValuePair<Load, VLayout>>();

        // what is written for this very loadout, then what is built in for it, then the helicopter's ordinary load
        static bool LoadOf(string craft, string loadout, int seats, out Load l)
        {
            string key = craft + "/" + loadout; l = null;
            if (loadout != null && loadout.StartsWith("Assault", StringComparison.OrdinalIgnoreCase) && Layout.Of(craft) != null && !writtenLoads.TryGetValue(key, out l))
            {
                try { l = ReadLoad(craft, loadout, seats); }
                catch (Exception e) { l = null; Log.LogError(key + ": its load could not be read from the files: " + e); }
                writtenLoads[key] = l;
            }
            return l != null || Types.TryGetValue(key, out l) || Types.TryGetValue(craft, out l);
        }

        static Load ReadLoad(string craft, string loadout, int seats)
        {
            var ini = IniHandler.get("aircraft/" + craft + ".ini"); string sec = "WeaponSystem1" + loadout, key = craft + "/" + loadout;
            string list = Ini.Text(ini, sec, "Assault_Vehicles", ""), squad = Ini.Text(ini, sec, "Assault_Squad", ""); int asked = Ini.Whole(ini, sec, "Assault_Squads", -1);
            if (list.Length == 0 && squad.Length == 0 && asked < 0) return null;
            Load usual; Types.TryGetValue(craft, out usual);
            if (squad.Length > 0 && !Figures.IsSquad(squad)) { Log.LogWarning(key + ": the plugin does not know the men of " + squad + ", the squad of the mission's year goes instead"); squad = ""; }
            var load = new Load { Squad = squad.Length > 0 ? squad : usual != null && !usual.Squad.StartsWith("sov_", StringComparison.Ordinal) ? usual.Squad : Era };
            load.Men = Size(load.Squad);
            var hold = HoldSize.Of(craft); var lay = Layout.Of(craft);
            if (list.Length > 0 && (hold == null || lay.Rear == null || lay.Rear.CargoSpots == null)) { Log.LogWarning(key + ": this helicopter can't take vehicles inside, they are left out"); list = ""; }
            var cars = new List<double[]>(); var say = new List<string>();
            foreach (var p in Ini.List(list))
            {
                bool have = Has("land_units/" + p.Key + ".ini");
                if (!have) { Log.LogWarning(key + ": " + p.Key + " is not in any mod that is switched on, it is left out"); continue; }
                var f = Facts.Of(p.Key, true); Item it;
                if (f.Given) it = new Item { Unit = p.Key, Name = f.Full, Crew = f.Crew, Long = f.Mobile ? f.All : 0, Nose = f.Nose, Half = f.Half, Crewmen = f.Crewmen };
                else { it = Cargo(p.Key, Usual(p.Key)); if (it.Long <= 0 && f.Mobile) it.Long = f.All; }
                for (int i = 0; i < p.Value; i++) { load.Cargo.Add(it); if (it.Long > 0) cars.Add(new double[] { it.Long, f.Tons, it.Crew }); }
                say.Add(p.Value + " " + it.Name);
            }
            int most = usual != null ? usual.Squads : 1, fit = hold != null ? Mathf.Min(most, hold.Fit(cars, load.Men, seats)) : Mathf.Min(most, seats / Mathf.Max(1, load.Men));
            if (fit < 0) Log.LogWarning(key + ": its vehicles are too long or too heavy for the hold (" + hold.Length + " m, " + hold.Tons + " t) or carry more people than it has seats (" + seats + ")");
            if (asked > most) Log.LogWarning(key + ": " + asked + " squads are written, the helicopter takes " + most);
            load.Squads = asked < 0 ? Mathf.Max(0, fit) : Mathf.Min(asked, most);
            Log.LogInfo(key + ": load read from the files: " + string.Join(", ", say.ToArray()) + (say.Count > 0 ? " and " : "") + load.Squads + " x " + load.Men + " men (" + load.Squad + ")");
            return load;
        }

        // the crews of the guns and vehicles that are built in
        static int Usual(string unit) { foreach (var l in Types.Values) foreach (var c in l.Cargo) if (c.Unit == unit) return c.Crew; return 3; }

        // a vehicle that carries men: [TroopDismount] in its own file, else what is built in
        static bool DoorsOf(string id, out Load l, out VLayout lay)
        {
            KeyValuePair<Load, VLayout> w;
            if (!writtenDoors.TryGetValue(id, out w))
            {
                try { w = ReadDoors(id); }
                catch (Exception e) { w = new KeyValuePair<Load, VLayout>(null, null); Log.LogError(id + ": [TroopDismount] could not be read: " + e); }
                writtenDoors[id] = w;
            }
            l = w.Key; lay = w.Value ?? VLayout.Of(id);
            return (l != null || VTypes.TryGetValue(id, out l)) && lay != null;
        }

        static KeyValuePair<Load, VLayout> ReadDoors(string id)
        {
            const string sec = "TroopDismount"; var none = new KeyValuePair<Load, VLayout>(null, null);
            if (!Has("land_units/" + id + ".ini")) return none;
            var ini = IniHandler.get("land_units/" + id + ".ini");
            if (!ini.doesSectionExist(sec)) return none;
            string squad = Ini.Text(ini, sec, "Squad", "sov_squad");
            if (squad != Era && !Figures.IsSquad(squad)) { Log.LogWarning(id + ": the plugin does not know the men of " + squad + ", the squad of the mission's year goes instead"); squad = Era; }
            var l = new Load { Squad = squad, Men = Size(squad), Squads = Mathf.Clamp(Ini.Whole(ini, sec, "Squads", 1), 1, 3) };
            VLayout v = null; string doors = Ini.Text(ini, sec, "Doors", "");
            if (ini.doesKeyExist(sec, "SillZ"))
            {
                var d = doors.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i < d.Length; i++) d[i] = d[i].Trim();
                var axes = Ini.Text(ini, sec, "HingeAxes", "").Split('|'); var turn = Row(Ini.Text(ini, sec, "Turn", ""));
                v = new VLayout
                {
                    Doors = d, Axes = new Vector3[d.Length], Turn = new float[d.Length], Seconds = Ini.Number(ini, sec, "Seconds", 1.8f),
                    FloorY = Ini.Number(ini, sec, "FloorY", 1f), SillY = Ini.Number(ini, sec, "SillY", -1f), SillZ = Ini.Number(ini, sec, "SillZ", -3f), FootZ = Ini.Number(ini, sec, "FootZ", -4f), InsideZ = Ini.Number(ini, sec, "InsideZ", -1.5f),
                    Files = Row(Ini.Text(ini, sec, "Files", "0")), Behind = Ini.Number(ini, sec, "Behind", 11f), Spread = Ini.Number(ini, sec, "Spread", 9f), Clear = Ini.Number(ini, sec, "Clear", 6f),
                    Interval = Ini.Number(ini, sec, "Interval", 1f), Timeout = Ini.Number(ini, sec, "Timeout", 45f), Hop = Ini.Yes(ini, sec, "JumpDown"), Side = Ini.Yes(ini, sec, "SideDoors"), SideZ = Ini.Number(ini, sec, "SideZ", 0), Seated = Ini.Text(ini, sec, "Seated", null)
                };
                for (int i = 0; i < d.Length; i++)
                {
                    var a = Row(i < axes.Length ? axes[i] : ""); v.Axes[i] = a.Length == 3 ? new Vector3(a[0], a[1], a[2]).normalized : Vector3.up;
                    v.Turn[i] = i < turn.Length ? turn[i] : 90f;
                }
                if (v.Files.Length == 0) v.Files = new[] { 0f };
                var way = new List<Vector2>(); foreach (var w in Ini.Text(ini, sec, "WayRound", "").Split('|')) { var a = Row(w); if (a.Length == 2) way.Add(new Vector2(a[0], a[1])); }
                if (way.Count == 0) way.Add(new Vector2(0.2f, v.FootZ - 1.1f));
                v.Way = way.ToArray();
            }
            else if (VLayout.Of(id) == null) { Log.LogWarning(id + ": [TroopDismount] does not say where the men come out (SillZ), they stay inside"); return none; }
            Log.LogInfo(id + ": troops read from its file: " + l.Squads + " x " + l.Men + " men (" + l.Squad + ")" + (v != null ? ", doors " + (doors.Length > 0 ? doors : "none") : ""));
            return new KeyValuePair<Load, VLayout>(l, v);
        }

        static float[] Row(string s) { var p = s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries); var r = new float[p.Length]; for (int i = 0; i < r.Length; i++) r[i] = Ini.Number(p[i], 0); return r; }
    }
}
