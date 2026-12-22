using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds three graybox scenes that follow the supplied floor-plan reference.</summary>
public static class BuildFloorMapBlockouts
{
    private const string OutputFolder = "Assets/Game/Scenes/Map Blockout";
    private const string FloorPath = "Assets/Game/Resources/Blockout/Floor 1x1.prefab";
    private const string WallPath = "Assets/Game/Resources/Blockout/Wall 1x3.prefab";
    private const string StairPath = "Assets/Game/Resources/Blockout/Stairs 1.5x2.prefab";

    private static GameObject floorPrefab;
    private static GameObject wallPrefab;
    private static GameObject stairPrefab;
    private static Transform levelRoot;
    private static Transform activeGroup;

    [MenuItem("Tools/Blockout/Build Three Floor Maps")]
    public static void BuildAll()
    {
        if (!LoadPrefabs()) return;

        System.IO.Directory.CreateDirectory(OutputFolder);
        BuildFirstFloor();
        BuildSecondFloor();
        BuildBasement();
        AssetDatabase.Refresh();
        Debug.Log("Created the first floor, second floor, and basement map blockout scenes.");
    }

    [MenuItem("Tools/Blockout/Rebuild Basement from Plan")]
    public static void RebuildBasementOnly()
    {
        if (!LoadPrefabs()) return;
        System.IO.Directory.CreateDirectory(OutputFolder);
        var basementPath = OutputFolder + "/Basement Blockout.unity";
        Scene basementScene = default;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded && scene.path == basementPath)
            {
                basementScene = scene;
                break;
            }
        }

        bool replaceLoadedScene = basementScene.IsValid() && basementScene.isLoaded;
        if (replaceLoadedScene)
        {
            EditorSceneManager.SetActiveScene(basementScene);
        }
        else
        {
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid() && string.IsNullOrEmpty(activeScene.path) && activeScene.rootCount == 0)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                replaceLoadedScene = true;
            }
        }

        BuildBasement(replaceLoadedScene);
        AssetDatabase.Refresh();
        Debug.Log("Rebuilt only the Basement Blockout scene from the floor-plan reference.");
    }

    private static bool LoadPrefabs()
    {
        floorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FloorPath);
        wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WallPath);
        stairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StairPath);
        if (floorPrefab != null && wallPrefab != null && stairPrefab != null) return true;
        Debug.LogError("Floor map blockout prefabs could not be loaded. Check the Blockout resource paths.");
        return false;
    }

    private static void BeginLevel(string levelName)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SetActiveScene(scene);
        var root = new GameObject("Blockout - " + levelName);
        levelRoot = root.transform;
        activeGroup = levelRoot;
        CreateSceneCameraAndLight();
    }

    private static void FinishLevel(string fileName)
    {
        var scene = SceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene, OutputFolder + "/" + fileName + ".unity");
        EditorSceneManager.CloseScene(scene, true);
        levelRoot = null;
        activeGroup = null;
    }

    private static void CreateSceneCameraAndLight()
    {
        var cameraObject = new GameObject("Blockout Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0, 12, -14);
        cameraObject.transform.rotation = Quaternion.Euler(35, 0, 0);
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 55;
        cameraObject.AddComponent<AudioListener>();

        var lightObject = new GameObject("Blockout Directional Light");
        lightObject.transform.rotation = Quaternion.Euler(50, -30, 0);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
    }

    // Tile ranges are inclusive and centered on integer world coordinates.
    private static void Floors(int xMin, int xMax, int zMin, int zMax, string roomName)
    {
        var room = new GameObject("Room - " + roomName);
        room.transform.SetParent(levelRoot, false);
        activeGroup = room.transform;
        for (int x = xMin; x <= xMax; x++)
        for (int z = zMin; z <= zMax; z++)
            Spawn(floorPrefab, new Vector3(x, 0, z), Quaternion.identity, "Floor tile");

        var labelObject = new GameObject("Label - " + roomName);
        labelObject.transform.SetParent(room.transform, false);
        labelObject.transform.SetPositionAndRotation(
            new Vector3((xMin + xMax) * 0.5f, 0.12f, (zMin + zMax) * 0.5f),
            Quaternion.Euler(-90, 0, 0));
        var label = labelObject.AddComponent<TextMesh>();
        label.text = roomName;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 48;
        label.characterSize = 0.09f;
        label.color = new Color(0.12f, 0.12f, 0.12f);
        activeGroup = levelRoot;
    }

    // A wall prefab is one metre long and 3.2 metres tall. Wall centers are integer aligned.
    private static void HorizontalWall(int xMin, int xMax, float z, params int[] doorGaps)
    {
        var gaps = new HashSet<int>(doorGaps);
        for (int x = xMin; x <= xMax; x++)
            if (!gaps.Contains(x)) Spawn(wallPrefab, new Vector3(x, 1.6f, z), Quaternion.identity, "Wall");
    }

    private static void VerticalWall(float x, int zMin, int zMax, params int[] doorGaps)
    {
        var gaps = new HashSet<int>(doorGaps);
        for (int z = zMin; z <= zMax; z++)
            if (!gaps.Contains(z)) Spawn(wallPrefab, new Vector3(x, 1.6f, z), Quaternion.Euler(0, 90, 0), "Wall");
    }

    private static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, string label)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = label + " - " + activeGroup.childCount.ToString("000");
        instance.transform.SetParent(activeGroup, true);
        instance.transform.SetPositionAndRotation(position, rotation);
        return instance;
    }

    private static void Stairs(Vector3 position, float yaw)
    {
        Spawn(stairPrefab, position, Quaternion.Euler(0, yaw, 0), "Stair connection");
    }

    private static void BuildFirstFloor()
    {
        BeginLevel("1st Floor");
        Floors(-6, -4, 0, 2, "Stair Landing");
        Floors(-3, -1, -1, 2, "Hall");
        Floors(0, 4, 0, 3, "Living Room");
        Floors(-3, 0, -4, -2, "Kitchen");
        Floors(1, 4, -4, -1, "Dining Room");

        HorizontalWall(-3, 4, 3.5f);
        HorizontalWall(-3, 4, -4.5f);
        VerticalWall(-3.5f, -1, 2);
        VerticalWall(4.5f, -4, 3);
        VerticalWall(-6.5f, 0, 2);
        HorizontalWall(-6, -4, -0.5f);
        HorizontalWall(-6, -4, 2.5f);

        VerticalWall(-0.5f, 0, 2, 1); // hall to living room
        VerticalWall(0.5f, -4, -2, -3); // kitchen to dining room
        HorizontalWall(-3, -1, -1.5f, -2); // hall to kitchen
        HorizontalWall(0, 4, -0.5f, 2); // living room to dining room
        Stairs(new Vector3(-5, 0.75f, 1), 90);
        FinishLevel("1st Floor Blockout");
    }

    private static void BuildSecondFloor()
    {
        BeginLevel("2nd Floor");
        Floors(-4, -2, 1, 3, "Bathroom");
        Floors(-1, 0, 0, 2, "Hall");
        Floors(1, 4, 0, 3, "Master Bedroom");
        Floors(1, 4, -3, -1, "Kid Bedroom");
        Floors(-4, -2, -2, 0, "Stair Landing");

        HorizontalWall(-4, 4, 3.5f);
        HorizontalWall(-4, 4, -3.5f);
        VerticalWall(-4.5f, -2, 3);
        VerticalWall(4.5f, -3, 3);
        HorizontalWall(-4, -2, -2.5f);
        HorizontalWall(-4, -2, 0.5f, -3); // bathroom to hall route
        VerticalWall(-1.5f, 0, 2, 1);
        VerticalWall(0.5f, 0, 3, 1); // hall to master bedroom
        HorizontalWall(1, 4, -0.5f, 2); // master to kid bedroom
        Stairs(new Vector3(-3, 0.75f, -1), 0);
        FinishLevel("2nd Floor Blockout");
    }

    private static void BuildBasement(bool replaceLoadedScene = false)
    {
        if (replaceLoadedScene)
        {
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.SetActiveScene(scene);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Blockout - Basement" ||
                    root.name == "Blockout Camera" ||
                    root.name == "Blockout Directional Light")
                    Object.DestroyImmediate(root);
            }

            levelRoot = new GameObject("Blockout - Basement").transform;
            activeGroup = levelRoot;
            CreateSceneCameraAndLight();
        }
        else
        {
            BeginLevel("Basement");
        }
        Floors(-1, 1, 11, 12, "Stair Landing");
        Floors(-3, 2, 7, 10, "Storage Room");
        Floors(3, 5, 7, 8, "East Passage");
        Floors(4, 5, 4, 6, "East Passage");
        Floors(0, 5, 4, 5, "Upper Cross Passage");

        Floors(-5, -2, 0, 2, "Prison Cell 2");
        Floors(2, 5, 0, 2, "Prison Cell 1");
        Floors(-5, -2, -3, -1, "Prison Cell 3");
        Floors(2, 5, -3, -1, "Prison Cell 4");
        Floors(-1, 1, -3, 3, "Central Prison Passage");

        Floors(-1, 1, -6, -4, "South Passage");
        Floors(0, 4, -7, -6, "East Turn");
        Floors(4, 5, -9, -7, "South East Passage");
        Floors(-5, 5, -10, -9, "Lower Ritual Hall");
        Floors(-1, 1, -13, -11, "Altar Connector");
        Floors(-5, -2, -13, -11, "Altar");
        Floors(2, 5, -13, -11, "Cooking Room");

        // Entry and storage perimeter, with a one metre opening from storage into the passage.
        HorizontalWall(-3, 2, 10.5f, -1, 0, 1);
        VerticalWall(-3.5f, 7, 10);
        VerticalWall(2.5f, 7, 10, 8);
        HorizontalWall(-3, 2, 6.5f);
        Stairs(new Vector3(0, 0.75f, 11), 90);

        // The winding connector leaves storage to the east, turns south, then returns west.
        HorizontalWall(3, 5, 8.5f);
        VerticalWall(5.5f, 4, 8);
        HorizontalWall(3, 5, 3.5f);
        VerticalWall(-0.5f, 4, 5);
        VerticalWall(5.5f, 4, 5);

        // Four cells arranged as two pairs around the central passage.
        HorizontalWall(-5, -2, 2.5f);
        HorizontalWall(2, 5, 2.5f);
        HorizontalWall(-5, -2, -0.5f);
        HorizontalWall(2, 5, -0.5f);
        HorizontalWall(-5, -2, -3.5f);
        HorizontalWall(2, 5, -3.5f);
        VerticalWall(-5.5f, -3, 2);
        VerticalWall(5.5f, -3, 2);
        VerticalWall(-1.5f, -3, 2, 1, -2);
        VerticalWall(1.5f, -3, 2, 1, -2);

        // Long south leg, east bend, and the final hall connecting altar and cooking room.
        VerticalWall(-1.5f, -6, -4);
        VerticalWall(1.5f, -6, -4, -6);
        HorizontalWall(0, 4, -7.5f);
        VerticalWall(3.5f, -7, -6, -7);
        VerticalWall(5.5f, -9, -7);
        HorizontalWall(-5, 5, -8.5f, 5);
        HorizontalWall(-5, -2, -10.5f, -3);
        HorizontalWall(2, 5, -10.5f, 3);
        VerticalWall(-5.5f, -13, -11);
        VerticalWall(5.5f, -13, -11);
        VerticalWall(-1.5f, -13, -11, -12);
        VerticalWall(1.5f, -13, -11, -12);
        HorizontalWall(-5, -2, -13.5f);
        HorizontalWall(2, 5, -13.5f);
        if (replaceLoadedScene)
        {
            var scene = SceneManager.GetActiveScene();
            if (!EditorSceneManager.SaveScene(scene, OutputFolder + "/Basement Blockout.unity"))
                Debug.LogError("Could not save the rebuilt basement scene.");
            levelRoot = null;
            activeGroup = null;
        }
        else
        {
            FinishLevel("Basement Blockout");
        }
    }
}
