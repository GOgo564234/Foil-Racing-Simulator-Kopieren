// WindSelfTest.cs
// Selbsttest für die Wind-Mathematik (WindUnits, WindMath, ApparentWind).
// Start über das Unity-Menü: Foil Racing → Run Wind Self-Test
//
// Der Test verändert NICHTS: keine Szene, keine Assets. Er rechnet nur bekannte Beispiele
// nach und schreibt das Ergebnis in die Console.

using UnityEditor;
using UnityEngine;
using FoilRacing.Wind;

namespace FoilRacing.EditorTools
{
    public static class WindSelfTest
    {
        // Erlaubte Abweichungen (Kommazahlen sind nie ganz exakt).
        const float SpeedTolerance = 0.01f;  // m/s
        const float AngleTolerance = 0.05f;  // Grad

        static int passed;
        static int failed;

        [MenuItem("Foil Racing/Run Wind Self-Test")]
        public static void Run()
        {
            passed = 0;
            failed = 0;
            Debug.Log("[WindSelfTest] ===== Start =====");

            // ---------- 1. Einheiten ----------
            CheckValue("1 kn = 0,514444 m/s", WindUnits.KnotsToMetersPerSecond(1f), 0.514444f, 0.00001f);
            CheckValue("12 kn = 6,1733 m/s", WindUnits.KnotsToMetersPerSecond(12f), 6.17333f, 0.0001f);
            CheckValue("10 m/s = 19,438 kn", WindUnits.MetersPerSecondToKnots(10f), 19.4384f, 0.001f);
            CheckValue("Hin- und Rückrechnung 15 kn",
                WindUnits.MetersPerSecondToKnots(WindUnits.KnotsToMetersPerSecond(15f)), 15f, 0.0001f);

            // ---------- 2. Winkel normieren ----------
            CheckValue("Normalize360(370) = 10",   WindMath.NormalizeDegrees360(370f),  10f, 0.0001f);
            CheckValue("Normalize360(-90) = 270",  WindMath.NormalizeDegrees360(-90f), 270f, 0.0001f);
            CheckValue("Normalize360(360) = 0",    WindMath.NormalizeDegrees360(360f),   0f, 0.0001f);
            CheckValue("Normalize180(270) = -90",  WindMath.NormalizeDegrees180(270f), -90f, 0.0001f);
            CheckValue("Normalize180(-200) = 160", WindMath.NormalizeDegrees180(-200f), 160f, 0.0001f);
            CheckValue("Normalize180(-180) = 180", WindMath.NormalizeDegrees180(-180f), 180f, 0.0001f);

            // ---------- 3. Kompassrichtung ↔ Vektor ----------
            CheckVector("Richtung 0° = Nord (+Z)",   WindMath.BearingToUnitVector(0f),   new Vector3(0, 0, 1));
            CheckVector("Richtung 90° = Ost (+X)",   WindMath.BearingToUnitVector(90f),  new Vector3(1, 0, 0));
            CheckVector("Richtung 180° = Süd (-Z)",  WindMath.BearingToUnitVector(180f), new Vector3(0, 0, -1));
            CheckVector("Richtung 270° = West (-X)", WindMath.BearingToUnitVector(270f), new Vector3(-1, 0, 0));

            // ---------- 4. Wahrer Wind: "aus" vs. "nach" ----------
            CheckVector("8 m/s aus Nord strömt nach Süden",
                WindMath.WindVelocityFromDirection(0f, 8f), new Vector3(0, 0, -8));
            CheckVector("5 m/s aus West strömt nach Osten",
                WindMath.WindVelocityFromDirection(270f, 5f), new Vector3(5, 0, 0));
            CheckAngle("Luft strömt nach Süden → Wind kommt aus 0°",
                WindMath.DirectionFromOfVelocity(new Vector3(0, 0, -8)), 0f);
            CheckAngle("Luft strömt nach Osten → Wind kommt aus 270°",
                WindMath.DirectionFromOfVelocity(new Vector3(5, 0, 0)), 270f);

            // ---------- 5. Scheinbarer Wind ----------
            Vector3 northWind8 = WindMath.WindVelocityFromDirection(0f, 8f);

            // 5a) Referenzbeispiel: 8 m/s aus Nord, Board 10 m/s nach Osten.
            ApparentWind reference = WindMath.ComputeApparentWind(northWind8, new Vector3(10, 0, 0), 90f);
            Debug.Log($"[WindSelfTest] Referenzbeispiel: {reference}");
            CheckValue("Referenz: AWS ≈ 12,81 m/s", reference.SpeedMetersPerSecond, 12.806f, SpeedTolerance);
            CheckAngle("Referenz: Richtung ≈ 51,3°", reference.DirectionFromDegrees, 51.34f);
            CheckAngle("Referenz: AWA ≈ -38,7° (Backbord)", reference.AngleToHeadingDegrees, -38.66f);

            // 5b) Spiegelbild: Board fährt nach Westen → Wind kommt von rechts (Steuerbord, positiv).
            ApparentWind mirror = WindMath.ComputeApparentWind(northWind8, new Vector3(-10, 0, 0), 270f);
            CheckValue("Spiegel: AWS ≈ 12,81 m/s", mirror.SpeedMetersPerSecond, 12.806f, SpeedTolerance);
            CheckAngle("Spiegel: AWA ≈ +38,7° (Steuerbord)", mirror.AngleToHeadingDegrees, 38.66f);

            // 5c) Board steht still → scheinbarer Wind = wahrer Wind.
            ApparentWind still = WindMath.ComputeApparentWind(northWind8, Vector3.zero, 90f);
            CheckValue("Stillstand: AWS = 8 m/s", still.SpeedMetersPerSecond, 8f, SpeedTolerance);
            CheckAngle("Stillstand: AWA = -90° (Wind genau von links)", still.AngleToHeadingDegrees, -90f);

            // 5d) Genau gegen den Wind (5 m/s nach Norden) → Wind addiert sich, kommt genau von vorn.
            ApparentWind upwind = WindMath.ComputeApparentWind(northWind8, new Vector3(0, 0, 5), 0f);
            CheckValue("Gegenan: AWS = 13 m/s", upwind.SpeedMetersPerSecond, 13f, SpeedTolerance);
            CheckAngle("Gegenan: AWA = 0°", upwind.AngleToHeadingDegrees, 0f);

            // 5e) Genau mit dem Wind, gleich schnell (8 m/s nach Süden) → Flaute an Bord.
            ApparentWind calm = WindMath.ComputeApparentWind(northWind8, new Vector3(0, 0, -8), 180f);
            CheckValue("Mitwind gleich schnell: AWS = 0", calm.SpeedMetersPerSecond, 0f, SpeedTolerance);
            CheckTrue("Mitwind gleich schnell: IsCalm = true", calm.IsCalm);
            CheckTrue("Referenzbeispiel: IsCalm = false", !reference.IsCalm);

            // 5f) Senkrechte Bewegung (z. B. Abheben aufs Foil) wird vorerst ignoriert.
            ApparentWind vertical = WindMath.ComputeApparentWind(northWind8, new Vector3(10, 3, 0), 90f);
            CheckValue("Senkrechter Anteil ignoriert: AWS ≈ 12,81 m/s",
                vertical.SpeedMetersPerSecond, 12.806f, SpeedTolerance);

            // ---------- 6. ConstantWindField (Windmodell über IWindProvider) ----------
            float twelveKnots = WindUnits.KnotsToMetersPerSecond(12f);
            IWindProvider field = new ConstantWindField(twelveKnots, 0f); // nur über das Interface nutzen

            Vector3 atOrigin = field.GetWindVelocity(Vector3.zero, 0.0);
            CheckVector("Feld: 12 kn aus Nord → (0, 0, -6,173) m/s", atOrigin, new Vector3(0f, 0f, -6.17333f));

            Vector3 elsewhere = field.GetWindVelocity(new Vector3(500f, 10f, -300f), 3600.5);
            CheckVector("Feld: anderer Ort und andere Zeit → gleicher Wind", elsewhere, atOrigin);
            CheckTrue("Feld: gleiche Frage → exakt gleiche Antwort",
                field.GetWindVelocity(Vector3.zero, 0.0) == atOrigin);

            var westWind = new ConstantWindField(5f, 270f);
            CheckVector("Feld: 5 m/s aus West strömt nach +X",
                westWind.GetWindVelocity(Vector3.zero, 0.0), new Vector3(5f, 0f, 0f));

            westWind.Set(5f, 370f);
            CheckAngle("Feld: Richtung 370° wird zu 10° normiert", westWind.DirectionFromDegrees, 10f);

            CheckThrows("Feld: negative Windstärke wird abgelehnt", () => new ConstantWindField(-1f, 0f));
            CheckThrows("Feld: NaN-Richtung wird abgelehnt", () => new ConstantWindField(5f, float.NaN));

            // ---------- Zusammenfassung ----------
            string summary = $"[WindSelfTest] ===== Ergebnis: {passed} bestanden, {failed} fehlgeschlagen =====";
            if (failed == 0) Debug.Log(summary);
            else Debug.LogError(summary);
        }

