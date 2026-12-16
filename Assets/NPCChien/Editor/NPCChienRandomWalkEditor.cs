#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

[CustomEditor(typeof(NPCChienRandomWalk))]
public sealed class NPCChienRandomWalkEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Chỉ các object trong Walkable Ground Roots được đi bộ. Bật Return To Start After Each Trip để NPC quay về vị trí ban đầu sau mỗi lượt. Bake lại sau khi sửa GravelGround hoặc vật cản. Không tạo NavMesh links.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            if (GUILayout.Button("Bake Map For This NPC"))
                Bake((NPCChienRandomWalk)target);
    }

    static Bounds TransformBounds(Matrix4x4 m, Bounds b)
    {
        Vector3 x = m.MultiplyVector(new Vector3(b.extents.x, 0, 0));
        Vector3 y = m.MultiplyVector(new Vector3(0, b.extents.y, 0));
        Vector3 z = m.MultiplyVector(new Vector3(0, 0, b.extents.z));
        Vector3 extents = new Vector3(
            Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
            Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
            Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        return new Bounds(m.MultiplyPoint3x4(b.center), extents * 2);
    }

    public static void Bake(NPCChienRandomWalk walker)
    {
        if (walker.walkableGroundRoots == null || !walker.walkableGroundRoots.Any(t => t))
            throw new InvalidOperationException("Chọn GravelGround trong Walkable Ground Roots trước.");
        var scene = walker.gameObject.scene;
        var markups = new List<NavMeshBuildMarkup>();
        foreach (var ground in walker.walkableGroundRoots.Where(t => t))
        {
            if (ground.gameObject.scene != scene)
                throw new InvalidOperationException("Ground phải nằm trong cùng scene với NPC.");
            markups.Add(new NavMeshBuildMarkup
            {
                root = ground, applyToChildren = true, overrideArea = true, area = 0,
                overrideGenerateLinks = true, generateLinks = false
            });
        }

        foreach (var animator in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (animator.gameObject.scene == scene)
                markups.Add(new NavMeshBuildMarkup
                {
                    root = animator.transform, applyToChildren = true, ignoreFromBuild = true
                });

        var sources = new List<NavMeshBuildSource>();
        foreach (var root in scene.GetRootGameObjects())
        {
            if (!root.activeInHierarchy) continue;
            var local = new List<NavMeshBuildSource>();
            // Everything else is an obstacle, not a floor. The GravelGround markup alone is Walkable.
            NavMeshBuilder.CollectSources(root.transform, ~0, NavMeshCollectGeometry.RenderMeshes,
                1, false, markups, false, local);
            sources.AddRange(local);
        }
        if (sources.Count == 0)
            throw new InvalidOperationException("Không tìm được hình học của mặt đất.");

        Bounds bounds = new Bounds();
        bool hasBounds = false;
        foreach (var source in sources)
        {
            Bounds b;
            if (source.sourceObject is Mesh mesh)
                b = TransformBounds(source.transform, mesh.bounds);
            else if (source.sourceObject is TerrainData terrain)
                b = TransformBounds(source.transform, terrain.bounds);
            else
                b = TransformBounds(source.transform, new Bounds(Vector3.zero, source.size));
            if (!hasBounds) { bounds = b; hasBounds = true; } else bounds.Encapsulate(b);
        }
        bounds.Expand(2f);

        var agent = walker.GetComponent<NavMeshAgent>();
        var settings = NavMesh.GetSettingsByID(agent.agentTypeID);
        if (settings.agentTypeID < 0)
            settings = NavMesh.GetSettingsByIndex(0);
        settings.agentRadius = walker.radius;
        settings.agentHeight = walker.height;
        settings.agentClimb = .25f;
        settings.agentSlope = 40f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = .08f;
        settings.overrideTileSize = true;
        settings.tileSize = 128;

        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (!data)
            throw new InvalidOperationException("Không tạo được NavMesh từ GravelGround.");
        data.name = "Chien - GravelGround walkable map";

        var handle = NavMesh.AddNavMeshData(data, Vector3.zero, Quaternion.identity);
        string report;
        try
        {
            var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = 1 };
            if (!NavMesh.SamplePosition(walker.transform.position, out var start, .8f, filter)
                || Vector2.Distance(new Vector2(start.position.x, start.position.z),
                    new Vector2(walker.transform.position.x, walker.transform.position.z)) > .4f)
                throw new InvalidOperationException("NPC Chiến chưa đứng trên GravelGround đi được. Chưa thay vị trí NPC.");

            walker.rootHeightOffset = walker.transform.position.y - start.position.y;
            var triangulation = NavMesh.CalculateTriangulation();
            var random = new System.Random(43217);
            var path = new NavMeshPath();
            int reachable = 0;
            for (int i = 0; i < 160 && triangulation.indices.Length >= 3; i++)
            {
                int t = random.Next(triangulation.indices.Length / 3) * 3;
                Vector3 a = triangulation.vertices[triangulation.indices[t]];
                Vector3 b = triangulation.vertices[triangulation.indices[t + 1]];
                Vector3 c = triangulation.vertices[triangulation.indices[t + 2]];
                Vector3 candidate = (a + b + c) / 3;
                if (NavMesh.CalculatePath(start.position, candidate, filter, path)
                    && path.status == NavMeshPathStatus.PathComplete)
                    reachable++;
            }
            if (reachable == 0)
                throw new InvalidOperationException("Không có đường đi nối với vị trí NPC.");
            report = "Sources: " + sources.Count + "; triangles: " + triangulation.indices.Length / 3
                + "; complete reachable routes in 160 checks: " + reachable
                + "; start: " + start.position
                + "; only ground: " + string.Join(", ", walker.walkableGroundRoots.Select(t => t.name));
        }
        catch { Object.DestroyImmediate(data); throw; }
        finally { if (handle.valid) handle.Remove(); }

        const string folder = "Assets/NPCChien/Navigation";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        const string file = folder + "/Chien_GravelGround_NavMesh.asset";
        var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(file);
        if (existing)
        {
            EditorUtility.CopySerialized(data, existing);
            Object.DestroyImmediate(data);
            EditorUtility.SetDirty(existing);
            data = existing;
        }
        else AssetDatabase.CreateAsset(data, file);

        Undo.RecordObject(walker, "NPC Chien ground navigation");
        walker.mapNavMesh = data;
        walker.bakedAgentTypeID = settings.agentTypeID;
        agent.enabled = false; // The script loads its private map before enabling the agent at runtime.
        EditorUtility.SetDirty(walker);
        PrefabUtility.RecordPrefabInstancePropertyModifications(walker);
        PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
        AssetDatabase.SaveAssetIfDirty(data);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log(report, walker);
        File.WriteAllText("Assets/NPCChien/Navigation/Bake-check.txt", report);
    }
}
#endif
