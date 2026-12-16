using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class NpcReturnPatrolSetup
{
    const string AvatarModelPath = "Assets/npc_casual_set_00/Mesh/npc_hmn_01m.fbx";
    const string ControllerPath = "Assets/trà/models/Animator Controller npc.controller";
    const string WalkPath = "Assets/npc_Dat/Catwalk Walk Forward 03.fbx";
    const string TurnPath = "Assets/npc_Dat/Catwalk Walk Stop Twist R.fbx";
    const string IdlePath = "Assets/trà/models/idle.anim";

    [MenuItem("Tools/Room Interactions/Setup White NPC Return Patrol")]
    static void SetupBothScenes()
    {
        var active = SceneManager.GetActiveScene();
        int activeCount = SetupScene(active);
        int buildCount = 0;
        const string buildScenePath = "Assets/Scenes/Nhóm 4.unity";
        if (active.path != buildScenePath)
        {
            var build = EditorSceneManager.OpenScene(buildScenePath, OpenSceneMode.Additive);
            buildCount = SetupScene(build);
            EditorSceneManager.CloseScene(build, true);
            if (active.IsValid()) SceneManager.SetActiveScene(active);
        }
        EditorUtility.DisplayDialog("White NPC return patrol",
            $"Active scene: {activeCount} NPC configured. Build scene: {buildCount}. The white NPC walks to a reachable spot, pauses/turns, returns home, and repeats.", "OK");
    }

    static int SetupScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return 0;
        var avatar = AssetDatabase.LoadAllAssetsAtPath(AvatarModelPath).OfType<Avatar>().FirstOrDefault();
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (avatar)
        {
            ConfigureHumanoidImporter(WalkPath, avatar, true);
            ConfigureHumanoidImporter(TurnPath, avatar, false);
        }
        var walk = FindClip(WalkPath, "Catwalk Walk Forward 03");
        var turn = FindClip(TurnPath, "Catwalk Walk Stop Twist R");
        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdlePath);
        if (!avatar || !controller || !walk || !turn || !idle)
        {
            EditorUtility.DisplayDialog("NPC animation assets missing",
                $"Avatar: {avatar}; controller: {controller}; walk: {walk}; turn: {turn}; idle: {idle}", "OK");
            return 0;
        }

        var selectedWalker = Selection.activeGameObject
            ? Selection.activeGameObject.GetComponent<NPCChienRandomWalk>()
            : null;
        var candidates = Resources.FindObjectsOfTypeAll<NPCChienRandomWalk>()
            .Where(w => w && w.gameObject.scene.IsValid() && w.gameObject.scene.path == scene.path)
            .ToArray();
        var walker = selectedWalker && selectedWalker.gameObject.scene.path == scene.path
            ? selectedWalker
            : candidates.FirstOrDefault(w => w.gameObject.name.IndexOf("Dat", System.StringComparison.OrdinalIgnoreCase) >= 0);
        if (!walker && candidates.Length > 0)
        {
            Vector3 referencePosition = Selection.activeTransform ? Selection.activeTransform.position : candidates[0].transform.position;
            walker = candidates.OrderBy(w => (w.transform.position - referencePosition).sqrMagnitude).First();
        }
        if (!walker)
        {
            Debug.LogError($"Could not find NPCChienRandomWalk on npc_Dat in {scene.path}");
            return 0;
        }

        var animator = walker.GetComponent<Animator>() ?? walker.GetComponentInChildren<Animator>();
        if (!animator) animator = Undo.AddComponent<Animator>(walker.gameObject);
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        Undo.RecordObject(walker, "Set white NPC return patrol");
        walker.returnToStartAfterEachTrip = true;
        walker.turnAnimationSeconds = .8f;
        walker.speed = 1f;
        walker.minimumTripDistance = 2f;
        walker.pauseSeconds = new Vector2(1f, 1.5f);
        walker.walkClip = walk;
        walker.turnClip = turn;
        walker.idleClip = idle;
        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(walker);
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        PrefabUtility.RecordPrefabInstancePropertyModifications(walker);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Configured return patrol for {walker.name} at {walker.transform.position} in {scene.path}", walker);
        return 1;
    }

    static AnimationClip FindClip(string path, string nameFragment)
    {
        string fileName = System.IO.Path.GetFileName(path);
        string[] candidates = {
            path,
            "Assets/FBX CONVERT/" + fileName,
            "Assets/VRD_Interaction_Kit/Animations/" + fileName
        };
        foreach (var candidatePath in candidates.Distinct())
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(candidatePath).OfType<AnimationClip>()
                .Where(clip => clip && !clip.name.StartsWith("__preview__"))
                .ToArray();
            var match = clips.FirstOrDefault(clip => clip.name.Contains(nameFragment));
            if (match) return match;
            if (clips.Length > 0) return clips[0];
        }
        return null;
    }

    static void ConfigureHumanoidImporter(string path, Avatar avatar, bool loop)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!importer) return;
        var clips = importer.clipAnimations.Length > 0
            ? importer.clipAnimations
            : importer.defaultClipAnimations;
        bool changed = importer.animationType != ModelImporterAnimationType.Human ||
            importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther ||
            importer.sourceAvatar != avatar || !importer.importAnimation;
        foreach (var clip in clips)
        {
            if (clip.loopTime == loop) continue;
            clip.loopTime = loop;
            changed = true;
        }
        if (!changed) return;

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.importAnimation = true;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }
}
