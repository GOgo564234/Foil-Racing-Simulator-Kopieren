// ApparentWind.cs
// Ergebnis-Paket einer Berechnung des scheinbaren Windes.
// Enthält nur Daten (keine Logik) – berechnet wird in WindMath.ComputeApparentWind.

using UnityEngine;

namespace FoilRacing.Wind
{
    // "readonly struct": ein kleiner, unveränderlicher Werte-Container.
    // Einmal erzeugt, können die Werte nicht mehr versehentlich überschrieben werden.
    public readonly struct ApparentWind
    {
        // Geschwindigkeitsvektor der Luft RELATIV zum Board, in m/s, Weltkoordinaten.
        // Zeigt dorthin, wohin die Luft (vom Board aus gesehen) strömt. Horizontal (y = 0).
        public readonly Vector3 Velocity;

        // AWS: Betrag des scheinbaren Windes in m/s.
        public readonly float SpeedMetersPerSecond;

        // Absolute Richtung, AUS der der scheinbare Wind kommt (0–360°, 0 = Nord, im Uhrzeigersinn).
        public readonly float DirectionFromDegrees;

        // AWA: Winkel zur Board-Ausrichtung (−180° … +180°).
        // Positiv = Wind von rechts (Steuerbord), negativ = Wind von links (Backbord), 0 = genau von vorn.
        public readonly float AngleToHeadingDegrees;

        public ApparentWind(Vector3 velocity, float speedMetersPerSecond,
                            float directionFromDegrees, float angleToHeadingDegrees)
        {
            Velocity              = velocity;
            SpeedMetersPerSecond  = speedMetersPerSecond;
            DirectionFromDegrees  = directionFromDegrees;
            AngleToHeadingDegrees = angleToHeadingDegrees;
        }

        // Nur für Anzeige: AWS in Knoten.
        public float SpeedKnots => WindUnits.MetersPerSecondToKnots(SpeedMetersPerSecond);

        public override string ToString()
        {
            return $"AWS {SpeedMetersPerSecond:F2} m/s ({SpeedKnots:F1} kn), " +
                   $"aus {DirectionFromDegrees:F1}°, AWA {AngleToHeadingDegrees:F1}°";
        }
    }
}
