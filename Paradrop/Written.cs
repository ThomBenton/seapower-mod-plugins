// Written - loads that are written in the mods' own files instead of in this plugin (part of the Paradrop plugin since 0.11.0; parachute loads since 0.12.0).
// So a mod with vehicles can give an aircraft of another mod a loadout, and a new vehicle does not need a new plugin. README.md, "Loads from your own mod", has the keys.
//   the loadout's section, added to the aircraft with #!extend aircraft/sov_il76.ini:   [WeaponSystem1AirlandT54]  Airland_Vehicles=sov_t54
//                                                                                       [WeaponSystem1ParadropMix]  Paradrop_Vehicles=sov_btrd*2,sov_2s9
//   the vehicle's own file, land_units/<id>.ini (Shared/Facts.cs):                      [AirTransport]  Name=T-54  Crew=4  ...
// How many squads go along is worked out from the room, the weight and the number of people (class Deck), unless the section says it.
using System;
using System.Collections.Generic;
using System.Globalization;
using SeaPower;
using UnityEngine;
using Written;

namespace Paradrop
{
    public partial class Plugin
    {
        static readonly Dictionary<string, Haul> written = new Dictionary<string, Haul>();       // by aircraft/loadout; null: nothing is written for it
        static readonly Dictionary<string, Load> writtenDrops = new Dictionary<string, Load>();

        // what is written goes before what is built in
        static bool HaulOf(string craft, string loadout, out Haul l)
        {
            string key = craft + "/" + loadout; l = null;
            if ((craft == "sov_il76" || craft == "usaf_c130h") && !string.IsNullOrEmpty(loadout) && !written.TryGetValue(key, out l))              // the holds that have been measured for landings
            {
                try { l = ReadHaul(craft, loadout); }
                catch (Exception e) { l = null; Log.LogError(key + ": its load could not be read from the files: " + e); }
                written[key] = l;
            }
            return l != null || Hauls.TryGetValue(key, out l);
        }

        static bool LoadOf(string craft, string loadout, out Load l)
        {
            string key = craft + "/" + loadout; l = null;
            if ((craft == "sov_il76" || craft == "usaf_c130h" || craft == "usaf_c-130") && !string.IsNullOrEmpty(loadout) && !writtenDrops.TryGetValue(key, out l))
            {
                try { l = ReadDrop(craft, loadout); }
                catch (Exception e) { l = null; Log.LogError(key + ": its load could not be read from the files: " + e); }
                writtenDrops[key] = l;
            }
            return l != null || Types.TryGetValue(key, out l);
        }

        static List<Facts> Vehicles(string list, List<string> say)
        {
            var all = new List<Facts>(); var names = new List<string>(); var count = new Dictionary<string, int>();
            foreach (var p in Ini.List(list))
            {
                var f = Facts.Of(p.Key, Have(p.Key));
                if (Have(p.Key) && !f.Given) Log.LogWarning(p.Key + " has no section [AirTransport] in its file: how it stands and drives in the hold is guessed from its length");
                for (int i = 0; i < p.Value; i++) all.Add(f);
                if (!count.ContainsKey(f.Name)) { names.Add(f.Name); count[f.Name] = 0; }
                count[f.Name] += p.Value;
            }
            foreach (var n in names) say.Add(count[n] + " " + n);
            return all;
        }

        // squads: those written, or as many as fit (fit below 0: the vehicles alone are too much)
        static int HowMany(string key, int asked, int fit, Room h)
        {
            if (fit < 0) Log.LogWarning(key + ": its vehicles are too long or too heavy for the hold (" + h.Tons + " t, " + (h.Front - h.First).ToString("0.0", CultureInfo.InvariantCulture) + " m)");
            if (asked > Mathf.Max(0, fit)) Log.LogWarning(key + ": " + asked + " squads are written, " + Mathf.Max(0, fit) + " fit");
            return asked < 0 ? Mathf.Max(0, fit) : Mathf.Min(asked, Mathf.Max(0, fit));
        }

        static string Say(List<string> say, int squads, int gunners)
        {
            string men = squads == 0 ? "" : squads + (squads == 1 ? " rifle squad" : " rifle squads") + (gunners > 0 ? ", " + gunners + " with an anti-aircraft gunner" : "");
            return string.Join(", ", say.ToArray()) + (say.Count > 0 && men.Length > 0 ? " and " : "") + men;
        }

