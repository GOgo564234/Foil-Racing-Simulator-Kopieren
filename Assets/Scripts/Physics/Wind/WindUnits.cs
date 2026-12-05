// WindUnits.cs
// Umrechnung zwischen Knoten (Anzeige/Eingabe) und Metern pro Sekunde (intern).
//
// REGEL FÜR DAS GANZE PROJEKT: Intern wird ausschließlich in SI-Einheiten gerechnet
// (Meter, Sekunden, m/s). Knoten tauchen nur im Inspector und in Anzeigen auf.

namespace FoilRacing.Wind
{
    public static class WindUnits
    {
        // 1 Knoten = 1 Seemeile pro Stunde = 1852 m / 3600 s ≈ 0,514444 m/s (exakte Definition).
        public const float MetersPerSecondPerKnot = 1852f / 3600f;

        public static float KnotsToMetersPerSecond(float knots)
        {
            return knots * MetersPerSecondPerKnot;
        }

        public static float MetersPerSecondToKnots(float metersPerSecond)
        {
            return metersPerSecond / MetersPerSecondPerKnot;
        }
    }
}
