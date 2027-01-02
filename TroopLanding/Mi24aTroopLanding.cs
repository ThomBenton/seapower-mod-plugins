// Helicopter Troop Landing (Mi-24A, Mi-4A, Mi-6A, Mi-8TV, Mi-26, Mi-2URN, Mi-24D) and troop dismount (Pbv 302, BTR-152) - BepInEx 5 plugin for Sea Power 0.9.3 (own code, written against the game's Seapower-Scripts.dll)
// The helicopter flies to the landing zone, lands on open ground, opens its cabin doors, lets its men out and takes off again.
// The men become ordinary land units (sov_squad, eight men each) under the player's orders. What differs between the types (doors, ways
// out, wheels, speed) is in the class Layout. The same file is shipped in several mods; only one copy of it runs.
// 0.6.0: the Mi-6A (sov_mi6, Warsaw Pact Air Power): rear clamshell doors and two loading ramps; all its squads walk out down the ramps at once,
// each to its own place round the helicopter (class Rear).
// 0.6.1: the Mi-8TV (sov_mi8tv): a sliding door on the port side (Layout.Move) and rear clamshell doors; three squads, one after another.
// 0.6.2: Mi-6A clamshells hinged along their slanted front edges (Thomas's photo marks), 80 degrees; ramps after the doors; men walk aft between the doors.
// 0.6.3: the Mi-26 (sov_mi26, Warsaw Pact Air Power): two clamshell doors swing out sideways, then the lower door with its ramp drops to the ground;
// four squads walk down the ramp in two files (class Rear, with its own way round the doors: Rear.Way).
// 0.6.4: the Mi-2URN (pol_mi2urn): the port rear cabin door, hinged at its front edge, swings 85 degrees forward; one squad of eight.
// 0.6.5: the Mi-24D (sov_mi24d): the same split cabin doors and ways out as the Mi-24A, its own door meshes, wheels and nose.
// 0.6.6: cargo units besides the squads (Load.Cargo, Rear.CargoSpots): the Mi-6A also brings an SA-7 team (wp_sa-7_launcher) and a ZU-23-2
// (sov_zu23). They come down the ramps first, the gun on both ramps, and are set up behind the tail; then the squads walk out (class Mover).
// 0.7.0: land vehicles (class Veh, VLayout): the Swedish Pbv 302 (swe_pbv302) stops, opens its two rear doors, lets a squad of eight (swe_squad) walk out
// and gather behind it, and shuts the doors. Panel button or Ctrl+L on the selected vehicle; "Mi24aLanding_Auto=True" in the mission makes it dismount at its
// last waypoint. The squad figures (class Figures) now serve both sov_squad and swe_squad.
// 0.7.1: troops (and cargo) come with the loadout "Assault" only. The mission key TroopLanding_Troops=True puts them in any loadout, 0 leaves them out.
// 0.7.2: sling loads (Layout.Sling): with the loadout "Sling" the Mi-6A starts in the air with a Ural-375 and its ZU-23 (wp_aaa_ural_zu-23)
// hanging under it on a cable and sling legs. "Set down the load" (or TroopLanding_Auto) flies it to the last waypoint, hovers, lowers the
// load onto the ground, lets it go and flies on. While it hangs the load is a real unit with HasControl off (hidden from sensors, weapons and
// triggers) and swings as a damped pendulum; the helicopter is held to SpeedFactor of its top speed.
// 0.7.3: the slung load is made after the scan of all units, not during it (0.7.2 stopped with "Collection was modified" and left the load in the air).
// 0.7.4: each squad type has its own running pictures (Figures.Set): swe_squad reads assets/swe_squad/models/swe_squad_run.bin, the Swedish soldiers
// with Ak 5, ksp 58 and Grg m/86 that the Strf 90 squads use too; sov_squad keeps sov_squad_run.bin. A type without its own file falls back to sov_squad's.
// 0.7.5: the slung load stays on its cable. The game draws a land unit from a separate model root (_objectResourcesRoot) that it copies from
// the unit in Update, and turns a mobile unit's body back to non-kinematic after spawning, so the load showed a frame late and sagged between
// frames. Now the pendulum steps with the helicopter's physics step, and every pose sets the unit, its body (kept kinematic) and its model root.
// 0.7.6: the Mi-26's doors, wheels and way out fit its new model (2.0, from drawings). Needs sov_mi26.obj 2.0.
// 0.7.7: the sling legs end on the load's corners. When the load is hooked on, its drawn model is measured (mesh bounds under
// _objectResourcesRoot): the legs go to the corners at 80 % of its height, and it hangs by its real bottom and centre, not by guesses.
// 0.7.8: squads in the distance (class Figures): a third, simple running man for <man>_lod2 ("FAR2" at the end of the run file, optional), the whole squad as one
// mesh in <id>_man1_lod3 (hidden while the men are on their way out), and next to no work for squads that are out of sight or standing still.
// 0.7.9: the Mi-26's three side doors with steps open too (mi26_door_f, _l, _r in sov_mi26.obj and .ini; without them nothing changes).
// 0.8.0: the sling load is measured from its full-detail model only (_lod0Parent), never from its damage models or collider meshes;
// 0.7.7 took everything under the model root and got the Ural 9.7 x 18.4 m, so the legs spread far past the truck.
// 0.9.0: the BTR-152 family (sov_btr152, _btr152v, _btr152v1, _btr152k1, _btre152v): one rear door, hinged on the port side with the spare wheel on it, swings
// 90 degrees; the men come out in one file, stoop in the door and jump down the last metre (VLayout.Hop). Two squads of eight, one in the roofed K1.
// 0.9.1: a load per loadout ("<helicopter>/<loadout>=..." in the config). The Mi-6A's loadout "AssaultBTR" carries one BTR-152V1 with its two squads
// inside (built in as sov_mi6/AssaultBTR=sov_squad*8*0+sov_btr152v1*18). It waits deep in the hold (Item.Long), drives down the ramps to its place
// behind the tail and is then an ordinary vehicle: Ctrl+L dismounts it. If the Mi-6 lands by itself (TroopLanding_Auto) the BTR dismounts at once.
// A carried vehicle has HasControl off, a kinematic body and no spawn height correction, and its drawn model follows it every frame.
// 0.9.2: the sling load is measured in the frame its LOD 0 meshes really hang under (the model root, else the unit, else the LOD 0 parent itself).
// 0.8.0 measured against the model root while the meshes were elsewhere, so the size was right but the offset put the truck far from its ropes.
// An offset larger than the load itself is now refused (it hangs by its zero point), and the log gives the frame and the offset.
// 0.9.3: seated troops in the BTR-152V1 (VLayout.Seated = "btr152v1_man"): sixteen figures btr152v1_man01..16 (+ _lod1) in its OBJ and ini. While the
// vehicle stands idle the last n of them are shown for n troops on board (so also while it rides in the Mi-6A); when the men get out, each figure
// disappears as its man leaves the door, man01 (nearest the door) first. Shown and hidden by scale, as the walkers are (the game's level of detail
// switching turns objects on and off).
// 0.9.4: the sling legs go to the load's lower corners (SlingSpec.Attach, 35 % of its measured height: bumper and frame level on the Ural), and the
// Mi-6A's legs are 4.5 m (were 3.5) so they run steeper past the cab. Thomas's 0.9.2 test: the load hung right under the ring at last.
// 0.9.5: two more Mi-6A loadouts: "AssaultBRDM" (a BRDM-1 and a 2P32 Falanga carrier, sov_brdm1 mod) and "AssaultASU" (two ASU-57 with their crews and
// a rifle squad, sov_asu57 mod). Vehicles with a length (Item.Long) now wait one behind the other in the hold, the first to leave nearest the sill.
// 0.9.6: the ZPU-4 (sov_zpu4, four 14.5 mm, in Warsaw Pact Air Power) as cargo. The Mi-6A's loadout "AssaultZPU4" carries four squads, an SA-7 team and
// one ZPU-4 with its crew of five (built in as sov_mi6/AssaultZPU4=sov_squad*8*4+wp_sa-7_launcher*3+sov_zpu4*5). Its Item.Long is 8 m though the gun is
// 4.5 m, so that it waits behind the SA-7 team (at InsideZ) and not on top of it.
// 0.9.7: vehicles in the Mi-26 (Rear.CargoSpots): loadouts "AssaultBTR" (a BTR-152V1 with two squads inside, two more in the cabin), "AssaultBRDM" (a 2P32
// and a BRDM-1; the 2P32 rides at the rear, where the hold is high enough for its raised rails), "AssaultASU" (two ASU-57 and two squads) and "AssaultZPU4"
// (two ZPU-4, an SA-7 team and four squads). The Mi-26's hold floor rises towards the nose (Rear.Slope), and its vehicles follow the floor and the ramp
// with two axles (Mover.Half) instead of turning about their middle at the sill. The other helicopters are as before. A load without squads in the cabin
// no longer reports "The troops can't get out".
// 0.9.8: the SA-9 Gaskin (sov_sa9, BRDM-2 with Strela-1, own mod) as cargo. The Mi-6A's loadout "AssaultSA9" carries one SA-9 with its crew of three
// and two rifle squads (built in as sov_mi6/AssaultSA9=sov_squad*8*2+sov_sa9*3), about 8.9 t of the 12 t. Its launcher stays folded in the hold.
// 0.9.9: two more Mi-26 loadouts: "AssaultSA9" (two SA-9 on the BRDM-2, sov_sa9 mod) and "AssaultUral57" (the stock Ural with a 57 mm S-60, and a rifle
// squad). The S-60's gun crew stands 3.4 m above the ground, too high for the hold: an item's crew figures (Item.Crewmen) are hidden while it is carried and
// shown when it has parked. Needs sov_mi26.obj of 30 Dec 2026, 14:00 or later (the older one has a panel across the top of the rear opening).
// 0.9.10: guns and teams from the hold (ZPU-4, ZU-23-2, SA-7) ended up at sea level, under the ground wherever the land is higher. createLandUnit makes a unit at
//        height 0 and the game lifts it to the ground once, soon after; the end point was read before that. The game lifts only units that can move back up later.
//        The end point now gets the ground's own height.
// 0.9.9 also: everything set down takes over the weapon status (hold, tight, free) of the helicopter or vehicle that brought it; the game starts such units on
// "tight", so they did not open fire by themselves even when their helicopter was on "free".
// The game keeps command of the helicopter all the time (it can be seen, hit and ordered); from the last part of the approach until it is
// back in the air the plugin places it after each of the game's own steps. The troops on board are the game's own ground cargo, so they
// show in the unit window, are saved with the game and count in mission conditions (MinimumTroops, UnitsInTheArea with UnitTypes=sov_squad).
// 0.9.11: two more Mi-6A loadouts, so each vehicle can be picked on its own in the mission editor: "AssaultBRDM1" (a BRDM-1 with its crew and two rifle
//        squads, sov_mi6/AssaultBRDM1=sov_squad*8*2+sov_brdm1*2) and "Assault2P32" (a 2P32 Falanga carrier with its crew and two squads). The vehicles are
//        now also in Warsaw Pact Air Power itself (BTR-152V1, BRDM-1, 2P32, ASU-57, SA-9), so the pack needs no vehicle mods.
// 0.9.12: the BMD-1 (sov_bmd1). Its troop hatch behind the turret opens forward; five paratroopers (sov_squad5: the first five men of sov_squad, same OBJ and run file) climb out,
//        walk aft over the engine deck and jump down from the stern. Built in as loads too: sov_mi6/AssaultBMD (one BMD-1 and two rifle squads, about 10 t of 12 t) and
//        sov_mi26/AssaultBMD (two and two squads, about 18 t of 20 t); they need the loadout AssaultBMD in the helicopter's ini and the BMD-1 mod.
// 0.9.13: the BTR-D (sov_btrd), dropped from the Il-76 by the Paradrop plugin. The hood behind its cabin opens forward; a squad of eight (sov_squad) climbs out,
//        walks aft over the engine deck and jumps down from the stern, as on the BMD-1.
// 0.9.14: the modern Russian squad (rus_squad, its own mod) in the Mi-24D, loadout "AssaultModern" (built in as sov_mi24d/AssaultModern=rus_squad*8). If that mod is not
//        switched on the helicopter carries the ordinary sov_squad instead (Fit). The figures of rus_squad are moved here from now on; the list is left in the AppDomain
//        (Figures.Handled) so that Modern Squads 0.1.1 and later keeps its hands off them: two plugins changing the same meshes would leave men stuck in a running pose.
// 0.9.15: mission key TroopLanding_WeaponStatus=Free|Tight|Hold (helicopter section): the squads and cargo units that get out have this weapon status. Without it they take
//        over the helicopter's, as before. So a helicopter can hold its fire while the men it has landed fight.
// 0.9.16: the BMD-2 (sov_bmd2) and BMD-3 (sov_bmd3), dropped from the Il-76 by the Paradrop plugin. Five paratroopers (sov_squad5) climb out through the hatch behind the turret,
//        walk aft over the engine deck and jump down from the stern, as on the BMD-1.
// 0.9.18: the BMP-1 (sov_bmp1): two rear doors, a squad of eight (sov_squad) in two files, as the BMP-2.
// 0.9.17: the BMP-2 (sov_bmp2): two rear doors, a squad of eight (sov_squad) in two files. The BTR-90 (sov_btr90): two-part doors in both sides (VLayout.Side), four men out on each side;
//        it carries the modern Russian squad (rus_squad), or sov_squad when that mod is not switched on (Fit, now also for vehicles).
// 0.9.19: the UH-1D and UH-1H (usa_uh1d, usa_uh1h, mod usa_uh1) with a US air cavalry squad (us_cav_squad). The cabin doors are always slid back: nothing opens, and the
//        men get out on both sides at once. The squad is seen sitting in the cabin (Layout.Seated: uh1_man01..08, odd = port, even = starboard, nearest the door first);
//        each man's seated figure is hidden as his running one appears.
// 0.9.20: the BMD-4 and BMD-4M (sov_bmd4, sov_bmd4m). Five modern Russian soldiers (rus_squad5: the first five men of rus_squad, same OBJ and run file) climb out behind the turret and jump
//        down from the stern; the BMD-4M also folds down the plate across the way out. Without the mod Modern Russian Infantry they carry sov_squad5. The deck the men walk on may slope
//        (VLayout.SillY), also for the BMD-3, whose men used to walk a little inside the deck.
// 0.9.21: troops of the vehicle's own time. The BMP-1, BTR-D, BMD-1 and BMD-2 carry Soviet soldiers of about 1970 (sov_1970_squad, sov_1970_squad5), the BMP-2 and BMD-3 Russian ones of about
//        2000 (rus_2000_squad, rus_2000_squad5), or those of 1970 in a mission before 1994. Where those soldiers are not switched on: sov_squad and sov_squad5 as before (Fit). A game saved
//        with an older version keeps the men it had.
// 0.9.22: the new Soviet and Russian soldiers in the Mi-6A. Three loadouts with the same load as "Assault" (six squads of eight, an SA-7 team and a ZU-23-2), each with its own men:
//        "Assault1970" (sov_1970_squad), "Assault2000" (rus_2000_squad, or the 1970 men in a mission before 1994) and "AssaultModern" (rus_squad). Built in as
//        sov_mi6/Assault1970=sov_1970_squad*8*6+wp_sa-7_launcher*3+sov_zu23*5 and the same for the other two. Where those soldiers are not switched on: sov_squad (Fit).
//        The squads of 1970 and 2000 get their own names in the unit window.
// 0.9.23: the same two loadouts for the Mi-24D: "Assault1970" (sov_1970_squad) and "Assault2000" (rus_2000_squad), one squad of eight, beside its "AssaultModern".
// 0.9.24: "Assault1970", "Assault2000" and "AssaultModern" now work in every helicopter that carries sov_squad with "Assault" (Mi-2URN, Mi-4A, Mi-6A, Mi-8TV, Mi-24A, Mi-24D, Mi-26): the same load
//        with other men. Nothing has to be added here for them; the helicopter only needs the loadout in its own ini and the names file. First used by the Mi-24A, whose mod brings the three
//        squads along. A helicopter in a saved game lets out the squad it had on board.
// 0.9.25: the new soldiers in the Mi-26. "Assault1970", "Assault2000" and "AssaultModern" carry four squads of one kind (sov_mi26/Assault1970=sov_1970_squad*8*4 and so on). The squads of
//        its other loads ("Assault" and those with vehicles) are men of the mission's year (era_squad): sov_1970_squad before 1994, rus_2000_squad until 2017, rus_squad from 2018, as
//        from the Il-76. Without those soldiers' files: sov_squad as before. A game saved with an older version lands the squads it had.
// 0.9.27: the men of a team of six (and five) are found again when they leave a helicopter: their meshes carry the name of the whole squad (us_2000_squad_man1). In 0.9.26 none
//        was found ("0 figures"), so the team from the MH-6 stood at its place at once instead of stepping off the benches. Now also a warning in the log when that happens.
// 0.9.26: the MH-6 Little Bird (usa_mh6, mod usa_littlebird). Six men sit outside on two benches, three on each side, and step off on both sides at once. "Assault2000" carries
//        us_2000_squad6, "Assault2025" us_2025_squad6: the first six men of us_2000_squad and us_2025_squad, same OBJ and run file, as the squads of five. A helicopter with
//        several loads of men has a set of seated figures for each: mh6_man01_2000, mh6_man01_2025 and so on, the ending is that of the loadout "Assault...".
// 0.9.32: no error in the log any more when the window is opened or folded.
// 0.10.2: the Swedish Hkp 4A, 4B, 4C and 4D (swe_hkp4a to swe_hkp4d, mod swe_hkp4; Boeing Vertol 107). The upper hatch goes up into the tail, the ramp drops to the ground and three
//        squads walk out in two files. "Assault" carries swe_squad (about 1970), "Assault2000" swe_2000_squad (M90).
// 0.10.1: the Swedish Hkp 3B and Hkp 3C (swe_hkp3b, swe_hkp3c, mod swe_hkp3; Agusta-Bell 204B). Both sliding doors come a little out of their frames and run aft along the narrowing
//        hull (Move with Turn), eight men get out on both sides. "Assault" carries swe_squad (about 1970), "Assault2000" swe_2000_squad (M90), which is a new squad here.
// 0.10.0: loads of helicopters, and the squad and doors of armoured vehicles, can be written in the mods' own files (Written.cs): another mod can give a helicopter a loadout
// with its own vehicle, without a new plugin. What is written goes before what is built in; the built-in loads are unchanged.
// 0.9.31: picking up with the Mi-24A and Mi-24D: men who come from astern run round the stub wings to the door, not through them (Layout.Wing).
// 0.9.30: the window takes clicks over the maximised map too (reported on the Workshop). The game's interface (Noesis) takes every click that lies over something of its own, and the map is
//        such a thing. While the mouse is over the window the plugin sets the game's own switch for that, MouseControlState.setMouseIsOverUIWindow, as the game's debug windows do.
// 0.9.29: picking troops up again (asked for on the Workshop). "Pick up troops" (Ctrl+Alt+L, or TroopLanding_PickUp=True in a mission): the helicopter lands beside the nearest own squad
//        that fits, near its last waypoint if it has one; the men run to the doors, climb in, the squad leaves the map (the game's own despawnObject) and the helicopter takes off. Several
//        squads within 200 m are taken one after another while there is room. It can land them again. Helicopters with seated figures only take their own kind of squad.
// 0.9.28: 1) the panels fold up to a small button, which is how they start (asked for on the Workshop). Click it to open, "-" to fold; drag it by its left edge. Open or folded, and
//        where it stands, is remembered in the config. 2) fast roping from the MH-6 (Layout.Fast): "Rope the troops down" (Ctrl+Shift+L, or TroopLanding_Rope=True in a mission). It hovers
//        10 m up, 25 m over forest and towns, lets a rope down from the bar on each side, the men slide down one after another, the ropes are dropped and it flies on. Slopes of up to
//        25 degrees, forest and towns are allowed, water is not. The men's picture on the rope comes at the end of the run file ("ROP1"); without it the jumping one is used.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using SeaPower;

namespace Mi24aTroopLanding
{
    internal enum Phase { Flying, Armed, Approach, Down, Ground, Up }

    internal class Heli
    {
        public Helicopter H;
        public string Squad;                 // land unit carried
        public int Men, Squads;              // in one squad, and how many squads it can carry
        public List<Plugin.Item> Cargo = new List<Plugin.Item>();   // guns and teams carried besides the squads (rear ramp only)
        public Layout L;
        public int Wave;                     // squads let out on this landing
        public Phase Phase;
        public bool Seeded, NoTroops, ForceTroops, Auto, AutoDone, HasZone, FixedZone;
        public ObjectBase.WeaponStatus? Fire;    // of the men who get out; null = the helicopter's own
        public GeoPosition Zone;             // landing zone, in degrees so that the game may move its map origin
        public Vector2 Off, Vel;             // metres and m/s from the zone, x east-ish, y = Unity z
        public float Y, Vy;                  // metres above sea level (the model's own zero point)
        public float Yaw, Pitch, Roll, StartY;
        public double Since;
        public bool Gear, Wait, Unloaded, SquadOut;
        public Vector3 Normal = Vector3.up;
        public float RestY;                  // height of the zero point when it stands on its wheels
        public GeoPosition From;             // where an automatic landing came from
        public string Status = "";
        public string Zoned = "";            // what is wrong with the zone
        public readonly List<Walker> Walkers = new List<Walker>();
        public readonly List<Mover> Movers = new List<Mover>();
        // sling
        public bool SlingMode, SlingFlight, SlingDone, LoadKinematic, HookKnown;
        public LandUnit Load;
        public Vector3 LoadOff, LoadVel, HookPrev, HookVel;  // metres and m/s; HookPrev in the world
        public Vector3 LoadPos; public Quaternion LoadRot;   // last pose given to the load
        public float SpeedOrig;
        public Transform[] Ropes;
        public double NextCheck;
        public Hinge[] Doors;                // cabin door halves, null until looked for
        public float DoorAt;                 // 0 shut, 1 open
        public List<Transform[]> Seats;      // seated figures, each with its lower levels of detail
        public int SeatsShown = -1;
        // picking up
        public bool Picking, PickFirst, Took, CanPick;
        public LandUnit Fetch;
        public readonly List<Walker> Boarders = new List<Walker>();
        // fast roping
        public bool Roping, RopeFirst;       // this time by rope; the mission asks for it
        public float Hover;                  // metres between the skids and the ground
        public Transform[] Lines;            // the ropes, port and starboard
        public Vector3[] LineTop;            // where they were let go
        public float LineOut, LineFall, LineV, Sway;
        public bool LinesDone;
    }

    internal enum VPhase { Idle, Stopping, Opening, Out, Closing }

    // a land vehicle with troops in it (Pbv 302): it stops, opens its rear doors, the men walk out and gather behind it
    internal class Veh
    {
        public LandUnit U;
        public string Squad;
        public int Men, Squads;
        public VLayout L;
        public VPhase Phase;
        public bool Seeded, NoTroops, Auto, AutoDone, SawWaypoints, WasMobile;
        public double Since;
        public string Status = "";
        public Hinge[] Doors;
        public float DoorAt;                 // 0 shut, 1 open
        public readonly List<Walker> Walkers = new List<Walker>();
        public List<Transform[]> Seats;      // seated figures, nearest the door first; each with its lower levels of detail
        public int SeatsShown = -1;
    }

    // how a vehicle's doors and ways out are laid out; metres in the vehicle's frame (x right, z ahead, y above the ground it stands on)
    internal class VLayout
    {
        public string[] Doors; public Vector3[] Axes; public float[] Turn;   // mesh names (their beginnings), hinge axis and how far each turns
        public float Seconds = 1.8f;
        public float FloorY, SillZ, FootZ, InsideZ;      // floor of the troop compartment, the door sill, where the men step down, where the files start inside
        public float SillY = -1f;                        // height of the floor at the sill where it slopes; below zero: FloorY
        public float[] Files;                            // sideways offsets of the files of men
        public Vector2[] Way;                            // from the foot of the step round the open doors, for a file on the right (x is mirrored for the left)
        public float Behind = 9f, Spread = 9f, Clear = 7f;   // squad's distance behind the vehicle, sideways step between squads, far enough for the doors to shut
        public float Interval = 0.9f, Timeout = 40f;
        public bool Hop;                                 // stoop in the door and jump down from the sill, instead of walking down
        public bool Side; public float SideZ;            // doors in both sides: InsideZ, SillZ and FootZ are then minus the distances from the middle line, SideZ is where the doors are along the vehicle,
                                                         // and Files only says which side (-1 port, 1 starboard)
        public string Doorway { get { return Side ? "side" : "rear"; } }
        internal Vector3 At(float file, float y, float z) { return Side ? new Vector3(Mathf.Sign(file) * -z, y, SideZ) : new Vector3(file, y, z); }
        public string Seated;                            // seated figures <Seated>01, 02, ... (and _lod1, _lod2), nearest the door first; null: none

        // Pbv 302: two doors at the rear, hinged at the outer edges of the rear plate (x +-1.06 m, z -2.30 m), swing out and aft 105 degrees. Eight men
        // in two files, down a 0.6 m step. Door cut: Documents\Sea Power\Pbv302\doors\make_doors.py
        static readonly VLayout Pbv302 = new VLayout
        {
            Doors = new[] { "pbv302_door_l", "pbv302_door_r" },
            Axes = new[] { Vector3.up, Vector3.up }, Turn = new[] { 105f, -105f },
            Seconds = 1.8f, FloorY = 0.60f, SillZ = -2.42f, FootZ = -3.05f, InsideZ = -1.25f, Files = new[] { -0.38f, 0.38f },
            Way = new[] { new Vector2(1.05f, -4.7f) }, Behind = 9f, Clear = 7f
        };

