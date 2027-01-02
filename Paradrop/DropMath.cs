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

internal static class Deck
{
    public const double Yaw = 210;                                            // he stands turned 30 degrees from straight aft: 0.6 m wide with his rifle, against 0.8 m
    static readonly double[] Abreast = { -1.40, -0.68, 0.04, 0.76, 1.48 }, Files = { -1.3, -0.65, 0, 0.65, 1.3 };
    // beside a vehicle of at most 2.72 m there is half a metre on each side: one man behind the other along the wall. Not symmetrical, because he holds his rifle on one side
    const double Left = -1.51, Right = 1.65;

    // what fits in the Il-76 to land with: room on the floor, people and weight. cars: each one's ends from its zero point (back is negative, nose positive), how far its gun may reach
    // out over the shut ramp, 1 if men can stand beside it, its weight in tons, the people in it
    public const double Most = 145, Tons = 48, Front = 11.3, First = -6.3, Between = 0.3, Row = 0.6;
    public static double Rear(System.Collections.Generic.List<double[]> cars) { double z = First - (cars.Count > 0 ? cars[0][2] : 0); foreach (var c in cars) z += c[1] - c[0] + Between; return z; }
    public static int Squads(System.Collections.Generic.List<double[]> cars)
    {
        double z = First - (cars.Count > 0 ? cars[0][2] : 0), tons = 0, people = 0; int room = 0;
        var beside = new System.Collections.Generic.List<double[]>();
        foreach (var c in cars) { double from = z; z += c[1] - c[0]; if (c[3] > 0) beside.Add(new[] { from, z }); z += Between; tons += c[4]; people += c[5]; }
        double block = cars.Count > 0 ? z + 0.2 : First;
        room = Room(block, beside);
        if (z - Between > Front || tons > Tons || people > Most) return -1;      // the vehicles alone are too much
        return (int)Math.Min(room / 8, Math.Min((Most - people) / 8, Tons - tons));          // a squad with its kit: 1 t
    }

    // the same for a parachute load: vehicles on pallets (1.5 t each), the first one's middle at z -4.2, at most 126 paratroopers.
    // cars: length, nose from its middle, 1 if men can stand beside it, tons, people. gap: between two vehicles
    public const double MostPara = 126, FrontCar = 11.8;
    public static int DropSquads(System.Collections.Generic.List<double[]> cars, double gap)
    {
        double z = -4.2, tons = 0, people = 0, block = First, end = First; int room = 0;
        var beside = new System.Collections.Generic.List<double[]>();
        for (int i = 0; i < cars.Count; i++)
        {
            var c = cars[i]; if (i > 0) z += (cars[i - 1][0] + c[0]) / 2 + gap;
            if (c[2] > 0) beside.Add(new[] { z - c[0] / 2, z + c[1] });
            end = z + c[1]; block = end + 0.5; tons += c[3] + 1.5; people += c[4];
        }
        room = Room(block, beside);
        if (end > FrontCar || tons > Tons || people > MostPara) return -1;
        return (int)Math.Min(room / 8, Math.Min((MostPara - people) / 8, Tons - tons));
    }
    static int Room(double block, System.Collections.Generic.List<double[]> beside)
    {
        int room = 0;
        for (double y = First; y <= Math.Min(Front, block - 0.5) + 0.02; y += Row) foreach (var b in beside) if (y >= b[0] - 0.3 && y <= b[1] + 0.3) { room += 2; break; }
        for (double y = block; y <= Front + 0.02; y += Row) room += 5;
        return room;
    }

    // the first n places from the ramp forward. beside: z from, z to of each vehicle that is narrow enough to stand by; block: from here on the floor is free, five abreast
    public static System.Collections.Generic.List<Place> Places(int n, double from, double block, double front, double rows, System.Collections.Generic.List<double[]> beside)
    {
        var all = new System.Collections.Generic.List<Place>();
        for (int close = 0; close < 12; close++, rows *= 0.94)                // not enough room (a vehicle that turned out longer): closer together
        {
            all.Clear(); int row = 0;
            for (double z = from; z <= Math.Min(front, block - 0.5) + 0.02; z += rows)
                foreach (var b in beside) if (z >= b[0] - 0.3 && z <= b[1] + 0.3)
                {
                    bool outer = row++ % 2 == 0;
                    all.Add(new Place { X = Left, Z = z, LaneX = outer ? -1.3 : -0.45, Lane = outer ? 0 : 1 });
                    all.Add(new Place { X = Right, Z = z, LaneX = outer ? 1.3 : 0.45, Lane = outer ? 4 : 3 });
                    break;
                }
            for (double z = block; z <= front + 0.02; z += rows) for (int k = 0; k < 5; k++) all.Add(new Place { X = Abreast[k], Z = z, LaneX = Files[k], Lane = k });
            if (all.Count >= n) break;
        }
        while (all.Count < n) all.Add(all.Count > 4 ? all[all.Count - 5] : new Place { Z = front, Lane = 2 });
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
