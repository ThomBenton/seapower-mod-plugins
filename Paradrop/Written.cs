// Written - loads that are written in the mods' own files instead of in this plugin (part of the Paradrop plugin since 0.11.0).
// So a mod with vehicles can give an aircraft of another mod a loadout, and a new vehicle does not need a new plugin. README.md, "Loads from your own mod", has the keys.
//   the loadout's section, added to the aircraft with #!extend aircraft/sov_il76.ini:   [WeaponSystem1AirlandT54]  Airland_Vehicles=sov_t54
//   the vehicle's own file, land_units/<id>.ini:                                        [AirTransport]  Name=T-54  Crew=4  ...
// How many squads go along is worked out from the room, the weight and the number of people (Deck.Squads), unless the section has Airland_Squads.
using System;
using System.Collections.Generic;
using System.Globalization;
using SeaPower;
using UnityEngine;

namespace Paradrop
{
    public partial class Plugin
    {
        static readonly Dictionary<string, Haul> written = new Dictionary<string, Haul>();       // by aircraft/loadout; null: nothing is written for it

        // the load of a landing: built in, or written in the files
        static bool HaulOf(string craft, string loadout, out Haul l)
        {
            string key = craft + "/" + loadout;
            if (Hauls.TryGetValue(key, out l)) return true;
            if (craft != "sov_il76" || string.IsNullOrEmpty(loadout)) return false;              // the only hold that has been measured for landings
            if (!written.TryGetValue(key, out l))
            {
                try { l = ReadHaul(craft, loadout); }
                catch (Exception e) { l = null; Log.LogError(key + ": its load could not be read from the files, it flies empty: " + e); }
                written[key] = l;
            }
            return l != null;
        }

        static Haul ReadHaul(string craft, string loadout)
        {
            var ini = IniHandler.get("aircraft/" + craft + ".ini"); string sec = "WeaponSystem1" + loadout, key = craft + "/" + loadout;
            string list = Text(ini, sec, "Airland_Vehicles", "");
            if (list.Length == 0) return null;
            var cars = new List<Wheels>(); var room = new List<double[]>(); var names = new List<string>(); var count = new Dictionary<string, int>();
            foreach (string part in list.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Split('*'); string id = p[0].Trim(); int n = p.Length > 1 ? Mathf.Clamp(Whole(p[1], 1), 1, 6) : 1;
                if (id.Length == 0) continue;
                string name; double tons; var w = ReadWheels(id, out name, out tons);
                for (int i = 0; i < n; i++) { cars.Add(w); room.Add(new[] { w.Back, w.Nose, w.Over, w.Slim ? 1.0 : 0, tons, w.Crew }); }
                if (!count.ContainsKey(name)) { names.Add(name); count[name] = 0; }
                count[name] += n;
            }
            if (cars.Count == 0) return null;
            int fit = Deck.Squads(room), squads = Whole(Text(ini, sec, "Airland_Squads", ""), -1);
            if (fit < 0) Log.LogWarning(key + ": its vehicles are too long or too heavy for the hold (" + Deck.Tons + " t, " + (Deck.Front - Deck.First).ToString("0.0", CultureInfo.InvariantCulture) + " m)");
            if (squads < 0) squads = Mathf.Max(0, fit);
            else if (squads > fit) { Log.LogWarning(key + ": " + squads + " squads are written, " + Mathf.Max(0, fit) + " fit"); squads = Mathf.Max(0, fit); }
            int gunners = Mathf.Clamp(Whole(Text(ini, sec, "Airland_Gunners", ""), squads >= 3 ? 1 : 0), 0, squads);
            var say = new List<string>(); foreach (var n in names) say.Add(count[n] + " " + n);
            string title = string.Join(", ", say.ToArray()) + (squads == 0 ? "" : " and " + squads + (squads == 1 ? " rifle squad" : " rifle squads") + (gunners > 0 ? ", " + gunners + " with an anti-aircraft gunner" : ""));
            Log.LogInfo(key + ": load read from the files: " + title);
            return new Haul { Title = title, Veh = cars.ToArray(), Squads = squads, Gunners = gunners };
        }

        // a vehicle from its own file. All in metres from its zero point; what is missing is taken from its length, and its real ends are measured on the model once it is on board
        static Wheels ReadWheels(string id, out string name, out double tons)
        {
            const string sec = "AirTransport";
            name = id; tons = 0;
            if (!Have(id)) return new Wheels { Id = id, Name = id, Crew = 3, Back = -3.3f, Nose = 3.3f, Half = 1.9f };          // its mod is off: the aircraft stays empty and says so
            var ini = IniHandler.get("land_units/" + id + ".ini");
            if (!ini.doesSectionExist(sec)) Log.LogWarning(id + " has no section [" + sec + "] in its file: how it stands and drives in the hold is guessed from its length");
            float length = Number(ini, "General", "Length", 6.6f);
            name = Text(ini, sec, "Name", id);
            tons = Number(ini, sec, "Weight", Number(ini, "Physics", "Mass", 10f));
            float half = Number(ini, sec, "TrackHalf", length * 0.3f);
            return new Wheels
            {
                Id = id, Name = name + (Text(ini, sec, "Squad", "").Length > 0 ? ", crew and " + Text(ini, sec, "Squad", "") : " and crew"), Crew = Mathf.Max(1, Whole(Text(ini, sec, "Crew", ""), 3)),
                Back = Number(ini, sec, "Back", -length / 2), Nose = Number(ini, sec, "Nose", length / 2), Over = Number(ini, sec, "GunAhead", 0),
                Half = half, Lead = Number(ini, sec, "WheelsToExit", half), Trail = Number(ini, sec, "WheelsFromExit", half), Belly = Number(ini, sec, "Belly", 0),
                Stern = Number(ini, sec, "Stern", 0), Low = Number(ini, sec, "SternHeight", 0),
                Backs = Yes(ini, sec, "TailFirst"), Slim = Yes(ini, sec, "MenBeside"), Radar = Yes(ini, sec, "RadarOffOnBoard")
            };
        }

        static string Text(IniHandler ini, string sec, string key, string without) { return ini != null && ini.doesKeyExist(sec, key) ? (ini.readValue(sec, key, without, false) ?? without).Trim() : without; }
        static bool Yes(IniHandler ini, string sec, string key) { return string.Equals(Text(ini, sec, key, ""), "True", StringComparison.OrdinalIgnoreCase); }
        static float Number(IniHandler ini, string sec, string key, float without) { float v; return float.TryParse(Text(ini, sec, key, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : without; }
        static int Whole(string s, int without) { int v; return int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : without; }
    }
}
