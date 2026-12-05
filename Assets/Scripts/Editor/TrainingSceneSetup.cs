// TrainingSceneSetup.cs
// Editor-Werkzeug: baut in der Szene "Training" eine erste, ruhende Wasserfläche
// mit Sonne und Kamera auf.
//
// WICHTIG: Das ist ein optischer PLATZHALTER. Es gibt hier keine Wellen und keine
// Wasserphysik. Die Wasserlinie liegt bei y = 0 – darauf baut die spätere Physik auf.
//
// Dieses Skript liegt in einem Ordner namens "Editor". Dadurch nutzt Unity es nur im
// Editor und packt es nie in die fertige App.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FoilRacing.EditorTools
{
    public static class TrainingSceneSetup
    {
        // ---------- Einstellungen an einer Stelle ----------
        const string TrainingScenePath = "Assets/Training.unity";
        const string MaterialPath      = "Assets/Materials/Ocean_Base.mat";
        const string UrpLitShaderName  = "Universal Render Pipeline/Lit";

        const string OceanName  = "Ocean";
        const string SunName    = "Sun";
        const string OldSunName = "Directional Light";
        const string CameraName = "Main Camera";

        // Unity-Plane = 10 x 10 m. Skalierung 200 -> 2000 x 2000 m = 2 x 2 km.
        const float OceanScale = 200f;

        // Dunkles Petrol-Blau #0E3A4A (Werte 0-255 / 255).
        static readonly Color OceanColor = new Color(14f / 255f, 58f / 255f, 74f / 255f, 1f);
        const float OceanSmoothness = 0.9f; // 0 = matt, 1 = Spiegel
        const float OceanMetallic   = 0f;   // Wasser ist kein Metall

        // Sonne: 30 Grad über dem Horizont, steht vor der Kamera (leicht seitlich),
        // damit ein Glanzlicht auf dem Wasser sichtbar ist.
        static readonly Vector3 SunRotation = new Vector3(30f, 200f, 0f);
        const float SunColorTemperature = 5800f; // Kelvin, warmweißes Tageslicht

        static readonly Vector3 CameraPosition = new Vector3(0f, 3f, -15f);
        static readonly Vector3 CameraRotation = new Vector3(8f, 0f, 0f); // leicht nach unten
        const float CameraFarClip = 5000f; // Sichtweite in Metern

        // ---------- Menüpunkt ----------
        [MenuItem("Foil Racing/Setup Training Scene")]
        public static void SetupTrainingScene()
        {
            // 1) Ist wirklich die Szene "Training" geöffnet und aktiv?
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != TrainingScenePath)
            {
                EditorUtility.DisplayDialog(
                    "Falsche Szene",
                    $"Bitte zuerst '{TrainingScenePath}' öffnen.\nAktuell aktiv: '{scene.path}'.\n\nEs wurde nichts verändert.",
                    "OK");
                return;
            }

            // 2) Ist der URP-Lit-Shader verfügbar?
            Shader litShader = Shader.Find(UrpLitShaderName);
            if (litShader == null)
            {
                EditorUtility.DisplayDialog("Shader fehlt",
                    $"Shader '{UrpLitShaderName}' nicht gefunden. Ist URP aktiv?\n\nEs wurde nichts verändert.", "OK");
                return;
            }

            // 3) Bestehende Objekte suchen.
            GameObject ocean     = FindInScene(scene, OceanName);
            GameObject sun       = FindInScene(scene, SunName);
            GameObject oldSun    = FindInScene(scene, OldSunName);
            GameObject cameraObj = FindInScene(scene, CameraName);
            Material   existingMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            // 4) Plan zusammenstellen und den Nutzer fragen, bevor etwas passiert.
            string plan = "Geplante Schritte:\n\n";
            plan += existingMaterial == null
                ? $"• Material neu anlegen: {MaterialPath}\n"
                : "• Material 'Ocean_Base' existiert bereits → wird unverändert verwendet\n";
            plan += ocean == null
                ? "• Objekt 'Ocean' neu anlegen (2 x 2 km, Höhe 0)\n"
                : "• 'Ocean' existiert bereits → wird NICHT verändert\n";

            bool sunWillChange = sun == null && oldSun != null && oldSun.GetComponent<Light>() != null;
            if (sun != null)
                plan += "• 'Sun' existiert bereits → wird NICHT verändert\n";
            else if (sunWillChange)
                plan += "• 'Directional Light' → umbenennen in 'Sun', 30° hoch, 5800 K\n";
            else
                plan += "• Kein 'Directional Light' gefunden → Licht wird übersprungen\n";

            bool cameraWillChange = cameraObj != null && cameraObj.GetComponent<Camera>() != null;
            plan += cameraWillChange
                ? "• 'Main Camera' → Position (0, 3, -15), 8° nach unten, Sichtweite 5000 m\n"
                : "• Keine 'Main Camera' gefunden → Kamera wird übersprungen\n";

            plan += "\nDanach wird nur 'Training.unity' gespeichert.";

            if (!EditorUtility.DisplayDialog("Foil Racing – Training Scene einrichten", plan, "Ausführen", "Abbrechen"))
            {
                Debug.Log("[TrainingSceneSetup] Abgebrochen – nichts verändert.");
                return;
            }

            // Alle folgenden Schritte als EINEN Rückgängig-Schritt (Cmd+Z) zusammenfassen.
            Undo.SetCurrentGroupName("Setup Training Scene");
            int undoGroup = Undo.GetCurrentGroup();

            // 5) Material
            Material oceanMaterial = existingMaterial != null ? existingMaterial : CreateOceanMaterial(litShader);

            // 6) Ozean
            if (ocean == null)
                CreateOcean(oceanMaterial);

            // 7) Sonne
            if (sunWillChange)
                ConfigureSun(oldSun);

            // 8) Kamera
            if (cameraWillChange)
                ConfigureCamera(cameraObj);

            Undo.CollapseUndoOperations(undoGroup);

            // 9) Nur diese eine Szene speichern.
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            if (saved)
                Debug.Log("[TrainingSceneSetup] Fertig. 'Training.unity' wurde gespeichert.");
            else
                Debug.LogError("[TrainingSceneSetup] Speichern von 'Training.unity' ist fehlgeschlagen.");
        }

        // ---------- Hilfsmethoden ----------

        // Sucht ein GameObject mit genau diesem Namen in der Szene (auch in Unterobjekten).
        static GameObject FindInScene(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == objectName)
                        return t.gameObject;
                }
            }
            return null;
        }

        static Material CreateOceanMaterial(Shader litShader)
        {
            var material = new Material(litShader) { name = "Ocean_Base" };
            material.SetColor("_BaseColor", OceanColor);
            material.SetFloat("_Smoothness", OceanSmoothness);
            material.SetFloat("_Metallic", OceanMetallic);

            AssetDatabase.CreateAsset(material, MaterialPath); // schreibt die .mat-Datei
            AssetDatabase.SaveAssetIfDirty(material);          // speichert NUR dieses Asset
            Debug.Log($"[TrainingSceneSetup] Material angelegt: {MaterialPath}");
            return material;
        }

        static void CreateOcean(Material oceanMaterial)
        {
            GameObject ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Undo.RegisterCreatedObjectUndo(ocean, "Create Ocean");
            ocean.name = OceanName;

            ocean.transform.position   = Vector3.zero;           // Wasserlinie y = 0
            ocean.transform.rotation   = Quaternion.identity;
            ocean.transform.localScale = new Vector3(OceanScale, 1f, OceanScale);

            // Die Plane bringt automatisch einen MeshCollider mit. Den brauchen wir nicht:
            // Das Board wird später durch eigene Auftriebs-Physik getragen, nicht durch
            // eine harte Kollisionsfläche.
            var collider = ocean.GetComponent<MeshCollider>();
            if (collider != null)
                Object.DestroyImmediate(collider);

            var renderer = ocean.GetComponent<MeshRenderer>();
            renderer.sharedMaterial    = oceanMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off; // flaches Wasser wirft keinen Schatten
            renderer.receiveShadows    = true;                  // Board-Schatten später sichtbar

            Debug.Log("[TrainingSceneSetup] 'Ocean' angelegt (2 x 2 km).");
        }

        static void ConfigureSun(GameObject lightObject)
        {
            var light = lightObject.GetComponent<Light>();
            Undo.RecordObject(lightObject, "Rename Sun");
            Undo.RecordObject(lightObject.transform, "Rotate Sun");
            Undo.RecordObject(light, "Configure Sun");

            lightObject.name = SunName;
            lightObject.transform.rotation = Quaternion.Euler(SunRotation);
            light.useColorTemperature = true;
            light.colorTemperature    = SunColorTemperature;

            Debug.Log("[TrainingSceneSetup] 'Directional Light' → 'Sun' eingerichtet.");
        }

        static void ConfigureCamera(GameObject cameraObject)
        {
            var camera = cameraObject.GetComponent<Camera>();
            Undo.RecordObject(cameraObject.transform, "Move Camera");
            Undo.RecordObject(camera, "Configure Camera");

            cameraObject.transform.position = CameraPosition;
            cameraObject.transform.rotation = Quaternion.Euler(CameraRotation);
            camera.farClipPlane = CameraFarClip;

            Debug.Log("[TrainingSceneSetup] 'Main Camera' ausgerichtet.");
        }
    }
}
