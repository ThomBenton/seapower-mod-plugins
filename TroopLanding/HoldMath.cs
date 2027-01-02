using System;
using System.Collections.Generic;

// how many rifle squads go along in a helicopter with vehicles in its hold. No Unity or game types, so that HoldTests.cs can run it
internal class HoldSize
{
    public double Length, Tons, Gap, First; public int Squads;              // Length: usable metres from the sill; First: where the first vehicle's end is; Squads: most in the cabin
    public const double PerSquad = 2.2;                                    // metres of bench for a squad of eight

    // cars: length, tons, people. seats: the helicopter's TransportCapacity. -1: the vehicles alone are too much
    public int Fit(List<double[]> cars, int men, int seats)
    {
        double z = First, tons = 0; int people = 0;
        foreach (var c in cars) { z += c[0] + Gap; tons += c[1]; people += (int)c[2]; }
        if (cars.Count > 0) z -= Gap;
        if (z > Length + 0.011 || tons > Tons || people > seats) return -1;
        int by = cars.Count == 0 ? Squads : (int)Math.Floor((Length - z) / PerSquad);
        return Math.Max(0, Math.Min(Math.Min(by, Squads), Math.Min((seats - people) / Math.Max(1, men), cars.Count == 0 ? Squads : (int)(Tons - tons))));
    }

    // measured in the models: Mi-26 11.5 m, Mi-6A 12 m. Others carry no vehicles inside
    public static HoldSize Of(string id)
    {
        if (id == "sov_mi26") return new HoldSize { Length = 11.5, Tons = 20, Gap = 0.1, First = -0.1, Squads = 4 };
        if (id == "sov_mi6") return new HoldSize { Length = 12, Tons = 12, Gap = 0.2, First = 0.2, Squads = 6 };
        return null;
    }
}
