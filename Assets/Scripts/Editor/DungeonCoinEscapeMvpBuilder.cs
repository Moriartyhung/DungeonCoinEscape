using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class DungeonCoinEscapeMvpBuilder
{
    private const string ScenePath = "Assets/Scenes/DungeonMVP.unity";
    private const string GeneratedArtFolder = "Assets/Art/Generated";
    private const string OgaDungeonTilesPath = "Assets/Art/CC0/OpenGameArt/DungeonTileset/dungeon_tiles.png";
    private const string KenneyCharactersPath = "Assets/Art/CC0/Kenney/RoguelikeCharacters/roguelikeChar_transparent.png";
    private const string CoinClipPath = "Assets/Audio/CC0/Kenney/RPGAudio/coin_collect.ogg";
    private const string DoorOpenClipPath = "Assets/Audio/CC0/Kenney/RPGAudio/door_open.ogg";
    private const string DamageClipPath = "Assets/Audio/CC0/Kenney/RPGAudio/damage_click.ogg";

    [MenuItem("Dungeon Coin Escape/Build MVP Scene")]
    public static void BuildMvpScene()
    {
        EnsureFolder("Assets", "Art");
        EnsureFolder("Assets", "Audio");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Scenes");
        EnsureFolder("Assets", "Scripts");
        EnsureFolder("Assets", "UI");
        EnsureFolder("Assets/Art", "Generated");

        Sprite floorSprite = CreateFloorSprite();
        Sprite wallSprite = CreateWallSprite();
        Sprite playerSprite = CreatePlayerSprite();
        Sprite coinSprite = CreateCircleSpriteAsset("coin", new Color32(245, 198, 65, 255), new Color32(152, 104, 20, 255));
        Sprite trapSprite = CreateSpikeSpriteAsset();
        Sprite exitSprite = CreateSpriteAsset("exit", new Color32(140, 46, 31, 255), new Color32(55, 24, 18, 255));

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

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "DungeonMVP";

        CreateCamera();

        Transform environment = new GameObject("Environment").transform;
        Transform collectibles = new GameObject("Collectibles").transform;
        Transform hazards = new GameObject("Hazards").transform;

        GameObject playerAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        GameObject coinAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Coin.prefab");
        GameObject trapAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Trap.prefab");
        GameObject exitAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ExitDoor.prefab");

        CreateTilemapDungeon(environment, floorSprite, wallSprite);

        GameObject player = InstantiatePrefab(playerAsset, new Vector2(-5, 0), null);

        Vector2[] coinPositions =
        {
            new Vector2(-3, 3),
            new Vector2(1, 3),
            new Vector2(4, 1),
            new Vector2(-4, -3),
            new Vector2(3, -3)
        };

        foreach (Vector2 position in coinPositions)
        {
            InstantiatePrefab(coinAsset, position, collectibles);
        }

        Vector2[] trapPositions =
        {
            new Vector2(-1, -2),
            new Vector2(2, 2)
        };

        foreach (Vector2 position in trapPositions)
        {
            InstantiatePrefab(trapAsset, position, hazards);
        }

        GameObject exit = InstantiatePrefab(exitAsset, new Vector2(5, 0), null);
        Canvas canvas = CreateUi(out Text coinText, out Text hpText, out Text messageText, out GameObject endPanel);

        GameObject gameManagerObject = new GameObject("GameManager");
        GameManager gameManager = gameManagerObject.AddComponent<GameManager>();
        AudioSource audioSource = gameManagerObject.AddComponent<AudioSource>();
        SerializedObject serializedGameManager = new SerializedObject(gameManager);
        serializedGameManager.FindProperty("requiredCoins").intValue = coinPositions.Length;
        serializedGameManager.FindProperty("exitDoor").objectReferenceValue = exit.GetComponent<ExitDoor>();
        serializedGameManager.FindProperty("coinText").objectReferenceValue = coinText;
        serializedGameManager.FindProperty("hpText").objectReferenceValue = hpText;
        serializedGameManager.FindProperty("messageText").objectReferenceValue = messageText;
        serializedGameManager.FindProperty("endPanel").objectReferenceValue = endPanel;
        serializedGameManager.FindProperty("audioSource").objectReferenceValue = audioSource;
        serializedGameManager.FindProperty("coinClip").objectReferenceValue = LoadAudioClip(CoinClipPath);
        serializedGameManager.FindProperty("damageClip").objectReferenceValue = LoadAudioClip(DamageClipPath);
        serializedGameManager.FindProperty("doorOpenClip").objectReferenceValue = LoadAudioClip(DoorOpenClipPath);
        serializedGameManager.FindProperty("gameEndClip").objectReferenceValue = LoadAudioClip(DoorOpenClipPath);
        serializedGameManager.ApplyModifiedPropertiesWithoutUndo();

        CreateEventSystem();
        Selection.activeGameObject = player;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Dungeon Coin Escape MVP scene generated at " + ScenePath + ". Open it and press Play.");
    }

    private static void CreateTilemapDungeon(Transform parent, Sprite floorSprite, Sprite wallSprite)
    {
        Tile floorTile = CreateTileAsset("FloorTile", floorSprite, false);
        Tile wallTile = CreateTileAsset("WallTile", wallSprite, true);

        GameObject gridObject = new GameObject("TilemapGrid");
        gridObject.transform.SetParent(parent);
        gridObject.AddComponent<Grid>();

        Tilemap floorMap = CreateTilemap("FloorTilemap", gridObject.transform, 0, false);
        Tilemap wallMap = CreateTilemap("WallTilemap", gridObject.transform, 1, true);

        for (int x = -6; x <= 6; x++)
        {
            for (int y = -4; y <= 4; y++)
            {
                floorMap.SetTile(new Vector3Int(x, y, 0), floorTile);
            }
        }

        for (int x = -7; x <= 7; x++)
        {
            wallMap.SetTile(new Vector3Int(x, -5, 0), wallTile);
            wallMap.SetTile(new Vector3Int(x, 5, 0), wallTile);
        }

        for (int y = -4; y <= 4; y++)
        {
            wallMap.SetTile(new Vector3Int(-7, y, 0), wallTile);
            wallMap.SetTile(new Vector3Int(7, y, 0), wallTile);
        }

        Vector3Int[] wallPositions =
        {
            new Vector3Int(-2, 1, 0),
            new Vector3Int(-1, 1, 0),
            new Vector3Int(0, 1, 0),
            new Vector3Int(2, -1, 0),
            new Vector3Int(3, -1, 0),
            new Vector3Int(-4, -1, 0)
        };

        foreach (Vector3Int position in wallPositions)
        {
            wallMap.SetTile(position, wallTile);
        }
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
            tilemapObject.AddComponent<CompositeCollider2D>();
        }

        return tilemap;
    }

    private static Tile CreateTileAsset(string name, Sprite sprite, bool hasCollider)
    {
        string path = "Assets/Art/Generated/" + name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }

        tile.sprite = sprite;
        tile.colliderType = hasCollider ? Tile.ColliderType.Sprite : Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, child);
        }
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

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 5.8f;
        camera.backgroundColor = new Color(0.07f, 0.07f, 0.09f);
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        cameraObject.AddComponent<AudioListener>();
    }

    private static Canvas CreateUi(out Text coinText, out Text hpText, out Text messageText, out GameObject endPanel)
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

        coinText = CreateText("CoinText", canvas.transform, font, "Coins: 0 / 5", 24, TextAnchor.UpperLeft);
        RectTransform coinRect = coinText.rectTransform;
        coinRect.anchorMin = new Vector2(0f, 1f);
        coinRect.anchorMax = new Vector2(0f, 1f);
        coinRect.pivot = new Vector2(0f, 1f);
        coinRect.anchoredPosition = new Vector2(24f, -18f);
        coinRect.sizeDelta = new Vector2(320f, 40f);

        hpText = CreateText("HpText", canvas.transform, font, "HP: 3 / 3", 24, TextAnchor.UpperRight);
        RectTransform hpRect = hpText.rectTransform;
        hpRect.anchorMin = new Vector2(1f, 1f);
        hpRect.anchorMax = new Vector2(1f, 1f);
        hpRect.pivot = new Vector2(1f, 1f);
        hpRect.anchoredPosition = new Vector2(-24f, -18f);
        hpRect.sizeDelta = new Vector2(260f, 40f);

        Text hintText = CreateText("HintText", canvas.transform, font, "Collect all coins, reach the green exit. Press R to restart.", 18, TextAnchor.LowerCenter);
        RectTransform hintRect = hintText.rectTransform;
        hintRect.anchorMin = new Vector2(0.5f, 0f);
        hintRect.anchorMax = new Vector2(0.5f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 16f);
        hintRect.sizeDelta = new Vector2(760f, 32f);

        endPanel = new GameObject("EndPanel");
        endPanel.transform.SetParent(canvas.transform, false);
        Image panelImage = endPanel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.72f);
        RectTransform panelRect = endPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        messageText = CreateText("MessageText", endPanel.transform, font, "Game Over", 56, TextAnchor.MiddleCenter);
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
}
