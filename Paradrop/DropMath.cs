// Falling men and vehicles, without Unity so that it can be tested outside the game. Metres, seconds, m/s.
using System;

internal enum Kind { Man, Vehicle }

internal class Body
{
    public readonly Kind Kind;
    public double Ahead, Height, Vx, Vy, Time, Touch;    // Ahead: along the aircraft's track from the exit; Height: above the ground at the exit's level
    public bool Down, Rocket;
    // sink rates and opening times are estimates: a man about 5.5 m/s under his canopy, a BMD-1 on its single large one about 18 m/s until the braking rocket
    double Free { get { return Kind == Kind.Man ? 50 : 42; } }
    double Open { get { return Kind == Kind.Man ? 5.5 : 18; } }
    public double OpenAt { get { return Kind == Kind.Man ? 2.0 : 3.0; } }
    double Fill { get { return Kind == Kind.Man ? 1.8 : 3.0; } }
    public const double RocketHeight = 5, RocketEnd = 1.5;

    public Body(Kind kind, double speed, double height) { Kind = kind; Vx = speed; Height = height; }

    // how full the canopy is, 0 to 1
    public double Canopy { get { double k = Math.Max(0, Math.Min(1, (Time - OpenAt) / Fill)); return k * k * (3 - 2 * k); } }

    // above: height over the ground right here (the ground may rise or fall under it)
    public void Step(double dt, double above)
    {
        while (dt > 1e-9 && !Down)
        {
            double h = Math.Min(dt, 0.02);
            dt -= h; Time += h;
            double v = Math.Sqrt(Vx * Vx + Vy * Vy), vt = Free * Math.Pow(Open / Free, Canopy), k = 9.81 / (vt * vt);
            double f = 1 / (1 + k * v * h);                       // implicit drag: stable however hard the canopy opens
            Vx *= f; Vy = (Vy - 9.81 * h) * f;
            if (Kind == Kind.Vehicle && above <= RocketHeight && Vy < -RocketEnd)
            {
                Rocket = true;
                double left = Math.Max(0.05, above), a = (Vy * Vy - RocketEnd * RocketEnd) / (2 * left);
                Vy = Math.Min(-RocketEnd, Vy + a * h); Vx *= 1 - Math.Min(1, 3 * h);
            }
            double dy = Vy * h;
            Ahead += Vx * h; Height += dy; above += dy;
            if (above <= 0) { Down = true; Touch = -Vy; }
        }
    }
}

internal static class Drop
{
    // when number i leaves, seconds after the first; the second file goes half a step after the first
    public static double ExitTime(int i, int files, double interval) { return (i / files) * interval + (i % files) * interval / files; }
    public static double Last(int n, int files, double interval) { return n < 1 ? 0 : ExitTime(n - 1, files, interval); }

    // how far ahead of his exit he lands
    public static double Throw(Kind k, double speed, double height)
    {
        var b = new Body(k, speed, Math.Max(1, height));
        for (int i = 0; i < 20000 && !b.Down; i++) b.Step(0.1, b.Height);
        return b.Ahead;
    }

    // how far before the drop point the first one leaves, so that the middle of the line lands on it
    public static double Green(double length, double ahead) { return length / 2 + ahead; }

    // the line they come down in, metres along the track from where the first one leaves: its length and its middle. Vehicles and men are thrown differently far
    public static void Line(double[] outs, bool[] car, double speed, double height, out double length, out double middle)
    {
        double near = 1e9, far = -1e9, tc = -1, tm = -1;
        for (int i = 0; i < outs.Length; i++)
        {
            double t = car[i] ? (tc < 0 ? tc = Throw(Kind.Vehicle, speed, height) : tc) : (tm < 0 ? tm = Throw(Kind.Man, speed, height) : tm);
            near = Math.Min(near, outs[i] * speed + t); far = Math.Max(far, outs[i] * speed + t);
        }
        if (outs.Length == 0) near = far = 0;
        length = far - near; middle = (near + far) / 2;
    }

