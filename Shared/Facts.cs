// Facts - what a vehicle's own file says about how it is carried (built into Paradrop and TroopLanding), and small helpers for reading the game's ini files.
// land_units/<id>.ini, section [AirTransport]; the keys are in README.md, "Loads from your own mod". Metres from the vehicle's zero point, tons.
using System;
using System.Globalization;
using SeaPower;

namespace Written
{
    internal static class Ini
    {
        internal static string Text(IniHandler ini, string sec, string key, string without) { return ini != null && ini.doesKeyExist(sec, key) ? (ini.readValue(sec, key, without, false) ?? without).Trim() : without; }
        internal static bool Yes(IniHandler ini, string sec, string key) { return string.Equals(Text(ini, sec, key, ""), "True", StringComparison.OrdinalIgnoreCase); }
        internal static float Number(IniHandler ini, string sec, string key, float without) { return Number(Text(ini, sec, key, ""), without); }
        internal static float Number(string s, float without) { float v; return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : without; }
        internal static int Whole(string s, int without) { int v; return int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : without; }
        internal static int Whole(IniHandler ini, string sec, string key, int without) { return Whole(Text(ini, sec, key, ""), without); }

        // "sov_bmp1*2,sov_sa9" as id and number, in that order
        internal static System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>> List(string s)
        {
            var all = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>>();
            foreach (string part in s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Split('*'); string id = p[0].Trim();
                if (id.Length > 0) all.Add(new System.Collections.Generic.KeyValuePair<string, int>(id, p.Length > 1 ? Math.Max(1, Math.Min(6, Whole(p[1], 1))) : 1));
            }
            return all;
        }
    }

    internal class Facts
    {
        public string Id, Name, Full, Riders, Crewmen; public int Crew = 3; public float Tons = 10, Back = -3.3f, Nose = 3.3f, GunAhead, Half = 1.9f, Lead = 1.9f, Trail = 1.9f, Belly, Stern, Low;
        public bool Given, Mobile = true, Backs, Slim, Radar;                // Given: the section is there
        public float Hull { get { return Nose - GunAhead - Back; } }           // its length without what the gun reaches ahead
        public float All { get { return Nose - Back; } }

        // have: its file is in a mod that is switched on
        internal static Facts Of(string id, bool have)
        {
            const string sec = "AirTransport";
            if (!have) return new Facts { Id = id, Name = id, Full = id };
            var ini = IniHandler.get("land_units/" + id + ".ini");
            float length = Ini.Number(ini, "General", "Length", 6.6f), half = Ini.Number(ini, sec, "TrackHalf", length * 0.3f);
            string name = Ini.Text(ini, sec, "Name", id), squad = Ini.Text(ini, sec, "Squad", ""), none = null;
            return new Facts
            {
                Id = id, Given = ini.doesSectionExist(sec), Name = name, Full = name + (squad.Length > 0 ? ", crew and " + squad : " and crew"), Crew = Math.Max(1, Ini.Whole(ini, sec, "Crew", 3)),
                Mobile = Ini.Yes(ini, "General", "IsMobile"), Tons = Ini.Number(ini, sec, "Weight", Ini.Number(ini, "Physics", "Mass", 10f)),
                Back = Ini.Number(ini, sec, "Back", -length / 2), Nose = Ini.Number(ini, sec, "Nose", length / 2), GunAhead = Ini.Number(ini, sec, "GunAhead", 0),
                Half = half, Lead = Ini.Number(ini, sec, "WheelsToExit", half), Trail = Ini.Number(ini, sec, "WheelsFromExit", half), Belly = Ini.Number(ini, sec, "Belly", 0),
                Stern = Ini.Number(ini, sec, "Stern", 0), Low = Ini.Number(ini, sec, "SternHeight", 0),
                Backs = Ini.Yes(ini, sec, "TailFirst"), Slim = Ini.Yes(ini, sec, "MenBeside"), Radar = Ini.Yes(ini, sec, "RadarOffOnBoard"),
                Riders = Ini.Text(ini, sec, "RidersMesh", none), Crewmen = Ini.Text(ini, sec, "HideOnBoard", none)
            };
        }
    }
}
