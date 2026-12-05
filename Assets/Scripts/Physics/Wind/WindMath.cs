// WindMath.cs
// Reine Wind-Mathematik: keine Szene, keine Grafik, kein Zustand.
//
// KONVENTIONEN (gelten im ganzen Projekt):
//   • Weltachsen: Nord = +Z, Ost = +X, oben = +Y. Wasserlinie bei y = 0.
//   • Winkel in Grad, im Uhrzeigersinn ab Nord (0° = Nord, 90° = Ost, 180° = Süd, 270° = West).
//   • Windrichtung ("Direction From") = Richtung, AUS der der Wind kommt.
//   • Windgeschwindigkeits-VEKTOR = Richtung, IN die die Luft strömt.
//   • Alle Geschwindigkeiten in m/s, im Weltkoordinatensystem.
//   • Der Wind wird vorerst rein horizontal betrachtet (y-Anteile werden ignoriert).

using UnityEngine;

namespace FoilRacing.Wind
{
    public static class WindMath
    {
        // Unterhalb dieser Geschwindigkeit gilt Wind als "Flaute": Richtung ist dann nicht definiert.
        public const float CalmThresholdMetersPerSecond = 1e-4f;

        // ---------- Winkel-Hilfen ----------

        // Bringt einen beliebigen Winkel in den Bereich [0, 360). Beispiel: 370 → 10, −90 → 270.
        public static float NormalizeDegrees360(float degrees)
        {
            float result = degrees % 360f;          // % = Rest der Division; kann negativ sein
            if (result < 0f) result += 360f;
            return result;
        }

        // Bringt einen Winkel in den Bereich (−180, 180]. Beispiel: 270 → −90, −200 → 160.
        public static float NormalizeDegrees180(float degrees)
        {
            float result = NormalizeDegrees360(degrees);
            if (result > 180f) result -= 360f;
            return result;
        }

        // ---------- Richtung ↔ Vektor ----------

        // Einheitsvektor (Länge 1), der in die Kompassrichtung 'bearingDegrees' zeigt.
        // 0° → (0, 0, 1) = Nord,  90° → (1, 0, 0) = Ost.
        public static Vector3 BearingToUnitVector(float bearingDegrees)
        {
            float radians = bearingDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }

        // Kompassrichtung (0–360°), in die ein horizontaler Vektor zeigt.
        // Umkehrung von BearingToUnitVector. Für einen Nullvektor wird 0 geliefert.
        public static float VectorToBearing(Vector3 vector)
        {
            if (new Vector2(vector.x, vector.z).sqrMagnitude < CalmThresholdMetersPerSecond * CalmThresholdMetersPerSecond)
                return 0f;
            return NormalizeDegrees360(Mathf.Atan2(vector.x, vector.z) * Mathf.Rad2Deg);
        }

        // ---------- Wind ----------

        // Wahrer Wind als Geschwindigkeitsvektor der Luft (m/s).
        // directionFromDegrees: woher der Wind KOMMT. Die Luft strömt in die Gegenrichtung,
        // deshalb das Minuszeichen.
        public static Vector3 WindVelocityFromDirection(float directionFromDegrees, float speedMetersPerSecond)
        {
            return -speedMetersPerSecond * BearingToUnitVector(directionFromDegrees);
        }

        // Richtung, AUS der ein Wind mit dem Luft-Geschwindigkeitsvektor 'airVelocity' kommt.
        // Die Luft strömt dorthin, wo der Vektor hinzeigt – sie kommt also aus der Gegenrichtung.
        public static float DirectionFromOfVelocity(Vector3 airVelocity)
        {
            return VectorToBearing(-airVelocity);
        }

        // Scheinbarer Wind = wahrer Wind − Boardgeschwindigkeit (beides Vektoren in Weltkoordinaten, m/s).
        //   trueWindVelocity:   Luftbewegung über Grund (z. B. aus WindVelocityFromDirection)
        //   boardVelocityWorld: Bewegung des Boards über Grund, im Weltkoordinatensystem
        //   boardHeadingDegrees: wohin die Boardnase zeigt (0° = Nord). Bewusst getrennt von der
        //                        Bewegungsrichtung, weil ein Board auch leicht seitlich driften kann.
        public static ApparentWind ComputeApparentWind(Vector3 trueWindVelocity,
                                                       Vector3 boardVelocityWorld,
                                                       float boardHeadingDegrees)
        {
            Vector3 apparent = trueWindVelocity - boardVelocityWorld;
            apparent.y = 0f; // vorerst rein horizontal

            float speed = apparent.magnitude; // Pythagoras: √(x² + z²)

            if (speed < CalmThresholdMetersPerSecond)
                return new ApparentWind(Vector3.zero, 0f, 0f, 0f); // Flaute: keine Richtung definierbar

            float directionFrom = DirectionFromOfVelocity(apparent);
            float angleToHeading = NormalizeDegrees180(directionFrom - boardHeadingDegrees);

            return new ApparentWind(apparent, speed, directionFrom, angleToHeading);
        }
    }
}
