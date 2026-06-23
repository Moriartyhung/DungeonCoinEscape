using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class DungeonCoinEscapeMvpBuilder
{
    private const string GeneratedArtFolder = "Assets/Art/Generated";
    private const string OgaDungeonTilesPath = "Assets/Art/CC0/OpenGameArt/DungeonTileset/dungeon_tiles.png";
    private const string KenneyCharactersPath = "Assets/Art/CC0/Kenney/RoguelikeCharacters/roguelikeChar_transparent.png";
    private const string CoinClipPath = "Assets/Audio/CC0/Kenney/RPGAudio/coin_collect.ogg";
    private const string DoorOpenClipPath = "Assets/Audio/CC0/Kenney/RPGAudio/door_open.ogg";
    private const string DamageClipPath = "Assets/Audio/CC0/Kenney/RPGAudio/damage_click.ogg";

    [MenuItem("Dungeon Coin Escape/Build MVP Scene")]
    public static void BuildMvpScene()
    {
        BuildAllLevels();
    }

    [MenuItem("Dungeon Coin Escape/Build All Levels")]
    public static void BuildAllLevels()
    {
        EnsureProjectFolders();

        Sprite floorSprite = CreateFloorSprite();
        Sprite wallSprite = CreateWallSprite();
        Sprite playerSprite = CreatePlayerSprite();
        Sprite coinSprite = CreateCircleSpriteAsset("coin", new Color32(245, 198, 65, 255), new Color32(152, 104, 20, 255));
        Sprite trapSprite = CreateSpikeSpriteAsset();
        Sprite exitSprite = CreateSpriteAsset("exit", new Color32(140, 46, 31, 255), new Color32(55, 24, 18, 255));

        CreatePrefabAssets(playerSprite, coinSprite, trapSprite, exitSprite);

        LevelConfig[] levels = CreateLevelConfigs();
        EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[levels.Length];

        for (int i = 0; i < levels.Length; i++)
        {
            BuildLevelScene(levels[i], floorSprite, wallSprite);
            buildScenes[i] = new EditorBuildSettingsScene(levels[i].ScenePath, true);
        }

        EditorBuildSettings.scenes = buildScenes;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Dungeon Coin Escape levels generated: " + levels.Length + " scenes.");
    }

    private static void BuildLevelScene(LevelConfig config, Sprite floorSprite, Sprite wallSprite)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(config);

        Transform environment = new GameObject("Environment").transform;
        Transform collectibles = new GameObject("Collectibles").transform;
        Transform hazards = new GameObject("Hazards").transform;

        GameObject playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        GameObject coinAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Coin.prefab");
        GameObject trapAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trap.prefab");
        GameObject exitAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ExitDoor.prefab");

        CreateTilemapDungeon(environment, floorSprite, wallSprite, config);
        GameObject player = InstantiatePrefab(playerAsset, config.PlayerStart, null);

        foreach (Vector2 position in config.CoinPositions)
        {
            InstantiatePrefab(coinAsset, position, collectibles);
        }

        foreach (Vector2 position in config.TrapPositions)
        {
            InstantiatePrefab(trapAsset, position, hazards);
        }

        GameObject exit = InstantiatePrefab(exitAsset, config.ExitPosition, null);
        CreateUi(config, out Text coinText, out Text hpText, out Text levelText, out Text messageText, out GameObject endPanel);
        CreateGameManager(config, exit, coinText, hpText, levelText, messageText, endPanel);
        CreateEventSystem();

        Selection.activeGameObject = player;
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), config.ScenePath);
    }

    private static void CreateGameManager(LevelConfig config, GameObject exit, Text coinText, Text hpText, Text levelText, Text messageText, GameObject endPanel)
    {
        GameObject gameManagerObject = new GameObject("GameManager");
        GameManager gameManager = gameManagerObject.AddComponent<GameManager>();
        AudioSource audioSource = gameManagerObject.AddComponent<AudioSource>();
        SerializedObject serializedGameManager = new SerializedObject(gameManager);
        serializedGameManager.FindProperty("maxHp").intValue = config.MaxHp;
        serializedGameManager.FindProperty("requiredCoins").intValue = config.CoinPositions.Length;
        serializedGameManager.FindProperty("levelName").stringValue = config.DisplayName;
        serializedGameManager.FindProperty("exitDoor").objectReferenceValue = exit.GetComponent<ExitDoor>();
        serializedGameManager.FindProperty("coinText").objectReferenceValue = coinText;
        serializedGameManager.FindProperty("hpText").objectReferenceValue = hpText;
        serializedGameManager.FindProperty("levelText").objectReferenceValue = levelText;
        serializedGameManager.FindProperty("messageText").objectReferenceValue = messageText;
        serializedGameManager.FindProperty("endPanel").objectReferenceValue = endPanel;
        serializedGameManager.FindProperty("audioSource").objectReferenceValue = audioSource;
        serializedGameManager.FindProperty("coinClip").objectReferenceValue = LoadAudioClip(CoinClipPath);
        serializedGameManager.FindProperty("damageClip").objectReferenceValue = LoadAudioClip(DamageClipPath);
        serializedGameManager.FindProperty("doorOpenClip").objectReferenceValue = LoadAudioClip(DoorOpenClipPath);
        serializedGameManager.FindProperty("gameEndClip").objectReferenceValue = LoadAudioClip(DoorOpenClipPath);
        serializedGameManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateTilemapDungeon(Transform parent, Sprite floorSprite, Sprite wallSprite, LevelConfig config)
    {
        Tile floorTile = CreateTileAsset("FloorTile", floorSprite, false);
        Tile wallTile = CreateTileAsset("WallTile", wallSprite, true);

        GameObject gridObject = new GameObject("TilemapGrid");
        gridObject.transform.SetParent(parent);
        gridObject.AddComponent<Grid>();

        Tilemap floorMap = CreateTilemap("FloorTilemap", gridObject.transform, 0, false);
        Tilemap wallMap = CreateTilemap("WallTilemap", gridObject.transform, 1, true);
        HashSet<Vector3Int> wallCells = new HashSet<Vector3Int>();

        for (int x = -config.HalfWidth; x <= config.HalfWidth; x++)
        {
            for (int y = -config.HalfHeight; y <= config.HalfHeight; y++)
            {
                floorMap.SetTile(new Vector3Int(x, y, 0), floorTile);
            }
        }

        for (int x = -config.HalfWidth - 1; x <= config.HalfWidth + 1; x++)
        {
            wallCells.Add(new Vector3Int(x, -config.HalfHeight - 1, 0));
            wallCells.Add(new Vector3Int(x, config.HalfHeight + 1, 0));
        }

        for (int y = -config.HalfHeight; y <= config.HalfHeight; y++)
        {
            wallCells.Add(new Vector3Int(-config.HalfWidth - 1, y, 0));
            wallCells.Add(new Vector3Int(config.HalfWidth + 1, y, 0));
        }

        foreach (Vector3Int position in config.WallPositions)
        {
            wallCells.Add(position);
        }

        foreach (Vector3Int position in wallCells)
        {
            wallMap.SetTile(position, wallTile);
        }

        CreateWallBlockers(parent, wallMap, wallCells);
    }

    private static Tilemap CreateTilemap(string name, Transform parent, int sortingOrder, bool addCollision)
    {
        GameObject tilemapObject = new GameObject(name);
        tilemapObject.transform.SetParent(parent);
        Tilemap tilemap = tilemapObject.AddComponent<Tilemap>();
        TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
        renderer.sortingOrder = sortingOrder;

        if (addCollision)
        {
            Rigidbody2D body = tilemapObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            TilemapCollider2D collider = tilemapObject.AddComponent<TilemapCollider2D>();
            collider.usedByComposite = true;
            collider.extrusionFactor = 0.05f;
            CompositeCollider2D composite = tilemapObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }

        return tilemap;
    }

    private static void CreateWallBlockers(Transform parent, Tilemap wallMap, IEnumerable<Vector3Int> wallCells)
    {
        GameObject blockerRoot = new GameObject("WallCollision");
        blockerRoot.transform.SetParent(parent);

        foreach (Vector3Int cell in wallCells)
        {
            GameObject blocker = new GameObject("WallBlocker");
            blocker.transform.SetParent(blockerRoot.transform);
            blocker.transform.position = wallMap.GetCellCenterWorld(cell);
            BoxCollider2D collider = blocker.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
        }
    }

    private static Tile CreateTileAsset(string name, Sprite sprite, bool hasCollider)
    {
        string path = GeneratedArtFolder + "/" + name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }

        tile.sprite = sprite;
        tile.colliderType = hasCollider ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static LevelConfig[] CreateLevelConfigs()
    {
        return new[]
        {
            new LevelConfig(
                "Level 1",
                "Assets/Scenes/DungeonLevel1.unity",
                6,
                4,
                3,
                new Vector2(-5, 0),
                new Vector2(5, 0),
                new[] { new Vector2(-3, 3), new Vector2(1, 3), new Vector2(4, 1), new Vector2(-4, -3), new Vector2(3, -3) },
                new[] { new Vector2(-1, -2), new Vector2(2, 2) },
                new[] { new Vector3Int(-2, 1, 0), new Vector3Int(-1, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(2, -1, 0), new Vector3Int(3, -1, 0), new Vector3Int(-4, -1, 0) }
            ),
            new LevelConfig(
                "Level 2",
                "Assets/Scenes/DungeonLevel2.unity",
                7,
                4,
                3,
                new Vector2(-6, -3),
                new Vector2(6, 3),
                new[] { new Vector2(-5, 2), new Vector2(-2, 3), new Vector2(1, 0), new Vector2(3, -3), new Vector2(5, 1), new Vector2(0, -3) },
                new[] { new Vector2(-3, -1), new Vector2(2, 2), new Vector2(4, -1) },
                new[] { new Vector3Int(-4, -2, 0), new Vector3Int(-3, -2, 0), new Vector3Int(-2, -2, 0), new Vector3Int(0, 2, 0), new Vector3Int(1, 2, 0), new Vector3Int(2, 2, 0), new Vector3Int(3, 0, 0) }
            ),
            new LevelConfig(
                "Level 3",
                "Assets/Scenes/DungeonLevel3.unity",
                7,
                5,
                3,
                new Vector2(0, -4),
                new Vector2(0, 4),
                new[] { new Vector2(-6, 4), new Vector2(-4, -1), new Vector2(-1, 2), new Vector2(2, -2), new Vector2(4, 2), new Vector2(6, -4), new Vector2(0, 0) },
                new[] { new Vector2(-2, -3), new Vector2(2, 3), new Vector2(5, 0), new Vector2(-5, 0) },
                new[] { new Vector3Int(-1, -1, 0), new Vector3Int(0, -1, 0), new Vector3Int(1, -1, 0), new Vector3Int(-3, 1, 0), new Vector3Int(-3, 2, 0), new Vector3Int(3, -2, 0), new Vector3Int(3, -1, 0) }
            ),
            new LevelConfig(
                "Level 4",
                "Assets/Scenes/DungeonLevel4.unity",
                8,
                5,
                4,
                new Vector2(-7, 4),
                new Vector2(7, -4),
                new[] { new Vector2(-6, -4), new Vector2(-5, 1), new Vector2(-2, 4), new Vector2(1, -3), new Vector2(3, 3), new Vector2(5, -1), new Vector2(6, 4), new Vector2(0, 1) },
                new[] { new Vector2(-4, 3), new Vector2(-1, -1), new Vector2(2, 2), new Vector2(4, -3), new Vector2(6, 0) },
                new[] { new Vector3Int(-5, 3, 0), new Vector3Int(-4, 3, 0), new Vector3Int(-3, 3, 0), new Vector3Int(-2, -2, 0), new Vector3Int(-1, -2, 0), new Vector3Int(0, -2, 0), new Vector3Int(2, 0, 0), new Vector3Int(3, 0, 0), new Vector3Int(4, 0, 0), new Vector3Int(5, 2, 0) }
            ),
            new LevelConfig(
                "Final Level",
                "Assets/Scenes/DungeonLevel5.unity",
                8,
                5,
                4,
                new Vector2(-7, -4),
                new Vector2(7, 4),
                new[] { new Vector2(-6, 4), new Vector2(-4, -1), new Vector2(-2, 2), new Vector2(0, -4), new Vector2(2, 1), new Vector2(4, -2), new Vector2(6, 0), new Vector2(7, -4), new Vector2(-7, 1) },
                new[] { new Vector2(-5, 3), new Vector2(-3, -3), new Vector2(0, 0), new Vector2(3, 3), new Vector2(5, -3), new Vector2(6, 2) },
                new[] { new Vector3Int(-6, -1, 0), new Vector3Int(-5, -1, 0), new Vector3Int(-4, -1, 0), new Vector3Int(-2, 3, 0), new Vector3Int(-1, 3, 0), new Vector3Int(0, 3, 0), new Vector3Int(2, -3, 0), new Vector3Int(3, -3, 0), new Vector3Int(4, -3, 0), new Vector3Int(5, 1, 0), new Vector3Int(6, 1, 0) }
            )
        };
    }

    private static void EnsureProjectFolders()
    {
        EnsureFolder("Assets", "Art");
        EnsureFolder("Assets", "Audio");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Scenes");
        EnsureFolder("Assets", "Scripts");
        EnsureFolder("Assets", "UI");
        EnsureFolder("Assets/Art", "Generated");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
    }

    private static void CreatePrefabAssets(Sprite playerSprite, Sprite coinSprite, Sprite trapSprite, Sprite exitSprite)
    {
        GameObject playerPrefab = CreatePlayerPrefab(playerSprite);
        GameObject coinPrefab = CreateSpritePrefab("Coin", coinSprite, typeof(CircleCollider2D), true, 4);
        coinPrefab.AddComponent<Coin>();
        PrefabUtility.SaveAsPrefabAsset(coinPrefab, "Assets/Prefabs/Coin.prefab");

        GameObject trapPrefab = CreateSpritePrefab("Trap", trapSprite, typeof(BoxCollider2D), true, 3);
        trapPrefab.AddComponent<Trap>();
        PrefabUtility.SaveAsPrefabAsset(trapPrefab, "Assets/Prefabs/Trap.prefab");

        GameObject exitPrefab = CreateSpritePrefab("ExitDoor", exitSprite, typeof(BoxCollider2D), true, 2);
        exitPrefab.AddComponent<ExitDoor>();
        PrefabUtility.SaveAsPrefabAsset(exitPrefab, "Assets/Prefabs/ExitDoor.prefab");

        Object.DestroyImmediate(playerPrefab);
        Object.DestroyImmediate(coinPrefab);
        Object.DestroyImmediate(trapPrefab);
        Object.DestroyImmediate(exitPrefab);
    }

    private static Sprite CreateSpriteAsset(string name, Color32 fill, Color32 border)
    {
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                bool isBorder = x < 3 || x > 28 || y < 3 || y > 28;
                texture.SetPixel(x, y, isBorder ? border : fill);
            }
        }

        texture.Apply();
        return SaveTextureAsSprite(texture, name);
    }

    private static Sprite CreateFloorSprite()
    {
        if (File.Exists(OgaDungeonTilesPath))
        {
            return CropSourceSprite(OgaDungeonTilesPath, "oga_floor", 48, 48, 16, 16, 16f);
        }

        return CreateSpriteAsset("floor", new Color32(36, 34, 43, 255), new Color32(48, 45, 58, 255));
    }

    private static Sprite CreateWallSprite()
    {
        if (File.Exists(OgaDungeonTilesPath))
        {
            return CropSourceSprite(OgaDungeonTilesPath, "oga_wall", 32, 96, 16, 16, 16f);
        }

        return CreateSpriteAsset("wall", new Color32(82, 78, 92, 255), new Color32(52, 49, 62, 255));
    }

    private static Sprite CreatePlayerSprite()
    {
        if (File.Exists(KenneyCharactersPath))
        {
            return CropSourceSprite(KenneyCharactersPath, "kenney_player", 0, 0, 16, 16, 16f);
        }

        return CreateSpriteAsset("player", new Color32(72, 142, 255, 255), new Color32(28, 65, 135, 255));
    }

    private static Sprite CropSourceSprite(string sourcePath, string name, int sourceX, int sourceTopY, int width, int height, float pixelsPerUnit)
    {
        Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        source.LoadImage(File.ReadAllBytes(sourcePath));
        source.filterMode = FilterMode.Point;

        Texture2D cropped = new Texture2D(width, height, TextureFormat.RGBA32, false);
        cropped.filterMode = FilterMode.Point;
        Color[] pixels = source.GetPixels(sourceX, source.height - sourceTopY - height, width, height);
        cropped.SetPixels(pixels);
        cropped.Apply();
        Object.DestroyImmediate(source);

        return SaveTextureAsSprite(cropped, name, pixelsPerUnit);
    }

    private static Sprite CreateCircleSpriteAsset(string name, Color32 fill, Color32 border)
    {
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        Vector2 center = new Vector2(15.5f, 15.5f);

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                if (distance > 13f)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
                else
                {
                    texture.SetPixel(x, y, distance > 10f ? border : fill);
                }
            }
        }

        texture.Apply();
        return SaveTextureAsSprite(texture, name);
    }

    private static Sprite CreateSpikeSpriteAsset()
    {
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        Color32 baseColor = new Color32(90, 88, 98, 255);
        Color32 spikeColor = new Color32(210, 216, 225, 255);

        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                texture.SetPixel(x, y, Color.clear);
            }
        }

        for (int x = 3; x < 29; x++)
        {
            for (int y = 2; y < 8; y++)
            {
                texture.SetPixel(x, y, baseColor);
            }
        }

        DrawTriangle(texture, 4, 8, 10, 27, spikeColor);
        DrawTriangle(texture, 12, 8, 18, 27, spikeColor);
        DrawTriangle(texture, 20, 8, 26, 27, spikeColor);

        texture.Apply();
        return SaveTextureAsSprite(texture, "trap_spikes");
    }

    private static void DrawTriangle(Texture2D texture, int left, int bottom, int right, int top, Color32 color)
    {
        float center = (left + right) * 0.5f;
        float halfWidth = (right - left) * 0.5f;

        for (int y = bottom; y <= top; y++)
        {
            float t = Mathf.InverseLerp(bottom, top, y);
            float width = Mathf.Lerp(halfWidth, 0f, t);
            for (int x = Mathf.CeilToInt(center - width); x <= Mathf.FloorToInt(center + width); x++)
            {
                if (x >= 0 && x < 32 && y >= 0 && y < 32)
                {
                    texture.SetPixel(x, y, color);
                }
            }
        }
    }

    private static Sprite SaveTextureAsSprite(Texture2D texture, string name, float pixelsPerUnit = 32f)
    {
        string path = GeneratedArtFolder + "/" + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static AudioClip LoadAudioClip(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    private static GameObject CreateSpritePrefab(string name, Sprite sprite, System.Type colliderType, bool isTrigger, int sortingOrder)
    {
        GameObject gameObject = new GameObject(name);
        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;

        if (colliderType != null)
        {
            Collider2D collider = (Collider2D)gameObject.AddComponent(colliderType);
            collider.isTrigger = isTrigger;
        }

        PrefabUtility.SaveAsPrefabAsset(gameObject, "Assets/Prefabs/" + name + ".prefab");
        return gameObject;
    }

    private static GameObject CreatePlayerPrefab(Sprite sprite)
    {
        GameObject player = CreateSpritePrefab("Player", sprite, typeof(BoxCollider2D), false, 5);
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        player.AddComponent<PlayerController>();
        PrefabUtility.SaveAsPrefabAsset(player, "Assets/Prefabs/Player.prefab");
        return player;
    }

    private static GameObject InstantiatePrefab(GameObject prefab, Vector2 position, Transform parent)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position = position;
        instance.transform.SetParent(parent);
        return instance;
    }

    private static void CreateCamera(LevelConfig config)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(config.HalfHeight + 1.8f, 5.8f);
        camera.backgroundColor = new Color(0.07f, 0.07f, 0.09f);
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        cameraObject.AddComponent<AudioListener>();
    }

    private static Canvas CreateUi(LevelConfig config, out Text coinText, out Text hpText, out Text levelText, out Text messageText, out GameObject endPanel)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        GameObject canvasObject = new GameObject("Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        coinText = CreateText("CoinText", canvas.transform, font, "Coins: 0 / " + config.CoinPositions.Length, 24, TextAnchor.UpperLeft);
        RectTransform coinRect = coinText.rectTransform;
        coinRect.anchorMin = new Vector2(0f, 1f);
        coinRect.anchorMax = new Vector2(0f, 1f);
        coinRect.pivot = new Vector2(0f, 1f);
        coinRect.anchoredPosition = new Vector2(24f, -18f);
        coinRect.sizeDelta = new Vector2(320f, 40f);

        levelText = CreateText("LevelText", canvas.transform, font, config.DisplayName, 24, TextAnchor.UpperCenter);
        RectTransform levelRect = levelText.rectTransform;
        levelRect.anchorMin = new Vector2(0.5f, 1f);
        levelRect.anchorMax = new Vector2(0.5f, 1f);
        levelRect.pivot = new Vector2(0.5f, 1f);
        levelRect.anchoredPosition = new Vector2(0f, -18f);
        levelRect.sizeDelta = new Vector2(260f, 40f);

        hpText = CreateText("HpText", canvas.transform, font, "HP: " + config.MaxHp + " / " + config.MaxHp, 24, TextAnchor.UpperRight);
        RectTransform hpRect = hpText.rectTransform;
        hpRect.anchorMin = new Vector2(1f, 1f);
        hpRect.anchorMax = new Vector2(1f, 1f);
        hpRect.pivot = new Vector2(1f, 1f);
        hpRect.anchoredPosition = new Vector2(-24f, -18f);
        hpRect.sizeDelta = new Vector2(260f, 40f);

        Text hintText = CreateText("HintText", canvas.transform, font, "Collect all coins, reach the green exit. R restart, Q/Esc quit.", 18, TextAnchor.LowerCenter);
        RectTransform hintRect = hintText.rectTransform;
        hintRect.anchorMin = new Vector2(0.5f, 0f);
        hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 16f);
        hintRect.sizeDelta = new Vector2(860f, 32f);

        endPanel = new GameObject("EndPanel");
        endPanel.transform.SetParent(canvas.transform, false);
        Image panelImage = endPanel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.72f);
        RectTransform panelRect = endPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        messageText = CreateText("MessageText", endPanel.transform, font, "Game Over", 52, TextAnchor.MiddleCenter);
        RectTransform messageRect = messageText.rectTransform;
        messageRect.anchorMin = Vector2.zero;
        messageRect.anchorMax = Vector2.one;
        messageRect.offsetMin = Vector2.zero;
        messageRect.offsetMax = Vector2.zero;

        endPanel.SetActive(false);
        return canvas;
    }

    private static Text CreateText(string name, Transform parent, Font font, string text, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        Text uiText = textObject.AddComponent<Text>();
        uiText.font = font;
        uiText.text = text;
        uiText.fontSize = fontSize;
        uiText.color = Color.white;
        uiText.alignment = alignment;
        uiText.raycastTarget = false;
        return uiText;
    }

    private static void CreateEventSystem()
    {
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<InputSystemUIInputModule>();
    }

    private readonly struct LevelConfig
    {
        public LevelConfig(string displayName, string scenePath, int halfWidth, int halfHeight, int maxHp, Vector2 playerStart, Vector2 exitPosition, Vector2[] coinPositions, Vector2[] trapPositions, Vector3Int[] wallPositions)
        {
            DisplayName = displayName;
            ScenePath = scenePath;
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
            MaxHp = maxHp;
            PlayerStart = playerStart;
            ExitPosition = exitPosition;
            CoinPositions = coinPositions;
            TrapPositions = trapPositions;
            WallPositions = wallPositions;
        }

        public string DisplayName { get; }
        public string ScenePath { get; }
        public int HalfWidth { get; }
        public int HalfHeight { get; }
        public int MaxHp { get; }
        public Vector2 PlayerStart { get; }
        public Vector2 ExitPosition { get; }
        public Vector2[] CoinPositions { get; }
        public Vector2[] TrapPositions { get; }
        public Vector3Int[] WallPositions { get; }
    }
}
