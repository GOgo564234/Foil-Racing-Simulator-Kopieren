// IWindProvider.cs
// Einheitliche Schnittstelle ("Vertrag") für jede Windquelle im Simulator.
//
// Wer Wind braucht (Segel, Anzeige, Telemetrie), kennt NUR dieses Interface – nicht die
// konkrete Klasse dahinter. So kann das Windmodell später ausgetauscht oder erweitert werden
// (Böen, Winddreher, räumliche Windfelder), ohne den Code der Nutzer zu ändern.
//
// VERTRAGSREGELN – jede Klasse, die IWindProvider erfüllt, MUSS sich daran halten:
//   1. Rückgabe = Geschwindigkeitsvektor der LUFT über Grund, in m/s, Weltkoordinaten.
//      Er zeigt dorthin, WOHIN die Luft strömt (Wind aus Nord → (0, 0, −v)).
//      Die Richtung "FROM" ist nur eine Angabe für Eingabe und Anzeige.
//   2. Einheiten: Meter, Sekunden, m/s (SI).
//   3. Reine Abfrage: Das Ergebnis hängt nur von Position, Zeit und Konfiguration ab.
//      Kein versteckter Zustand, kein Zufall pro Aufruf, keine Abhängigkeit von Bildrate
//      oder Aufrufreihenfolge. Gleiche Frage → gleiche Antwort (reproduzierbare Simulation).
//   4. Die Zeit wird vom Aufrufer übergeben (Simulationszeit), nicht intern gelesen.

using UnityEngine;

namespace FoilRacing.Wind
{
    public interface IWindProvider
    {
        // worldPosition:          Ort der Abfrage in Weltkoordinaten (Meter). y = Höhe über Wasser.
        // simulationTimeSeconds:  Simulationszeit in Sekunden. 'double' statt 'float', damit
        //                         auch nach vielen Stunden keine Genauigkeit verloren geht.
        Vector3 GetWindVelocity(Vector3 worldPosition, double simulationTimeSeconds);
    }
}