    // when each man reaches the edge of the ramp. They stand in this order, dist metres from the edge, start walking at t0 or as soon after as there is room for them,
    // and leave in files (lane): per seconds between two men of a file, any seconds between any two men
    public static double[] Exits(double[] dist, int[] lane, double t0, double walk, double per, double any)
    {
        var o = new double[dist.Length]; double last = -1e9; var of = new System.Collections.Generic.Dictionary<int, double>();
        for (int i = 0; i < o.Length; i++)
        {
            double t = Math.Max(t0 + dist[i] / walk, last + any), b;
            if (of.TryGetValue(lane[i], out b)) t = Math.Max(t, b + per);
            o[i] = last = of[lane[i]] = t;
        }
        return o;
    }
}

// where a man stands in the hold, and the file he leaves by; metres in the aircraft's frame, x to the right, z forward
internal struct Place { public double X, Z, LaneX; public int Lane; }

// the room in an aircraft, metres in its own frame: men stand from First (at the ramp) to Front; FirstCar: middle of the first vehicle on a pallet, FrontCar: as far forward as the last one's nose may come
internal class Room
{
    public string Id; public double Front, First, FirstCar, FrontCar, Most, MostPara, Tons;
    public double[] Abreast, Files;                                           // men side by side, and the files they leave in
    public double Left, Right, Outer, Inner;                                  // where a man stands beside a narrow vehicle (one behind the other along the wall; not symmetrical, because he holds his rifle on one side), and the files he then takes
    public static readonly Room Il76 = new Room { Id = "sov_il76", Front = 11.3, First = -6.3, FirstCar = -4.2, FrontCar = 11.8, Most = 145, MostPara = 126, Tons = 48,
        Abreast = new[] { -1.40, -0.68, 0.04, 0.76, 1.48 }, Files = new[] { -1.3, -0.65, 0, 0.65, 1.3 }, Left = -1.51, Right = 1.65, Outer = 1.3, Inner = 0.45 };
    // the C-130H's hold: 12.2 m of floor ahead of the ramp, 2.8 m wide at the floor and 3.2 m at the shoulders, 2.74 m high. 92 soldiers, 64 paratroopers, 19 t (42,000 lb)
    public static readonly Room C130H = new Room { Id = "usaf_c130h", Front = 7.45, First = -4.1, FirstCar = -1.95, FrontCar = 7.6, Most = 92, MostPara = 64, Tons = 19,
        Abreast = new[] { -1.10, -0.36, 0.38, 1.12 }, Files = new[] { -1.05, -0.35, 0.35, 1.05 }, Left = -1.30, Right = 1.38, Outer = 1.05, Inner = 0.35 };
    public static Room Of(string id) { return id == C130H.Id ? C130H : Il76; }
}

internal static class Deck
{
    public const double Yaw = 210;                                            // he stands turned 30 degrees from straight aft: 0.6 m wide with his rifle, against 0.8 m

    // what fits to land with (h: the aircraft's room, the Il-76 if it is not given): room on the floor, people and weight. cars: each one's ends from its zero point (back is negative, nose positive), how far its gun may reach
    // out over the shut ramp, 1 if men can stand beside it, its weight in tons, the people in it
    public const double Between = 0.3, Row = 0.6;
    public static int Squads(System.Collections.Generic.List<double[]> cars, Room h = null)
    {
        h = h ?? Room.Il76;
        double z = h.First - (cars.Count > 0 ? cars[0][2] : 0), tons = 0, people = 0; int room = 0;
        var beside = new System.Collections.Generic.List<double[]>();
        foreach (var c in cars) { double from = z; z += c[1] - c[0]; if (c[3] > 0) beside.Add(new[] { from, z }); z += Between; tons += c[4]; people += c[5]; }
        double block = cars.Count > 0 ? z + 0.2 : h.First;
        room = Places(block, beside, h);
        if (z - Between > h.Front || tons > h.Tons || people > h.Most) return -1;      // the vehicles alone are too much
        return (int)Math.Min(room / 8, Math.Min((h.Most - people) / 8, h.Tons - tons));          // a squad with its kit: 1 t
    }

