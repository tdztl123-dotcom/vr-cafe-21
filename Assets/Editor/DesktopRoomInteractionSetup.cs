/*using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class DesktopRoomInteractionSetup
{
    const string UmbrellaSetupKey = "ModernRoom.UmbrellaFoldSetup.v2";

    static DesktopRoomInteractionSetup()
    {
        EditorApplication.delayCall += AutoSetupUmbrellasOnce;
    }

    static void AutoSetupUmbrellasOnce()
    {
        if (EditorPrefs.GetBool(UmbrellaSetupKey, false)) return;
        var active = SceneManager.GetActiveScene();
        int activeCount = SetupUmbrellas(active);
        int buildCount = 0;
        const string buildScenePath = "Assets/Scenes/Nhóm 4.unity";
        if (active.path != buildScenePath)
        {
            var build = EditorSceneManager.OpenScene(buildScenePath, OpenSceneMode.Additive);
            buildCount = SetupUmbrellas(build);
            EditorSceneManager.CloseScene(build, true);
            if (active.IsValid()) SceneManager.SetActiveScene(active);
        }
        if (activeCount + buildCount > 0)
            EditorPrefs.SetBool(UmbrellaSetupKey, true);
    }

    [MenuItem("Tools/Room Interactions/Enable Desktop G and Right Click")]
    static void EnableDesktopInteractions()
    {
        var scene = SceneManager.GetActiveScene();
        bool activeConfigured = SetupScene(scene);
        bool buildConfigured = false;
        const string buildScenePath = "Assets/Scenes/Nhóm 4.unity";
        if (scene.path != buildScenePath)
        {
            var buildScene = EditorSceneManager.OpenScene(buildScenePath, OpenSceneMode.Additive);
            buildConfigured = SetupScene(buildScene);
            EditorSceneManager.CloseScene(buildScene, true);
            if (scene.IsValid()) SceneManager.SetActiveScene(scene);
        }
        Selection.activeGameObject = Camera.main ? Camera.main.gameObject : null;
        EditorUtility.DisplayDialog("Desktop room interactions",
            $"Active scene configured: {activeConfigured}. Build scene configured: {buildConfigured}. Both scenes are saved. Aim at an umbrella and press G to close it; right-click to toggle it open/closed. Press G on a Rigidbody object to pick up or drop it.", "OK");
    }

    static bool SetupScene(Scene scene)
    {
        Camera camera = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            camera = root.GetComponentInChildren<Camera>(true);
            if (camera && camera.CompareTag("MainCamera")) break;
            if (camera) camera = null;
        }

        if (!camera)
        {
            return false;
        }

        if (!camera.GetComponent<DesktopRoomInteraction>())
            Undo.AddComponent<DesktopRoomInteraction>(camera.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }

    [MenuItem("Tools/Room Interactions/Setup Umbrella Open Close")]
    static void SetupUmbrellaInteractions()
    {
        var active = SceneManager.GetActiveScene();
        int activeCount = SetupUmbrellas(active);
        int buildCount = 0;
        const string buildScenePath = "Assets/Scenes/Nhóm 4.unity";
        if (active.path != buildScenePath)
        {
            var build = EditorSceneManager.OpenScene(buildScenePath, OpenSceneMode.Additive);
            buildCount = SetupUmbrellas(build);
            EditorSceneManager.CloseScene(build, true);
            if (active.IsValid()) SceneManager.SetActiveScene(active);
        }
        EditorUtility.DisplayDialog("Umbrella interactions",
            $"Active '{active.path}': {activeCount} umbrella(s); Build scene: {buildCount}. Names: {string.Join(", ", FindUmbrellaRigs(active).Select(t => t.name))}. In desktop Play Mode aim at an umbrella and press G to close it or right-click to toggle open/closed; in VR select it with the ray/controller.", "OK");
    }

    static int SetupUmbrellas(Scene scene)
    {
        var rigs = FindUmbrellaRigs(scene);
        int configured = 0;
        foreach (var rig in rigs)
            if (SetupUmbrella(rig)) configured++;
        if (configured > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        return configured;
    }

    static System.Collections.Generic.List<Transform> FindUmbrellaRigs(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return new System.Collections.Generic.List<Transform>();
        // Restrict this operation to the user's requested hierarchy subtree.
        // Umbrella components elsewhere in the scene are intentionally ignored.
        var root = Resources.FindObjectsOfTypeAll<Transform>()
            .FirstOrDefault(t => t && t.gameObject.scene.IsValid() &&
                t.gameObject.scene.path == scene.path &&
                t.name == "GianChinh_DaSua_Parterre_GheGap_DuGap");
        if (!root) return new System.Collections.Generic.List<Transform>();

        var candidates = root.GetComponentsInChildren<VRScaleFoldInteractable>(true)
            .Where(f => f && System.Text.RegularExpressions.Regex.IsMatch(
                f.name, @"^Umbrella[1-5]_OpenClose_Rig(?: \(\d+\))?$"))
            .GroupBy(f => System.Text.RegularExpressions.Regex.Replace(f.name, @" \(\d+\)$", ""))
            .Select(group => group.OrderBy(f => f.name.EndsWith(")") ? 1 : 0).First())
            .Select(f => f.transform)
            .ToList();
        return candidates;
    }

    static bool SetupUmbrella(Transform rig)
    {
        var existingFold = rig.GetComponent<VRScaleFoldInteractable>();
        if (existingFold && existingFold.FoldTarget)
        {
            var existingInteractable = existingFold.Interactable ?? rig.GetComponent<XRSimpleInteractable>();
            if (!existingInteractable) existingInteractable = Undo.AddComponent<XRSimpleInteractable>(rig.gameObject);
            var existingCollider = rig.GetComponent<BoxCollider>();
            if (!existingCollider) existingCollider = Undo.AddComponent<BoxCollider>(rig.gameObject);
            var existingRenderers = rig.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (existingRenderers.Length > 0)
            {
                var worldBounds = existingRenderers[0].bounds;
                foreach (var renderer in existingRenderers.Skip(1)) worldBounds.Encapsulate(renderer.bounds);
                var localBounds = new Bounds(rig.InverseTransformPoint(worldBounds.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? worldBounds.min.x : worldBounds.max.x,
                        (i & 2) == 0 ? worldBounds.min.y : worldBounds.max.y,
                        (i & 4) == 0 ? worldBounds.min.z : worldBounds.max.z);
                    localBounds.Encapsulate(rig.InverseTransformPoint(corner));
                }
                existingCollider.center = localBounds.center;
                existingCollider.size = Vector3.Max(localBounds.size * 1.05f, new Vector3(.1f, .1f, .1f));
            }
            existingCollider.isTrigger = false;
            var serialized = new SerializedObject(existingInteractable);
            var colliderList = serialized.FindProperty("m_Colliders");
            if (colliderList != null && colliderList.isArray)
            {
                colliderList.arraySize = 1;
                colliderList.GetArrayElementAtIndex(0).objectReferenceValue = existingCollider;
                serialized.ApplyModifiedProperties();
            }
            existingFold.Configure(existingInteractable, existingFold.FoldTarget, new Vector3(0.1f, 0.1f, 1f), 0.7f);
            EditorUtility.SetDirty(rig.gameObject);
            return true;
        }
        string prefix = rig.name;
        int duplicateSuffix = prefix.IndexOf(" (", System.StringComparison.Ordinal);
        if (duplicateSuffix >= 0) prefix = prefix.Substring(0, duplicateSuffix);
        prefix = prefix.Replace("_OpenClose_Rig", "");
        var canopy = rig.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == prefix + "_Canopy");
        if (!canopy) return false;

        var pivot = rig.Find("VR_Fold_Pivot");
        if (!pivot)
        {
            var pivotObject = new GameObject("VR_Fold_Pivot");
            Undo.RegisterCreatedObjectUndo(pivotObject, "Create umbrella fold pivot");
            pivot = pivotObject.transform;
            pivot.SetParent(rig, false);
        }

        bool IsFoldPart(Transform t) => t != pivot &&
            (t.name == prefix + "_Canopy" || t.name.StartsWith(prefix + "_Rib"));
        var parts = rig.GetComponentsInChildren<Transform>(true)
            .Where(IsFoldPart)
            .Where(t =>
            {
                for (var ancestor = t.parent; ancestor && ancestor != rig; ancestor = ancestor.parent)
                    if (IsFoldPart(ancestor)) return false;
                return true;
            })
            .ToArray();

        // Older setup versions could leave an existing, empty pivot in place,
        // making only the umbrella that already had its parts parented appear to work.
        // Detach with world transforms preserved, reset the pivot, then group all
        // canopy and rib roots under it consistently.
        foreach (var part in parts)
            if (part.parent != rig)
                Undo.SetTransformParent(part, rig, "Rebuild umbrella fold group");
        pivot.SetParent(rig, false);
        pivot.position = canopy.position;
        pivot.rotation = rig.rotation;
        pivot.localScale = Vector3.one;
        foreach (var part in parts)
            Undo.SetTransformParent(part, pivot, "Group umbrella canopy and ribs");
        if (pivot.childCount == 0) return false;

        var interactable = rig.GetComponent<XRSimpleInteractable>();
        if (!interactable) interactable = Undo.AddComponent<XRSimpleInteractable>(rig.gameObject);
        var collider = rig.GetComponent<BoxCollider>();
        if (!collider) collider = Undo.AddComponent<BoxCollider>(rig.gameObject);
        var renderers = rig.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            var localBounds = new Bounds(rig.InverseTransformPoint(bounds.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                localBounds.Encapsulate(rig.InverseTransformPoint(corner));
            }
            collider.center = localBounds.center;
            collider.size = Vector3.Max(localBounds.size * 1.05f, new Vector3(0.1f, 0.1f, 0.1f));
        }
        collider.isTrigger = false;

        var serializedInteractable = new SerializedObject(interactable);
        var colliders = serializedInteractable.FindProperty("m_Colliders");
        if (colliders != null && colliders.isArray)
        {
            colliders.arraySize = 1;
            colliders.GetArrayElementAtIndex(0).objectReferenceValue = collider;
            serializedInteractable.ApplyModifiedProperties();
        }

        var fold = rig.GetComponent<VRScaleFoldInteractable>();
        if (!fold) fold = Undo.AddComponent<VRScaleFoldInteractable>(rig.gameObject);
        fold.Configure(interactable, pivot, new Vector3(0.1f, 0.1f, 1f), 0.7f);
        EditorUtility.SetDirty(rig.gameObject);
        return true;
    }
}
*/
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class DesktopRoomInteractionSetup
{
    const string UmbrellaSetupKey = "ModernRoom.UmbrellaFoldSetup.v2";

    static DesktopRoomInteractionSetup()
    {
        EditorApplication.delayCall += AutoSetupUmbrellasOnce;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += AutoSetupUmbrellasOnce;
    }

    static bool CanEditScene()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode) return true;

        Debug.LogWarning("Hãy thoát Play Mode trước khi chạy lệnh thiết lập Scene.");
        return false;
    }

    static void AutoSetupUmbrellasOnce()
    {
        if (!CanEditScene()) return;
        if (EditorPrefs.GetBool(UmbrellaSetupKey, false)) return;
        var active = SceneManager.GetActiveScene();
        int activeCount = SetupUmbrellas(active);
        int buildCount = 0;
        const string buildScenePath = "Assets/Scenes/Nhóm 4.unity";
        if (active.path != buildScenePath)
        {
            var build = EditorSceneManager.OpenScene(buildScenePath, OpenSceneMode.Additive);
            buildCount = SetupUmbrellas(build);
            EditorSceneManager.CloseScene(build, true);
            if (active.IsValid()) SceneManager.SetActiveScene(active);
        }
        if (activeCount + buildCount > 0)
            EditorPrefs.SetBool(UmbrellaSetupKey, true);
    }

    [MenuItem("Tools/Room Interactions/Enable Desktop G and Right Click")]
    static void EnableDesktopInteractions()
    {
        if (!CanEditScene()) return;
        var scene = SceneManager.GetActiveScene();
        bool activeConfigured = SetupScene(scene);
        bool buildConfigured = false;
        const string buildScenePath = "Assets/Scenes/Nhóm 4.unity";
        if (scene.path != buildScenePath)
        {
            var buildScene = EditorSceneManager.OpenScene(buildScenePath, OpenSceneMode.Additive);
            buildConfigured = SetupScene(buildScene);
            EditorSceneManager.CloseScene(buildScene, true);
            if (scene.IsValid()) SceneManager.SetActiveScene(scene);
        }
        Selection.activeGameObject = Camera.main ? Camera.main.gameObject : null;
        EditorUtility.DisplayDialog("Desktop room interactions",
            $"Active scene configured: {activeConfigured}. Build scene configured: {buildConfigured}. Both scenes are saved. Aim at an umbrella and press G to close it; right-click to toggle it open/closed. Press G on a Rigidbody object to pick up or drop it.", "OK");
    }

    static bool SetupScene(Scene scene)
    {
        Camera camera = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            camera = root.GetComponentInChildren<Camera>(true);
            if (camera && camera.CompareTag("MainCamera")) break;
            if (camera) camera = null;
        }

        if (!camera)
        {
            return false;
        }

        if (!camera.GetComponent<DesktopRoomInteraction>())
            Undo.AddComponent<DesktopRoomInteraction>(camera.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }

    [MenuItem("Tools/Room Interactions/Setup Umbrella Open Close")]
    static void SetupUmbrellaInteractions()
    {
        if (!CanEditScene()) return;
        var active = SceneManager.GetActiveScene();
        int activeCount = SetupUmbrellas(active);
        int buildCount = 0;
        const string buildScenePath = "Assets/Scenes/Nhóm 4.unity";
        if (active.path != buildScenePath)
        {
            var build = EditorSceneManager.OpenScene(buildScenePath, OpenSceneMode.Additive);
            buildCount = SetupUmbrellas(build);
            EditorSceneManager.CloseScene(build, true);
            if (active.IsValid()) SceneManager.SetActiveScene(active);
        }
        EditorUtility.DisplayDialog("Umbrella interactions",
            $"Active '{active.path}': {activeCount} umbrella(s); Build scene: {buildCount}. Names: {string.Join(", ", FindUmbrellaRigs(active).Select(t => t.name))}. In desktop Play Mode aim at an umbrella and press G to close it or right-click to toggle open/closed; in VR select it with the ray/controller.", "OK");
    }

    static int SetupUmbrellas(Scene scene)
    {
        if (!CanEditScene()) return 0;
        var rigs = FindUmbrellaRigs(scene);
        int configured = 0;
        foreach (var rig in rigs)
            if (SetupUmbrella(rig)) configured++;
        if (configured > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        return configured;
    }

    static System.Collections.Generic.List<Transform> FindUmbrellaRigs(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return new System.Collections.Generic.List<Transform>();
        // Restrict this operation to the user's requested hierarchy subtree.
        // Umbrella components elsewhere in the scene are intentionally ignored.
        var root = Resources.FindObjectsOfTypeAll<Transform>()
            .FirstOrDefault(t => t && t.gameObject.scene.IsValid() &&
                t.gameObject.scene.path == scene.path &&
                t.name == "GianChinh_DaSua_Parterre_GheGap_DuGap");
        if (!root) return new System.Collections.Generic.List<Transform>();

        var candidates = root.GetComponentsInChildren<VRScaleFoldInteractable>(true)
            .Where(f => f && System.Text.RegularExpressions.Regex.IsMatch(
                f.name, @"^Umbrella[1-5]_OpenClose_Rig(?: \(\d+\))?$"))
            .GroupBy(f => System.Text.RegularExpressions.Regex.Replace(f.name, @" \(\d+\)$", ""))
            .Select(group => group.OrderBy(f => f.name.EndsWith(")") ? 1 : 0).First())
            .Select(f => f.transform)
            .ToList();
        return candidates;
    }

    static bool SetupUmbrella(Transform rig)
    {
        var existingFold = rig.GetComponent<VRScaleFoldInteractable>();
        if (existingFold && existingFold.FoldTarget)
        {
            var existingInteractable = existingFold.Interactable ?? rig.GetComponent<XRSimpleInteractable>();
            if (!existingInteractable) existingInteractable = Undo.AddComponent<XRSimpleInteractable>(rig.gameObject);
            var existingCollider = rig.GetComponent<BoxCollider>();
            if (!existingCollider) existingCollider = Undo.AddComponent<BoxCollider>(rig.gameObject);
            var existingRenderers = rig.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (existingRenderers.Length > 0)
            {
                var worldBounds = existingRenderers[0].bounds;
                foreach (var renderer in existingRenderers.Skip(1)) worldBounds.Encapsulate(renderer.bounds);
                var localBounds = new Bounds(rig.InverseTransformPoint(worldBounds.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? worldBounds.min.x : worldBounds.max.x,
                        (i & 2) == 0 ? worldBounds.min.y : worldBounds.max.y,
                        (i & 4) == 0 ? worldBounds.min.z : worldBounds.max.z);
                    localBounds.Encapsulate(rig.InverseTransformPoint(corner));
                }
                existingCollider.center = localBounds.center;
                existingCollider.size = Vector3.Max(localBounds.size * 1.05f, new Vector3(.1f, .1f, .1f));
            }
            existingCollider.isTrigger = false;
            var serialized = new SerializedObject(existingInteractable);
            var colliderList = serialized.FindProperty("m_Colliders");
            if (colliderList != null && colliderList.isArray)
            {
                colliderList.arraySize = 1;
                colliderList.GetArrayElementAtIndex(0).objectReferenceValue = existingCollider;
                serialized.ApplyModifiedProperties();
            }
            existingFold.Configure(existingInteractable, existingFold.FoldTarget, new Vector3(0.1f, 0.1f, 1f), 0.7f);
            EditorUtility.SetDirty(rig.gameObject);
            return true;
        }
        string prefix = rig.name;
        int duplicateSuffix = prefix.IndexOf(" (", System.StringComparison.Ordinal);
        if (duplicateSuffix >= 0) prefix = prefix.Substring(0, duplicateSuffix);
        prefix = prefix.Replace("_OpenClose_Rig", "");
        var canopy = rig.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == prefix + "_Canopy");
        if (!canopy) return false;

        var pivot = rig.Find("VR_Fold_Pivot");
        if (!pivot)
        {
            var pivotObject = new GameObject("VR_Fold_Pivot");
            Undo.RegisterCreatedObjectUndo(pivotObject, "Create umbrella fold pivot");
            pivot = pivotObject.transform;
            pivot.SetParent(rig, false);
        }

        bool IsFoldPart(Transform t) => t != pivot &&
            (t.name == prefix + "_Canopy" || t.name.StartsWith(prefix + "_Rib"));
        var parts = rig.GetComponentsInChildren<Transform>(true)
            .Where(IsFoldPart)
            .Where(t =>
            {
                for (var ancestor = t.parent; ancestor && ancestor != rig; ancestor = ancestor.parent)
                    if (IsFoldPart(ancestor)) return false;
                return true;
            })
            .ToArray();

        // Older setup versions could leave an existing, empty pivot in place,
        // making only the umbrella that already had its parts parented appear to work.
        // Detach with world transforms preserved, reset the pivot, then group all
        // canopy and rib roots under it consistently.
        foreach (var part in parts)
            if (part.parent != rig)
                Undo.SetTransformParent(part, rig, "Rebuild umbrella fold group");
        pivot.SetParent(rig, false);
        pivot.position = canopy.position;
        pivot.rotation = rig.rotation;
        pivot.localScale = Vector3.one;
        foreach (var part in parts)
            Undo.SetTransformParent(part, pivot, "Group umbrella canopy and ribs");
        if (pivot.childCount == 0) return false;

        var interactable = rig.GetComponent<XRSimpleInteractable>();
        if (!interactable) interactable = Undo.AddComponent<XRSimpleInteractable>(rig.gameObject);
        var collider = rig.GetComponent<BoxCollider>();
        if (!collider) collider = Undo.AddComponent<BoxCollider>(rig.gameObject);
        var renderers = rig.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            var localBounds = new Bounds(rig.InverseTransformPoint(bounds.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                localBounds.Encapsulate(rig.InverseTransformPoint(corner));
            }
            collider.center = localBounds.center;
            collider.size = Vector3.Max(localBounds.size * 1.05f, new Vector3(0.1f, 0.1f, 0.1f));
        }
        collider.isTrigger = false;

        var serializedInteractable = new SerializedObject(interactable);
        var colliders = serializedInteractable.FindProperty("m_Colliders");
        if (colliders != null && colliders.isArray)
        {
            colliders.arraySize = 1;
            colliders.GetArrayElementAtIndex(0).objectReferenceValue = collider;
            serializedInteractable.ApplyModifiedProperties();
        }

        var fold = rig.GetComponent<VRScaleFoldInteractable>();
        if (!fold) fold = Undo.AddComponent<VRScaleFoldInteractable>(rig.gameObject);
        fold.Configure(interactable, pivot, new Vector3(0.1f, 0.1f, 1f), 0.7f);
        EditorUtility.SetDirty(rig.gameObject);
        return true;
    }
}