        // ---------- Prüf-Hilfen ----------

        static void CheckValue(string name, float actual, float expected, float tolerance)
        {
            Report(name, Mathf.Abs(actual - expected) <= tolerance, $"{actual:F4}", $"{expected:F4}");
        }

        // Winkel: 359,99° und 0° sind fast gleich – Mathf.DeltaAngle berücksichtigt das.
        static void CheckAngle(string name, float actual, float expected)
        {
            Report(name, Mathf.Abs(Mathf.DeltaAngle(actual, expected)) <= AngleTolerance,
                   $"{actual:F2}°", $"{expected:F2}°");
        }

        static void CheckVector(string name, Vector3 actual, Vector3 expected)
        {
            Report(name, Vector3.Distance(actual, expected) <= 0.0001f,
                   actual.ToString("F3"), expected.ToString("F3"));
        }

        static void CheckTrue(string name, bool condition)
        {
            Report(name, condition, condition ? "true" : "false", "true");
        }

        // Erwartet, dass 'action' eine ArgumentException (oder Unterart) auslöst.
        static void CheckThrows(string name, System.Action action)
        {
            try
            {
                action();
                Report(name, false, "keine Exception", "ArgumentException");
            }
            catch (System.ArgumentException)
            {
                Report(name, true, "ArgumentException", "ArgumentException");
            }
        }

        static void Report(string name, bool ok, string actual, string expected)
        {
            if (ok)
            {
                passed++;
                Debug.Log($"[WindSelfTest] ✅ PASS  {name}  (Ergebnis {actual})");
            }
            else
            {
                failed++;
                Debug.LogError($"[WindSelfTest] ❌ FAIL  {name}  (Ergebnis {actual}, erwartet {expected})");
            }
        }
    }
}