        // BTR-152 family: one door in the rear plate (x -0.41..0.40 m, z -3.07 m, sill 1.0 m up), hinged at its port edge, 90 degrees, no more: the spare
        // wheel on it would go into the rear plate. One file between the benches. Model scripts: Documents\Sea Power\BTR-152
        static VLayout Seat(VLayout l, string seated) { l.Seated = seated; return l; }
        static VLayout Btr(string mesh, float floor)
        {
            return new VLayout
            {
                Doors = new[] { mesh + "_door" }, Axes = new[] { Vector3.up }, Turn = new[] { 90f },
                Seconds = 2.0f, FloorY = floor, SillZ = -3.13f, FootZ = -4.05f, InsideZ = -1.95f, Files = new[] { 0f }, Hop = true,
                Way = new[] { new Vector2(0.25f, -5.2f) }, Behind = 11.5f, Spread = 13f, Clear = 7f, Interval = 0.95f, Timeout = 50f
            };
        }
        // BMD-1: one hatch in the roof behind the turret (x +-0.60 m, z -1.17..-0.51 m), hinged at its front edge, 80 degrees. One file, over the engine deck
        // (1.23 m up) between the raised sides and down from the stern (z -2.70 m). Model scripts: Documents\Sea Power\BMD-1
        static readonly VLayout Bmd1 = new VLayout
        {
            Doors = new[] { "bmd1_hatch" }, Axes = new[] { Vector3.right }, Turn = new[] { 80f },
            Seconds = 1.8f, FloorY = 1.24f, SillZ = -2.68f, FootZ = -3.75f, InsideZ = -0.95f, Files = new[] { 0f }, Hop = true,
            Way = new[] { new Vector2(0.2f, -4.8f) }, Behind = 10.5f, Clear = 6f, Interval = 1.1f, Timeout = 40f
        };
        // BMD-2: the hull of the BMD-1, so the same hatch and the same way out. Model scripts: Documents\Sea Power\BMD-2 and BMD-3
        static VLayout Bmd2()
        {
            return new VLayout
            {
                Doors = new[] { "bmd2_hatch" }, Axes = new[] { Vector3.right }, Turn = new[] { 80f },
                Seconds = 1.8f, FloorY = 1.24f, SillZ = -2.68f, FootZ = -3.75f, InsideZ = -0.95f, Files = new[] { 0f }, Hop = true,
                Way = new[] { new Vector2(0.2f, -4.8f) }, Behind = 10.5f, Clear = 6f, Interval = 1.1f, Timeout = 40f
            };
        }
        // BMD-3: a hatch behind the turret (x +-0.55 m, z -1.77..-1.01 m), hinged at its front edge, 80 degrees. One file down the trough over the engine, which falls
        // from 1.30 to 1.01 m, and down from the stern (z -2.90 m)
        static VLayout Bmd3()
        {
            return new VLayout
            {
                Doors = new[] { "bmd3_hatch" }, Axes = new[] { Vector3.right }, Turn = new[] { 80f },
                Seconds = 1.8f, FloorY = 1.40f, SillY = 1.02f, SillZ = -2.95f, FootZ = -4.05f, InsideZ = -1.40f, Files = new[] { 0f }, Hop = true,
                Way = new[] { new Vector2(0.2f, -5.1f) }, Behind = 11.5f, Clear = 6f, Interval = 1.1f, Timeout = 40f
            };
        }
        // BMD-4: the hull of the BMD-3. BMD-4M: a lid behind the turret (x -0.71..0.58 m, z -1.40..-1.07 m), hinged at its front edge, 80 degrees, and the plate across the front of the trough
        // between the engine covers (x -0.35..0.22 m), hinged at its foot, folds aft on to the floor. One file along the trough (1.50 m up) and down from the stern (z -3.00 m).
        // Model scripts: Documents\Sea Power\BMD-4 and BMD-4M
        static VLayout Bmd4() { VLayout v = Bmd3(); v.Doors = new[] { "bmd4_hatch" }; return v; }
        static VLayout Bmd4m()
        {
            return new VLayout
            {
                Doors = new[] { "bmd4m_hatch", "bmd4m_flap" }, Axes = new[] { Vector3.right, Vector3.right }, Turn = new[] { 80f, -86f },
                Seconds = 2.0f, FloorY = 1.53f, SillY = 1.50f, SillZ = -3.02f, FootZ = -4.30f, InsideZ = -1.25f, Files = new[] { -0.06f }, Hop = true,
                Way = new[] { new Vector2(0.2f, -5.4f) }, Behind = 11.5f, Clear = 6f, Interval = 1.1f, Timeout = 40f
            };
        }
        // BMP-2: two doors in the stern (x +-0.02..0.94 m, sill 0.61 m up, z -3.02 m), hinged at their outer edges along the leaning stern plate, 105 degrees. Two files, stooping:
        // the doorway is only 0.9 m high. Model scripts: Documents\Sea Power\BMP-2 and BTR-90
        static VLayout Bmp2()
        {
            return new VLayout
            {
                Doors = new[] { "bmp2_door_l", "bmp2_door_r" }, Axes = new[] { new Vector3(0, 0.9795f, -0.2014f), new Vector3(0, 0.9795f, -0.2014f) }, Turn = new[] { 105f, -105f },
                Seconds = 1.8f, FloorY = 0.63f, SillZ = -3.10f, FootZ = -3.85f, InsideZ = -2.10f, Files = new[] { -0.48f, 0.48f }, Hop = true,
                Way = new[] { new Vector2(0.75f, -5.3f) }, Behind = 10.5f, Clear = 6f, Interval = 1.0f, Timeout = 40f
            };
        }
        // BMP-1: as the BMP-2; doorway x +-0.03..0.92 m, 0.95 m high, sill 0.53 m up, z -3.09 m. Model scripts: Documents\Sea Power\BMP-1
        static VLayout Bmp1()
        {
            VLayout v = Bmp2();
            v.Doors = new[] { "bmp1_door_l", "bmp1_door_r" };
            v.Axes = new[] { new Vector3(0, 0.9759f, -0.2181f), new Vector3(0, 0.9759f, -0.2181f) };
            v.FloorY = 0.55f; v.SillZ = -3.16f; v.FootZ = -3.90f;
            return v;
        }
        // BTR-90: a door in each side between the second and third wheels (z -0.62..0.09 m). The upper half swings up about its top edge, the lower half folds out and becomes a
        // step 0.87 m above the ground. The men go out to both sides, four and four, and round behind the vehicle
        static VLayout Btr90()
        {
            return new VLayout
            {
                Doors = new[] { "btr90_upper_l", "btr90_lower_l", "btr90_upper_r", "btr90_lower_r" }, Axes = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }, Turn = new[] { -100f, 50f, 100f, -50f },
                Seconds = 1.8f, FloorY = 0.92f, InsideZ = -0.30f, SillZ = -1.80f, FootZ = -2.75f, Side = true, SideZ = -0.27f, Files = new[] { -1f, 1f }, Hop = true,
                Way = new[] { new Vector2(3.1f, -2.6f), new Vector2(2.6f, -5.4f) }, Behind = 11f, Clear = 5f, Interval = 1.1f, Timeout = 40f
            };
        }
        // BTR-D: a hood behind the cabin (x +-0.62 m, z -1.41..-0.59 m), hinged at its front edge, 80 degrees. One file of eight over the engine deck
        // (1.23 m up) between the raised sides and down from the stern (z -2.92 m). Model scripts: Documents\Sea Power\BTR-D
        static readonly VLayout Btrd = new VLayout
        {
            Doors = new[] { "btrd_hatch" }, Axes = new[] { Vector3.right }, Turn = new[] { 80f },
            Seconds = 1.8f, FloorY = 1.24f, SillZ = -2.90f, FootZ = -3.97f, InsideZ = -1.05f, Files = new[] { 0f }, Hop = true,
            Way = new[] { new Vector2(0.2f, -5.0f) }, Behind = 11.5f, Clear = 6f, Interval = 1.1f, Timeout = 50f
        };
        static readonly Dictionary<string, VLayout> All = new Dictionary<string, VLayout>
        {
            { "swe_pbv302", Pbv302 }, { "sov_bmd1", Bmd1 }, { "sov_btrd", Btrd }, { "sov_bmd2", Bmd2() }, { "sov_bmd3", Bmd3() }, { "sov_bmd4", Bmd4() }, { "sov_bmd4m", Bmd4m() }, { "sov_bmp1", Bmp1() }, { "sov_bmp2", Bmp2() }, { "sov_btr90", Btr90() },
            { "sov_btr152", Btr("btr152", 1.00f) }, { "sov_btr152v", Btr("btr152v", 1.00f) }, { "sov_btr152v1", Seat(Btr("btr152v1", 1.00f), "btr152v1_man") },
            { "sov_btr152k1", Btr("btr152k1", 1.00f) }, { "sov_btre152v", Btr("btre152v", 1.06f) }
        };
        internal static VLayout Of(string id) { VLayout l; return id != null && All.TryGetValue(id, out l) ? l : null; }
    }

    // a cabin door or half of one, turned from shut: by Euler angles (Angle), or Deg degrees about Axis while the opening goes from From to To
    internal class Hinge { public Transform T; public Quaternion Shut; public Vector3 Angle, Axis, Pos, Move; public float Deg, From, To = 1; }   // Move: a sliding door (out, then along)

    // a hold opened at the tail with ramps down to the ground (Mi-6A); metres in the helicopter's frame from the zero point (y up)
    internal class Rear
    {
        public float FloorY, SillZ, FootZ, InsideZ, RampX;    // hold floor, its rear edge, foot of the ramps, where the files start, ramp centres
        public float Interval = 0.9f, Clear = 22f, Timeout = 240f;
        public Vector2[] Spots;                                // where the squads gather (x to starboard, y ahead), in the order they are used
        public Vector2[] Way;                                  // from the foot of the ramp round the open doors, for the starboard file (x is mirrored for port); null = the Mi-6A's
        public Vector2[] CargoSpots;                           // where cargo units (guns, teams) are set up; null = no cargo
        public float Slope;                                    // the hold floor rises this much per metre ahead of the sill; above 0 = cargo follows floor and ramp with two axles
        public float SillGap = 0.2f, Gap = 0.2f;               // the first vehicle's end from the sill, and between vehicles in the hold (m)
        public Vector2 CargoTurn;                              // cargo turns aside here before it reaches the tail boom's low parts (x mirrored for port places); zero = straight to its place
        internal float Floor(float z) { return FloorY + Slope * Mathf.Max(0f, z - SillZ); }
        public float CargoSpeed = 1.6f, CargoInterval = 4.5f;  // m/s, and seconds between two cargo units on the ramps
    }

    // a load slung under the helicopter: metres in the helicopter's frame from its zero point
    internal class SlingSpec
    {
        public string Loadout, Unit, Name;
        public float HookY, HookZ, Rope = 12f, Legs = 3.5f, LoadHeight = 3f, HalfWidth = 1.2f, HalfLength = 3.4f;   // hook, cable to the ring, ring down to where the legs end, that point's height above the load's bottom, and corners
        public float Attach = 0.35f;                                // where the legs end on a measured load, as a share of its height (low corners: bumpers, frame)
        public float SpeedFactor = 0.6f, Drag = 0.06f, Damp = 0.25f;
        public float Hang { get { return -HookY + Rope + Legs + LoadHeight; } }
        public bool Measured; public int Tries;                     // set from the load's drawn model when it is first hooked on
        public Vector3 Origin;                                      // from the load's bottom centre to its zero point, in its own axes (Unity units)   // from the zero point to the load's bottom, hanging straight
    }

    // a cargo unit (gun, team) taken down the ramps in one piece to where it is set up
    internal class Mover
    {
        public LandUnit U; public Transform Heli;
        public readonly List<Vector3> Way = new List<Vector3>();   // helicopter's frame (/M) until it starts, then the world
        public Vector3 FinalPos; public Quaternion FinalRot;
        public float Delay, Gone, Speed, ClearM;
        public int OnRamp;                                         // the first points of Way are on the floor and the ramps (heights kept); the rest on the ground
        public bool Started, Done, Clear;
        public float Half;                                         // metres from its middle to each axle when it follows the floor with two axles; 0 = its middle only
        public List<Transform> Hidden; public List<Vector3> HiddenScale;   // crew figures too tall for the hold, shown again when it has parked
        public bool Vehicle, Dismount;                             // a vehicle gets its control back when it is out; Dismount: its troops get out at once
    }

    // one way out of the cabin, in metres in the helicopter's frame (x right, z ahead, y above the ground it stands on)
    internal class Exit
    {
        public int Side;                     // -1 port, 1 starboard, 0 the tail end
        public Vector3 In, Edge, Step;       // inside the cabin, edge of the floor or lowered door, first step on the ground (for the port side or the port file)
        public float[] Files;                // sideways offsets of the files of men
        public Vector2[] Round;              // way to a squad on the other side (or, for the tail end, to either side); x is towards the side he leaves by
        public Vector2 Ground;               // where the ground must be good for it
    }

    // fast ropes, metres in the helicopter's frame from the zero point
    internal class FastSpec { public float X, Y, Z, Low = 10f, High = 25f, Interval = 2.6f; }

    internal class Layout
    {
        public string[] Doors; public Vector3[] Open;    // mesh names (their beginnings) and how far each turns
        public Exit[] Exits;
        public bool Gear;                    // wheels that fold
        public float Sit, Squat;             // how it stands on its wheels: pitch in degrees (minus = nose up) and how much lower the zero point then is, metres
        public float Fast, Nose, Main, Track;            // approach speed m/s, wheels ahead of and behind the zero point, half the track
        public Vector3[] Axes; public float[] Turn, From, To; // instead of Open: each door turns Turn degrees about its axis in its share of the time
        public Vector3[] Move;                           // sliding doors, metres in the helicopter's frame: x and y first (out of the frame), then z (along the side); null = none slide
        public float Seconds = 1.8f, Zone = 15f;          // doors from shut to open; radius of good ground for landing
        public Rear Rear;
        public float Wing;                               // stub wings behind the doors: men who come from astern run round them, this far out (m); 0 = nothing in the way
        public SlingSpec Sling;
        public FastSpec Ropes;                           // fast ropes; null = it only lands
        public string Seated;                            // beginning of the names of the seated figures, 01.. (odd = port, even = starboard); null = none

        static readonly Layout Mi24a = new Layout
        {
            Doors = new[] { "mi24a_door_cabup_l", "mi24a_door_cabup_r", "mi24a_door_cabdn_l", "mi24a_door_cabdn_r" },
            Open = new[] { new Vector3(0, 0, -96f), new Vector3(0, 0, 96f), new Vector3(0, 0, 107f), new Vector3(0, 0, -107f) },
            Gear = true, Fast = 65f, Nose = 3.1f, Main = -1.25f, Track = 1.5f, Wing = 5.5f,      // the wings reach 3.58 m out from z -0.38 m aft, about a metre above the ground
            Exits = new[] { Mi24Door(-1), Mi24Door(1) }
        };
        static Exit Mi24Door(int side)
        {
            return new Exit
            {
                Side = side, In = new Vector3(0.60f, 1.02f, 1.12f), Edge = new Vector3(1.33f, 0.90f, 1.12f), Step = new Vector3(2.1f, 0, 1.12f), Files = new[] { 0.22f, -0.22f },
                Round = new[] { new Vector2(2.7f, 3.0f), new Vector2(2.5f, 6.4f), new Vector2(1.2f, 7.6f), new Vector2(-1.2f, 7.8f) }, Ground = new Vector2(5f, 1.1f)
            };
        }
        // Mi-4A: a door on the port side, hinged at its rear edge, behind the main wheel, and two clamshell doors under the tail boom
        static readonly Layout Mi4a = new Layout
        {
            Doors = new[] { "mi4_dcab", "mi4_clam_l", "mi4_clam_r" },
            Open = new[] { new Vector3(0, -110f, 0), new Vector3(0, 90f, 0), new Vector3(0, -90f, 0) },
            Gear = false, Fast = 48f, Nose = 2.72f, Main = -1.16f, Track = 1.9f, Sit = -2.36f, Squat = 0.112f,   // the main wheels of the model hang 0.16 m higher than the nose wheels
            Exits = new[]
            {
                new Exit
                {
                    Side = -1, In = new Vector3(0.60f, 0.97f, -1.62f), Edge = new Vector3(1.10f, 0.97f, -1.72f), Step = new Vector3(2.75f, 0, -1.80f), Files = new[] { 0f },
                    Round = new[] { new Vector2(3.4f, 0.5f), new Vector2(2.7f, 6.4f), new Vector2(1.2f, 7.6f), new Vector2(-1.2f, 7.8f) }, Ground = new Vector2(5f, -1.7f)
                },
                new Exit
                {
                    Side = 0, In = new Vector3(0, 0.97f, -2.10f), Edge = new Vector3(0, 0.97f, -2.50f), Step = new Vector3(0, 0, -3.75f), Files = new[] { 0.42f, -0.42f },
                    Round = new[] { new Vector2(1.6f, -5.0f), new Vector2(4.2f, -4.6f) }, Ground = new Vector2(0, -5f)
                }
            }
        };
        // Mi-6A: two clamshell doors hinged along their slanted front edges swing out and down 80 degrees, then two ramps unfold from the hold
        // floor down to the ground. Hinges and angles from build_doors.py (Documents\Sea Power\Mi-6\doors\door_spec.json).
        static readonly Layout Mi6 = new Layout
        {
            Doors = new[] { "mi6_clam_r", "mi6_clam_l", "mi6_ramp_r", "mi6_ramp_l" },
            Open = new[] { Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero },
            Axes = new[] { new Vector3(-0.085113f, -0.691296f, 0.717542f), new Vector3(-0.085113f, 0.691296f, -0.717542f), Vector3.right, Vector3.right },
            Turn = new[] { 80f, 80f, -211.95f, -211.95f }, From = new[] { 0f, 0f, 0.55f, 0.55f }, To = new[] { 0.6f, 0.6f, 1f, 1f },
            Seconds = 7f, Zone = 22f,
            Gear = false, Fast = 55f, Nose = 6.8f, Main = -2.3f, Track = 3.8f,
            Exits = new Exit[0],
            // the cargo hook in the floor hatch under the main rotor; a Ural-375 with ZU-23 (7.9 t, the Mi-6 slung up to 8 t)
            Sling = new SlingSpec { Loadout = "Sling", Unit = "wp_aaa_ural_zu-23", Name = "Ural-375 with ZU-23", HookY = -2.30f, HookZ = -0.4f, Rope = 12f, Legs = 4.5f, LoadHeight = 1.15f, HalfWidth = 1.1f, HalfLength = 3.3f },
            Rear = new Rear
            {
                FloorY = -2.05f, SillZ = -4.86f, FootZ = -6.89f, InsideZ = -2.4f, RampX = 0.58f,
                // port and starboard in turn, beyond the main rotor (17.5 m); the outer ring is used where the inner one is bad ground
                Spots = new[] { new Vector2(-26, -4), new Vector2(26, -4), new Vector2(-26, -16), new Vector2(26, -16), new Vector2(-26, 8), new Vector2(26, 8), new Vector2(-26, -28), new Vector2(26, -28),
                                new Vector2(-40, -4), new Vector2(40, -4), new Vector2(-40, -16), new Vector2(40, -16), new Vector2(-40, 8), new Vector2(40, 8), new Vector2(-40, -28), new Vector2(40, -28) },
                // guns and teams: well behind the tail rotor (z -21.4 m), either side of the centreline
                CargoSpots = new[] { new Vector2(-8, -36), new Vector2(8, -36), new Vector2(0, -44), new Vector2(-14, -44), new Vector2(14, -44) }
            }
        };
        // Mi-8TV: a sliding door on the port side behind the cockpit (comes out of its frame, then runs aft along the fuselage) and two clamshell
        // doors at the rear of the cabin, hinged at their front edges. The model's main wheels hang 0.28 m higher than the nose wheels.
        // Door cut and hinges: Documents\Sea Power\Mi-8\doors\cut_mi8_doors.py
        static readonly Layout Mi8tv = new Layout
        {
            Doors = new[] { "mi8_door_l", "mi8_clam_l", "mi8_clam_r" },
            Open = new[] { Vector3.zero, Vector3.zero, Vector3.zero },
            Axes = new[] { Vector3.zero, new Vector3(0.013361f, 0.915233f, -0.402703f), new Vector3(-0.013361f, 0.915233f, -0.402703f) },      // clamshell hinges along the slanted seams (top 2.30 m, foot 1.70 m aft of the rotor)
            Turn = new[] { 0f, 100f, -100f }, From = new[] { 0f, 0f, 0f }, To = new[] { 1f, 1f, 1f },
            Move = new[] { new Vector3(-0.05f, 0, -0.76f), Vector3.zero, Vector3.zero },
            Seconds = 2.5f, Zone = 16f,
            Gear = false, Fast = 55f, Nose = 2.95f, Main = -1.25f, Track = 2.25f, Sit = -3.81f, Squat = 0.196f,
            Exits = new[]
            {
                new Exit
                {
                    Side = -1, In = new Vector3(0.45f, 1.11f, 2.72f), Edge = new Vector3(1.30f, 1.11f, 2.72f), Step = new Vector3(2.10f, 0, 2.72f), Files = new[] { 0f },
                    Round = new[] { new Vector2(2.6f, 3.6f), new Vector2(2.4f, 6.6f), new Vector2(1.0f, 8.2f), new Vector2(-1.2f, 8.4f) }, Ground = new Vector2(5f, 2.7f)
                },
                new Exit
                {
                    Side = 0, In = new Vector3(0, 1.11f, -2.00f), Edge = new Vector3(0, 1.11f, -3.40f), Step = new Vector3(0, 0, -4.20f), Files = new[] { 0.40f, -0.40f },
                    Round = new[] { new Vector2(1.8f, -5.0f), new Vector2(4.6f, -4.6f) }, Ground = new Vector2(0, -5.5f)
                }
            }
        };
        // Mi-26, model 2.0 built from drawings: two clamshell doors hinged along the slanted seams under the tail boom swing out and up 110 degrees,
        // then the lower door with its ramp, hinged across the hold floor at z -4.81 m, drops 33.4 degrees until its two toe plates are on the
        // ground at z -8.42 m. The three side doors (port forward, port and starboard aft) hinge at the hold floor and fall outwards 136 degrees,
        // steps up, their feet 0.3-0.5 m clear of the ground; the men still use the ramp. Hinges: Documents\Sea Power\Mi-26\model2\tools\doors.py (doors.json, spec.json). All wheels are level.
        static readonly Layout Mi26 = new Layout
        {
            Doors = new[] { "mi26_clam_l", "mi26_clam_r", "mi26_ramp", "mi26_door_f", "mi26_door_l", "mi26_door_r" },
            Open = new Vector3[6],
            Axes = new[] { new Vector3(0.117625f, 0.457496f, -0.881397f), new Vector3(-0.117625f, 0.457496f, -0.881397f), Vector3.right,
                            new Vector3(0.045529f, 0.039570f, 0.998179f), new Vector3(0.000970f, 0.039611f, 0.999215f), new Vector3(-0.000970f, 0.039611f, 0.999215f) },
            Turn = new[] { 110f, -110f, -33.4f, 136f, 136f, -136f }, From = new[] { 0f, 0f, 0.35f, 0.1f, 0.2f, 0.2f }, To = new[] { 0.6f, 0.6f, 1f, 0.7f, 0.8f, 0.8f },
            Seconds = 6f, Zone = 20f,
            Gear = false, Fast = 55f, Nose = 7.21f, Main = -1.73f, Track = 2.5f,
            Exits = new Exit[0],
            Rear = new Rear
            {
                FloorY = -1.66f, SillZ = -4.81f, FootZ = -8.42f, InsideZ = -1.5f, RampX = 0.58f, Clear = 20f, Slope = 0.0396f, SillGap = -0.1f, Gap = 0.1f,
                // vehicles and guns: well behind the tail rotor (back to z -24.2 m), either side of the centreline
                CargoSpots = new[] { new Vector2(-8, -38), new Vector2(8, -38), new Vector2(0, -46), new Vector2(-14, -46), new Vector2(14, -46) }, CargoTurn = new Vector2(4.5f, -17.5f),
                // beyond the main rotor (16 m), port and starboard in turn; the outer ring where the inner one is bad ground
                Spots = new[] { new Vector2(-24, -6), new Vector2(24, -6), new Vector2(-24, 6), new Vector2(24, 6), new Vector2(-24, -18), new Vector2(24, -18),
                                new Vector2(-36, -6), new Vector2(36, -6), new Vector2(-36, 6), new Vector2(36, 6), new Vector2(-36, -18), new Vector2(36, -18) },
                // off the ramp, aft past the open clamshells, then out
                Way = new[] { new Vector2(0.9f, -9.8f), new Vector2(3.4f, -12.6f), new Vector2(10.5f, -12.6f) }
            }
        };
        // Mi-2URN (pol_mi2urn, Poland): the large cabin door at the rear of the port side, hinged at its front edge (as on the real Mi-2), on a hinge
        // line leaning in with the side; it swings 85 degrees forward, clear of the main gear leg. One squad of eight, one file. The model stands level.
        // Door cut and hinge: Documents\Sea Power\Mi-2\doors\cut_mi2_door.py (spec.json)
        static readonly Layout Mi2 = new Layout
        {
            Doors = new[] { "mi2_door_l" },
            Open = new[] { Vector3.zero },
            Axes = new[] { new Vector3(0.158634f, 0.987337f, 0f) }, Turn = new[] { 85f }, From = new[] { 0f }, To = new[] { 1f },
            Seconds = 1.8f, Zone = 12f,
            Gear = false, Fast = 42f, Nose = 2.13f, Main = -0.34f, Track = 1.525f,
            Exits = new[]
            {
                new Exit
                {
                    Side = -1, In = new Vector3(0.30f, 0.62f, -1.00f), Edge = new Vector3(0.62f, 0.64f, -1.00f), Step = new Vector3(1.45f, 0, -1.05f), Files = new[] { 0f },
                    Round = new[] { new Vector2(2.3f, -0.5f), new Vector2(2.3f, 2.6f), new Vector2(1.2f, 3.9f), new Vector2(-1.2f, 4.1f) }, Ground = new Vector2(5f, -1.0f)
                }
            }
        };
        // Mi-24D: split cabin doors as the Mi-24A's (upper half up 96 degrees, lower half down 107 degrees to make the step), cut along the door painted
        // on the model: z 0.68..2.04 m, sill 1.10 m above the ground. The nose wheels hang 0.09 m higher than the main wheels, so it stands 1.2 degrees
        // nose down. Door cut and hinges: Documents\Sea Power\Mi-24D\doors\cut_mi24d_doors.py (door_spec.json).
        static readonly Layout Mi24d = new Layout
        {
            Doors = new[] { "mi24_door_cabup_l", "mi24_door_cabup_r", "mi24_door_cabdn_l", "mi24_door_cabdn_r" },
            Open = new[] { new Vector3(0, 0, -96f), new Vector3(0, 0, 96f), new Vector3(0, 0, 107f), new Vector3(0, 0, -107f) },
            Gear = true, Fast = 65f, Nose = 3.48f, Main = -0.92f, Track = 1.67f, Sit = 1.17f, Squat = 0.019f, Wing = 5.5f,      // the wings reach 3.33 m out from z -0.22 m aft
            Exits = new[] { Mi24dDoor(-1), Mi24dDoor(1) }
        };
        static Exit Mi24dDoor(int side)
        {
            return new Exit
            {
                Side = side, In = new Vector3(0.60f, 1.09f, 1.36f), Edge = new Vector3(1.40f, 0.95f, 1.36f), Step = new Vector3(2.15f, 0, 1.36f), Files = new[] { 0.22f, -0.22f },
                Round = new[] { new Vector2(2.7f, 3.2f), new Vector2(2.5f, 7.0f), new Vector2(1.2f, 8.3f), new Vector2(-1.2f, 8.5f) }, Ground = new Vector2(5f, 1.36f)
            };
        }
        // UH-1D/H: wide door openings on both sides with the doors slid back for good (no moving parts). Floor 1.05 m above the ground, doorway for the men between
        // z 0.65 and 1.65 m ahead of the rotor axis (the door guns stand aft of it), skids 1.29 m out. Four men on each side.
        static readonly Layout Uh1 = new Layout
        {
            Doors = new string[0], Open = new Vector3[0], Seconds = 0.5f, Zone = 13f, Seated = "uh1_man",
            Gear = false, Fast = 50f, Nose = 1.79f, Main = -0.71f, Track = 1.29f,
            Exits = new[] { Uh1Door(-1), Uh1Door(1) }
        };
        static Exit Uh1Door(int side)
        {
            return new Exit
            {
                Side = side, In = new Vector3(0.75f, 1.05f, 1.12f), Edge = new Vector3(1.22f, 1.03f, 1.12f), Step = new Vector3(2.0f, 0, 1.12f), Files = new[] { 0.26f, -0.26f },
                Round = new[] { new Vector2(2.7f, 2.9f), new Vector2(2.5f, 5.4f), new Vector2(1.2f, 6.6f), new Vector2(-1.2f, 6.8f) }, Ground = new Vector2(5f, 1.1f)
            };
        }
        // Hkp 3B/3C (Agusta-Bell 204B): a sliding door on each side of the short cabin, opening z 0.33-1.63 m ahead of the rotor axis, floor 0.82 m above the ground. Each door comes
        // 55 mm out and runs 1.305 m aft while it turns 14 degrees, its rear edge in, because the hull narrows there. Skids 1.28 m out, bearing from z -0.27 to 1.49 m. Four men on each side.
        static readonly Layout Hkp3 = new Layout
        {
            Doors = new[] { "hkp3_door_l", "hkp3_door_r" }, Open = new Vector3[2], Seated = "hkp3_man",
            Axes = new[] { Vector3.up, Vector3.up }, Turn = new[] { -14f, 14f }, From = new[] { 0f, 0f }, To = new[] { 1f, 1f },
            Move = new[] { new Vector3(-0.055f, 0, -1.305f), new Vector3(0.055f, 0, -1.305f) }, Seconds = 1.6f, Zone = 13f,
            Gear = false, Fast = 50f, Nose = 1.49f, Main = -0.27f, Track = 1.28f,
            Exits = new[] { Hkp3Door(-1), Hkp3Door(1) }
        };
        // Hkp 4A-D (Boeing Vertol 107): the ramp is hinged at the cabin floor (z -3.47 m) and drops 39 degrees, its tip on the ground at z -5.0 m; the upper hatch swings up into the tail.
        // The tail is 2.3 m above the ground at its end, so the men walk straight out aft under it and then turn. Rotors of 15.24 m at z 5.05 and -5.04 m. Zero point 2.00 m above the ground.
        static readonly Layout Hkp4 = new Layout
        {
            Doors = new[] { "hkp4_ramp", "hkp4_hatch" }, Open = new Vector3[2],
            Axes = new[] { Vector3.right, Vector3.right }, Turn = new[] { -39f, -30f }, From = new[] { 0.4f, 0f }, To = new[] { 1f, 0.5f },
            Move = new[] { Vector3.zero, new Vector3(0, 0.75f, 0.75f) }, Seconds = 5f, Zone = 20f,
            Gear = false, Fast = 55f, Nose = 5.05f, Main = -2.50f, Track = 1.95f,
            Exits = new Exit[0],
            Rear = new Rear
            {
                FloorY = -1.22f, SillZ = -3.47f, FootZ = -5.00f, InsideZ = -1.0f, RampX = 0.42f, Clear = 16f, Slope = 0.066f,
                // beyond the rotors, port and starboard in turn; the outer ring where the inner one is bad ground
                Spots = new[] { new Vector2(-19, -4), new Vector2(19, -4), new Vector2(-19, -15), new Vector2(19, -15), new Vector2(-19, 7), new Vector2(19, 7),
                                new Vector2(-30, -4), new Vector2(30, -4), new Vector2(-30, -15), new Vector2(30, -15), new Vector2(-30, 7), new Vector2(30, 7) },
                Way = new[] { new Vector2(0.50f, -7.3f), new Vector2(2.2f, -8.6f), new Vector2(8.5f, -8.6f) }
            }
        };
        static Exit Hkp3Door(int side)
        {
            return new Exit
            {
                Side = side, In = new Vector3(0.75f, 0.82f, 0.98f), Edge = new Vector3(1.20f, 0.80f, 0.98f), Step = new Vector3(2.0f, 0, 0.98f), Files = new[] { 0.26f, -0.26f },
                Round = new[] { new Vector2(2.7f, 2.9f), new Vector2(2.5f, 5.3f), new Vector2(1.2f, 6.5f), new Vector2(-1.2f, 6.7f) }, Ground = new Vector2(5f, 1.0f)
            };
        }
        // MH-6 Little Bird: a bench outside each door (top 0.735 m above the ground, middle 0.905 m out, z -0.8 to 0.98 m), three men on each, feet 0.25 m above the ground.
        // They slide off and step down past the skid (1.0 m out). Skids bear from z -0.56 to 1.69 m. Nothing opens.
        static readonly Layout Mh6 = new Layout
        {
            Doors = new string[0], Open = new Vector3[0], Seconds = 0.5f, Zone = 10f, Seated = "mh6_man",
            Gear = false, Fast = 60f, Nose = 1.60f, Main = -0.50f, Track = 1.00f, Ropes = new FastSpec { X = 1.40f, Y = 0.79f, Z = 0.385f },
            Exits = new[] { Mh6Bench(-1), Mh6Bench(1) }
        };
        static Exit Mh6Bench(int side)
        {
            return new Exit
            {
                Side = side, In = new Vector3(1.10f, 0.30f, 0.09f), Edge = new Vector3(1.28f, 0.20f, 0.09f), Step = new Vector3(1.70f, 0, 0.09f), Files = new[] { 0.60f, 0f, -0.60f },
                Round = new[] { new Vector2(2.4f, 2.2f), new Vector2(2.1f, 3.5f), new Vector2(1.0f, 4.2f), new Vector2(-1.0f, 4.4f) }, Ground = new Vector2(4.5f, 0.1f)
            };
        }
        internal static Layout Of(string id) { return id == "swe_hkp4a" || id == "swe_hkp4b" || id == "swe_hkp4c" || id == "swe_hkp4d" ? Hkp4 : id == "swe_hkp3b" || id == "swe_hkp3c" ? Hkp3 : id == "usa_mh6" ? Mh6 : id == "usa_uh1d" || id == "usa_uh1h" ? Uh1 : id == "sov_mi24a" ? Mi24a : id == "sov_mi4a" ? Mi4a : id == "sov_mi6" ? Mi6 : id == "sov_mi8tv" ? Mi8tv : id == "sov_mi26" ? Mi26 : id == "pol_mi2urn" ? Mi2 : id == "sov_mi24d" ? Mi24d : null; }
    }

    // one man on his way from the cabin door to his place in the squad
    internal class Walker
    {
        public LandUnit Unit;
        public Transform T;
        public readonly List<Transform> Far = new List<Transform>(); // the same man in the lower levels of detail
        public Vector3 RestPos, Scale;
        public Quaternion RestRot;
        public Vector3 DoorLocal, EdgeLocal, StepLocal; // in the helicopter's frame: inside the cabin, edge of the lowered door half, ground
        public Vector3 Door, Edge, Step;     // in the world, fixed when he starts
        public Transform Heli;
        public readonly List<Vector3> Way = new List<Vector3>();     // the way on the ground round the nose, helicopter's frame; the world once he has started
        public Vector3 Face;
        public Figures Men; public int No;   // the squad he belongs to, and which man he is
        public float Delay, Gone, Pace = 1;
        public bool Started, Done, Clear;    // Clear = far enough from the helicopter for it to take off
        public Transform[] Seat;             // his seated figure in the vehicle, hidden as he leaves
        public bool Ramp;                    // out of a hold along the floor and down a ramp (no door to step over, no jump)
        public float ClearM = 12f;
        public bool Roped, Landed;           // down a rope; he has let go of it
        public Vector3 RopeLocal;            // its upper end, helicopter's frame
        public float Out, Swing, Fall;       // side; 0..1 from the bench to the rope; metres slid
    }

    [BepInPlugin(Id, "Helicopter Troop Landing", "0.10.2")]
    public partial class Plugin : BaseUnityPlugin
    {
        public const string Id = "se.thomas.mi24atrooplanding";
        internal const float M = 67.2f;                 // metres per game unit
        const float Knot = 0.514444f, KnotsToUnits = 0.007655409f;
        internal const string KeyKnown = "Mi24aLanding_Known", KeyTroops = "Mi24aLanding_Troops", KeyAuto = "Mi24aLanding_Auto", KeyZone = "Mi24aLanding_Zone", KeyFire = "TroopLanding_WeaponStatus", KeyRope = "TroopLanding_Rope", KeyPick = "TroopLanding_PickUp";

        internal static ManualLogSource Log;
        internal class Item { public string Unit, Name; public int Crew; public float Long, Nose, Half; public string Crewmen; }   // Nose: from its zero point to its foremost end (0: half its length); Half: half its wheelbase (0: from its length); Long: a vehicle's length in metres (it waits deeper in the hold)
        internal class Load { public string Squad; public int Men, Squads; public List<Item> Cargo = new List<Item>(); }
        static Item Cargo(string unit, int crew)
        {
            string name = unit == "wp_sa-7_launcher" ? "SA-7 team" : unit == "sov_zu23" ? "ZU-23-2 and crew" : unit == "sov_zpu4" ? "ZPU-4 and crew" : unit == "sov_btr152v1" ? "BTR-152V1 with two squads"
                : unit == "sov_brdm1" ? "BRDM-1 and crew" : unit == "sov_2p32" ? "2P32 Falanga carrier and crew" : unit == "sov_asu57" ? "ASU-57 and crew" : unit == "sov_sa9" ? "SA-9 Gaskin and crew" : unit == "sov_bmd1" ? "BMD-1 with five paratroopers" : unit == "wp_aaa_ural_s-60" ? "Ural with 57 mm gun and crew" : unit;
            float lng = unit.StartsWith("sov_btr152") || unit == "sov_btre152v" ? 6.9f : unit == "sov_brdm1" || unit == "sov_2p32" ? 5.6f : unit == "sov_asu57" ? 4.6f : unit == "sov_zpu4" ? 8f : unit == "sov_sa9" ? 5.8f : unit == "sov_bmd1" ? 5.6f : unit == "wp_aaa_ural_s-60" ? 7.35f : 0f;   // ASU-57: hull 3.48 m and the gun beyond it
            return new Item { Unit = unit, Crew = Mathf.Max(1, crew), Name = name, Long = lng, Crewmen = unit == "wp_aaa_ural_s-60" ? "wp_ural_s-60_crew" : null };
        }
        static Item Cargo(string unit, int crew, float lng) { var c = Cargo(unit, crew); c.Long = lng; return c; }
        internal static readonly Dictionary<string, Load> Types = new Dictionary<string, Load>();
        internal static readonly Dictionary<Helicopter, Heli> Helis = new Dictionary<Helicopter, Heli>();
        internal static readonly Dictionary<string, Load> VTypes = new Dictionary<string, Load>();
        internal static readonly Dictionary<LandUnit, Veh> Vehs = new Dictionary<LandUnit, Veh>();
        static ConfigEntry<string> cTypes;
        static ConfigEntry<float> cSlope, cSearch, cOut, cRun, cInterval;
        static ConfigEntry<bool> cWait, cDoors, cBoth;
        static ConfigEntry<KeyboardShortcut> cKey, cRopeKey, cPickKey;
        static ConfigEntry<bool> cOpen;
        static ConfigEntry<int> cX, cY;
        static double nextScan;

        Heli shown;
        Veh shownV;
        Rect window = new Rect(20, 380, 300, 10), windowV = new Rect(20, 380, 300, 10);
        bool guiBroken;
        static bool updateBroken;

        void Awake()
        {
            Log = Logger;
            if (AppDomain.CurrentDomain.GetData(Id) != null) { updateBroken = guiBroken = true; Log.LogInfo("Already running from another mod, this copy stays off."); return; }
            AppDomain.CurrentDomain.SetData(Id, "running");
            AppDomain.CurrentDomain.SetData(Id + ".squads", string.Join(",", Figures.Handled));
            cTypes = Config.Bind("Landing", "Helicopters", "sov_mi24a=sov_squad*8", "Helicopter=land unit*men in it*number of units[+cargo unit*crew...], separated by commas. sov_mi24a=sov_squad*8, sov_mi4a=sov_squad*8*2, sov_mi6=sov_squad*8*6+wp_sa-7_launcher*3+sov_zu23*5, sov_mi8tv=sov_squad*8*3, sov_mi26=era_squad*8*4 (era_squad: soldiers of the mission's year), pol_mi2urn=sov_squad*8, sov_mi24d=sov_squad*8, sov_mi24d/AssaultModern=rus_squad*8, sov_mi24d/Assault1970=sov_1970_squad*8 and sov_mi24d/Assault2000=rus_2000_squad*8, sov_mi6/Assault1970, /Assault2000 and /AssaultModern (as sov_mi6 with sov_1970_squad, rus_2000_squad, rus_squad), usa_uh1d and usa_uh1h=us_cav_squad*8, swe_hkp3b and swe_hkp3c=swe_squad*8 and with /Assault2000=swe_2000_squad*8, swe_hkp4a to swe_hkp4d=swe_squad*8*3 and with /Assault2000=swe_2000_squad*8*3, and for every helicopter with sov_squad also /Assault1970, /Assault2000 and /AssaultModern (the same load with sov_1970_squad, rus_2000_squad or rus_squad) are always there unless given here; other helicopters have no known doors. Cargo units only leave helicopters with a rear ramp (Mi-6A, Mi-26). Land vehicles are given the same way (swe_pbv302=swe_squad*8, sov_btr152, sov_btr152v, sov_btr152v1 and sov_btre152v=sov_squad*8*2 and sov_btr152k1=sov_squad*8 are always there).");
            cSlope = Config.Bind("Landing", "MaxSlopeDegrees", 8f, "Steepest ground to land on.");
            cSearch = Config.Bind("Landing", "SearchMetres", 600f, "If the chosen point is no good, look for open ground this far away.");
            cOut = Config.Bind("Troops", "AssembleMetres", 24f, "Where the squad gathers, measured from the middle of the helicopter.");
            cRun = Config.Bind("Troops", "RunMetresPerSecond", 2.6f, "How fast the men run from the door.");
            cInterval = Config.Bind("Troops", "SecondsBetweenMen", 1.2f, "Time between two men in the door.");
            cWait = Config.Bind("Landing", "WaitOnTheGround", false, "Stay on the ground after the troops are out until ordered to take off.");
            cDoors = Config.Bind("Troops", "OpenCabinDoors", true, "Open the cabin doors on the ground.");
            cBoth = Config.Bind("Troops", "UseBothDoors", true, "Half the men leave on each side; those on the far side run round the nose to the squad.");
            cKey = Config.Bind("Controls", "LandKey", new KeyboardShortcut(KeyCode.L, KeyCode.LeftControl), "Same as the main button of the panel.");
            cRopeKey = Config.Bind("Controls", "RopeKey", new KeyboardShortcut(KeyCode.L, KeyCode.LeftControl, KeyCode.LeftShift), "Rope the troops down (MH-6).");
            cPickKey = Config.Bind("Controls", "PickUpKey", new KeyboardShortcut(KeyCode.L, KeyCode.LeftControl, KeyCode.LeftAlt), "Pick up the nearest squad.");
            cOpen = Config.Bind("Panel", "Open", false, "The panel is open. False: only a small button is shown until it is clicked. Changed by clicking in the game.");
            cX = Config.Bind("Panel", "X", 20, "Where the panel or its button stands, from the left edge of the screen. Changed by dragging it in the game.");
            cY = Config.Bind("Panel", "Y", 380, "The same, from the top.");
            window.x = windowV.x = cX.Value; window.y = windowV.y = cY.Value;
            foreach (var part in cTypes.Value.Split(','))
            {
                var a = part.Split('=');
                if (a.Length != 2 || a[0].Trim().Length == 0) continue;
                var parts = a[1].Split('+');
                var b = parts[0].Split('*');
                int n;
                if (b.Length < 2 || !int.TryParse(b[1].Trim(), out n) || n < 1) n = 8;
                int q;
                if (b.Length < 3 || !int.TryParse(b[2].Trim(), out q) || q < 1) q = 1;
                var load = new Load { Squad = b[0].Trim(), Men = n, Squads = q };
                for (int i = 1; i < parts.Length; i++)
                {
                    var c = parts[i].Split('*');
                    int crew;
                    if (c[0].Trim().Length == 0) continue;
                    if (c.Length < 2 || !int.TryParse(c[1].Trim(), out crew)) crew = 1;
                    load.Cargo.Add(Cargo(c[0].Trim(), crew));
                }
                string kind = a[0].Trim(), baseKind = kind.Split('/')[0].Trim();   // "sov_mi6/AssaultBTR": only for that loadout
                if (kind != baseKind && Layout.Of(baseKind) != null) Types[baseKind + "/" + kind.Substring(kind.IndexOf('/') + 1).Trim()] = load;
                else if (Layout.Of(a[0].Trim()) != null) Types[a[0].Trim()] = load;
                else if (VLayout.Of(a[0].Trim()) != null) VTypes[a[0].Trim()] = load;
                else Log.LogWarning("Helicopters: the doors of " + a[0].Trim() + " are not known, left out.");
            }
            if (!Types.ContainsKey("sov_mi24a")) Types["sov_mi24a"] = new Load { Squad = "sov_squad", Men = 8, Squads = 1 };
            if (!Types.ContainsKey("sov_mi4a")) Types["sov_mi4a"] = new Load { Squad = "sov_squad", Men = 8, Squads = 2 };
            if (!Types.ContainsKey("sov_mi6")) Types["sov_mi6"] = new Load { Squad = "sov_squad", Men = 8, Squads = 6, Cargo = new List<Item> { Cargo("wp_sa-7_launcher", 3), Cargo("sov_zu23", 5) } };
            if (!Types.ContainsKey("sov_mi6/AssaultBRDM")) Types["sov_mi6/AssaultBRDM"] = new Load { Squad = "sov_squad", Men = 8, Squads = 0, Cargo = new List<Item> { Cargo("sov_brdm1", 2), Cargo("sov_2p32", 2) } };
            if (!Types.ContainsKey("sov_mi6/AssaultASU")) Types["sov_mi6/AssaultASU"] = new Load { Squad = "sov_squad", Men = 8, Squads = 1, Cargo = new List<Item> { Cargo("sov_asu57", 3), Cargo("sov_asu57", 3) } };
            if (!Types.ContainsKey("sov_mi6/AssaultBTR")) Types["sov_mi6/AssaultBTR"] = new Load { Squad = "sov_squad", Men = 8, Squads = 0, Cargo = new List<Item> { Cargo("sov_btr152v1", 18) } };
            if (!Types.ContainsKey("sov_mi6/AssaultBRDM1")) Types["sov_mi6/AssaultBRDM1"] = new Load { Squad = "sov_squad", Men = 8, Squads = 2, Cargo = new List<Item> { Cargo("sov_brdm1", 2) } };
            if (!Types.ContainsKey("sov_mi6/Assault2P32")) Types["sov_mi6/Assault2P32"] = new Load { Squad = "sov_squad", Men = 8, Squads = 2, Cargo = new List<Item> { Cargo("sov_2p32", 2) } };
            if (!Types.ContainsKey("sov_mi6/AssaultSA9")) Types["sov_mi6/AssaultSA9"] = new Load { Squad = "sov_squad", Men = 8, Squads = 2, Cargo = new List<Item> { Cargo("sov_sa9", 3) } };
            if (!Types.ContainsKey("sov_mi6/AssaultZPU4")) Types["sov_mi6/AssaultZPU4"] = new Load { Squad = "sov_squad", Men = 8, Squads = 4, Cargo = new List<Item> { Cargo("wp_sa-7_launcher", 3), Cargo("sov_zpu4", 5) } };
            if (!Types.ContainsKey("sov_mi8tv")) Types["sov_mi8tv"] = new Load { Squad = "sov_squad", Men = 8, Squads = 3 };
            if (!Types.ContainsKey("sov_mi26")) Types["sov_mi26"] = new Load { Squad = Era, Men = 8, Squads = 4 };
            if (!Types.ContainsKey("sov_mi26/AssaultBTR")) Types["sov_mi26/AssaultBTR"] = new Load { Squad = Era, Men = 8, Squads = 2, Cargo = new List<Item> { Cargo("sov_btr152v1", 18) } };
            if (!Types.ContainsKey("sov_mi26/AssaultBRDM")) Types["sov_mi26/AssaultBRDM"] = new Load { Squad = Era, Men = 8, Squads = 0, Cargo = new List<Item> { Cargo("sov_2p32", 2), Cargo("sov_brdm1", 2) } };
            if (!Types.ContainsKey("sov_mi26/AssaultASU")) Types["sov_mi26/AssaultASU"] = new Load { Squad = Era, Men = 8, Squads = 2, Cargo = new List<Item> { Cargo("sov_asu57", 3), Cargo("sov_asu57", 3) } };
            if (!Types.ContainsKey("sov_mi26/AssaultZPU4")) Types["sov_mi26/AssaultZPU4"] = new Load { Squad = Era, Men = 8, Squads = 4, Cargo = new List<Item> { Cargo("sov_zpu4", 5, 4.6f), Cargo("sov_zpu4", 5, 4.6f), Cargo("wp_sa-7_launcher", 3, 1.5f) } };
            if (!Types.ContainsKey("sov_mi26/AssaultSA9")) Types["sov_mi26/AssaultSA9"] = new Load { Squad = Era, Men = 8, Squads = 0, Cargo = new List<Item> { Cargo("sov_sa9", 3, 5.7f), Cargo("sov_sa9", 3, 5.7f) } };
            if (!Types.ContainsKey("sov_mi26/AssaultUral57")) Types["sov_mi26/AssaultUral57"] = new Load { Squad = Era, Men = 8, Squads = 1, Cargo = new List<Item> { Cargo("wp_aaa_ural_s-60", 7) } };
            foreach (var m in new[] { new[] { "Assault1970", "sov_1970_squad" }, new[] { "Assault2000", "rus_2000_squad" }, new[] { "AssaultModern", "rus_squad" } })
                if (!Types.ContainsKey("sov_mi26/" + m[0])) Types["sov_mi26/" + m[0]] = new Load { Squad = m[1], Men = 8, Squads = 4 };
            if (!Types.ContainsKey("pol_mi2urn")) Types["pol_mi2urn"] = new Load { Squad = "sov_squad", Men = 8, Squads = 1 };
            if (!Types.ContainsKey("sov_mi24d")) Types["sov_mi24d"] = new Load { Squad = "sov_squad", Men = 8, Squads = 1 };
            if (!Types.ContainsKey("sov_mi24d/AssaultModern")) Types["sov_mi24d/AssaultModern"] = new Load { Squad = "rus_squad", Men = 8, Squads = 1 };
            if (!Types.ContainsKey("sov_mi24d/Assault1970")) Types["sov_mi24d/Assault1970"] = new Load { Squad = "sov_1970_squad", Men = 8, Squads = 1 };
            if (!Types.ContainsKey("sov_mi24d/Assault2000")) Types["sov_mi24d/Assault2000"] = new Load { Squad = "rus_2000_squad", Men = 8, Squads = 1 };
            foreach (var id in new[] { "usa_uh1d", "usa_uh1h" }) if (!Types.ContainsKey(id)) Types[id] = new Load { Squad = "us_cav_squad", Men = 8, Squads = 1 };
            foreach (var id in new[] { "swe_hkp3b", "swe_hkp3c" })
            {
                if (!Types.ContainsKey(id)) Types[id] = new Load { Squad = "swe_squad", Men = 8, Squads = 1 };
                if (!Types.ContainsKey(id + "/Assault2000")) Types[id + "/Assault2000"] = new Load { Squad = "swe_2000_squad", Men = 8, Squads = 1 };
            }
            foreach (var id in new[] { "swe_hkp4a", "swe_hkp4b", "swe_hkp4c", "swe_hkp4d" })
            {
                if (!Types.ContainsKey(id)) Types[id] = new Load { Squad = "swe_squad", Men = 8, Squads = 3 };
                if (!Types.ContainsKey(id + "/Assault2000")) Types[id + "/Assault2000"] = new Load { Squad = "swe_2000_squad", Men = 8, Squads = 3 };
            }
            if (!Types.ContainsKey("usa_mh6")) Types["usa_mh6"] = new Load { Squad = "us_2000_squad6", Men = 6, Squads = 1 };
            if (!Types.ContainsKey("usa_mh6/Assault2025")) Types["usa_mh6/Assault2025"] = new Load { Squad = "us_2025_squad6", Men = 6, Squads = 1 };
            foreach (var m in new[] { new[] { "Assault1970", "sov_1970_squad" }, new[] { "Assault2000", "rus_2000_squad" }, new[] { "AssaultModern", "rus_squad" } })
                if (!Types.ContainsKey("sov_mi6/" + m[0])) Types["sov_mi6/" + m[0]] = new Load { Squad = m[1], Men = 8, Squads = 6, Cargo = new List<Item> { Cargo("wp_sa-7_launcher", 3), Cargo("sov_zu23", 5) } };
            if (!Types.ContainsKey("sov_mi6/AssaultBMD")) Types["sov_mi6/AssaultBMD"] = new Load { Squad = "sov_squad", Men = 8, Squads = 2, Cargo = new List<Item> { Cargo("sov_bmd1", 7) } };
            if (!Types.ContainsKey("sov_mi26/AssaultBMD")) Types["sov_mi26/AssaultBMD"] = new Load { Squad = Era, Men = 8, Squads = 2, Cargo = new List<Item> { Cargo("sov_bmd1", 7), Cargo("sov_bmd1", 7) } };
            // the load of "Assault" with the soldiers of another time, for every helicopter that carries the ordinary Soviet riflemen
            foreach (var id in new List<string>(Types.Keys))
            {
                if (id.IndexOf('/') >= 0 || Types[id].Squad != "sov_squad") continue;
                foreach (var m in new[] { new[] { "Assault1970", "sov_1970_squad" }, new[] { "Assault2000", "rus_2000_squad" }, new[] { "AssaultModern", "rus_squad" } })
                    if (!Types.ContainsKey(id + "/" + m[0])) Types[id + "/" + m[0]] = new Load { Squad = m[1], Men = Types[id].Men, Squads = Types[id].Squads, Cargo = Types[id].Cargo };
            }
            if (!VTypes.ContainsKey("sov_bmd1")) VTypes["sov_bmd1"] = new Load { Squad = "sov_1970_squad5", Men = 5, Squads = 1 };
            if (!VTypes.ContainsKey("sov_bmp1")) VTypes["sov_bmp1"] = new Load { Squad = "sov_1970_squad", Men = 8, Squads = 1 };
            if (!VTypes.ContainsKey("sov_bmp2")) VTypes["sov_bmp2"] = new Load { Squad = "rus_2000_squad", Men = 8, Squads = 1 };
            if (!VTypes.ContainsKey("sov_btr90")) VTypes["sov_btr90"] = new Load { Squad = "rus_squad", Men = 8, Squads = 1 };
            if (!VTypes.ContainsKey("sov_bmd2")) VTypes["sov_bmd2"] = new Load { Squad = "sov_1970_squad5", Men = 5, Squads = 1 };
            if (!VTypes.ContainsKey("sov_bmd3")) VTypes["sov_bmd3"] = new Load { Squad = "rus_2000_squad5", Men = 5, Squads = 1 };
            foreach (var v in new[] { "sov_bmd4", "sov_bmd4m" }) if (!VTypes.ContainsKey(v)) VTypes[v] = new Load { Squad = "rus_squad5", Men = 5, Squads = 1 };
            if (!VTypes.ContainsKey("sov_btrd")) VTypes["sov_btrd"] = new Load { Squad = "sov_1970_squad", Men = 8, Squads = 1 };
            if (!VTypes.ContainsKey("swe_pbv302")) VTypes["swe_pbv302"] = new Load { Squad = "swe_squad", Men = 8, Squads = 1 };
            foreach (var id in new[] { "sov_btr152", "sov_btr152v", "sov_btr152v1", "sov_btre152v", "sov_btr152k1" })
                if (!VTypes.ContainsKey(id)) VTypes[id] = new Load { Squad = "sov_squad", Men = 8, Squads = id == "sov_btr152k1" ? 1 : 2 };
            var h = new Harmony(Id);
            Patch(h, AccessTools.Method(typeof(Helicopter), "OnFixedUpdate"), nameof(Hooks.FixedPostfix));
            Patch(h, AccessTools.Method(typeof(LandUnit), "OnFixedUpdate"), nameof(Hooks.SquadPostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "WriteUnitData"), nameof(Hooks.WritePostfix));
            Patch(h, AccessTools.Method(typeof(SaveLoadManager), "LoadAdditionalUnitData"), nameof(Hooks.LoadPostfix));
            Log.LogInfo("Helicopter Troop Landing 0.10.2 loaded. Helicopters: " + string.Join(", ", new List<string>(Types.Keys).ToArray()) + ". Vehicles: " + string.Join(", ", new List<string>(VTypes.Keys).ToArray()));
        }

        static void Patch(Harmony h, MethodInfo m, string post)
        {
            if (m == null) { Log.LogError("Game function for " + post + " not found (new game version?)"); return; }
            h.Patch(m, null, new HarmonyMethod(typeof(Hooks), post));
        }

        // ---------------------------------------------------------------- which helicopters
        internal static Heli StateOf(ObjectBase o)
        {
            var h = o as Helicopter;
            if (h == null || h._obp == null || h._obp._objectIniName == null) return null;
            Heli s;
            if (Helis.TryGetValue(h, out s)) return s;
            Load t;
            if (!LoadOf(h._obp._objectIniName, h._obp._loadoutVariant, h._obp._transportCapacity, out t)) return null;
            var lay = Layout.Of(h._obp._objectIniName);
            s = new Heli { H = h, Squad = Fit(t.Squad), Men = t.Men, Squads = t.Squads, L = lay, Wait = cWait.Value };
            if (lay != null && lay.Rear != null && lay.Rear.CargoSpots != null) s.Cargo = t.Cargo;
            if (lay != null && lay.Sling != null && string.Equals(h._obp._loadoutVariant, lay.Sling.Loadout, StringComparison.OrdinalIgnoreCase)) s.SlingMode = true;
            Helis[h] = s;
            return s;
        }

        // squads that are not part of the helicopter mods: the ordinary riflemen go instead when their files are not in any mod that is switched on
        static readonly Dictionary<string, bool> here = new Dictionary<string, bool>();
        static bool Has(string file) { try { var p = Singleton<FileManager>.Instance.GetFile(file); return !string.IsNullOrEmpty(p) && File.Exists(p); } catch (Exception) { return false; } }
        const string Era = "era_squad";                                // stands for the squad of the mission's year
        static string Fit(string squad)
        {
            if (squad == Era) { int y = MissionYear(); squad = y >= 2018 ? "rus_squad" : y >= 1994 ? "rus_2000_squad" : "sov_1970_squad"; }
            string whole = Figures.Whole(squad), five = squad == whole ? "" : "5";
            if (whole == "rus_2000_squad") { int y = MissionYear(); if (y > 0 && y < 1994) { whole = "sov_1970_squad"; squad = whole + five; } }
            if (whole != "rus_squad" && whole != "rus_2000_squad" && whole != "sov_1970_squad") return squad;
            bool ok;
            if (!here.TryGetValue(squad, out ok))
            {
                here[squad] = ok = Has("assets/" + whole + "/models/" + whole + "_run.bin") && Has("land_units/" + squad + ".ini");
                if (!ok) Log.LogWarning(squad + " is not installed or not switched on, sov_squad" + five + " is carried instead.");
            }
            return ok ? squad : "sov_squad" + five;
        }

        // the year of the mission, from its own file ("Date=1985,6,14" under [Environment]); 0 if it can't be read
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

        internal static Veh VehOf(ObjectBase o)
        {
            var l = o as LandUnit;
            if (l == null || l._obp == null || l._obp._objectIniName == null) return null;
            Veh s;
            if (Vehs.TryGetValue(l, out s)) return s;
            Load t;
            VLayout doors;
            if (!DoorsOf(l._obp._objectIniName, out t, out doors)) return null;
            s = new Veh { U = l, Squad = Fit(t.Squad), Men = t.Men, Squads = t.Squads, L = doors, WasMobile = true };
            Vehs[l] = s;
            return s;
        }

        static bool InMission()
        {
            return Singleton<SceneCreator>.InstanceExists() && Singleton<ObjectsManager>.InstanceExists()
                && Singleton<RenderPosition>.InstanceExists() && Singleton<SceneCreator>.Instance.IsLoadingDone;
        }

        // the loadout with troops: "Assault", or any name that starts with it
        internal static bool Assault(Helicopter h) { string v = h._obp._loadoutVariant; return v != null && v.StartsWith("Assault", StringComparison.OrdinalIgnoreCase); }

        static string SquadName(string id)
        {
            switch (Figures.Whole(id))
            {
                case "rus_squad": return "Rifle squad (modern)";
                case "rus_2000_squad": return "Rifle squad (2000)";
                case "sov_1970_squad": return "Rifle squad (1970)";
                case "swe_2000_squad": return "Rifle squad (2000)";
                case "us_cav_squad": return "Air cavalry squad";
                case "us_2000_squad": return "Special operations team (2000)";
                case "us_2025_squad": return "Special operations team (2025)";
                default: return "Rifle squad";
            }
        }

        // a new helicopter gets its troops once; a saved one keeps what it had
        static void Seed(Heli s)
        {
            if (s.Seeded) return;
            s.Seeded = true;
            if (s.NoTroops || Troops(s) > 0 || s.SlingMode || !(s.ForceTroops || Assault(s.H))) return;   // a sling flight carries no troops
            int room = s.H._obp._transportCapacity;
            for (int i = 0; i < s.Squads && room > 0; i++)
            {
                int n = Mathf.Min(s.Men, room);
                room -= n;
                s.H.GroundCargoManifest.Add(new GroundCargoManifestEntry { GroundUnitId = s.Squad, DisplayName = SquadName(s.Squad), Personnel = n });
                s.H._obp.CurrentTransportedOnBoard.Value += n;
            }
            foreach (var c in s.Cargo)
            {
                if (room < c.Crew) break;
                room -= c.Crew;
                s.H.GroundCargoManifest.Add(new GroundCargoManifestEntry { GroundUnitId = c.Unit, DisplayName = c.Name, Personnel = c.Crew });
                s.H._obp.CurrentTransportedOnBoard.Value += c.Crew;
            }
        }

        // the same bookkeeping as the game's GroundCargo.Deliver, which a plugin can't call
        static void TakeOff(Heli s, int n, string id = null) { TakeOff(s.H, n, id); }
        static void TakeOff(ObjectBase o, int n, string id = null)
        {
            var list = o.GroundCargoManifest;
            var on = o._obp.CurrentTransportedOnBoard;
            on.Value = Mathf.Max(0, on.Value - n);
            foreach (var e in list) { if (id != null && e.GroundUnitId != id) continue; int k = Mathf.Min(n, e.Personnel); e.Personnel -= k; n -= k; }
            list.RemoveAll(e => e.Personnel <= 0);
        }

        static int OnBoard(Heli s, string id) { return OnBoard(s.H, id); }
        static int OnBoard(ObjectBase o, string id) { int n = 0; foreach (var e in o.GroundCargoManifest) if (e.GroundUnitId == id) n += e.Personnel; return n; }

        internal static int Troops(Heli s) { return s.H.EmbarkedGroundPersonnel; }

        static void Scan()
        {
            double now = GameTime.missionElapsedTime;
            if (now >= nextScan - 10 && now < nextScan) return;      // the clock starts again in every mission
            nextScan = now + 1;
            var hookUp = new List<Heli>();
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects)
            {
                Figures.Of(o as LandUnit);
                var v = o == null || o.IsDestroyed ? null : VehOf(o);
                if (v != null) { ScanVeh(v); continue; }
                var s = o == null || o.IsDestroyed ? null : StateOf(o);
                if (s == null) continue;
                if (!s.Seeded)
                {
                    Seed(s);
                    Log.LogInfo(o.getUIDAndDisplayName() + ": " + Troops(s) + " troops on board" + (s.Auto ? ", lands by itself" : ""));
                }
                if (s.L != null && s.L.Seated != null && s.Walkers.Count == 0 && s.Boarders.Count == 0) ShowSeats(s, Troops(s));
                if (s.SlingMode && s.Load == null && !s.SlingDone && s.H.HasControl) hookUp.Add(s);   // made after the loop: a new unit changes the list
                if (s.Auto && !s.AutoDone && s.Phase == Phase.Flying && s.H.HasControl && (!s.SlingMode || s.Load != null))
                {
                    s.AutoDone = true;
                    s.From = Geo(o.transform.position);
                    if (Troops(s) > 0 || s.Load != null) { s.Picking = false; s.Roping = s.RopeFirst && s.L != null && s.L.Ropes != null; Arm(s); }
                    else if (s.PickFirst) PickUp(s);
                }
            }
            foreach (var h in hookUp) HookUp(h);
        }

        void Update()
        {
            Hover();                                                    // always, also outside a mission: it must be able to let go
            if (updateBroken) return;
            try
            {
                if (!InMission()) { shown = null; shownV = null; writtenLoads.Clear(); writtenDoors.Clear(); Prune(); return; }
                var sel = Singleton<RenderPosition>.Instance.getSelectedObject();
                var st = sel != null && sel.IsPlayerUnit ? StateOf(sel) : null;
                var sv = sel != null && sel.IsPlayerUnit ? VehOf(sel) : null;
                if (sv != null) shownV = sv; else if (sel != null) shownV = null;
                if (shownV != null && (shownV.U == null || shownV.U.IsDestroyed)) shownV = null;
                if (shownV != null && cKey.Value.IsDown()) VMain(shownV);
                // keep the panel when a click on it deselects the helicopter, but not when another unit is chosen
                if (st != null) shown = st; else if (sel != null) shown = null;
                if (shown != null && (shown.H == null || shown.H.IsDestroyed || !shown.H.HasControl)) shown = null;
                if (shown != null && cKey.Value.IsDown()) Main(shown);
                if (shown != null && shown.L.Ropes != null && cRopeKey.Value.IsDown() && (shown.Phase != Phase.Flying || Troops(shown) > 0)) Main(shown, true);
                if (shown != null) shown.CanPick = (shown.Phase == Phase.Flying || (shown.Phase == Phase.Ground && shown.Unloaded && !shown.Roping && !shown.SlingFlight && shown.Walkers.Count == 0)) && Takes(shown);
                if (shown != null && cPickKey.Value.IsDown() && shown.CanPick) PickUp(shown);
                if (!GameTime.IsPaused()) Scan();
            }
            catch (Exception e) { updateBroken = true; Log.LogError("Stopped after an error: " + e); }
        }

        void LateUpdate()
        {
            if (updateBroken || GameTime.IsPaused()) return;
            try
            {
                foreach (var s in Helis.Values)
                {
                    if (s.Boarders.Count > 0 && (s.H == null || s.H.IsDestroyed)) Stay(s);
                    if (s.H != null) Doors(s, GameTime.deltaTime);
                    if (s.Movers.Count > 0) Move(s, GameTime.deltaTime);
                    if (s.Load != null) Swing(s, 0f);                   // the pendulum steps with the physics (FixedPostfix); here it is only drawn
                    Lines(s, GameTime.deltaTime);
                    if (s.Walkers.Count > 0) Walk(s.Walkers, GameTime.deltaTime);
                    if (s.Boarders.Count > 0) foreach (var w in s.Boarders) Enter(w, GameTime.deltaTime);
                }
                if (leaving.Count > 0)
                {
                    var gone = leaving.ToArray(); leaving.Clear();
                    foreach (var u in gone)
                        try { if (u != null) u.despawnObject(true); }
                        catch (Exception e) { Log.LogError("Taking a squad on board off the map failed: " + e); }
                }
                foreach (var v in Vehs.Values) if (v.U != null) VStep(v, GameTime.deltaTime);
                Figures.March(GameTime.deltaTime);
            }
            catch (Exception e) { updateBroken = true; Log.LogError("Stopped after an error: " + e); }
        }

        static void Prune()
        {
            foreach (var k in new List<Helicopter>(Helis.Keys)) if (k == null) { Coil(Helis[k]); Helis.Remove(k); }
            foreach (var k in new List<LandUnit>(Vehs.Keys)) if (k == null) Vehs.Remove(k);
            Figures.Prune();
        }

        // ---------------------------------------------------------------- orders
        static void Main(Heli s, bool rope = false)
        {
            switch (s.Phase)
            {
                case Phase.Flying: s.Roping = rope; s.Picking = false; Arm(s); return;
                case Phase.Armed: s.Phase = Phase.Flying; s.HasZone = false; if (s.Picking) { s.Picking = s.FixedZone = false; s.Fetch = null; s.H.RemoveWaypoints(); } s.Status = ""; return;
                case Phase.Approach:
                case Phase.Down: Leave(s, "Landing broken off"); return;
                case Phase.Ground: if (s.Unloaded) Leave(s, "Take-off ordered"); return;
            }
        }

        static void Arm(Heli s)
        {
            s.Phase = Phase.Armed;
            if (!s.FixedZone) s.HasZone = false;
            s.NextCheck = 0;
            Log.LogInfo((s.Picking ? "Pick-up ordered: " : s.Roping ? "Roping ordered: " : "Landing ordered: ") + s.H.getUIDAndDisplayName() + ", " + Troops(s) + " troops on board");
        }

        static void Leave(Heli s, string why)
        {
            if (s.Boarders.Count > 0) Stay(s);
            s.Picking = false; s.Fetch = null;
            s.Phase = Phase.Up;
            s.Since = GameTime.missionElapsedTime;
            Log.LogInfo(why + ": " + s.H.getUIDAndDisplayName());
        }

        // while flying to the zone: follow the player's last waypoint, start the approach in time to slow down
        static void Watch(Heli s)
        {
            double now = GameTime.missionElapsedTime;
            if (now < s.NextCheck && s.NextCheck - now < 5) return;
            s.NextCheck = now + 0.5;
            var h = s.H;
            Vector3 p = h.transform.position;
            if (s.Picking)
            {
                if (s.Fetch == null || s.Fetch.IsDestroyed || s.Fetch.IsDespawned) s.Fetch = Nearest(s, Local(s.Zone), 1500f);
                if (s.Fetch == null) { s.Phase = Phase.Flying; s.HasZone = s.FixedZone = s.Picking = false; s.Status = "The squad is gone."; return; }
                s.Zone = Geo(s.Fetch.transform.position); s.FixedZone = true;
            }
            GeoPosition want = s.FixedZone ? s.Zone : Geo(p);
            bool there = !s.FixedZone;
            if (!s.FixedZone && h.HasWaypoints())
            {
                var all = h.GetAllWaypointsGeoPositions(false);
                if (all != null && all.Count > 0) { want = all[all.Count - 1].Item1; there = false; }
            }
            if (!Map.Ready(want)) { s.Status = "Reading the map..."; return; }
            float v = Mathf.Max(0, h.getVelocityInKnots()) * Knot;
            float d = Flat(Local(want) - p).magnitude * M;
            float brake = v * v / (2 * 1.4f) + 150f;
            if (d > brake + 900f) { s.Status = (s.Picking ? "Flying to the squad, " : s.Roping ? "Roping at the last waypoint, " : "Landing at the last waypoint, ") + Dist(d) + " to go."; if (s.FixedZone && !h.HasWaypoints()) h.setWaypointTask(want); return; }
            string wrong;
            GeoPosition zone;
            bool found = FindZone(s, want, out zone, out wrong);
            if (found && s.Picking && Flat(Local(zone) - Local(want)).magnitude * M > 200f) { found = false; wrong = "no open ground near the squad"; }
            if (!found)
            {
                s.Status = s.Picking ? "Can't land there: " + wrong + ". Move the squad to open ground." : (s.Roping ? "No roping there: " + wrong + ". Move the last waypoint." : "No landing there: " + wrong + ". Move the last waypoint to open ground.");
                if (s.Zoned != wrong) { s.Zoned = wrong; Log.LogInfo(h.getUIDAndDisplayName() + ": no landing zone near " + Text(want) + ": " + wrong); }
                if (there || d < brake) { s.Phase = Phase.Flying; s.FixedZone = s.Picking = false; s.Fetch = null; }
                return;
            }
            d = Flat(Local(zone) - p).magnitude * M;
            s.Zoned = "";
            if (d > brake) { s.Status = "Landing zone found, " + Dist(d) + " to go."; return; }
            Begin(s, zone);
        }

        static void Begin(Heli s, GeoPosition zone)
        {
            var h = s.H;
            s.Zone = zone; s.HasZone = true;
            Vector3 o = h.transform.position - Local(zone), f = Flat(h.transform.forward).normalized;
            s.Off = new Vector2(o.x, o.z) * M;
            s.Vel = new Vector2(f.x, f.z) * (h.getVelocityInKnots() * Knot);
            s.Y = s.StartY = h.transform.position.y * M;
            s.Vy = 0;
            var e = h.transform.eulerAngles;
            s.Yaw = e.y; s.Pitch = Mathf.DeltaAngle(0, e.x); s.Roll = Mathf.DeltaAngle(0, e.z);
            s.Gear = s.Unloaded = s.SquadOut = s.Took = false; s.Wave = 0;
            if (s.Picking && s.Fetch != null) s.Fetch.RemoveWaypoints();
            s.LineOut = s.LineFall = s.LineV = s.Sway = 0; Coil(s); s.LinesDone = false; s.LineTop = null;
            if (s.Roping) s.Hover = Tall(zone) ? s.L.Ropes.High : s.L.Ropes.Low;
            s.SlingFlight = s.Load != null;
            h.RemoveWaypoints();
            h.EndAllAlignment("TroopLanding");
            s.Phase = Phase.Approach;
            s.Since = GameTime.missionElapsedTime;
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: approach to {1}, {2:0} m away, {3:0} m/s, height {4:0} m, zone {5:0} m above sea level",
                h.getUIDAndDisplayName(), Text(zone), s.Off.magnitude, s.Vel.magnitude, s.Y, HeightAt(s, Vector2.zero)));
        }

        // trees or houses under the helicopter or close by
        static bool Tall(GeoPosition g)
        {
            if (Map.Cover(g) != null) return true;
            Vector3 c = Local(g);
            for (int k = 0; k < 8; k++) if (Map.Cover(Geo(c + new Vector3(Mathf.Sin(k * Mathf.PI / 4f), 0, Mathf.Cos(k * Mathf.PI / 4f)) * (30f / M))) != null) return true;
            return false;
        }

        // ---------------------------------------------------------------- flying it down and up again
        internal static void Step(Heli s, float dt)
        {
            if (s.H == null || s.H.IsDestroyed || !s.H.HasControl) { if (s.Phase != Phase.Flying) { s.Phase = Phase.Flying; s.HasZone = false; } if (s.Boarders.Count > 0) Stay(s); s.Picking = false; return; }
            if (s.Phase == Phase.Flying) return;
            if (s.Phase == Phase.Armed) { Watch(s); return; }
            for (int k = 0; k < 40 && dt > 0; k++, dt -= 0.05f)
            {
                float t = Mathf.Min(dt, 0.05f);
                if (s.Phase == Phase.Approach) Approach(s, t);
                else if (s.Phase == Phase.Down) Down(s, t);
                else if (s.Phase == Phase.Ground) { OnGround(s); break; }
                else if (s.Phase == Phase.Up) Up(s, t);
                if (s.Phase == Phase.Flying) break;
            }
            Pose(s);
        }

        static void Approach(Heli s, float dt)
        {
            float dist = s.Off.magnitude, v = s.Vel.magnitude, here = HeightAt(s, s.Off), zone = HeightAt(s, Vector2.zero), wheels = Lift(s);
            Vector2 to = dist > 0.01f ? -s.Off / dist : Vector2.zero;
            float vmax = Mathf.Min(s.L.Fast, Mathf.Min(Mathf.Sqrt(2 * 1.4f * dist), dist * 0.5f + 0.15f));
            Vector2 dv = to * vmax - s.Vel, acc = Vector2.ClampMagnitude(dv / dt, 2.6f);
            s.Vel += acc * dt;
            s.Off += s.Vel * dt;
            // height: down a 7.5 degree slope, over everything on the way, never higher than it came
            float ahead = here;
            if (v > 2) foreach (float d in new[] { 40f, 90f, 160f, 260f }) if (d < dist) ahead = Mathf.Max(ahead, HeightAt(s, s.Off + s.Vel / v * d));
            float floor = ahead + wheels + Mathf.Clamp(dist * 0.1f, 3f, 25f), glide = zone + wheels + 3f + Mathf.Max(0, dist - 12f) * 0.13f;
            float want = Mathf.Max(floor, Mathf.Min(glide, Mathf.Max(s.StartY, floor)));
            Climb(s, Mathf.Clamp((want - s.Y) * 0.5f, dist > 250f ? -8f : -3.5f, 6f), 2.2f, dt);
            // nose where it goes, up when braking, bank into turns
            if (v > 3f) s.Yaw = Mathf.MoveTowardsAngle(s.Yaw, Mathf.Atan2(s.Vel.x, s.Vel.y) * Mathf.Rad2Deg, 22f * dt);
            float y = s.Yaw * Mathf.Deg2Rad; Vector2 f = new Vector2(Mathf.Sin(y), Mathf.Cos(y)), r = new Vector2(f.y, -f.x);
            Lean(s, Mathf.Clamp(Vector2.Dot(acc, f) * 4.2f, -11f, 9f) + 3.5f * v / 60f, Mathf.Clamp(-Vector2.Dot(acc, r) * 4.5f, -14f, 14f), dt);
            if (s.L.Gear && !s.Gear && (dist < 700f || s.Y - here < 60f)) { s.Gear = true; s.H.PlayCodeAnim("Gear_Extend"); }
            s.Status = "Approaching the landing zone, " + Dist(dist) + ".";
            if (dist < 1.2f && v < 0.9f && s.Y - zone < wheels + 9f) { s.Phase = Phase.Down; Stand(s); s.Since = GameTime.missionElapsedTime; }
            else if (GameTime.missionElapsedTime - s.Since > 300) Leave(s, "Approach took too long");
        }

        static void Down(Heli s, float dt)
        {
            s.Vel = Vector2.MoveTowards(s.Vel, Vector2.zero, 2f * dt);
            s.Off = Vector2.MoveTowards(s.Off, Vector2.zero, 0.3f * dt);
            Climb(s, -Mathf.Clamp((s.Y - s.RestY) * 0.8f, 0.3f, 1.6f), 1.5f, dt);
            Lean(s, 0, 0, dt);
            s.Status = s.Roping ? "Coming to the hover." : "Touching down.";
            if (s.Y > s.RestY + 0.01f) return;
            s.Y = s.RestY; s.Vy = 0; s.Vel = Vector2.zero; s.Pitch = s.Roll = 0;
            s.Phase = Phase.Ground;
            s.Since = GameTime.missionElapsedTime;
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, (s.Roping ? "{0} hovers at {1}, {4:0} m up, {3} troops on board" : "{0} is on the ground at {1}, slope {2:0.0} degrees, {3} troops on board"), s.H.getUIDAndDisplayName(), Text(s.Zone), Vector3.Angle(Vector3.up, s.Normal), Troops(s), s.Hover));
        }

        // open on the ground, shut in the air
        static void Doors(Heli s, float dt)
        {
            float want = s.Phase == Phase.Ground && !s.SlingFlight && cDoors.Value && GameTime.missionElapsedTime - s.Since > (s.SquadOut ? -1 : 0.7) ? 1 : 0;
            if (s.DoorAt == want) return;
            if (s.Doors == null)
            {
                var all = new List<Hinge>();
                // the game names a part after its mesh and makes one object for each level of detail (..., ..._lod1, ..._lod2)
                foreach (var t in s.H.GetComponentsInChildren<Transform>(true))
                {
                    for (int i = 0; i < s.L.Doors.Length; i++)
                        if (t.name.StartsWith(s.L.Doors[i], StringComparison.Ordinal))
                        {
                            var d = new Hinge { T = t, Shut = t.localRotation, Angle = s.L.Open[i] };
                            if (s.L.Axes != null) { d.Axis = s.L.Axes[i]; d.Deg = s.L.Turn[i]; d.From = s.L.From[i]; d.To = s.L.To[i]; }
                            d.Pos = t.localPosition; if (s.L.Move != null) d.Move = s.L.Move[i] / 68f;
                            all.Add(d);
                            break;
                        }
                }
                s.Doors = all.ToArray();
                Log.LogInfo(s.H.getUIDAndDisplayName() + ": " + s.Doors.Length + " door parts");
            }
            s.DoorAt = s.Doors.Length == 0 ? want : Mathf.MoveTowards(s.DoorAt, want, dt / s.L.Seconds);
            foreach (var d in s.Doors)
            {
                if (d.T == null) continue;
                float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((s.DoorAt - d.From) / Mathf.Max(0.01f, d.To - d.From)));
                d.T.localRotation = d.Axis == Vector3.zero ? d.Shut * Quaternion.Euler(d.Angle * k) : d.Shut * Quaternion.AngleAxis(d.Deg * k, d.Axis);
                if (d.Move != Vector3.zero)
                {
                    float o = Mathf.Clamp01(k / 0.2f), a = Mathf.Clamp01((k - 0.2f) / 0.8f);
                    d.T.localPosition = d.Pos + new Vector3(d.Move.x * o, d.Move.y * o, d.Move.z * a);
                }
            }
        }

        static bool DoorsMoving(Heli s, float want) { return cDoors.Value && !updateBroken && s.DoorAt != want; }

        static void OnGround(Heli s)
        {
            double t = GameTime.missionElapsedTime - s.Since;
            if (s.SlingFlight)                                          // hovering with the load on the ground
            {
                if (s.Load != null) { Release(s); s.Since = GameTime.missionElapsedTime; t = 0; }
                s.Unloaded = true;
                s.Status = "Load set down.";
                if (t > 2.5) Leave(s, "Load set down, flying on");
                return;
            }
            if (s.Picking) { Boarding(s, t); return; }
            if (!s.SquadOut)
            {
                if (Troops(s) == 0) { s.Unloaded = true; s.Status = s.Roping ? "No troops on board." : "On the ground, no troops on board."; if (!s.Wait && t > 6) Leave(s, "Taking off"); return; }
                s.Status = s.Roping ? "Ropes out." : s.L.Rear != null ? "Opening the rear doors." : "Opening the cabin doors.";
                if (s.Roping && s.LineOut < s.Hover && t < 10) return;
                if (t < 1.5 || (DoorsMoving(s, 1) && t < s.L.Seconds + 8)) return;
                s.SquadOut = true; s.Wave = 1;           // before anything can go wrong, so that there is never a second squad
                if (!Unload(s)) { s.Unloaded = true; s.Wait = true; }
                return;
            }
            if (!s.Unloaded)
            {
                bool clear = true;
                int n = 0;
                foreach (var w in s.Walkers) { if (!w.Done && !w.Clear) clear = false; if (w.Started) n++; }
                foreach (var v in s.Movers) if (!v.Done && !v.Clear) clear = false;
                s.Status = "Troops out: " + n + " of " + s.Walkers.Count + ".";
                if (s.Wave > 1) s.Status = "Squad " + s.Wave + ": " + s.Status;
                if (!clear && t < (s.L.Rear != null ? s.L.Rear.Timeout : 90)) return;
                if (s.Wave < s.Squads && Troops(s) > 0)
                {
                    if (s.Walkers.Count > 0 && t < 90) return;      // the next squad when the first has gathered
                    s.Wave++;
                    s.Since = GameTime.missionElapsedTime;
                    if (Unload(s)) return;
                }
                s.Unloaded = true;
                s.Since = GameTime.missionElapsedTime;
                return;
            }
            if (s.Wait) { if (s.Took) s.Status = "Troops on board. Waiting on the ground."; else if (Troops(s) == 0) s.Status = s.Roping ? "Troops out. Waiting in the hover." : "Troops out. Waiting on the ground."; return; }
            s.Status = s.Took ? "Troops on board." : "Troops out.";
            if (t > 2) Leave(s, s.Took ? "Troops on board, taking off" : Troops(s) > 0 ? "Not all troops could get out, taking off" : "Troops out, taking off");
        }

        static void Up(Heli s, float dt)
        {
            float h = s.Y - HeightAt(s, s.Off) - Wheels(s);
            if (DoorsMoving(s, 0) && s.Vy <= 0 && s.Y <= s.RestY + 0.02f && GameTime.missionElapsedTime - s.Since < s.L.Seconds + 8) { s.Status = s.L.Rear != null ? "Closing the rear doors." : "Closing the cabin doors."; return; }
            s.Vel = Vector2.MoveTowards(s.Vel, Vector2.zero, 2f * dt);
            s.Off += s.Vel * dt;
            Climb(s, 5f, 1.4f, dt);
            Lean(s, 0, 0, dt);
            s.Status = s.Roping ? "Climbing away." : "Taking off.";
            if (h < (s.Roping ? Mathf.Max(28f, s.Hover + 5f) : 28f)) return;
            if (s.Gear) { s.Gear = false; s.H.PlayCodeAnimsForFlight(false); }
            s.Phase = Phase.Flying; s.HasZone = s.FixedZone = false; s.SlingFlight = false;
            s.Status = "";
            Log.LogInfo(s.H.getUIDAndDisplayName() + " is in the air again, " + Troops(s) + " troops on board");
            if (s.Auto && !s.H.HasWaypoints() && (s.From._latitude != 0 || s.From._longitude != 0)) s.H.setWaypointTask(s.From);
        }

        static void Climb(Heli s, float want, float a, float dt) { s.Vy = Mathf.MoveTowards(s.Vy, want, a * dt); s.Y += s.Vy * dt; if (s.Phase == Phase.Down && s.Y < s.RestY) s.Y = s.RestY; }

        static void Lean(Heli s, float pitch, float roll, float dt)
        {
            float k = 1 - Mathf.Exp(-1.6f * dt);
            s.Pitch += (pitch - s.Pitch) * k; s.Roll += (roll - s.Roll) * k;
        }

        static float Wheels(Heli s) { return -s.H._hp._onGroundPivot.y * M; }
        // how high the zero point is above the ground when it is "down": on its wheels, or hovering with the slung load just on the ground
        static float Lift(Heli s) { return s.SlingFlight && s.Load != null ? s.L.Sling.Hang - 0.25f : s.Roping ? Wheels(s) + s.Hover : Wheels(s); }

        // the plane under the wheels: how high it will stand and how it leans
        static void Stand(Heli s)
        {
            if (s.SlingFlight || s.Roping) { s.Normal = Vector3.up; s.RestY = HeightAt(s, Vector2.zero) + Lift(s); return; }
            float y = s.Yaw * Mathf.Deg2Rad; Vector2 f = new Vector2(Mathf.Sin(y), Mathf.Cos(y)), r = new Vector2(f.y, -f.x);
            Vector2 a = f * s.L.Nose, b = f * s.L.Main - r * s.L.Track, c = f * s.L.Main + r * s.L.Track;
            Vector3 A = new Vector3(a.x, HeightAt(s, a), a.y), B = new Vector3(b.x, HeightAt(s, b), b.y), C = new Vector3(c.x, HeightAt(s, c), c.y);
            Vector3 n = Vector3.Cross(C - A, B - A).normalized; if (n.y < 0) n = -n;
            s.Normal = Vector3.RotateTowards(Vector3.up, n, 12f * Mathf.Deg2Rad, 0);
            float under = A.y + (n.x * A.x + n.z * A.z) / n.y;           // the plane at the zero point
            s.RestY = under + (Wheels(s) - s.L.Squat) / Mathf.Max(0.9f, s.Normal.y);
        }

        static void Pose(Heli s)
        {
            var h = s.H;
            Vector3 p = Local(s.Zone) + new Vector3(s.Off.x, 0, s.Off.y) / M;
            p.y = s.Y / M;
            Quaternion q = Quaternion.Euler(s.Pitch, s.Yaw, s.Roll);
            if (s.Roping && (s.Phase == Phase.Ground || s.Sway > 0))      // it never hangs quite still
            {
                s.Sway = Mathf.MoveTowards(s.Sway, s.Phase == Phase.Ground ? 1 : 0, 0.01f);
                float c = (float)(GameTime.missionElapsedTime % 3600.0) + s.Yaw;
                p += new Vector3(0.14f * Mathf.Sin(c * 0.9f), 0.10f * Mathf.Sin(c * 0.67f), 0.14f * Mathf.Sin(c * 0.73f + 1f)) * (s.Sway / M);
                q = Quaternion.Euler(s.Pitch + 0.8f * s.Sway * Mathf.Sin(c * 0.73f), s.Yaw, s.Roll + 0.9f * s.Sway * Mathf.Sin(c * 0.9f));
            }
            else if (!s.Roping && (s.Phase == Phase.Down || s.Phase == Phase.Ground || s.Phase == Phase.Up))
            {
                float low = 1f - Mathf.Clamp01((s.Y - s.RestY) / 1.2f);
                q = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, s.Normal), low) * Quaternion.Euler(s.Pitch + s.L.Sit * low, s.Yaw, s.Roll);
            }
            h.transform.position = p;
            h.transform.rotation = q;
            float v = s.Vel.magnitude;
            h._velocityInKnots = v / Knot;
            h._velocityInUnity = h._velocityInKnots * KnotsToUnits;
            h._velocityVecInUnity = new Vector3(s.Vel.x, s.Vy, s.Vel.y) / M;
        }

        // ---------------------------------------------------------------- picking up
        static readonly List<LandUnit> leaving = new List<LandUnit>();
        static int Size(string id) { return id.EndsWith("_squad5", StringComparison.Ordinal) ? 5 : id.EndsWith("_squad6", StringComparison.Ordinal) ? 6 : 8; }

        // has it room for one more squad?
        static bool Takes(Heli s)
        {
            if (s.L == null || s.SlingMode || (s.L.Seated != null && !Assault(s.H))) return false;
            int squads = 0;
            foreach (var e in s.H.GroundCargoManifest) if (e.Personnel > 0 && Figures.IsSquad(e.GroundUnitId)) squads += Mathf.CeilToInt(e.Personnel / (float)Size(e.GroundUnitId));
            return squads < s.Squads && s.H._obp._transportCapacity - Troops(s) >= 5;
        }

        static bool Fits(Heli s, LandUnit u)
        {
            if (u == null || u.IsDestroyed || u.IsDespawned || !u.HasControl || u._obp == null || u._taskforce != s.H._taskforce) return false;
            string id = u._obp._objectIniName;
            if (!Figures.IsSquad(id) || !u._isMobileAndCanMove || Size(id) > s.H._obp._transportCapacity - Troops(s)) return false;
            if (s.L.Seated != null && id != s.Squad) return false;      // the figures in the seats are of one kind
            foreach (var e in s.H.GroundCargoManifest) if (e.Personnel > 0 && Figures.IsSquad(e.GroundUnitId) && e.GroundUnitId != id) return false;
            var f = Figures.Of(u);
            if (f != null && f.Busy) return false;
            foreach (var o in Helis.Values) if (o != s && o.Picking && o.Fetch == u) return false;
            return true;
        }

        static LandUnit Nearest(Heli s, Vector3 from, float metres)
        {
            LandUnit best = null; float d = metres;
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects)
            {
                var u = o as LandUnit;
                if (u == null) continue;
                float k = Flat(u.transform.position - from).magnitude * M;
                if (k < d && Fits(s, u)) { d = k; best = u; }
            }
            return best;
        }

        static void PickUp(Heli s)
        {
            if (!Takes(s)) return;
            var h = s.H;
            if (s.Phase == Phase.Ground)                                // already standing there
            {
                if (Nearest(s, h.transform.position, 200f) == null) { s.Status = "No squad that fits within 200 m."; return; }
                s.Picking = true; s.Fetch = null; s.SquadOut = s.Unloaded = s.Took = false;
                s.Since = GameTime.missionElapsedTime;
                return;
            }
            if (s.Phase != Phase.Flying) return;
            Vector3 from = h.transform.position; bool way = false;
            if (h.HasWaypoints())
            {
                var all = h.GetAllWaypointsGeoPositions(false);
                if (all != null && all.Count > 0) { from = Local(all[all.Count - 1].Item1); way = true; }
            }
            var u = Nearest(s, from, way ? 2000f : 20000f);
            if (u == null && way) u = Nearest(s, h.transform.position, 20000f);
            if (u == null) { s.Status = "No squad that fits within 20 km."; return; }
            s.Picking = true; s.Roping = false; s.Fetch = u;
            s.Zone = Geo(u.transform.position); s.FixedZone = true;
            h.RemoveWaypoints();
            Arm(s);
            Log.LogInfo(h.getUIDAndDisplayName() + " picks up " + u.getUIDAndDisplayName());
        }

        static void Boarding(Heli s, double t)
        {
            var h = s.H;
            if (s.Boarders.Count == 0)
            {
                s.Status = s.L.Rear != null ? "Opening the rear doors." : "Ready for the troops.";
                if (t < 1.5 || (DoorsMoving(s, 1) && t < s.L.Seconds + 8)) return;
                var u = s.Fetch != null && Fits(s, s.Fetch) && Flat(s.Fetch.transform.position - h.transform.position).magnitude * M < 250f ? s.Fetch : Takes(s) ? Nearest(s, h.transform.position, 200f) : null;
                s.Fetch = u;
                if (u != null && Call(s, u)) { s.SquadOut = true; s.Since = GameTime.missionElapsedTime; return; }
                s.Picking = false; s.Fetch = null; s.SquadOut = s.Unloaded = true;
                s.Since = GameTime.missionElapsedTime;
                if (!s.Took) { s.Status = "No squad to pick up."; Log.LogInfo(h.getUIDAndDisplayName() + ": no squad to pick up"); }
                return;
            }
            var unit = s.Fetch;
            if (unit == null || unit.IsDestroyed) { Stay(s); s.Fetch = null; return; }
            int n = 0;
            foreach (var w in s.Boarders) if (w.Done) n++;
            s.Status = "Troops on board: " + n + " of " + s.Boarders.Count + ".";
            if (n < s.Boarders.Count && t < 150) return;
            string id = unit._obp._objectIniName; int men = Size(id);
            bool first = true;
            foreach (var e in h.GroundCargoManifest) if (e.Personnel > 0 && Figures.IsSquad(e.GroundUnitId)) first = false;
            if (first) { s.Squad = id; s.Men = men; }
            h.GroundCargoManifest.Add(new GroundCargoManifestEntry { GroundUnitId = id, DisplayName = SquadName(id), Personnel = men });
            h._obp.CurrentTransportedOnBoard.Value += men;
            s.Boarders.Clear(); s.SeatsShown = -1; s.Took = true; s.Fetch = null;
            Log.LogInfo(unit.getUIDAndDisplayName() + " is on board " + h.getUIDAndDisplayName() + ", " + Troops(s) + " troops in all");
            leaving.Add(unit);                                          // taken off the map in LateUpdate: here the game is going through its list of units
            s.Since = GameTime.missionElapsedTime - 1.5;                // the next one, if there is room and one is near
        }

        // the men start for the doors
        static bool Call(Heli s, LandUnit u)
        {
            var h = s.H;
            string id = u._obp._objectIniName;
            var found = new Dictionary<string, Transform>();
            foreach (var x in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(x.name)) found[x.name] = x;
            var figures = Figures.Of(u);
            float up = -Wheels(s);
            Vector3 mid = h.transform.InverseTransformPoint(u.transform.position) * 68f;
            int near = mid.x < 0 ? -1 : 1;
            var exits = s.L.Exits;
            var used = new Dictionary<int, int>();
            var seats = new List<KeyValuePair<int, Transform[]>>();
            if (FindSeats(s) != null) for (int i = 0; i < s.Seats.Count; i++) if (s.Seats[i][0] != null && s.Seats[i][0].localScale.sqrMagnitude == 0) seats.Add(new KeyValuePair<int, Transform[]>(i % 2 == 0 ? -1 : 1, s.Seats[i]));
            var men = new List<Transform>();
            for (int i = 1; i <= 16; i++) { Transform x; if (found.TryGetValue(Figures.Man(id) + i, out x)) men.Add(x); }
            men.Sort((a, b) => (a.position - h.transform.position).sqrMagnitude.CompareTo((b.position - h.transform.position).sqrMagnitude));
            for (int i = 0; i < men.Count; i++)
            {
                var m = men[i];
                var w = new Walker { Unit = u, T = m, Heli = h.transform, RestPos = m.localPosition, RestRot = m.localRotation, Scale = m.localScale, Delay = 0.25f * i, Pace = 1.35f };
                Func<float, float, float, Vector3> at = (x, y, z) => new Vector3(x, y, z) / M;
                int d;
                if (s.L.Rear != null)
                {
                    var q = s.L.Rear;
                    d = i % 2 == 0 ? near : -near;
                    w.Ramp = true;
                    w.StepLocal = at(d * q.RampX, up, q.FootZ); w.EdgeLocal = at(d * q.RampX, q.FloorY, q.SillZ); w.DoorLocal = at(d * q.RampX, q.Floor(q.InsideZ), q.InsideZ);
                    if (mid.z > q.FootZ - 5f) w.Way.Add(at(near * 9.5f, up, q.FootZ - 5.4f));      // round the open doors
                    w.Way.Add(at(d * 0.95f, up, q.FootZ - 4.3f));
                }
                else
                {
                    if (exits == null || exits.Length == 0) return false;
                    int e = 0;                                          // the near side first, then the others in turn
                    if (exits.Length > 1 && cBoth.Value) e = i % exits.Length; else for (int k = 0; k < exits.Length; k++) if (exits[k].Side == near) e = k;
                    var x = exits[e];
                    int no; used.TryGetValue(e, out no); used[e] = no + 1;
                    float file = x.Files[no % x.Files.Length];
                    d = x.Side == 0 ? near : x.Side;
                    Func<Vector3, Vector3> f = v => x.Side == 0 ? at(file, v.y + up, v.z) : at(d * v.x, v.y + up, v.z + file);
                    w.StepLocal = f(x.Step); w.EdgeLocal = f(x.Edge); w.DoorLocal = f(x.In);
                    if (s.L.Wing > 0 && mid.z < 1f) w.Way.Add(at(near * s.L.Wing, up, 1.6f));
                    if (x.Side == 0 || x.Side != near) for (int k = x.Round.Length - 1; k >= 0; k--) w.Way.Add(at(d * x.Round[k].x, up, x.Round[k].y));
                }
                foreach (var lod in new[] { "_lod1", "_lod2" }) { Transform q; if (found.TryGetValue(m.name + lod, out q)) w.Far.Add(q); }
                if (figures != null) { w.Men = figures; w.No = figures.Number(m); if (w.No < 0) w.Men = null; }
                if (seats.Count > 0) { int c = seats.FindIndex(z => z.Key == d); if (c < 0) c = 0; w.Seat = seats[c].Value; seats.RemoveAt(c); }
                s.Boarders.Add(w);
            }
            if (s.Boarders.Count == 0) { Log.LogWarning("No men named " + Figures.Man(id) + "1.. in " + id + ": they can't board."); return false; }
            if (figures != null) figures.Busy = true;
            u.RemoveWaypoints();
            u._isMobileAndCanMove = false;
            return true;
        }

        // one man on his way in: over the ground to the door, up, and gone (his seated figure appears)
        static void Enter(Walker w, float dt)
        {
            if (w.Done || w.T == null || w.Heli == null || (w.Delay -= dt) > 0) return;
            if (!w.Started)
            {
                w.Started = true;
                w.Door = w.Heli.TransformPoint(w.DoorLocal * M / 68f); w.Edge = w.Heli.TransformPoint(w.EdgeLocal * M / 68f); w.Step = w.Heli.TransformPoint(w.StepLocal * M / 68f);
                for (int i = 0; i < w.Way.Count; i++) w.Way[i] = w.Heli.TransformPoint(w.Way[i] * M / 68f);
                w.Way.Insert(0, w.T.position); w.Way.Add(w.Step);
                w.Face = Flat(w.T.forward).normalized;
            }
            float run = 0;
            for (int i = 1; i < w.Way.Count; i++) run += Flat(w.Way[i] - w.Way[i - 1]).magnitude * M;
            float rise = (w.Edge - w.Step).magnitude * M, deep = (w.Door - w.Edge).magnitude * M;
            w.Gone += cRun.Value * (w.Gone < run || w.Ramp ? w.Pace : 0.6f) * dt;
            Vector3 p, dir;
            if (w.Gone < run)
            {
                float left = w.Gone;
                p = w.Step; dir = Vector3.zero;
                for (int i = 1; i < w.Way.Count; i++)
                {
                    float leg = Flat(w.Way[i] - w.Way[i - 1]).magnitude * M;
                    if (left <= leg) { p = Vector3.Lerp(w.Way[i - 1], w.Way[i], left / Mathf.Max(0.01f, leg)); dir = Flat(w.Way[i] - w.Way[i - 1]); break; }
                    left -= leg;
                }
                p.y = Ground(p);
            }
            else if (w.Gone < run + rise) { p = Vector3.Lerp(w.Step, w.Edge, (w.Gone - run) / rise); dir = Flat(w.Edge - w.Step); }
            else if (w.Gone < run + rise + deep) { p = Vector3.Lerp(w.Edge, w.Door, (w.Gone - run - rise) / deep); dir = Flat(w.Door - w.Edge); }
            else
            {
                w.Done = true;
                if (w.Seat != null) foreach (var q in w.Seat) if (q != null) q.localScale = Vector3.one;
                w.T.localScale = Vector3.zero;
                Same(w);
                return;
            }
            w.T.position = p;
            if (dir.sqrMagnitude > 1e-12f) w.Face = Vector3.RotateTowards(w.Face, dir.normalized, 6f * dt, 0f);
            if (w.Men != null)
            {
                w.Men.Show(w.No, w.Gone < run || w.Ramp ? Figures.Run(w.Gone + w.No * 0.7f) : Figures.Door(w.Gone - run));
                w.T.localScale = w.Scale * w.Men.Tall(w.No);
            }
            w.T.rotation = Quaternion.LookRotation(w.Face.sqrMagnitude > 0.01f ? w.Face : Vector3.forward, Vector3.up);
            Same(w);
        }

        // broken off: the whole squad stays where it was
        static void Stay(Heli s)
        {
            LandUnit u = null;
            foreach (var w in s.Boarders)
            {
                if (w.Seat != null && w.Done) foreach (var q in w.Seat) if (q != null) q.localScale = Vector3.zero;
                if (w.Unit == null || w.T == null) continue;
                u = w.Unit;
                Finish(w);
                if (w.Men != null) w.Men.Busy = false;
            }
            s.Boarders.Clear(); s.SeatsShown = -1;
            if (u != null && !u.IsDestroyed) u._isMobileAndCanMove = true;
        }

        // ---------------------------------------------------------------- the men
        static bool Unload(Heli s)
        {
            if (OnBoard(s, s.Squad) < 1) foreach (var e in s.H.GroundCargoManifest) if (e.Personnel > 0 && Figures.IsSquad(e.GroundUnitId)) { s.Squad = e.GroundUnitId; break; }     // a saved game with another squad
            if (s.L.Rear != null) return UnloadRear(s);
            var h = s.H;
            Vector3 centre = Local(s.Zone); centre.y = 0;
            Vector3 right = Flat(h.transform.right).normalized, ahead = Flat(h.transform.forward).normalized;
            int side = 0; GeoPosition at = s.Zone;
            foreach (int k in new[] { -1, 1 })                              // port door first
            {
                Vector3 p = centre + (right * k * (s.Roping ? 14f : cOut.Value) + ahead * (3f + 22f * Mathf.Max(0, s.Wave - 1))) / M;
                string bad = Wrong(s, Geo(p), 12f, false);
                if (bad == null) { side = k; at = Geo(p); break; }
                s.Status = "The troops can't get out: " + bad + ".";
            }
            if (side == 0) { Log.LogInfo(h.getUIDAndDisplayName() + ": " + s.Status); return false; }
            at._height = 0;
            int men = Mathf.Min(Troops(s), s.Men);
            var om = Singleton<ObjectsManager>.Instance;
            LandUnit u = om.createLandUnit("Variant1", "Default", s.Squad, om._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, at, 0, Vector3.zero, h._taskforce, "", "", true);
            if (u == null) { s.Status = "The game could not create " + s.Squad + ". See LogOutput.log."; Log.LogError("createLandUnit returned nothing for " + s.Squad); return false; }
            TakeOff(s, men);
            u._performAutoFlatten = false;
            if (h._crew != null && u._crew != null) u._crew.SetCrewSkill(h._crew.OverallSkill);
            u._weaponStatus = s.Fire ?? h._weaponStatus;
            Vector3 look = right * side;
            u.transform.rotation = Quaternion.LookRotation(look, Vector3.up);
            u._isMobileAndCanMove = false;
            s.Walkers.Clear();
            var found = new Dictionary<string, Transform>();
            foreach (var t in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
            var men8 = new List<Transform>();
            for (int i = 1; i <= 16; i++) { Transform t; if (found.TryGetValue(Figures.Man(s.Squad) + i, out t)) men8.Add(t); }
            // who uses which door: those with the places nearest the nose the door on the far side (they run round the nose), those furthest back the
            // tail end; a door is only used if the ground there and on the way is good
            var ways = new List<Exit>();
            foreach (var x in s.L.Exits) if (x.Side == side) ways.Add(x);
            foreach (var x in s.L.Exits)
            {
                if (x.Side == side || (!cBoth.Value && !s.Roping && ways.Count > 0)) continue;
                var spots = new List<Vector2> { x.Side == 0 ? x.Ground : new Vector2(x.Side * x.Ground.x, x.Ground.y) };
                spots.Add(x.Side == 0 ? new Vector2(side * 5f, -4f) : new Vector2(0, 7.5f));
                bool good = true;
                foreach (var q in spots) if (Wrong(s, Geo(centre + (right * q.x + ahead * q.y) / M), 4f, false) != null) good = false;
                if (!good && !s.Roping && ways.Count > 0) continue;
                if (x.Side == 0) ways.Add(x); else ways.Insert(0, x);
            }
            var order = new List<Transform>(men8);
            order.Sort((p, q) => Vector3.Dot(q.position, ahead).CompareTo(Vector3.Dot(p.position, ahead)));
            var figures = Figures.Of(u);
            if (figures != null) figures.Busy = true;
            float up = -Wheels(s);
            var used = new int[ways.Count];
            var seated = new List<KeyValuePair<int, Transform[]>>();       // the seated figures now shown: side, and the figure
            if (FindSeats(s) != null) for (int i = 0; i < s.Seats.Count; i++) if (s.Seats[i][0] != null && s.Seats[i][0].localScale.sqrMagnitude > 0) seated.Add(new KeyValuePair<int, Transform[]>(i % 2 == 0 ? -1 : 1, s.Seats[i]));
            foreach (var t in men8)
            {
                int e = order.IndexOf(t) * ways.Count / men8.Count, k = used[e]++;
                var x = ways[e];
                bool round = x.Side != side;
                int d = x.Side == 0 ? side : x.Side;
                float file = x.Files[k % x.Files.Length], high = figures != null ? 0 : 0.07f;
                Func<Vector3, float, Vector3> at3 = (v, lift) => (x.Side == 0 ? new Vector3(file, v.y + up + lift, v.z) : new Vector3(d * v.x, v.y + up + lift, v.z + file)) / M;
                var w = new Walker
                {
                    Unit = u, T = t, Heli = h.transform, RestPos = t.localPosition, RestRot = t.localRotation, Scale = t.localScale, Delay = 0.3f + k * cInterval.Value + (round ? 0.25f : 0), Pace = round ? 1.3f : 1f,
                    DoorLocal = at3(x.In, high), EdgeLocal = at3(x.Edge, high), StepLocal = at3(x.Step, 0)
                };
                if (s.Roping)
                {
                    w.Roped = true; w.Out = d; w.ClearM = 0f;
                    w.RopeLocal = new Vector3(d * s.L.Ropes.X, s.L.Ropes.Y, s.L.Ropes.Z) / 68f;
                    w.DoorLocal = new Vector3(d * (x.In.x + 0.05f), x.In.y + up + 0.25f, x.In.z + file) / 68f;
                    w.Delay = 0.4f + k * s.L.Ropes.Interval + (d > 0 ? 0.7f : 0f);
                }
                else if (round) foreach (var p in x.Round) w.Way.Add(new Vector3(d * p.x, up, p.y + (x.Side == 0 ? -k : k) * 0.15f) / M);
                foreach (var lod in new[] { "_lod1", "_lod2" }) { Transform q; if (found.TryGetValue(t.name + lod, out q)) w.Far.Add(q); }
                if (figures != null) { w.Men = figures; w.No = figures.Number(t); if (w.No < 0) w.Men = null; }
                if (seated.Count > 0)                                       // the man sitting nearest that door, else anyone left
                {
                    int c = seated.FindIndex(q => q.Key == d);
                    if (c < 0) c = 0;
                    w.Seat = seated[c].Value;
                    seated.RemoveAt(c);
                }
                s.Walkers.Add(w);
                t.localScale = Vector3.zero;
                Same(w);
            }
            s.SeatsShown = -1;                                          // shown again by the count when all are out
            string by = "";
            for (int i = 0; i < ways.Count; i++) by += ", " + (ways[i].Side < 0 ? "port " : ways[i].Side > 0 ? "starboard " : "tail doors ") + used[i];
            if (s.Walkers.Count == 0) { u._isMobileAndCanMove = true; Log.LogWarning("No men named " + Figures.Man(s.Squad) + "1.. in " + s.Squad + ": they can't be shown walking."); }
            Log.LogInfo(h.getUIDAndDisplayName() + ": " + men + (s.Roping ? " men down the ropes at " : " men out at ") + Text(at) + by + ", " + s.Walkers.Count + " figures");
            return true;
        }

        // one man: from the bench to the rope, down it, and to his place in the squad
        const float Arm_ = 0.30f;                                      // from the middle of the man to the rope in his hands
        static void Slide(Walker w, float dt)
        {
            var h = w.Heli;
            if (!w.Started)
            {
                w.Started = true;
                if (w.Seat != null) foreach (var st in w.Seat) if (st != null) st.localScale = Vector3.zero;
                if (h == null) { Finish(w); return; }
                w.T.localScale = w.Scale;
            }
            Vector3 p;
            if (!w.Landed)
            {
                if (h != null) { w.Edge = h.TransformPoint(w.RopeLocal); w.Door = h.TransformPoint(w.DoorLocal); w.Face = -Flat(h.right * w.Out).normalized; }
                p = w.Edge - w.Face * (Arm_ / M);
                float ground = Ground(p), top = w.Edge.y - 1.95f / M;
                p.y = top;
                if (w.Swing < 1f)
                {
                    w.Swing = Mathf.Min(1f, w.Swing + dt / 0.6f);
                    p = Vector3.Lerp(w.Door, p, Mathf.SmoothStep(0, 1, w.Swing));
                }
                else
                {
                    float left = (top - ground) * M - w.Fall;
                    w.Fall += Mathf.Clamp(left * 2f, 2.2f, Mathf.Min(5.5f, 2.2f + w.Fall * 2f)) * dt;
                    p.y = top - w.Fall / M;
                    if (p.y <= ground) { p.y = ground; w.Landed = w.Clear = true; w.Step = p; w.Gone = 0; }
                }
                w.T.position = p;
                if (w.Men != null) { w.Men.Show(w.No, w.Men.OnRope); w.T.localScale = w.Scale * w.Men.Tall(w.No); }
                w.T.rotation = Quaternion.LookRotation(w.Face, Vector3.up);
                Same(w);
                return;
            }
            Vector3 goal = w.T.parent.TransformPoint(w.RestPos), way = Flat(goal - w.Step);
            float all = way.magnitude * M;
            w.Gone += cRun.Value * 1.2f * dt;
            if (w.Gone >= all) { Finish(w); return; }
            p = Vector3.Lerp(w.Step, goal, w.Gone / all); p.y = Ground(p);
            w.T.position = p;
            if (way.sqrMagnitude > 1e-12f) w.Face = Vector3.RotateTowards(w.Face, way.normalized, 6f * dt, 0f);
            if (w.Men != null) { w.Men.Show(w.No, Figures.Run(w.Gone + w.No * 0.7f)); w.T.localScale = w.Scale * w.Men.Tall(w.No); }
            w.T.rotation = Quaternion.Slerp(w.T.parent.rotation * w.RestRot, Quaternion.LookRotation(w.Face, Vector3.up), Mathf.Clamp01((all - w.Gone) / 1.5f));
            Same(w);
        }

        // the two ropes: let down when it hovers, dropped when the men are down or it breaks off
        static void Lines(Heli s, float dt)
        {
            if (!s.Roping && s.Lines == null) return;
            if (s.H == null || s.H.IsDestroyed) { Coil(s); return; }
            bool on = s.Roping && s.Phase == Phase.Ground && !s.Unloaded && Troops(s) + s.Walkers.Count > 0;
            if (on && s.Lines == null && !s.LinesDone) s.Lines = NewRopes(s, 2, "fast_rope_");
            if (s.Lines == null) return;
            var f = s.L.Ropes;
            if (on) s.LineOut += 9f * dt;
            else if (s.LineTop == null) s.LineTop = new Vector3[2];
            bool lying = !on;
            if (!on && s.LineFall == 0) for (int i = 0; i < 2; i++) s.LineTop[i] = s.H.transform.TransformPoint(new Vector3((i == 0 ? -1 : 1) * f.X, f.Y, f.Z) / 68f);
            if (!on) { s.LineV += 9f * dt; s.LineFall += s.LineV * dt + 0.001f; }
            for (int i = 0; i < 2; i++)
            {
                Vector3 a = on ? s.H.transform.TransformPoint(new Vector3((i == 0 ? -1 : 1) * f.X, f.Y, f.Z) / 68f) : s.LineTop[i];
                float ground = Ground(a) + 0.02f / M;
                if (!on) a.y -= s.LineFall / M;
                if (a.y > ground) lying = false; else a.y = ground + 0.001f / M;
                Vector3 b = a; b.y = on ? Mathf.Max(ground, a.y - s.LineOut / M) : ground;
                Rope(s.Lines[i], a, b, 0.045f);
            }
            if (lying) Coil(s);
        }

        static void Coil(Heli s)
        {
            if (s.Lines != null) foreach (var t in s.Lines) if (t != null) UnityEngine.Object.Destroy(t.gameObject);
            s.Lines = null; s.LinesDone = true;
        }

        static void Walk(List<Walker> list, float dt)
        {
            bool all = true;
            LandUnit u = null;
            foreach (var w in list)
            {
                if (w.Unit == null || w.T == null) continue;
                u = w.Unit;
                if (u.IsDestroyed) { w.Done = true; if (w.Men != null) { w.Men.Show(w.No, -1); w.Men.Busy = false; } w.T.localScale = w.Scale; Same(w); continue; }
                if (w.Done) continue;
                all = false;
                if ((w.Delay -= dt) > 0) continue;
                if (w.Roped) { Slide(w, dt); continue; }
                if (!w.Started)
                {
                    w.Started = true;
                    if (w.Seat != null) foreach (var st in w.Seat) if (st != null) st.localScale = Vector3.zero;
                    if (w.Heli == null) { Finish(w); continue; }
                    w.Door = w.Heli.TransformPoint(w.DoorLocal * M / 68f); w.Edge = w.Heli.TransformPoint(w.EdgeLocal * M / 68f); w.Step = w.Heli.TransformPoint(w.StepLocal * M / 68f);
                    for (int i = 0; i < w.Way.Count; i++) w.Way[i] = w.Heli.TransformPoint(w.Way[i] * M / 68f);
                    w.Face = Flat(w.Edge - w.Door).normalized;
                    w.T.localScale = w.Scale;
                }
                Vector3 goal = w.T.parent.TransformPoint(w.RestPos), p, dir;
                float sill = (w.Edge - w.Door).magnitude * M, first = sill + (w.Step - w.Edge).magnitude * M, second = 0;
                Vector3 from = w.Step;
                foreach (var v in w.Way) { second += Flat(v - from).magnitude * M; from = v; }
                second += Flat(goal - from).magnitude * M;
                w.Gone += cRun.Value * (w.Gone < sill && w.Men != null && !w.Ramp ? 0.5f : w.Pace) * dt;
                float bent = 0;                                             // 1 = stooping under the upper door half
                if (w.Ramp && w.Gone < first)
                {
                    // along the hold floor to the sill, then down the ramp
                    p = w.Gone < sill ? Vector3.Lerp(w.Door, w.Edge, w.Gone / sill) : Vector3.Lerp(w.Edge, w.Step, (w.Gone - sill) / Mathf.Max(0.01f, first - sill));
                    dir = Flat(w.Gone < sill ? w.Edge - w.Door : w.Step - w.Edge);
                }
                else if (w.Gone < sill)
                {
                    p = Vector3.Lerp(w.Door, w.Edge, w.Gone / sill);        // out over the lowered half
                    dir = Flat(w.Edge - w.Door);
                    bent = 1;
                }
                else if (w.Gone < first)
                {
                    float k = (w.Gone - sill) / (first - sill);             // a jump down from its edge
                    p = Vector3.Lerp(w.Edge, w.Step, k); p.y = Mathf.Lerp(w.Edge.y, Ground(w.Step), k * k);
                    dir = Flat(w.Step - w.Edge);
                    bent = 1 - Mathf.SmoothStep(0, 1, k);
                }
                else if (w.Gone < first + second)
                {
                    float left = w.Gone - first;
                    p = goal; dir = Vector3.zero; from = w.Step;
                    for (int i = 0; i <= w.Way.Count; i++)                  // which leg of the way he is on
                    {
                        Vector3 to = i < w.Way.Count ? w.Way[i] : goal;
                        float leg = Flat(to - from).magnitude * M;
                        if (left <= leg || i == w.Way.Count) { p = Vector3.Lerp(from, to, left / Mathf.Max(0.01f, leg)); dir = Flat(to - from); break; }
                        left -= leg; from = to;
                    }
                    p.y = Ground(p);
                }
                else { Finish(w); continue; }
                w.T.position = p;
                if (w.Heli == null || Flat(p - w.Heli.position).magnitude * M > w.ClearM) w.Clear = true;
                if (dir.sqrMagnitude > 1e-12f) w.Face = Vector3.RotateTowards(w.Face, dir.normalized, 5f * dt, 0f);
                if (w.Men != null)
                {
                    w.Men.Show(w.No, w.Ramp ? Figures.Run(w.Gone + w.No * 0.7f) : w.Gone < sill + 0.3f * (first - sill) ? Figures.Door(Mathf.Min(w.Gone, sill)) : w.Gone < first ? Figures.Jump : Figures.Run(w.Gone - first + w.No * 0.7f));
                    w.T.localScale = w.Scale * w.Men.Tall(w.No);
                    bent = 0;
                }
                else w.T.localScale = Vector3.Scale(w.Scale, new Vector3(1, 1 - 0.22f * bent, 1));
                Quaternion q = Quaternion.LookRotation(w.Face.sqrMagnitude > 0.01f ? w.Face : u.transform.forward, Vector3.up) * Quaternion.Euler(40f * bent, 0, 0);
                w.T.rotation = Quaternion.Slerp(w.T.parent.rotation * w.RestRot, q, Mathf.Clamp01((first + second - w.Gone) / 1.5f));
                Same(w);
            }
            if (!all) return;
            var units = new List<LandUnit>();
            foreach (var w in list) { if (w.Men != null) w.Men.Busy = false; if (w.Unit != null && !units.Contains(w.Unit)) units.Add(w.Unit); }
            list.Clear();
            foreach (var v in units)                                        // several squads at once from the Mi-6
            {
                v._isMobileAndCanMove = true;
                if (!v.IsDestroyed) Log.LogInfo(v.getUIDAndDisplayName() + " is ready for orders.");
            }
        }

        // all squads at once down the rear ramps: port squads by the left ramp, starboard ones by the right, one man after another in each file
        static bool UnloadRear(Heli s)
        {
            var h = s.H; var r = s.L.Rear;
            s.Wave = s.Squads;                                              // no further waves: whoever can't get out now stays on board
            Vector3 centre = Local(s.Zone); centre.y = 0;
            Vector3 right = Flat(h.transform.right).normalized, ahead = Flat(h.transform.forward).normalized;
            int want = Mathf.Min(s.Squads, (OnBoard(s, s.Squad) + s.Men - 1) / s.Men);
            float g0 = -Wheels(s);
            int cargo = UnloadCargo(s, centre, right, ahead, g0);
            float after = cargo > 0 ? cargo * r.CargoInterval + 3f : 0f;   // the squads wait until the last cargo unit is off the ramps
            if (want < 1 && cargo > 0)                                      // vehicles only, no squads in the cabin
            {
                s.Walkers.Clear();
                Log.LogInfo(h.getUIDAndDisplayName() + ": no squads in the cabin, " + cargo + " cargo unit(s) out by the rear ramps, " + Troops(s) + " still on board");
                return true;
            }
            var spots = new List<Vector2>();
            foreach (var o in r.Spots)
            {
                if (spots.Count >= want) break;
                if (Wrong(s, Geo(centre + (right * o.x + ahead * o.y) / M), 12f, false) == null) spots.Add(o);
            }
            if (spots.Count == 0) { s.Status = "The troops can't get out: no open ground round the helicopter."; Log.LogInfo(h.getUIDAndDisplayName() + ": " + s.Status); return cargo > 0; }
            var om = Singleton<ObjectsManager>.Instance;
            s.Walkers.Clear();
            var inFile = new int[2];
            int men = 0, made = 0;
            float g = -Wheels(s);
            foreach (var o in spots)
            {
                int n = Mathf.Min(OnBoard(s, s.Squad), s.Men);
                if (n < 1) break;
                GeoPosition at = Geo(centre + (right * o.x + ahead * o.y) / M); at._height = 0;
                LandUnit u = om.createLandUnit("Variant1", "Default", s.Squad, om._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, at, 0, Vector3.zero, h._taskforce, "", "", true);
                if (u == null)
                {
                    Log.LogError("createLandUnit returned nothing for " + s.Squad);
                    if (made == 0 && cargo == 0) { s.Status = "The game could not create " + s.Squad + ". See LogOutput.log."; return false; }
                    break;
                }
                TakeOff(s, n, s.Squad);
                made++; men += n;
                u._performAutoFlatten = false;
                if (h._crew != null && u._crew != null) u._crew.SetCrewSkill(h._crew.OverallSkill);
                u._weaponStatus = s.Fire ?? h._weaponStatus;
                int side = o.x < 0 ? -1 : 1, file = side < 0 ? 0 : 1;
                u.transform.rotation = Quaternion.LookRotation(right * side, Vector3.up);
                u._isMobileAndCanMove = false;
                var found = new Dictionary<string, Transform>();
                foreach (var t in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
                var figures = Figures.Of(u);
                if (figures != null) figures.Busy = true;
                var list = new List<Transform>();
                for (int i = 1; i <= 16; i++) { Transform t; if (found.TryGetValue(Figures.Man(s.Squad) + i, out t)) list.Add(t); }
                // the men whose places are furthest out go first, so that nobody runs through the squad
                list.Sort((p, q) => Vector3.Dot(q.position - u.transform.position, right * side).CompareTo(Vector3.Dot(p.position - u.transform.position, right * side)));
                float rx = side * r.RampX;
                foreach (var t in list)
                {
                    int k = inFile[file]++;
                    var w = new Walker
                    {
                        Unit = u, T = t, Heli = h.transform, RestPos = t.localPosition, RestRot = t.localRotation, Scale = t.localScale, Ramp = true, ClearM = r.Clear,
                        Delay = 0.3f + after + k * r.Interval, Pace = 1f,
                        DoorLocal = new Vector3(rx, r.Floor(r.InsideZ), r.InsideZ) / M, EdgeLocal = new Vector3(rx, r.FloorY, r.SillZ) / M, StepLocal = new Vector3(rx, g, r.FootZ) / M
                    };
                    // aft from the foot of the ramp between the open doors (they hang out to 4.1 m and back to 9.9 m), round their aft ends, then to his place
                    foreach (var p in r.Way ?? new[] { new Vector2(0.95f, r.FootZ - 4.3f), new Vector2(9.5f, r.FootZ - 5.4f) }) w.Way.Add(new Vector3(side * p.x, g, p.y) / M);
                    foreach (var lod in new[] { "_lod1", "_lod2" }) { Transform q; if (found.TryGetValue(t.name + lod, out q)) w.Far.Add(q); }
                    if (figures != null) { w.Men = figures; w.No = figures.Number(t); if (w.No < 0) w.Men = null; }
                    s.Walkers.Add(w);
                    t.localScale = Vector3.zero;
                    Same(w);
                }
                if (list.Count == 0) u._isMobileAndCanMove = true;
            }
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1} men in {2} squads out by the rear ramps (port file {3}, starboard file {4}), {5} still on board",
                h.getUIDAndDisplayName(), men, made, inFile[0], inFile[1], Troops(s)));
            return made > 0 || cargo > 0;
        }

        // guns and teams first: each is made at its place behind the tail, put in the hold and taken down both ramps along the centreline,
        // aft between the open doors and on to its place. A unit the game won't make, or with no good ground, stays on board.
        static int UnloadCargo(Heli s, Vector3 centre, Vector3 right, Vector3 ahead, float g)
        {
            var r = s.L.Rear; var h = s.H;
            if (r.CargoSpots == null || s.Cargo.Count == 0) return 0;
            var om = Singleton<ObjectsManager>.Instance;
            int made = 0, spot = 0;
            float stack = r.SillZ + r.SillGap;                             // vehicles wait one behind the other, the first out nearest the sill
            foreach (var c in s.Cargo)
            {
                if (OnBoard(s, c.Unit) < 1) continue;
                Vector2 o = Vector2.zero; bool found = false;
                while (spot < r.CargoSpots.Length && !found)
                {
                    o = r.CargoSpots[spot++];
                    found = Wrong(s, Geo(centre + (right * o.x + ahead * o.y) / M), 6f, false) == null;
                }
                if (!found) { Log.LogInfo(h.getUIDAndDisplayName() + ": no good ground behind the helicopter for " + c.Name + ", it stays on board"); continue; }
                GeoPosition at = Geo(centre + (right * o.x + ahead * o.y) / M); at._height = 0;
                LandUnit u = null;
                try { u = om.createLandUnit("Variant1", "Default", c.Unit, om._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, at, 0, Vector3.zero, h._taskforce, "", "", true); }
                catch (Exception e) { Log.LogError("createLandUnit failed for " + c.Unit + ": " + e.Message); }
                if (u == null) { Log.LogError("createLandUnit returned nothing for " + c.Unit + " (is its mod installed?), it stays on board"); continue; }
                TakeOff(s, c.Crew, c.Unit);
                u._performAutoFlatten = false;
                bool vehicle = u._isMobile;
                if (vehicle)                                               // carried, not driving: no spawn height fix, no control until it is out
                {
                    u._correctAltitudeOnSpawn = false;
                    u.HasControl = false;
                    u._isMobileAndCanMove = false;
                }
                if (h._crew != null && u._crew != null) u._crew.SetCrewSkill(h._crew.OverallSkill);
                u._weaponStatus = s.Fire ?? h._weaponStatus;
                Vector3 away = Flat(u.transform.position - h.transform.position);
                u.transform.rotation = Quaternion.LookRotation(away.sqrMagnitude > 1e-10f ? away.normalized : -ahead, Vector3.up);
                var body = u.RigidBody;
                if (body != null) body.isKinematic = true;             // carried, not dropped
                Vector3 end = u.transform.position; end.y = Ground(end) + u._groundOffset;   // just made, the unit is still at sea level: the game has not put it on the ground yet
                var m = new Mover { U = u, Heli = h.transform, FinalPos = end, FinalRot = u.transform.rotation, Delay = 0.3f + made * r.CargoInterval, Speed = r.CargoSpeed, ClearM = r.Clear, OnRamp = 3,
                    Vehicle = vehicle, Dismount = vehicle && s.Auto };
                float inside = r.InsideZ;
                if (c.Long > 0) { inside = stack + (c.Nose > 0 ? c.Nose : c.Long / 2); stack += c.Long + r.Gap; }      // nose to the sill
                if (r.Slope > 0 && c.Long > 0) m.Half = c.Half > 0 ? c.Half : c.Long * 0.28f;
                m.Way.Add(new Vector3(0, r.Floor(inside), inside) / M);
                m.Way.Add(new Vector3(0, r.FloorY, r.SillZ) / M);
                m.Way.Add(new Vector3(0, g, r.FootZ) / M);
                m.Way.Add(new Vector3(0, g, r.FootZ - 4.3f) / M);
                if (r.CargoTurn != Vector2.zero) m.Way.Add(new Vector3((o.x < 0 ? -1 : 1) * r.CargoTurn.x, g, r.CargoTurn.y) / M);
                if (c.Crewmen != null) Hide(m, c.Crewmen);
                s.Movers.Add(m);
                Place(m, 0f);                                      // in the hold from the start
                made++;
                Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1} out by the rear ramps, set up at {2:0} m right, {3:0} m ahead", h.getUIDAndDisplayName(), c.Name, o.x, o.y));
            }
            return made;
        }

        // where a cargo unit is after d metres; before it starts (d = 0, Way still in the helicopter's frame) it waits in the hold
        static void Place(Mover m, float d)
        {
            var t = m.U.transform;
            if (!m.Started)
            {
                if (m.Heli == null) return;
                t.position = m.Heli.TransformPoint(m.Way[0] * M / 68f);
                if (m.Half > 0) { t.rotation = Quaternion.LookRotation((m.Heli.TransformPoint(m.Way[1] * M / 68f) - t.position).normalized, m.Heli.up); return; }   // along the sloping floor
                t.rotation = Quaternion.LookRotation(-Flat(m.Heli.forward).normalized, Vector3.up);
                return;
            }
            if (m.Half > 0)
            {
                Vector3 back = OnWay(m, d - m.Half), front = OnWay(m, d + m.Half);
                t.position = (back + front) / 2;
                if ((front - back).sqrMagnitude > 1e-12f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation((front - back).normalized, Vector3.up), 0.3f);
                return;
            }
            Vector3 from = m.Way[0];
            for (int i = 1; i <= m.Way.Count; i++)
            {
                Vector3 to = i < m.Way.Count ? m.Way[i] : m.FinalPos;
                float leg = (i < m.OnRamp ? (to - from) : Flat(to - from)).magnitude * M;
                if (d <= leg || i == m.Way.Count)
                {
                    float k = Mathf.Clamp01(d / Mathf.Max(0.01f, leg));
                    Vector3 p = Vector3.Lerp(from, to, k);
                    Vector3 dir = to - from;
                    if (i >= m.OnRamp) { p.y = Ground(p); dir = Flat(dir); }
                    t.position = p;
                    if (dir.sqrMagnitude > 1e-12f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 0.15f);
                    return;
                }
                d -= leg; from = to;
            }
        }

        // a figure is one part of the unit, found by its object's or its mesh's name; hidden by scale (the game turns objects on and off itself)
        static void Hide(Mover m, string mesh)
        {
            m.Hidden = new List<Transform>(); m.HiddenScale = new List<Vector3>();
            foreach (var t in m.U.GetComponentsInChildren<Transform>(true))
            {
                var f = t.GetComponent<MeshFilter>();
                bool it = t.name.StartsWith(mesh, StringComparison.OrdinalIgnoreCase) || f != null && f.sharedMesh != null && f.sharedMesh.name.StartsWith(mesh, StringComparison.OrdinalIgnoreCase);
                if (!it || t.localScale.sqrMagnitude < 1e-9f) continue;
                m.Hidden.Add(t); m.HiddenScale.Add(t.localScale); t.localScale = Vector3.zero;
            }
            Log.LogInfo(m.U.getUIDAndDisplayName() + ": " + m.Hidden.Count + " crew part(s) hidden while it is carried");
        }
        static void Unhide(Mover m)
        {
            if (m.Hidden == null) return;
            for (int i = 0; i < m.Hidden.Count; i++) if (m.Hidden[i] != null) m.Hidden[i].localScale = m.HiddenScale[i];
            m.Hidden = null;
        }

        // the point d metres along a started unit's way: straight on before its start and beyond its end
        static Vector3 OnWay(Mover m, float d)
        {
            if (d < 0) return m.Way[0] + (m.Way[0] - m.Way[1]).normalized * (-d / M);
            Vector3 from = m.Way[0];
            for (int i = 1; ; i++)
            {
                bool last = i >= m.Way.Count, ramp = i < m.OnRamp;
                Vector3 to = last ? m.FinalPos : m.Way[i];
                float leg = (ramp ? (to - from) : Flat(to - from)).magnitude * M;
                if (d <= leg || last)
                {
                    Vector3 p = from + (to - from) * (d / Mathf.Max(0.01f, leg));
                    if (!ramp) p.y = Ground(p);
                    return p;
                }
                d -= leg; from = to;
            }
        }

        internal static readonly Dictionary<LandUnit, Heli> Slung = new Dictionary<LandUnit, Heli>();
        static Material ropeMat;

        // the load is made under the helicopter once it is high enough, as a real unit with control off, and hung on the hook
        static void HookUp(Heli s)
        {
            var h = s.H; var sp = s.L.Sling;
            float above = h.transform.position.y * M - Mathf.Max(0f, HeightM(Geo(h.transform.position)));
            if (above < sp.Hang + 6f) return;                          // still on the ground or too low: try again next second
            var om = Singleton<ObjectsManager>.Instance;
            GeoPosition at = Geo(h.transform.position); at._height = 0;
            LandUnit u = null;
            try { u = om.createLandUnit("Variant1", "Default", sp.Unit, om._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, at, 0, Vector3.zero, h._taskforce, "", "", true); }
            catch (Exception e) { Log.LogError("createLandUnit failed for " + sp.Unit + ": " + e.Message); }
            s.SlingDone = true;                                         // only ever one load per helicopter
            if (u == null) { Log.LogError(h.getUIDAndDisplayName() + ": the game could not make the slung " + sp.Unit + "; it flies without a load"); return; }
            u._performAutoFlatten = false;
            u._correctAltitudeOnSpawn = false;                          // the game would put it on the ground and make its body non-kinematic
            var body = u.RigidBody;
            s.LoadKinematic = body != null && body.isKinematic;
            if (body != null) body.isKinematic = true;
            u._isMobileAndCanMove = false;
            u.HasControl = false;
            if (h._crew != null && u._crew != null) u._crew.SetCrewSkill(h._crew.OverallSkill);
            u._weaponStatus = h._weaponStatus;
            s.Load = u; Slung[u] = s;
            s.HookKnown = false;
            s.SpeedOrig = h._maxSpeedSeaLevel;
            h._maxSpeedSeaLevel = s.SpeedOrig * sp.SpeedFactor;
            Measure(sp, u);
            MakeRopes(s);
            Swing(s, 0f);
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1} slung, {2:0} m under the hook; top speed {3:0} -> {4:0}", h.getUIDAndDisplayName(), sp.Name, sp.Rope + sp.Legs, s.SpeedOrig, h._maxSpeedSeaLevel));
        }

        // the load's size from its drawn meshes, in its own axes: the legs go to its corners and it hangs by its real bottom
        static void Measure(SlingSpec sp, LandUnit u)
        {
            if (sp.Measured || sp.Tries++ > 60) return;
            var lp = u.LandUnitParams;
            var root = lp != null ? lp._objectResourcesRoot : null;
            if (root == null) return;
            var from = lp._lod0Parent != null ? lp._lod0Parent : root;  // the full-detail model; the root also holds damage models and colliders
            // measure in the frame the meshes move with: the drawn root if they hang under it, else the unit, else their own parent object
            var rt = from.transform.IsChildOf(root.transform) ? root.transform : from.transform.IsChildOf(u.transform) ? u.transform : from.transform;
            Quaternion inv = Quaternion.Inverse(rt.rotation);
            var skip = new List<Transform>();
            foreach (var g in new[] { lp._kinematicCollidersParent, lp._meshCollidersParent, lp._systemCollidersParent, lp._collidersObject })
                if (g != null && g != from) skip.Add(g.transform);
            Vector3 mn = Vector3.one * 1e9f, mx = -mn; int n = 0;
            var sizes = new List<KeyValuePair<float, string>>();
            foreach (var mf in from.GetComponentsInChildren<MeshFilter>(false))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null) continue;
                bool under = false;
                foreach (var t in skip) if (mf.transform.IsChildOf(t)) { under = true; break; }
                if (under) continue;
                var b = mf.sharedMesh.bounds;
                Vector3 a = Vector3.one * 1e9f, z = -a;
                for (int i = 0; i < 8; i++)
                {
                    var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1));
                    var w = inv * (mf.transform.TransformPoint(c) - rt.position);
                    a = Vector3.Min(a, w); z = Vector3.Max(z, w);
                }
                mn = Vector3.Min(mn, a); mx = Vector3.Max(mx, z);
                var d = (z - a) * M;
                sizes.Add(new KeyValuePair<float, string>(Mathf.Max(d.x, d.z), string.Format(CultureInfo.InvariantCulture, "{0} {1:0.0}x{2:0.0}x{3:0.0}", mf.name, d.x, d.z, d.y)));
                n++;
            }
            if (n == 0) return;                                          // not drawn yet: try again at the next step
            sizes.Sort((p, q) => q.Key.CompareTo(p.Key));
            var big = new List<string>(); for (int i = 0; i < sizes.Count && i < 4; i++) big.Add(sizes[i].Value);
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: measuring {1} ({2}); game dimensions {3}; largest meshes (w x l x h m): {4}",
                sp.Name, from.name, from == root ? "whole model root, no LOD 0 parent" : "LOD 0", lp._dimensions, string.Join(", ", big.ToArray())));
            float high = (mx.y - mn.y) * M, half = (mx.x - mn.x) * 68f / 2, halfLong = (mx.z - mn.z) * 68f / 2;
            sp.Measured = true;
            if (high < 0.5f || high > 12f || half < 0.3f || half > 6f || halfLong < 0.5f || halfLong > 15f)
            {
                Log.LogWarning(string.Format(CultureInfo.InvariantCulture, "{0}: measured {1:0.0} x {2:0.0} x {3:0.0} m from {4} meshes, which looks wrong; the sling keeps its set size", sp.Name, half * 2, halfLong * 2, high, n));
                return;
            }
            sp.LoadHeight = sp.Attach * high; sp.HalfWidth = 0.95f * half; sp.HalfLength = 0.97f * halfLong;
            sp.Origin = new Vector3(-(mn.x + mx.x) / 2, -mn.y, -(mn.z + mx.z) / 2);
            Vector3 off = -sp.Origin * M;                               // the bottom centre seen from the zero point, metres
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: measured in the frame of {1} (LOD 0 under {2}); bottom centre {3:0.00} m right, {4:0.00} m up, {5:0.00} m ahead of the zero point",
                sp.Name, rt.name, from.transform.parent != null ? from.transform.parent.name : "nothing", off.x, off.y, off.z));
            if (Mathf.Abs(off.x) > half || Mathf.Abs(off.z) > halfLong || Mathf.Abs(off.y) > high)
            {
                Log.LogWarning(sp.Name + ": that offset is bigger than the load itself, so it is not used; the load hangs by its zero point");
                sp.Origin = Vector3.zero;
            }
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: measured {1:0.00} m wide, {2:0.00} m long, {3:0.00} m high from {4} meshes; legs to the corners {5:0.00} m up, zero point {6:0.00} m above the bottom",
                sp.Name, half * 2, halfLong * 2, high, n, sp.LoadHeight, -mn.y * M));
        }

        static void MakeRopes(Heli s) { s.Ropes = NewRopes(s, 5, "sling_rope_"); }
        static Transform[] NewRopes(Heli s, int count, string name)
        {
            if (ropeMat == null)
            {
                var tex = new Texture2D(2, 2);
                var c = new Color(0.16f, 0.16f, 0.15f);
                tex.SetPixels(new[] { c, c, c, c }); tex.Apply();
                MeshRenderer like = null;
                foreach (var r in s.H.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial != null) { like = r; break; }
                ropeMat = like != null ? new Material(like.sharedMaterial) : new Material(Shader.Find("Standard"));
                if (ropeMat.HasProperty("_MainTex")) ropeMat.SetTexture("_MainTex", tex);
                if (ropeMat.HasProperty("_Color")) ropeMat.SetColor("_Color", Color.white);
                foreach (var k in new[] { "_BumpMap", "_SpecTex" }) if (ropeMat.HasProperty(k)) ropeMat.SetTexture(k, null);
            }
            var made = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                g.name = name + i;
                var col = g.GetComponent<Collider>(); if (col != null) UnityEngine.Object.Destroy(col);
                var mr = g.GetComponent<MeshRenderer>(); mr.sharedMaterial = ropeMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                made[i] = g.transform;
            }
            return made;
        }

        static void Rope(Transform t, Vector3 a, Vector3 b, float metres)
        {
            if (t == null) return;
            Vector3 d = b - a;
            t.position = (a + b) * 0.5f;
            if (d.sqrMagnitude > 1e-14f) t.rotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            t.localScale = new Vector3(metres / 68f, d.magnitude * 0.5f, metres / 68f);
        }

        // a damped pendulum on the cable (it can go slack): gravity, air drag on the load, the cable pulling it with the hook
        internal static void Swing(Heli s, float dt)
        {
            var h = s.H; var sp = s.L.Sling; var u = s.Load;
            if (u == null) return;
            if (h == null || h.IsDestroyed || u.IsDestroyed) { Drop(s); return; }
            if (!sp.Measured && dt > 0) Measure(sp, u);
            Vector3 H = h.transform.TransformPoint(new Vector3(0, sp.HookY, sp.HookZ) / 68f);
            if (!s.HookKnown)
            {
                s.HookKnown = true; s.HookPrev = H;
                s.HookVel = Flat(h.transform.forward).normalized * Mathf.Max(0, h.getVelocityInKnots()) * Knot;
                s.LoadOff = new Vector3(0, -sp.Rope, 0); s.LoadVel = s.HookVel;
            }
            if (dt > 0)
            {
                Vector3 vh = (H - s.HookPrev) * M / dt;
                if (vh.magnitude > 300f) vh = s.HookVel;                 // the map moved its origin
                s.HookVel = vh; s.HookPrev = H;
                int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.02f), 1, 20); float st = dt / n;
                for (int i = 0; i < n; i++)
                {
                    Vector3 rel = s.LoadVel - vh;
                    s.LoadVel += (new Vector3(0, -9.81f, 0) - sp.Drag * s.LoadVel - sp.Damp * new Vector3(rel.x, 0, rel.z)) * st;
                    s.LoadOff += (s.LoadVel - vh) * st;
                    float L = s.LoadOff.magnitude;
                    if (L > sp.Rope)
                    {
                        Vector3 dn = s.LoadOff / L;
                        s.LoadOff = dn * sp.Rope;
                        float out_ = Vector3.Dot(s.LoadVel - vh, dn);
                        if (out_ > 0) s.LoadVel -= out_ * dn;
                    }
                }
            }
            // the ring at the cable's end; the load hangs under it and may stand on the ground (the cable goes slack)
            Vector3 ring = H + s.LoadOff / M;
            Vector3 down = (ring - H).sqrMagnitude > 1e-14f ? (ring - H).normalized : Vector3.down;
            Quaternion rot = Quaternion.FromToRotation(Vector3.down, Vector3.Slerp(Vector3.down, down, 0.6f)) * Quaternion.Euler(0, h.transform.eulerAngles.y, 0);
            Vector3 top = ring + rot * Vector3.down * (sp.Legs / M);
            Vector3 pos = top + rot * Vector3.down * (sp.LoadHeight / M);
            float gy = Ground(pos);
            if (pos.y < gy)                                             // resting on the ground
            {
                float up = gy - pos.y;
                pos.y += up; top.y += up; ring.y += up;
                rot = Quaternion.Euler(0, h.transform.eulerAngles.y, 0);
                s.LoadOff = (ring - H) * M;
                if (s.LoadVel.y < 0) s.LoadVel.y = 0;
                s.LoadVel.x = s.HookVel.x; s.LoadVel.z = s.HookVel.z;
            }
            s.LoadPos = pos; s.LoadRot = rot;
            Hold(s);
            if (s.Ropes != null)
            {
                Rope(s.Ropes[0], H, ring, 0.05f);
                int i = 1;
                foreach (var cx in new[] { -1, 1 }) foreach (var cz in new[] { -1, 1 })
                    Rope(s.Ropes[i++], ring, top + rot * new Vector3(cx * sp.HalfWidth, 0, cz * sp.HalfLength) / 68f, 0.035f);
            }
        }

        internal static void Hold(Heli s)
        {
            var u = s.Load;
            if (u == null || u.IsDestroyed) return;
            var sp = s.L.Sling;                                         // LoadPos is the load's bottom centre
            Vector3 at = s.LoadPos + s.LoadRot * (sp != null && sp.Measured ? sp.Origin : Vector3.up * u._groundOffset);
            u.transform.position = at; u.transform.rotation = s.LoadRot;
            var b = u.RigidBody;
            if (b != null)
            {
                if (!b.isKinematic) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; b.isKinematic = true; }
                b.position = at; b.rotation = s.LoadRot;
            }
            var lp = u.LandUnitParams;                                  // what is drawn: the game copies it from the unit only in Update
            var root = lp != null ? lp._objectResourcesRoot : null;
            if (root != null) { root.transform.position = at; root.transform.rotation = s.LoadRot; }
        }

        static void Unhook(Heli s)
        {
            if (s.Ropes != null) foreach (var t in s.Ropes) if (t != null) UnityEngine.Object.Destroy(t.gameObject);
            s.Ropes = null;
            if (s.Load != null) Slung.Remove(s.Load);
            if (s.H != null && s.SpeedOrig > 0) s.H._maxSpeedSeaLevel = s.SpeedOrig;
            s.Load = null;
        }

        // on the ground: control back, standing level, free to drive off
        static void Release(Heli s)
        {
            var u = s.Load;
            if (u == null) return;
            var p = u.transform.position; p.y = Ground(p) + u._groundOffset;
            Unhook(s);
            if (u.IsDestroyed) return;
            u.transform.position = p;
            u.transform.rotation = Quaternion.Euler(0, u.transform.eulerAngles.y, 0);
            var b = u.RigidBody;
            if (b != null) b.isKinematic = u._isMobile ? false : s.LoadKinematic;   // as the game leaves a mobile unit after spawning
            u.HasControl = true;
            u._isMobileAndCanMove = true;
            Log.LogInfo(string.Format("{0} set down at {1} by {2}", u.getUIDAndDisplayName(), Text(Geo(p)), s.H.getUIDAndDisplayName()));
        }

        // the helicopter is lost: the load falls with it
        static void Drop(Heli s)
        {
            var u = s.Load;
            Unhook(s);
            if (u == null || u.IsDestroyed) return;
            var b = u.RigidBody;
            if (b != null) b.isKinematic = false;
            u.HasControl = true;
            Log.LogInfo(u.getUIDAndDisplayName() + " fell from its helicopter");
        }

        static void Move(Heli s, float dt)
        {
            foreach (var m in s.Movers)
            {
                if (m.Done || m.U == null) { m.Done = true; continue; }
                if (m.U.IsDestroyed) { m.Done = true; continue; }
                if (!m.Started)
                {
                    Place(m, 0f);
                    if ((m.Delay -= dt) > 0) continue;
                    if (m.Heli == null) { m.Done = true; Unhide(m); m.U.transform.position = m.FinalPos; m.U.transform.rotation = m.FinalRot; continue; }
                    m.Started = true;
                    for (int i = 0; i < m.Way.Count; i++) m.Way[i] = m.Heli.TransformPoint(m.Way[i] * M / 68f);
                }
                m.Gone += m.Speed * dt;
                float total = 0; Vector3 from = m.Way[0];
                for (int i = 1; i <= m.Way.Count; i++) { Vector3 to = i < m.Way.Count ? m.Way[i] : m.FinalPos; total += (i < m.OnRamp ? (to - from) : Flat(to - from)).magnitude * M; from = to; }
                if (m.Gone >= total)
                {
                    m.Done = true;
                    Unhide(m);
                    m.U.transform.position = m.FinalPos; m.U.transform.rotation = m.FinalRot;
                    Show(m.U);
                    Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0} is set up, {1:0.0} m above sea level, ground there {2:0.0} m.", m.U.getUIDAndDisplayName(), m.U.transform.position.y * M, Ground(m.U.transform.position) * M));
                    if (m.Vehicle) Drive(m);
                    continue;
                }
                Place(m, m.Gone);
                Show(m.U);
                if (m.Heli == null || Flat(m.U.transform.position - m.Heli.position).magnitude * M > m.ClearM) m.Clear = true;
            }
            if (s.Movers.TrueForAll(m => m.Done)) s.Movers.Clear();
        }

        // the drawn model and the body follow the unit now, not at the game's next Update (a carried unit moves after it)
        static void Show(LandUnit u)
        {
            if (u == null || u.IsDestroyed) return;
            var b = u.RigidBody;
            if (b != null && b.isKinematic) { b.position = u.transform.position; b.rotation = u.transform.rotation; }
            var lp = u.LandUnitParams;
            var root = lp != null ? lp._objectResourcesRoot : null;
            if (root != null) { root.transform.position = u.transform.position; root.transform.rotation = u.transform.rotation; }
        }

        // a carried vehicle is out: control and physics back, and its troops out at once if the helicopter landed by itself
        static void Drive(Mover m)
        {
            var u = m.U;
            var b = u.RigidBody;
            if (b != null) b.isKinematic = false;
            u._isMobileAndCanMove = true;
            u.HasControl = true;
            var v = VehOf(u);
            if (v == null) return;
            SeedV(v);
            Log.LogInfo(u.getUIDAndDisplayName() + " drives off with " + TroopsV(v) + " troops on board" + (m.Dismount ? "; they dismount at once" : ""));
            if (m.Dismount && TroopsV(v) > 0) { v.AutoDone = true; VMain(v); }
        }

        static void Finish(Walker w) { w.Done = true; if (w.Men != null) w.Men.Show(w.No, -1); w.T.localPosition = w.RestPos; var at = w.T.position; at.y = Ground(at); w.T.position = at; w.T.localRotation = w.RestRot; w.T.localScale = w.Scale; Same(w); }

        static void Same(Walker w) { foreach (var q in w.Far) if (q != null) { q.localPosition = w.T.localPosition; q.localRotation = w.T.localRotation; q.localScale = w.T.localScale; } }

        internal static float Ground(Vector3 p) { return HeightM(Geo(p)) / M; }

        // ---------------------------------------------------------------- landing zones
        static bool FindZone(Heli s, GeoPosition want, out GeoPosition zone, out string wrong)
        {
            zone = want;
            if (!Globals._isTerrainEnabled) { wrong = "no terrain"; return false; }
            Vector3 c = Local(want); c.y = 0;
            Standing(c);
            wrong = Wrong(s, want, s.L.Zone, true);
            if (wrong == null) return true;
            for (float r = 40f; r <= cSearch.Value; r += 40f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f;
                    GeoPosition g = Geo(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (r / M));
                    if (Wrong(s, g, s.L.Zone, true) != null) continue;
                    zone = g;
                    return true;
                }
            return false;
        }

        // the ground covered by vehicles and buildings near the zone, with room for the rotor and for the squad to gather
        static readonly List<Bounds> standing = new List<Bounds>();
        static void Standing(Vector3 c)
        {
            standing.Clear();
            foreach (var o in Singleton<ObjectsManager>.Instance._listOfAllObjects)
            {
                var l = o as LandUnit;
                if (l == null || Slung.ContainsKey(l) || Flat(l.transform.position - c).magnitude * M > 2000f) continue;
                var b = new Bounds(l.transform.position, Vector3.zero);
                foreach (var r in l.GetComponentsInChildren<MeshRenderer>()) if (r.bounds.size.magnitude * M < 900f) b.Encapsulate(r.bounds);
                b.Expand(2f * 35f / M);
                standing.Add(b);
            }
        }

        // null when the ground is good, otherwise what is wrong with it
        static string Wrong(Heli s, GeoPosition g, float radius, bool units)
        {
            Vector3 c = Local(g); c.y = 0;
            float h0 = HeightM(g);
            if (h0 < 1.5f) return "water";
            float slope = Mathf.Tan((s.Roping ? 25f : cSlope.Value) * Mathf.Deg2Rad);
            foreach (var d in new[] { Vector3.forward, Vector3.right })
            {
                float a = HeightM(Geo(c + d * (radius / M))), b = HeightM(Geo(c - d * (radius / M)));
                if (a < 1.2f || b < 1.2f) return "too close to the water";
                if (Mathf.Abs(a - b) / (2 * radius) > slope || Mathf.Abs(a + b - 2 * h0) > radius * (s.Roping ? 0.5f : 0.12f)) return "too steep";
            }
            string k = Map.Cover(g);
            if (k != null && !(s.Roping && k != "a lake")) return k;
            if (!units) return null;
            foreach (var b in standing)
                if (c.x > b.min.x && c.x < b.max.x && c.z > b.min.z && c.z < b.max.z) return "something is standing there";
            foreach (var o in Helis.Values)
                if (o != s && o.H != null && o.HasZone && o.Phase != Phase.Flying && Flat(Local(o.Zone) - c).magnitude * M < Mathf.Max(45f, 1.5f * (s.L.Zone + o.L.Zone))) return "another helicopter is landing there";
            return null;
        }

        // ---------------------------------------------------------------- small helpers
        internal static GeoPosition Geo(Vector3 p) { return Utils.worldPositionFromUnityToLongLat(p, Globals._currentCenterTile); }
        internal static Vector3 Local(GeoPosition g) { return Utils.longLatToLocalV3(g, Globals._currentCenterTile); }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static float HeightM(GeoPosition g) { return TerrainUtils.GetRealHeightInMetersAt(g); }
        static float HeightAt(Heli s, Vector2 off) { return Mathf.Max(0f, HeightM(Geo(Local(s.Zone) + new Vector3(off.x, 0, off.y) / M))); }
        static string Dist(float m) { return m >= 1000 ? (m / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " km" : (Mathf.Round(m / 10f) * 10f).ToString("0", CultureInfo.InvariantCulture) + " m"; }
        static string Text(GeoPosition g) { return string.Format(CultureInfo.InvariantCulture, "{0:0.00000},{1:0.00000}", g._latitude, g._longitude); }

        // ---------------------------------------------------------------- land vehicles (Pbv 302)
        internal static int TroopsV(Veh v) { return v.U.EmbarkedGroundPersonnel; }

        // a new vehicle gets its troops once; a saved one keeps what it had
        static void SeedV(Veh s)
        {
            if (s.Seeded) return;
            s.Seeded = true;
            if (s.NoTroops || TroopsV(s) > 0) return;
            int room = s.U._obp._transportCapacity > 0 ? s.U._obp._transportCapacity : s.Men * s.Squads;
            for (int i = 0; i < s.Squads && room > 0; i++)
            {
                int n = Mathf.Min(s.Men, room);
                room -= n;
                s.U.GroundCargoManifest.Add(new GroundCargoManifestEntry { GroundUnitId = s.Squad, DisplayName = "Rifle squad", Personnel = n });
                s.U._obp.CurrentTransportedOnBoard.Value += n;
            }
        }

        static void ScanVeh(Veh v)
        {
            var u = v.U;
            if (!v.Seeded)
            {
                try { SeedV(v); } catch (Exception e) { v.Seeded = true; Log.LogError("Could not put troops in " + u.getUIDAndDisplayName() + ": " + e); }
                Log.LogInfo(u.getUIDAndDisplayName() + ": " + TroopsV(v) + " troops on board" + (v.Auto ? ", dismounts by itself" : ""));
            }
            if (v.Phase == VPhase.Idle) ShowSeats(v, TroopsV(v));
            if (!v.Auto || v.AutoDone || v.Phase != VPhase.Idle || u.IsDestroyed) return;
            if (u.HasWaypoints()) { v.SawWaypoints = true; return; }
            // it has driven to its last waypoint and stopped
            if (v.SawWaypoints && Mathf.Abs(u.getVelocityInKnots()) < 0.3f && TroopsV(v) > 0) { v.AutoDone = true; VMain(v); }
        }

        static void VMain(Veh v)
        {
            if (v.Phase == VPhase.Idle)
            {
                if (TroopsV(v) < 1 || v.U.IsDestroyed) { v.Status = "No troops on board."; return; }
                if (!v.U.HasControl) { v.Status = "Still in the helicopter."; return; }
                v.Phase = VPhase.Stopping;
                v.Since = GameTime.missionElapsedTime;
                v.Status = "Stopping.";
                v.U.RemoveWaypoints();
                Log.LogInfo("Dismount ordered: " + v.U.getUIDAndDisplayName() + ", " + TroopsV(v) + " troops on board");
            }
            else if (v.Phase == VPhase.Stopping) { v.Phase = VPhase.Idle; v.Status = ""; }
        }

        static void VStep(Veh v, float dt)
        {
            var u = v.U;
            double now = GameTime.missionElapsedTime, t = now - v.Since;
            if (u.IsDestroyed)
            {
                if (v.Phase != VPhase.Idle) { v.Phase = VPhase.Idle; v.Status = ""; }
            }
            else switch (v.Phase)
            {
                case VPhase.Stopping:
                    if (u.HasWaypoints()) u.RemoveWaypoints();
                    v.Status = "Stopping.";
                    if (Mathf.Abs(u.getVelocityInKnots()) < 0.4f || t > 30)
                    {
                        v.WasMobile = u._isMobileAndCanMove;
                        u._isMobileAndCanMove = false;            // it stays where it is while the doors are open
                        v.Phase = VPhase.Opening; v.Since = now;
                    }
                    break;
                case VPhase.Opening:
                    v.Status = "Opening the " + v.L.Doorway + " doors.";
                    if (t > 0.4 + (cDoors.Value ? v.L.Seconds : 0))
                    {
                        v.Phase = VUnload(v) ? VPhase.Out : VPhase.Closing;
                        v.Since = now;
                    }
                    break;
                case VPhase.Out:
                    {
                        bool clear = true; int n = 0;
                        foreach (var w in v.Walkers) { if (!w.Done && !w.Clear) clear = false; if (w.Started) n++; }
                        v.Status = "Troops out: " + n + " of " + v.Walkers.Count + ".";
                        if (v.Walkers.Count == 0 || clear || t > v.L.Timeout) { v.Phase = VPhase.Closing; v.Since = now; }
                    }
                    break;
                case VPhase.Closing:
                    v.Status = "Closing the " + v.L.Doorway + " doors.";
                    if (v.DoorAt <= 0.001f || !cDoors.Value || t > v.L.Seconds + 5)
                    {
                        u._isMobileAndCanMove = v.WasMobile;
                        v.Phase = VPhase.Idle;
                        v.Status = TroopsV(v) > 0 ? "Not all troops could get out." : "Troops out, ready to move.";
                    }
                    break;
            }
            VDoors(v, dt);
            if (v.Walkers.Count > 0) Walk(v.Walkers, dt);
        }

        // open while the men get out, shut otherwise
        // seated figures: <Seated>01..NN with their _lod1/_lod2, nearest the door first
        static List<Transform[]> FindSeats(Veh v)
        {
            if (v.Seats != null || v.L == null || v.L.Seated == null || v.U == null) return v.Seats;
            var found = new Dictionary<string, Transform>();
            foreach (var t in v.U.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
            v.Seats = new List<Transform[]>();
            for (int i = 1; i < 100; i++)
            {
                Transform t; string n = v.L.Seated + i.ToString("00");
                if (!found.TryGetValue(n, out t)) break;
                var set = new List<Transform> { t };
                foreach (var lod in new[] { "_lod1", "_lod2" }) { Transform q; if (found.TryGetValue(n + lod, out q)) set.Add(q); }
                v.Seats.Add(set.ToArray());
            }
            Log.LogInfo(v.U.getUIDAndDisplayName() + ": " + v.Seats.Count + " seated figures");
            return v.Seats;
        }

        // the same for a helicopter (UH-1D/H)
        static List<Transform[]> FindSeats(Heli s)
        {
            if (s.Seats != null || s.L == null || s.L.Seated == null || s.H == null) return s.Seats;
            var found = new Dictionary<string, Transform>();
            foreach (var t in s.H.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
            s.Seats = new List<Transform[]>();
            string load = s.H._obp != null ? s.H._obp._loadoutVariant ?? "" : "", end = Assault(s.H) && load.Length > 7 ? "_" + load.Substring(7) : "";
            if (!found.ContainsKey(s.L.Seated + "01" + end)) end = "";      // one set of figures for every load
            for (int i = 1; i < 100; i++)
            {
                Transform t; string n = s.L.Seated + i.ToString("00") + end;
                if (!found.TryGetValue(n, out t)) break;
                var set = new List<Transform> { t };
                foreach (var lod in new[] { "_lod1", "_lod2" }) { Transform q; if (found.TryGetValue(n + lod, out q)) set.Add(q); }
                s.Seats.Add(set.ToArray());
            }
            Log.LogInfo(s.H.getUIDAndDisplayName() + ": " + s.Seats.Count + " seated figures");
            return s.Seats;
        }

        static void ShowSeats(Heli s, int n)
        {
            var seats = FindSeats(s);
            if (seats == null || seats.Count == 0 || s.SeatsShown == n) return;
            s.SeatsShown = n;
            for (int i = 0; i < seats.Count; i++)
            {
                bool on = i >= seats.Count - n;
                foreach (var t in seats[i]) if (t != null) t.localScale = on ? Vector3.one : Vector3.zero;
            }
        }

        // the last n figures are shown (those furthest from the door stay longest), the others hidden
        static void ShowSeats(Veh v, int n)
        {
            var seats = FindSeats(v);
            if (seats == null || seats.Count == 0 || v.SeatsShown == n) return;
            v.SeatsShown = n;
            for (int i = 0; i < seats.Count; i++)
            {
                bool on = i >= seats.Count - n;
                foreach (var t in seats[i]) if (t != null) t.localScale = on ? Vector3.one : Vector3.zero;
            }
        }

        static void VDoors(Veh v, float dt)
        {
            float want = (v.Phase == VPhase.Opening || v.Phase == VPhase.Out) && cDoors.Value ? 1 : 0;
            if (v.DoorAt == want) return;
            if (v.Doors == null)
            {
                var all = new List<Hinge>();
                // a part is named after its mesh, one object for each level of detail (..., ..._lod1, ..._lod2)
                foreach (var t in v.U.GetComponentsInChildren<Transform>(true))
                    for (int i = 0; i < v.L.Doors.Length; i++)
                        if (t.name.StartsWith(v.L.Doors[i], StringComparison.Ordinal))
                        {
                            all.Add(new Hinge { T = t, Shut = t.localRotation, Axis = v.L.Axes[i], Deg = v.L.Turn[i], From = 0, To = 1 });
                            break;
                        }
                v.Doors = all.ToArray();
                Log.LogInfo(v.U.getUIDAndDisplayName() + ": " + v.Doors.Length + " door parts");
            }
            v.DoorAt = v.Doors.Length == 0 ? want : Mathf.MoveTowards(v.DoorAt, want, dt / v.L.Seconds);
            float k = Mathf.SmoothStep(0, 1, v.DoorAt);
            foreach (var d in v.Doors) if (d.T != null) d.T.localRotation = d.Shut * Quaternion.AngleAxis(d.Deg * k, d.Axis);
        }

        // the squad is made behind the vehicle; its men walk out of the rear doors in two files and take their places
        static bool VUnload(Veh v)
        {
            var u0 = v.U; var L = v.L;
            Vector3 centre = u0.transform.position; centre.y = 0;
            Vector3 ahead = Flat(u0.transform.forward).normalized, right = Flat(u0.transform.right).normalized;
            if (OnBoard(u0, v.Squad) < 1) foreach (var e in u0.GroundCargoManifest) if (e.Personnel > 0 && Figures.IsSquad(e.GroundUnitId)) { v.Squad = e.GroundUnitId; break; }     // a saved game with the squad of an older version
            int want = Mathf.Min(v.Squads, (OnBoard(u0, v.Squad) + v.Men - 1) / v.Men);
            var om = Singleton<ObjectsManager>.Instance;
            v.Walkers.Clear();
            int men = 0, made = 0, serial = 0;
            var seated = new List<Transform[]>();                 // the figures now shown, nearest the door first: one for each man who gets out
            if (FindSeats(v) != null) for (int i = 0; i < v.Seats.Count; i++) if (v.Seats[i][0] != null && v.Seats[i][0].localScale.sqrMagnitude > 0) seated.Add(v.Seats[i]);
            for (int q = 0; q < want; q++)
            {
                int n = Mathf.Min(OnBoard(u0, v.Squad), v.Men);
                if (n < 1) break;
                float side = q == 0 ? 0f : (q % 2 == 1 ? 1 : -1) * ((q + 1) / 2) * L.Spread;
                Vector3 p = centre + (-ahead * L.Behind + right * side) / M;
                GeoPosition at = Geo(p); at._height = 0;
                if (HeightM(at) < 1.5f) { v.Status = "The troops can't get out: water behind the vehicle."; Log.LogInfo(u0.getUIDAndDisplayName() + ": " + v.Status); continue; }
                LandUnit u = null;
                try { u = om.createLandUnit("Variant1", "Default", v.Squad, om._listOfAllObjects.Count + 1, Singleton<SceneCreator>.Instance.GeoCenterPosition, at, 0, Vector3.zero, u0._taskforce, "", "", true); }
                catch (Exception e) { Log.LogError("createLandUnit failed for " + v.Squad + ": " + e.Message); }
                if (u == null)
                {
                    Log.LogError("createLandUnit returned nothing for " + v.Squad + " (is its mod installed?)");
                    if (made == 0) { v.Status = "The game could not create " + v.Squad + ". See LogOutput.log."; return false; }
                    break;
                }
                TakeOff(u0, n, v.Squad);
                made++; men += n;
                u._performAutoFlatten = false;
                if (u0._crew != null && u._crew != null) u._crew.SetCrewSkill(u0._crew.OverallSkill);
                u._weaponStatus = u0._weaponStatus;
                u.transform.rotation = Quaternion.LookRotation(ahead, Vector3.up);
                u._isMobileAndCanMove = false;
                var found = new Dictionary<string, Transform>();
                foreach (var t in u.GetComponentsInChildren<Transform>(true)) if (!found.ContainsKey(t.name)) found[t.name] = t;
                var figures = Figures.Of(u);
                if (figures != null) figures.Busy = true;
                var list = new List<Transform>();
                for (int i = 1; i <= 16; i++) { Transform t; if (found.TryGetValue(Figures.Man(v.Squad) + i, out t)) list.Add(t); }
                // the men whose places are furthest back go first, so that nobody runs through the squad
                Vector3 back = -ahead, at0 = u0.transform.position;
                list.Sort((ma, mb) => Vector3.Dot(mb.position - at0, back).CompareTo(Vector3.Dot(ma.position - at0, back)));
                foreach (var t in list)
                {
                    int f = serial % L.Files.Length, k = serial / L.Files.Length;
                    serial++;
                    float fx = L.Files[f];
                    var w = new Walker
                    {
                        Unit = u, T = t, Heli = u0.transform, RestPos = t.localPosition, RestRot = t.localRotation, Scale = t.localScale, Ramp = !L.Hop, ClearM = L.Clear,
                        Delay = 0.3f + k * L.Interval, Pace = 1f,
                        DoorLocal = L.At(fx, L.FloorY, L.InsideZ) / M, EdgeLocal = L.At(fx, L.SillY < 0f ? L.FloorY : L.SillY, L.SillZ) / M, StepLocal = L.At(fx, 0f, L.FootZ) / M
                    };
                    foreach (var wp in L.Way) w.Way.Add(new Vector3(fx < 0 ? -wp.x : wp.x, 0f, wp.y) / M);
                    foreach (var lod in new[] { "_lod1", "_lod2" }) { Transform lt; if (found.TryGetValue(t.name + lod, out lt)) w.Far.Add(lt); }
                    if (figures != null) { w.Men = figures; w.No = figures.Number(t); if (w.No < 0) w.Men = null; }
                    if (serial - 1 < seated.Count) w.Seat = seated[serial - 1];
                    v.Walkers.Add(w);
                    t.localScale = Vector3.zero;
                    Same(w);
                }
                if (list.Count == 0) u._isMobileAndCanMove = true;
            }
            v.SeatsShown = -1;                                       // shown again by the count when the vehicle is idle
            Log.LogInfo(string.Format(CultureInfo.InvariantCulture, "{0}: {1} men in {2} squad(s) out by the {4} doors, {3} still on board", u0.getUIDAndDisplayName(), men, made, TroopsV(v), L.Doorway));
            if (made == 0 && v.Status.Length == 0) v.Status = "The troops can't get out.";
            return made > 0;
        }

        // ---------------------------------------------------------------- panel
        void OnGUI()
        {
            if (guiBroken || ((shown == null || shown.H == null) && (shownV == null || shownV.U == null))) return;
            try
            {
                float k = Mathf.Max(1f, Screen.height / 1080f);
                var old = GUI.matrix;
                GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
                // only here: what is drawn has to follow the same layout, else the game logs an error ("Getting control 5's position in a group with only 5 controls")
                if (folding && Event.current.type == EventType.Layout) { folding = false; cOpen.Value = !cOpen.Value; window.width = windowV.width = 300; window.height = windowV.height = 10; }
                bool heli = shown != null && shown.H != null;
                Rect w = heli ? window : windowV;
                w.x = Mathf.Clamp(w.x, 0, Screen.width / k - 100);
                w.y = Mathf.Clamp(w.y, 0, Screen.height / k - 60);
                if (!cOpen.Value) { w.width = 128; w.height = 28; w = GUI.Window(0x4D3236, w, DrawFolded, GUIContent.none, GUI.skin.box); }
                else if (heli) w = GUILayout.Window(0x4D3234, w, Draw, "Troop landing", GUILayout.Width(300));
                else w = GUILayout.Window(0x4D3235, w, DrawV, "Troop dismount", GUILayout.Width(300));
                window = windowV = w;                                       // one place for both
                drawn = Time.frameCount;
                if (!Input.GetMouseButton(0) && (cX.Value != (int)w.x || cY.Value != (int)w.y)) { cX.Value = (int)w.x; cY.Value = (int)w.y; }
                GUI.matrix = old;
            }
            catch (Exception e)
            {
                if (e is ExitGUIException) throw;
                guiBroken = true;
                Log.LogError("Panel switched off after an error (the key still works): " + e);
            }
        }

        // ---- mouse over the window: the game's interface leaves it alone meanwhile
        bool hover; float hoverNext; int drawn = -10;
        void Hover()
        {
            float k = Mathf.Max(1f, Screen.height / 1080f);
            Vector3 m = Input.mousePosition;
            bool there = !guiBroken && Time.frameCount - drawn <= 2 && window.Contains(new Vector2(m.x / k, (Screen.height - m.y) / k));
            bool held = Input.GetMouseButton(0) || Input.GetMouseButton(1);
            bool want = held ? hover && !guiBroken && Time.frameCount - drawn <= 2 : there;      // not in the middle of a drag, neither the game's nor ours
            if (want == hover && !(want && Time.unscaledTime > hoverNext)) return;               // said again now and then, in case the game has reset it
            hover = want; hoverNext = Time.unscaledTime + 0.5f;
            try { if (Singleton<MouseControlState>.InstanceExists(false)) Singleton<MouseControlState>.Instance.setMouseIsOverUIWindow(want); }
            catch (Exception e) { hoverNext = float.MaxValue; Log.LogWarning("Mouse over the window: " + e.Message); }
        }

        bool folding;
        void DrawFolded(int id)
        {
            bool heli = shown != null && shown.H != null;
            int n = heli ? Troops(shown) : shownV != null && shownV.U != null ? TroopsV(shownV) : 0;
            bool busy = heli ? shown.Phase != Phase.Flying : shownV != null && shownV.Phase != VPhase.Idle;
            GUI.Label(new Rect(5, 3, 14, 22), "::");
            if (GUI.Button(new Rect(20, 3, 105, 22), "Troops: " + n + (busy ? " ..." : ""))) folding = true;
            GUI.DragWindow(new Rect(0, 0, 20, 28));
        }
        void Fold() { if (GUI.Button(new Rect(274, 1, 22, 16), "-")) folding = true; }

        void DrawV(int id)
        {
            var v = shownV;
            if (v == null || v.U == null) return;
            Fold();
            GUILayout.Label(v.U.DisplayNameFull);
            int n = v.U.EmbarkedGroundPersonnel;
            GUILayout.Label("Troops on board: " + n);
            if (v.Status.Length > 0) GUILayout.Label(v.Status);
            else GUILayout.Label("It stops, opens the rear doors and lets the squad out behind it.");
            string b = v.Phase == VPhase.Idle ? "Dismount the troops" : v.Phase == VPhase.Stopping ? "Cancel" : v.Phase == VPhase.Opening || v.Phase == VPhase.Out ? "Troops getting out" : "Closing the doors";
            GUI.enabled = (v.Phase == VPhase.Idle && n > 0) || v.Phase == VPhase.Stopping;
            if (GUILayout.Button(b)) VMain(v);
            GUI.enabled = true;
            GUI.DragWindow();
        }

        void Draw(int id)
        {
            var s = shown;
            if (s == null || s.H == null) return;
            Fold();
            GUILayout.Label(s.H.DisplayNameFull);
            GUILayout.Label("Troops on board: " + Troops(s));
            if (s.Status.Length > 0) GUILayout.Label(s.Status);
            else if (s.Phase == Phase.Flying) GUILayout.Label(s.H.HasWaypoints() ? "It lands at the last waypoint." : "It lands below. Set a waypoint to land somewhere else.");
            bool men = Troops(s) > 0;
            if (s.Load != null) GUILayout.Label("Slung: " + s.L.Sling.Name);
            else if (!men && s.Phase == Phase.Flying && !s.SquadOut && !Assault(s.H)) GUILayout.Label("The loadout Assault carries troops.");
            string b = s.Phase == Phase.Flying ? (s.Load != null ? "Set down the load" : men ? "Land the troops" : "Land") : s.Phase == Phase.Armed ? (s.Roping ? "Cancel" : "Cancel the landing")
                : s.Phase == Phase.Approach || s.Phase == Phase.Down ? "Break off" : s.Phase == Phase.Ground ? (s.Roping ? "Fly on" : "Take off") : s.Roping ? "Climbing away" : "Taking off";
            GUI.enabled = s.Phase != Phase.Up && (s.Phase != Phase.Ground || s.Unloaded);
            if (GUILayout.Button(b)) Main(s);
            GUI.enabled = true;
            if (s.L.Ropes != null && men && s.Phase == Phase.Flying && GUILayout.Button("Rope the troops down")) Main(s, true);
            if (s.CanPick && GUILayout.Button("Pick up troops")) PickUp(s);
            s.Wait = GUILayout.Toggle(s.Wait, s.Roping && s.Phase != Phase.Flying ? " Wait in the hover afterwards" : " Wait on the ground afterwards");
            GUI.DragWindow();
        }
    }

    // the eight figures of one squad. The game only knows fixed models; here a man's mesh is changed for the next picture of a run as he moves
    // (sov_squad_run.bin, written by squad2/build.py), and changed back to his standing or kneeling one when he stops.
    internal class Figures
    {
        internal static readonly string[] Handled = { "sov_squad", "swe_squad", "sov_squad5", "rus_squad", "us_cav_squad", "rus_squad5", "sov_1970_squad", "sov_1970_squad5", "rus_2000_squad", "rus_2000_squad5", "us_2000_squad6", "us_2025_squad6", "swe_2000_squad" };
        internal static bool IsSquad(string id) { return Array.IndexOf(Handled, id) >= 0; }
        internal static string Whole(string id) { return id.EndsWith("_squad5", StringComparison.Ordinal) || id.EndsWith("_squad6", StringComparison.Ordinal) ? id.Substring(0, id.Length - 1) : id; }     // five or six men of a squad of eight
        internal static string Man(string id) { return Whole(id) + "_man"; }     // the men's meshes are named after the squad whose OBJ they come from
        static readonly string[] Data = { "assets/sov_squad/models/sov_squad_run.bin", "assets/swe_squad/models/swe_squad_run.bin" };
        class Kind { public Vector2[] UV; public int[][] Tris; public Vector3[][] P, N; public Mesh[][] M; public int[] FarV; public Vector2[] FarUV; }
        class Set { public Kind[] Kinds; public int[] ManKind; public float[] ManTall; public int Pictures; public bool OnRope; }   // the pictures of one squad type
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
        internal int OnRope { get { return set.OnRope ? set.Pictures : Jump; } }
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
            m = new Mesh { name = "sov_squad_pose" + p, hideFlags = HideFlags.DontUnloadUnusedAsset };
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
            string path = null;
            // its own file first (assets/<type>/models/<type>_run.bin), then sov_squad's
            foreach (var d in id == "sov_squad" ? Data : new[] { "assets/" + Whole(id) + "/models/" + Whole(id) + "_run.bin", Data[0] })
            {
                try { var p = Singleton<FileManager>.Instance.GetFile(d); if (!string.IsNullOrEmpty(p) && File.Exists(p)) { path = p; break; } } catch (Exception) { }
            }
            if (path == null)
                foreach (var m in id == "swe_squad" ? new[] { "swe_ground_units/" + Data[1], "swe_armed_forces/" + Data[1], "sov_mi24a/" + Data[0], "sov_mi4m/" + Data[0] } : new[] { "sov_mi24a/" + Data[0], "sov_mi4m/" + Data[0], "swe_ground_units/" + Data[1] })
                {
                    var p = Path.Combine(Application.streamingAssetsPath, m);
                    if (File.Exists(p)) { path = p; break; }
                }
            if (path == null) { Plugin.Log.LogWarning(id + ": no running pictures found, the men move without running."); return null; }
            try
            {
                using (var b = new BinaryReader(new MemoryStream(File.ReadAllBytes(path))))
                {
                    if (b.ReadInt32() != 0x31525153) throw new Exception("wrong file");
                    int nk = b.ReadInt32(); runs = b.ReadInt32(); int np = b.ReadInt32(); cycle = b.ReadSingle();
                    var set = new Set { ManKind = new int[8], ManTall = new float[8], Pictures = np };
                    for (int i = 0; i < 8; i++) { set.ManKind[i] = b.ReadInt32(); set.ManTall[i] = b.ReadSingle(); }
                    var all = new Kind[nk];
                    for (int j = 0; j < nk; j++)
                    {
                        int nv = b.ReadInt32(), a = b.ReadInt32(), c = b.ReadInt32();
                        var k = new Kind { UV = new Vector2[nv], Tris = new[] { new int[a], new int[c] }, P = new Vector3[np + 1][], N = new Vector3[np + 1][], M = new[] { new Mesh[np + 1], new Mesh[np + 1], new Mesh[np + 1] } };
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
                    // the man on a rope, after that
                    if (b.BaseStream.Length - b.BaseStream.Position > 4 && b.ReadInt32() == 0x31504F52)
                    {
                        foreach (var k in all)
                        {
                            int nv = k.UV.Length;
                            k.P[np] = new Vector3[nv]; k.N[np] = new Vector3[nv];
                            for (int i = 0; i < nv; i++) k.P[np][i] = new Vector3(b.ReadInt16(), b.ReadInt16(), b.ReadInt16()) * (0.0001f / 68f);
                            for (int i = 0; i < nv; i++) k.N[np][i] = new Vector3(b.ReadSByte(), b.ReadSByte(), b.ReadSByte()).normalized;
                        }
                        set.OnRope = true;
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

    // forest, town and lakes from the game's own map files, read once per 20 degree tile in the background
    internal static class Map
    {
        const int N = 2400;
        class Tile { public byte[] Kind; public bool Done; }
        static readonly Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();

        static string Name(GeoPosition g, out int r, out int c)
        {
            int y = Mathf.Clamp((int)Math.Floor((90 - g._latitude) / 20), 0, 8), x = Mathf.Clamp((int)Math.Floor((g._longitude + 180) / 20), 0, 17);
            r = Mathf.Clamp((int)Math.Round((90 - 20 * y - g._latitude) * 120), 0, N - 1);
            c = Mathf.Clamp((int)Math.Round((g._longitude - (20 * x - 180)) * 120), 0, N - 1);
            return "y" + (y + 1) + "x" + (x + 1).ToString("00");
        }

        internal static bool Ready(GeoPosition g)
        {
            int r, c;
            string n = Name(g, out r, out c);
            Tile t;
            if (tiles.TryGetValue(n, out t)) return t.Done;
            t = tiles[n] = new Tile();
            string a = Find(n + "-splat.lz4"), b = Find(n + "-splat2.lz4");
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    byte[] s = Unpack(File.ReadAllBytes(a)), q = Unpack(File.ReadAllBytes(b)), k = new byte[N * N];
                    // as the game: trees from vegetation 32 up, none in lakes; towns from urban density
                    for (int i = 0; i < k.Length; i++) k[i] = (byte)(q[i * 4 + 1] > 80 ? 3 : q[i * 4] >= 64 ? 2 : s[i * 4 + 1] > 32 ? 1 : 0);
                    t.Kind = k;
                }
                catch (Exception e) { Plugin.Log.LogWarning("Map tile " + n + " could not be read, forest and towns are not checked there: " + e.Message); }
                t.Done = true;
            });
            return false;
        }

        static string Find(string file)
        {
            try { string p = Singleton<FileManager>.Instance.GetTerrainFile(file); if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p; }
            catch (Exception) { }
            return Path.Combine(Application.streamingAssetsPath, "original/terrain/data/" + file);
        }

        internal static string Cover(GeoPosition g)
        {
            int r, c;
            Tile t;
            if (!tiles.TryGetValue(Name(g, out r, out c), out t) || t.Kind == null) return null;
            byte k = t.Kind[r * N + c];
            return k == 0 ? null : k == 1 ? "forest" : k == 2 ? "a town" : "a lake";
        }

        // a raw LZ4 block followed by its unpacked size (4 bytes)
        internal static byte[] Unpack(byte[] d)
        {
            int end = d.Length - 4, o = 0, i = 0;
            var u = new byte[BitConverter.ToInt32(d, end)];
            while (i < end)
            {
                int tok = d[i++], n = tok >> 4, b;
                if (n == 15) do { b = d[i++]; n += b; } while (b == 255);
                Buffer.BlockCopy(d, i, u, o, n); i += n; o += n;
                if (i >= end) break;
                int back = d[i] | d[i + 1] << 8; i += 2;
                n = tok & 15;
                if (n == 15) do { b = d[i++]; n += b; } while (b == 255);
                n += 4;
                if (back >= n) { Buffer.BlockCopy(u, o - back, u, o, n); o += n; }
                else for (int e = o + n; o < e; o++) u[o] = u[o - back];
            }
            return u;
        }
    }

    internal static class Hooks
    {
        static bool complained;
        static void Complain(string what, Exception e)
        {
            if (complained) return;
            complained = true;
            Plugin.Log.LogError(what + ": " + e);
        }

        public static void FixedPostfix(Helicopter __instance)
        {
            Heli s;
            if (Plugin.Helis.Count == 0 || !Plugin.Helis.TryGetValue(__instance, out s) || GameTime.IsPaused()) return;
            if (s.Load != null)                                          // the slung load swings at the same steps as the helicopter moves
            {
                try { Plugin.Swing(s, GameTime.fixedDeltaTime); }
                catch (Exception e) { Complain("Swinging the slung load failed", e); }
            }
            if (s.Phase == Phase.Flying) return;
            try { Plugin.Step(s, GameTime.fixedDeltaTime); }
            catch (Exception e) { s.Phase = Phase.Flying; s.HasZone = false; Complain("Landing failed", e); }
        }

        public static void SquadPostfix(LandUnit __instance)
        {
            try
            {
                Heli s;
                if (Plugin.Slung.Count > 0 && Plugin.Slung.TryGetValue(__instance, out s)) { Plugin.Hold(s); return; }
                Figures.Level(__instance);
            }
            catch (Exception e) { Complain("Keeping a squad level failed", e); }
        }

        public static void WritePostfix(IniHandler ini, List<ObjectBase> units)
        {
            try
            {
                foreach (var u in units)
                {
                    var lu = u as LandUnit;
                    Veh vs;
                    if (lu != null && !string.IsNullOrEmpty(u._sectionName) && Plugin.Vehs.TryGetValue(lu, out vs))
                    {
                        if (vs.Seeded) ini.writeValue(u._sectionName, Plugin.KeyKnown, "True");
                        if (vs.Auto) ini.writeValue(u._sectionName, Plugin.KeyAuto, vs.AutoDone ? "Done" : "True");
                        continue;
                    }
                    var h = u as Helicopter;
                    Heli s;
                    if (h == null || string.IsNullOrEmpty(u._sectionName) || !Plugin.Helis.TryGetValue(h, out s)) continue;
                    if (s.Seeded) ini.writeValue(u._sectionName, Plugin.KeyKnown, "True");
                    if (s.Auto) ini.writeValue(u._sectionName, Plugin.KeyAuto, s.AutoDone ? "Done" : "True");
                    if (s.Fire.HasValue) ini.writeValue(u._sectionName, Plugin.KeyFire, s.Fire.Value.ToString());
                    if (s.RopeFirst || (s.Roping && s.Phase != Phase.Flying && !s.SquadOut)) ini.writeValue(u._sectionName, Plugin.KeyRope, "True");
                    if (s.PickFirst || (s.Picking && !s.SquadOut && s.Phase != Phase.Flying)) ini.writeValue(u._sectionName, Plugin.KeyPick, "True");
                    // one on its way down starts the approach again in the loaded game; one with its troops out just flies on
                    if (s.Phase == Phase.Armed && !s.FixedZone) ini.writeValue(u._sectionName, Plugin.KeyZone, "Last");
                    else if ((s.Phase == Phase.Armed || s.Phase == Phase.Approach || s.Phase == Phase.Down || (s.Phase == Phase.Ground && !s.SquadOut)))
                        ini.writeValue(u._sectionName, Plugin.KeyZone, string.Format(CultureInfo.InvariantCulture, "{0:R},{1:R}", s.Zone._latitude, s.Zone._longitude));
                }
            }
            catch (Exception e) { Complain("Saving the landing failed", e); }
        }

        public static void LoadPostfix(ObjectBase obj, string pvKey)
        {
            try
            {
                if (obj is LandUnit)
                {
                    var vi = Singleton<SceneCreator>.Instance.MissionIni;
                    var vs = vi == null ? null : Plugin.VehOf(obj);
                    if (vs == null) return;
                    if (vi.doesKeyExist(pvKey, Plugin.KeyKnown)) vs.Seeded = true;
                    if (vi.doesKeyExist(pvKey, Plugin.KeyTroops)) vs.NoTroops = vi.readValue(pvKey, Plugin.KeyTroops, "", false).Trim() == "0";
                    if (vi.doesKeyExist(pvKey, Plugin.KeyAuto))
                    {
                        string av = vi.readValue(pvKey, Plugin.KeyAuto, "", false).Trim().ToLowerInvariant();
                        vs.Auto = av == "true" || av == "done";
                        vs.AutoDone = av == "done";
                    }
                    return;
                }
                if (!(obj is Helicopter)) return;
                var ini = Singleton<SceneCreator>.Instance.MissionIni;
                var s = ini == null ? null : Plugin.StateOf(obj);
                if (s == null) return;
                Func<string, string> key = k => ini.doesKeyExist(pvKey, k.Replace("Mi24aLanding", "TroopLanding")) ? k.Replace("Mi24aLanding", "TroopLanding") : k;
                string kTroops = key(Plugin.KeyTroops), kAuto = key(Plugin.KeyAuto), kZone = key(Plugin.KeyZone);
                if (ini.doesKeyExist(pvKey, Plugin.KeyKnown)) s.Seeded = true;
                if (ini.doesKeyExist(pvKey, Plugin.KeyPick)) s.Picking = s.PickFirst = ini.readValue(pvKey, Plugin.KeyPick, "", false).Trim().ToLowerInvariant() == "true";
                if (ini.doesKeyExist(pvKey, Plugin.KeyRope)) s.Roping = s.RopeFirst = s.L != null && s.L.Ropes != null && ini.readValue(pvKey, Plugin.KeyRope, "", false).Trim().ToLowerInvariant() == "true";
                if (ini.doesKeyExist(pvKey, kTroops))
                {
                    string t = ini.readValue(pvKey, kTroops, "", false).Trim().ToLowerInvariant();
                    s.NoTroops = t == "0" || t == "false";
                    s.ForceTroops = !s.NoTroops && t.Length > 0;
                }
                if (ini.doesKeyExist(pvKey, Plugin.KeyFire))
                {
                    ObjectBase.WeaponStatus f;
                    if (Enum.TryParse(ini.readValue(pvKey, Plugin.KeyFire, "", false).Trim(), true, out f)) s.Fire = f;
                }
                if (ini.doesKeyExist(pvKey, kAuto))
                {
                    string v = ini.readValue(pvKey, kAuto, "", false).Trim().ToLowerInvariant();
                    s.Auto = v == "true" || v == "done";
                    s.AutoDone = v == "done";
                }
                if (ini.doesKeyExist(pvKey, kZone))
                {
                    string z = ini.readValue(pvKey, kZone, "", false).Trim();
                    var a = z.Split(',');
                    double la, lo;
                    if (a.Length == 2 && double.TryParse(a[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out la) && double.TryParse(a[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lo))
                    {
                        s.Zone = new GeoPosition(la, lo, 0);
                        s.FixedZone = true;
                        if (!s.Auto || s.AutoDone) s.Phase = Phase.Armed;
                    }
                    else if (z == "Last") s.Phase = Phase.Armed;
                }
            }
            catch (Exception e) { Complain("Loading the landing failed", e); }
        }
    }
}