    // the same for a parachute load: vehicles on pallets (1.5 t each), the first one's middle at FirstCar, at most MostPara paratroopers.
    // cars: length, nose from its middle, 1 if men can stand beside it, tons, people. gap: between two vehicles
    public static int DropSquads(System.Collections.Generic.List<double[]> cars, double gap, Room h = null)
    {
        h = h ?? Room.Il76;
        double z = h.FirstCar, tons = 0, people = 0, block = h.First, end = h.First; int room = 0;
        var beside = new System.Collections.Generic.List<double[]>();
        for (int i = 0; i < cars.Count; i++)
        {
            var c = cars[i]; if (i > 0) z += (cars[i - 1][0] + c[0]) / 2 + gap;
            if (c[2] > 0) beside.Add(new[] { z - c[0] / 2, z + c[1] });
            end = z + c[1]; block = end + 0.5; tons += c[3] + 1.5; people += c[4];
        }
        room = Places(block, beside, h);
        if (end > h.FrontCar || tons > h.Tons || people > h.MostPara) return -1;
        return (int)Math.Min(room / 8, Math.Min((h.MostPara - people) / 8, h.Tons - tons));
    }
    static int Places(double block, System.Collections.Generic.List<double[]> beside, Room h)
    {
        int room = 0;
        for (double y = h.First; y <= Math.Min(h.Front, block - 0.5) + 0.02; y += Row) foreach (var b in beside) if (y >= b[0] - 0.3 && y <= b[1] + 0.3) { room += 2; break; }
        for (double y = block; y <= h.Front + 0.02; y += Row) room += h.Abreast.Length;
        return room;
    }

    // the first n places from the ramp forward. beside: z from, z to of each vehicle that is narrow enough to stand by; block: from here on the floor is free, side by side
    public static System.Collections.Generic.List<Place> Places(int n, double from, double block, double front, double rows, System.Collections.Generic.List<double[]> beside, Room h = null)
    {
        h = h ?? Room.Il76; int wide = h.Abreast.Length;
        var all = new System.Collections.Generic.List<Place>();
        for (int close = 0; close < 12; close++, rows *= 0.94)                // not enough room (a vehicle that turned out longer): closer together
        {
            all.Clear(); int row = 0;
            for (double z = from; z <= Math.Min(front, block - 0.5) + 0.02; z += rows)
                foreach (var b in beside) if (z >= b[0] - 0.3 && z <= b[1] + 0.3)
                {
                    bool outer = row++ % 2 == 0;
                    all.Add(new Place { X = h.Left, Z = z, LaneX = outer ? -h.Outer : -h.Inner, Lane = outer ? 0 : 1 });
                    all.Add(new Place { X = h.Right, Z = z, LaneX = outer ? h.Outer : h.Inner, Lane = outer ? wide - 1 : wide - 2 });
                    break;
                }
            for (double z = block; z <= front + 0.02; z += rows) for (int k = 0; k < wide; k++) all.Add(new Place { X = h.Abreast[k], Z = z, LaneX = h.Files[k], Lane = k });
            if (all.Count >= n) break;
        }
        while (all.Count < n) all.Add(all.Count >= wide ? all[all.Count - wide] : new Place { Z = front, Lane = 2 });
        all.RemoveRange(n, all.Count - n);
        return all;
    }
}

// who holds an airfield: enough of ours, none of theirs, for long enough
internal class Grip
{
    public int Need = 2, Ours, Theirs; public double Hold = 60, Held;
    public bool Ready { get { return Ours >= Need && Theirs == 0 && Held >= Hold; } }
    public void Step(int ours, int theirs, double dt)
    {
        Ours = ours; Theirs = theirs;
        Held = ours >= Need && theirs == 0 ? Math.Min(Hold, Held + dt) : 0;
    }
    public string Tell(double near)
    {
        if (Ours < Need) return Ours + " of our armed units by it; " + Need + " are needed, within " + (near / 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " km of a runway or taxiway.";
        if (Theirs > 0) return "Armed enemy troops or air defence are still near it.";
        return Held >= Hold ? "The airfield is in our hands. Ready to be taken." : "Holding it: " + Math.Floor(Held).ToString("0") + " of " + Hold.ToString("0") + " s.";
    }
}
