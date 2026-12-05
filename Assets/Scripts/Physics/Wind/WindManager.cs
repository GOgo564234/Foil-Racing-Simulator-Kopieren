// WindManager.cs
// Zentrale Wind-Verwaltung in der Szene (Unity-Komponente).
//
// Aufgaben:
//   • Eingabe im Inspector (Knoten und Grad – für Menschen gut lesbar)
//   • Eingaben prüfen und korrigieren (OnValidate)
//   • Einmal in SI umrechnen und an das Windmodell (ConstantWindField) übergeben
//   • Als IWindProvider die Anlaufstelle für alle sein, die Wind brauchen
//
// NICHT seine Aufgabe:
//   • Formeln (stehen in WindMath)       • Darstellung (macht später der WindVisualizer)
//
// Kein Singleton: Wer Wind braucht, bekommt im Inspector einen Verweis auf dieses Objekt
// und benutzt es im Code nur als IWindProvider.

using System;
using UnityEngine;

namespace FoilRacing.Wind
{
    [DisallowMultipleComponent]                       // nur ein WindManager pro GameObject
    [AddComponentMenu("Foil Racing/Wind Manager")]     // erscheint so unter "Add Component"
    public sealed class WindManager : MonoBehaviour, IWindProvider
    {
        // ---------- Grenzen und Standardwerte ----------
        public const float MaxSpeedKnots               = 60f;
        public const float DefaultSpeedKnots           = 12f;
        public const float DefaultDirectionFromDegrees = 0f;   // aus Nord

        // ---------- Inspector-Eingabe (nur Eingabe – gerechnet wird damit nicht direkt) ----------
        [Header("True Wind – Eingabe")]
        [Tooltip("Wahre Windstärke (TWS) in Knoten. Intern wird in m/s gerechnet.")]
        [SerializeField, Range(0f, MaxSpeedKnots)]
        float trueWindSpeedKnots = DefaultSpeedKnots;

        [Tooltip("Wahre Windrichtung (TWD): Richtung, AUS der der Wind kommt. 0° = Nord, 90° = Ost.")]
        [SerializeField, Range(0f, 360f)]
        float trueWindDirectionFromDegrees = DefaultDirectionFromDegrees;

        // ---------- Windmodell (reines C#, wird nicht gespeichert, sondern aus der Eingabe erzeugt) ----------
        ConstantWindField model;

        // Liefert das Modell und erzeugt es bei Bedarf. So funktioniert die Abfrage auch,
        // wenn jemand fragt, bevor Awake gelaufen ist (z. B. im Editor ohne Play-Modus).
        ConstantWindField Model
        {
            get
            {
                if (model == null)
                    ApplyInputToModel();
                return model;
            }
        }

        // ---------- Öffentliche Werte (alle aus dem Modell, also SI und normiert) ----------

        // Eingestellter Grundwind. Mit späteren Böen/Windfeldern kann der Wind an einem Ort
        // davon abweichen – den lokalen Wind liefert immer nur GetWindVelocity.
        public float ReferenceSpeedMetersPerSecond => Model.SpeedMetersPerSecond;
        public float ReferenceDirectionFromDegrees => Model.DirectionFromDegrees;

        // Nur für Anzeigen.
        public float ReferenceSpeedKnots => WindUnits.MetersPerSecondToKnots(ReferenceSpeedMetersPerSecond);

        // ---------- Unity-Ereignisse ----------

        // Wird beim Laden des Objekts aufgerufen – vor Start() und FixedUpdate() aller Objekte.
        void Awake()
        {
            ApplyInputToModel();
        }

        // Wird im Editor aufgerufen, wenn sich ein Wert im Inspector ändert (auch im Play-Modus).
        void OnValidate()
        {
            ApplyInputToModel(); // prüft und korrigiert die Eingabe, dann Übergabe ans Modell
        }

        // ---------- IWindProvider ----------

        public Vector3 GetWindVelocity(Vector3 worldPosition, double simulationTimeSeconds)
        {
            return Model.GetWindVelocity(worldPosition, simulationTimeSeconds);
        }

        // ---------- Steuerung per Code ----------

        // Grundwind per Code setzen (z. B. für Trainings- oder Regatta-Szenarien).
        // Erwartet m/s – KEINE Knoten. Ungültige Werte lösen eine Exception aus.
        public void SetReferenceWind(float speedMetersPerSecond, float directionFromDegrees)
        {
            float maxMetersPerSecond = WindUnits.KnotsToMetersPerSecond(MaxSpeedKnots);
            if (speedMetersPerSecond > maxMetersPerSecond)
                throw new ArgumentOutOfRangeException(nameof(speedMetersPerSecond), speedMetersPerSecond,
                    $"Windstärke darf höchstens {maxMetersPerSecond:F2} m/s ({MaxSpeedKnots} kn) betragen.");

            Model.Set(speedMetersPerSecond, directionFromDegrees); // prüft negativ/NaN und normiert

            // Inspector-Anzeige nachziehen, damit Eingabe und Modell übereinstimmen.
            trueWindSpeedKnots           = WindUnits.MetersPerSecondToKnots(Model.SpeedMetersPerSecond);
            trueWindDirectionFromDegrees = Model.DirectionFromDegrees;
        }

        // ---------- intern ----------

        // Korrigiert Eingaben, die über den Schieberegler hinaus (z. B. per Code oder
        // in der Szenendatei) ungültig geworden sind.
        void SanitizeInput()
        {
            if (float.IsNaN(trueWindSpeedKnots) || float.IsInfinity(trueWindSpeedKnots))
                trueWindSpeedKnots = DefaultSpeedKnots;
            trueWindSpeedKnots = Mathf.Clamp(trueWindSpeedKnots, 0f, MaxSpeedKnots);

            if (float.IsNaN(trueWindDirectionFromDegrees) || float.IsInfinity(trueWindDirectionFromDegrees))
                trueWindDirectionFromDegrees = DefaultDirectionFromDegrees;
            trueWindDirectionFromDegrees = WindMath.NormalizeDegrees360(trueWindDirectionFromDegrees);
        }

        // Die EINZIGE Stelle, an der Knoten in m/s umgerechnet werden.
        void ApplyInputToModel()
        {
            SanitizeInput();
            float speedMetersPerSecond = WindUnits.KnotsToMetersPerSecond(trueWindSpeedKnots);

            if (model == null)
                model = new ConstantWindField(speedMetersPerSecond, trueWindDirectionFromDegrees);
            else
                model.Set(speedMetersPerSecond, trueWindDirectionFromDegrees);
        }
    }
}