        static Haul ReadHaul(string craft, string loadout)
        {
            var ini = IniHandler.get("aircraft/" + craft + ".ini"); string sec = "WeaponSystem1" + loadout, key = craft + "/" + loadout;
            string list = Ini.Text(ini, sec, "Airland_Vehicles", ""); int asked = Ini.Whole(ini, sec, "Airland_Squads", -1);
            if (list.Length == 0 && asked < 1) return null;
            var h = Room.Of(craft); var say = new List<string>(); var cars = new List<Wheels>(); var room = new List<double[]>();
            foreach (var f in Vehicles(list, say))
            {
                cars.Add(new Wheels { Id = f.Id, Name = f.Full, Crew = f.Crew, Back = f.Back, Nose = f.Nose, Over = f.GunAhead, Half = f.Half, Lead = f.Lead, Trail = f.Trail, Belly = f.Belly, Stern = f.Stern, Low = f.Low, Backs = f.Backs, Slim = f.Slim, Radar = f.Radar });
                room.Add(new[] { f.Back, f.Nose, f.GunAhead, f.Slim ? 1.0 : 0, f.Tons, f.Crew });
            }
            int squads = HowMany(key, asked, Deck.Squads(room, h), h), gunners = h != Room.Il76 ? 0 : Mathf.Clamp(Ini.Whole(ini, sec, "Airland_Gunners", squads >= 3 ? 1 : 0), 0, squads);
            string title = Say(say, squads, gunners);
            Log.LogInfo(key + ": load read from the files: " + title);
            return new Haul { Title = title, Veh = cars.ToArray(), Squads = squads, Gunners = gunners };
        }

        static Load ReadDrop(string craft, string loadout)
        {
            var ini = IniHandler.get("aircraft/" + craft + ".ini"); string sec = "WeaponSystem1" + loadout, key = craft + "/" + loadout;
            string list = Ini.Text(ini, sec, "Paradrop_Vehicles", ""), squad = Ini.Text(ini, sec, "Paradrop_Squad", ""); int asked = Ini.Whole(ini, sec, "Paradrop_Squads", -1);
            bool side = craft == "usaf_c-130" || (craft == "usaf_c130h" && list.Length == 0), west = craft != "sov_il76"; var h = Room.Of(craft);      // our C-130H: men alone by the side doors, vehicles and who goes with them over the ramp
            if (side && list.Length > 0) { Log.LogWarning(key + ": vehicles can't leave by the side doors, they are left out"); list = ""; }
            if (list.Length == 0 && asked < 1) return null;
            var say = new List<string>(); var cars = new List<Car>(); var room = new List<double[]>(); double gap = 0.15; Facts last = null;
            foreach (var f in Vehicles(list, say))
            {
                cars.Add(new Car { Id = f.Id, Name = f.Full, Short = f.Name, Crew = f.Crew, Long = f.Hull, Nose = f.Nose, Slim = f.Slim, Radar = f.Radar, Riders = f.Riders });
                room.Add(new[] { f.Hull, f.Nose, f.Slim ? 1.0 : 0, f.Tons, f.Crew });
                if (last != null) gap = Math.Max(gap, last.Nose - f.Back + 0.1 - (last.Hull + f.Hull) / 2);          // no gun in the stern of the next one
                last = f;
            }
            gap = Ini.Number(ini, sec, "Paradrop_Gap", (float)gap);
            int fit = side ? 8 : Deck.DropSquads(room, gap, h);                     // C-130: 64 paratroopers
            int squads = HowMany(key, asked, fit, h), gunners = squad.Length > 0 || west ? 0 : Mathf.Clamp(Ini.Whole(ini, sec, "Paradrop_Gunners", squads >= 3 ? 1 : 0), 0, squads);
            var names = new List<string>(); foreach (var c in cars) if (!names.Contains(c.Short)) names.Add(c.Short);
            Log.LogInfo(key + ": parachute load read from the files: " + Say(say, squads, gunners) + (squad.Length > 0 ? " (" + squad + ")" : ""));
            return new Load { Cars = cars.ToArray(), Short = names.Count > 0 ? string.Join(" and ", names.ToArray()) : null, Gap = (float)gap, Squads = squads, Sa7 = gunners, US = west, Squad = squad.Length > 0 ? squad : null };
        }
    }
}
