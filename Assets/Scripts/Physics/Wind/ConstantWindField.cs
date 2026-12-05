// ConstantWindField.cs
// Das einfachste Windmodell: überall und jederzeit derselbe Wind.
//
// Reines C# (kein MonoBehaviour): Es braucht keine Szene und kein GameObject und kann
// deshalb direkt im Selbsttest geprüft werden. Unity-Eingabe und Knoten-Umrechnung
// übernimmt der WindManager – dieses Modell kennt ausschließlich SI-Einheiten.
//
// Ehrlicher Hinweis: Echter Wind ist nie konstant. Dieses Modell ist das Fundament,
// auf das später Böen, Winddreher und Windfelder aufsetzen.

using System;
using UnityEngine;

namespace FoilRacing.Wind
{
    // "sealed": Von dieser Klasse wird nicht geerbt. Erweiterungen entstehen als eigene
    // Klassen, die ebenfalls IWindProvider erfüllen.
    public sealed class ConstantWindField : IWindProvider
    {
        // Windstärke in m/s (≥ 0).
        public float SpeedMetersPerSecond { get; private set; }

        // Richtung, AUS der der Wind kommt, 0–360° (0 = Nord, 90 = Ost).
        public float DirectionFromDegrees { get; private set; }

        // Einmal vorberechneter Luft-Geschwindigkeitsvektor (wohin die Luft strömt).
        Vector3 airVelocity;

        public ConstantWindField(float speedMetersPerSecond, float directionFromDegrees)
        {
            Set(speedMetersPerSecond, directionFromDegrees);
        }

        // Wind neu einstellen. Erwartet m/s – KEINE Knoten.
        public void Set(float speedMetersPerSecond, float directionFromDegrees)
        {
            // Ungültige Werte sind hier ein Programmierfehler: lieber sofort laut scheitern,
            // als still mit falschen Zahlen weiterzurechnen.
            if (float.IsNaN(speedMetersPerSecond) || float.IsInfinity(speedMetersPerSecond) || speedMetersPerSecond < 0f)
                throw new ArgumentOutOfRangeException(nameof(speedMetersPerSecond),
                    speedMetersPerSecond, "Windstärke muss eine endliche Zahl ≥ 0 m/s sein.");
            if (float.IsNaN(directionFromDegrees) || float.IsInfinity(directionFromDegrees))
                throw new ArgumentOutOfRangeException(nameof(directionFromDegrees),
                    directionFromDegrees, "Windrichtung muss eine endliche Zahl sein.");

            SpeedMetersPerSecond = speedMetersPerSecond;
            DirectionFromDegrees = WindMath.NormalizeDegrees360(directionFromDegrees);
            airVelocity = WindMath.WindVelocityFromDirection(DirectionFromDegrees, SpeedMetersPerSecond);
        }

        // Erfüllt IWindProvider. Position und Zeit werden bei konstantem Wind bewusst
        // nicht ausgewertet – die Parameter existieren für spätere Modelle.
        public Vector3 GetWindVelocity(Vector3 worldPosition, double simulationTimeSeconds)
        {
            return airVelocity;
        }
    }
}
