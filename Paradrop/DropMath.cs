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
