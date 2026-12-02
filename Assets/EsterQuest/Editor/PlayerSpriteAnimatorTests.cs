using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PlayerSpriteAnimatorTests
{
    private const string BootstrapPath = "Assets/EsterQuest/Scenes/Bootstrap.unity";
    private const string WalkingSheetPath =
        "Assets/EsterQuest/OwnAssets/Characters/revamped sprites/mcWalkingSprite.png";
    private const string CarrySheetPath =
        "Assets/EsterQuest/OwnAssets/Characters/revamped sprites/mcCarrySprite.png";
    private const BindingFlags Instance = BindingFlags.Instance |
        BindingFlags.Public | BindingFlags.NonPublic;

    private Scene bootstrap;

    [SetUp]
    public void SetUp()
    {
        bootstrap = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Additive);
    }

    [TearDown]
    public void TearDown()
    {
        EditorSceneManager.CloseScene(bootstrap, true);
    }

    [Test]
    public void PersistentPlayerShowsRevampedWalkingSpriteWithoutChangingItsCollisionFootprint()
    {
        GameObject player = FindPlayer();
        Transform visual = player.transform.Find("PlayerVisual");
        Assert.That(visual, Is.Not.Null, "The persistent player needs a separate sprite visual.");

        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        Assert.That(renderer, Is.Not.Null);
        Assert.That(renderer.sprite, Is.Not.Null);
        Assert.That(renderer.sprite.name, Is.EqualTo("mcWalkingSprite_0"));
        Assert.That(renderer.color, Is.EqualTo(Color.white));
        Assert.That(visual.localScale, Is.EqualTo(new Vector3(6f, 6f, 1f)));
        Assert.That(player.GetComponent<SpriteRenderer>().enabled, Is.False,
            "The old black placeholder must not cover the character.");
        Assert.That(player.GetComponent<BoxCollider2D>().size, Is.EqualTo(Vector2.one));
        Assert.That(player.transform.localScale, Is.EqualTo(Vector3.one));
        Assert.That(player.GetComponent("PlayerSpriteAnimator2D"), Is.Not.Null);
    }

    [Test]
    public void WalkingUsesBothStepsAndNeutralPoseInAllFourDirections()
    {
        GameObject player = FindPlayer();
        PlayerController controller = player.GetComponent<PlayerController>();
        Component animator = player.GetComponent("PlayerSpriteAnimator2D");
        Assert.That(animator, Is.Not.Null);
        SpriteRenderer renderer = player.transform.Find("PlayerVisual")
            .GetComponent<SpriteRenderer>();

        CheckDirection(controller, animator, renderer, Vector2.down,
            "mcWalkingSprite_0", "mcWalkingSprite_1", "mcWalkingSprite_2");
        CheckDirection(controller, animator, renderer, Vector2.left,
            "mcWalkingSprite_6", "mcWalkingSprite_7", "mcWalkingSprite_8");
        CheckDirection(controller, animator, renderer, Vector2.right,
            "mcWalkingSprite_3", "mcWalkingSprite_4", "mcWalkingSprite_5");
        CheckDirection(controller, animator, renderer, Vector2.up,
            "mcWalkingSprite_9", "mcWalkingSprite_10", "mcWalkingSprite_11");
    }

    [Test]
    public void WalkingFramesShareOneStableGridAndPivot()
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(WalkingSheetPath)
            .OfType<Sprite>().ToArray();
        Assert.That(sprites.Length, Is.EqualTo(12));

        foreach (Sprite sprite in sprites)
        {
            int index = int.Parse(sprite.name.Split('_').Last());
            int column = index % 3;
            int row = index / 3;
            Assert.That(sprite.rect,
                Is.EqualTo(new Rect(column * 32, (3 - row) * 32, 32, 32)),
                sprite.name + " must use its complete cell so animation does not shift.");
            Assert.That(sprite.pivot, Is.EqualTo(new Vector2(16f, 16f)));
        }
    }

    [Test]
    public void CarryPoseUsesEveryDirectionAndReturnsToWalking()
    {
        GameObject player = FindPlayer();
        PlayerController controller = player.GetComponent<PlayerController>();
        Component animator = player.GetComponent("PlayerSpriteAnimator2D");
        SpriteRenderer renderer = player.transform.Find("PlayerVisual")
            .GetComponent<SpriteRenderer>();
        var owner = new GameObject("Carry request owner");
        try
        {
            SetCarryPose(animator, owner, true);
            CheckDirection(controller, animator, renderer, Vector2.down,
                "mcCarrySprite_0", "mcCarrySprite_1", "mcCarrySprite_2");
            CheckDirection(controller, animator, renderer, Vector2.left,
                "mcCarrySprite_6", "mcCarrySprite_7", "mcCarrySprite_8");
            CheckDirection(controller, animator, renderer, Vector2.right,
                "mcCarrySprite_3", "mcCarrySprite_4", "mcCarrySprite_5");
            CheckDirection(controller, animator, renderer, Vector2.up,
                "mcCarrySprite_9", "mcCarrySprite_10", "mcCarrySprite_11");
            SetCarryPose(animator, owner, false);
            SetControllerVector(controller, "facingDirection", Vector2.down);
            Advance(animator, 0f);
            Assert.That(renderer.sprite.name, Is.EqualTo("mcWalkingSprite_0"));
        }
        finally { Object.DestroyImmediate(owner); }
    }

    [Test]
    public void OneCarryOwnerCannotClearAnothersPose()
    {
        GameObject player = FindPlayer();
        PlayerController controller = player.GetComponent<PlayerController>();
        Component animator = player.GetComponent("PlayerSpriteAnimator2D");
        SpriteRenderer renderer = player.transform.Find("PlayerVisual")
            .GetComponent<SpriteRenderer>();
        var first = new GameObject("First carry owner");
        var second = new GameObject("Second carry owner");
        try
        {
            SetCarryPose(animator, first, true);
            SetCarryPose(animator, second, true);
            SetCarryPose(animator, first, false);
            SetControllerVector(controller, "facingDirection", Vector2.down);
            SetControllerVector(controller, "movementInput", Vector2.zero);
            Advance(animator, 0f);
            Assert.That(renderer.sprite.name, Is.EqualTo("mcCarrySprite_0"));
            SetCarryPose(animator, second, false);
            Advance(animator, 0f);
            Assert.That(renderer.sprite.name, Is.EqualTo("mcWalkingSprite_0"));
        }
        finally
        {
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void PersistentPlayerHasTwelveCarryFramesWithoutChangingCollision()
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(CarrySheetPath)
            .OfType<Sprite>().ToArray();
        Assert.That(sprites.Length, Is.EqualTo(12));
        GameObject player = FindPlayer();
        Component animator = player.GetComponent("PlayerSpriteAnimator2D");
        foreach (string name in new[] { "carryDownFrames", "carryLeftFrames",
                     "carryRightFrames", "carryUpFrames" })
            Assert.That(((Sprite[])animator.GetType().GetField(name, Instance)
                    ?.GetValue(animator))?.Length, Is.EqualTo(3), name);
        Assert.That(player.GetComponent<BoxCollider2D>().size,
            Is.EqualTo(Vector2.one));
    }

    [TestCase("FunctionalGroupHall", "Bay1CenterStudyBench", null)]
    [TestCase("FunctionalGroupHall", "Bay1WestStorage", null)]
    [TestCase("IntroductionHub", "WestMiddleToolBench", null)]
    [TestCase("IntroductionHub", "ChemicalTable", null)]
    [TestCase("IntroductionHub", "LessonTable", null)]
    public void FurnitureCoversThePlayerFromBehindAndRestoresItsOrderInFront(
        string roomName, string furnitureName, string tabletopGroup)
    {
        Scene previous = SceneManager.GetActiveScene();
        string roomPath = $"Assets/EsterQuest/Scenes/Rooms/{roomName}.unity";
        Scene room = SceneManager.GetSceneByPath(roomPath);
        bool alreadyLoaded = room.IsValid() && room.isLoaded;
        if (!alreadyLoaded)
            room = EditorSceneManager.OpenScene(roomPath, OpenSceneMode.Additive);

        GameObject player = FindPlayer();
        Component animator = player.GetComponent("PlayerSpriteAnimator2D");
        SpriteRenderer visual = player.transform.Find("PlayerVisual").GetComponent<SpriteRenderer>();
        BoxCollider2D playerBody = player.GetComponent<BoxCollider2D>();
        Vector3 originalPosition = player.transform.position;

        try
        {
            SceneManager.SetActiveScene(room);
            Transform piece = room.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>())
                .Single(item => item.name == furnitureName);
            var renderers = piece.GetComponentsInChildren<SpriteRenderer>().Where(part => part.enabled);
            if (tabletopGroup != null)
                renderers = renderers.Concat(piece.parent.Find(tabletopGroup).GetComponentsInChildren<SpriteRenderer>());
            SpriteRenderer[] parts = renderers.ToArray();
            int[] initialOrders = parts.Select(part => part.sortingOrder).ToArray();

            animator.GetType().GetMethod("Awake", Instance).Invoke(animator, null);
            MethodInfo update = animator.GetType().GetMethod("LateUpdate", Instance);
            Physics2D.SyncTransforms();
            Bounds furniture = piece.GetComponent<BoxCollider2D>().bounds;
            Vector3 bodyOffset = playerBody.bounds.center - originalPosition;
            float halfHeight = playerBody.bounds.extents.y;
            Vector3 nextToFurniture = new Vector3(furniture.center.x - bodyOffset.x, 0f, originalPosition.z);

            nextToFurniture.y = furniture.max.y + halfHeight + 0.02f - bodyOffset.y;
            player.transform.position = nextToFurniture;
            Physics2D.SyncTransforms();
            update.Invoke(animator, null);
            int[] behind = parts.Select(part => part.sortingOrder).ToArray();
            Assert.That(behind.Min(), Is.GreaterThan(visual.sortingOrder));
            Assert.That(behind.Select(order => order - behind.Min()),
                Is.EqualTo(initialOrders.Select(order => order - initialOrders.Min())));

            nextToFurniture.y = furniture.min.y - halfHeight - 0.02f - bodyOffset.y;
            player.transform.position = nextToFurniture;
            Physics2D.SyncTransforms();
            update.Invoke(animator, null);
            Assert.That(parts.Select(part => part.sortingOrder), Is.EqualTo(initialOrders));
            Assert.That(initialOrders.Max(), Is.LessThan(visual.sortingOrder));
        }
        finally
        {
            animator.GetType().GetMethod("OnDisable", Instance).Invoke(animator, null);
            player.transform.position = originalPosition;
            Physics2D.SyncTransforms();
            SceneManager.SetActiveScene(previous);
            if (!alreadyLoaded)
                EditorSceneManager.CloseScene(room, true);
        }
    }

    private static void CheckDirection(PlayerController controller, Component animator,
        SpriteRenderer renderer, Vector2 direction, string idle,
        string firstStep, string secondStep)
    {
        SetControllerVector(controller, "facingDirection", direction);
        SetControllerVector(controller, "movementInput", direction);
        Advance(animator, 0f);
        Assert.That(renderer.sprite.name, Is.EqualTo(firstStep));
        Advance(animator, 0.21f);
        Assert.That(renderer.sprite.name, Is.EqualTo(idle));
        Advance(animator, 0.21f);
        Assert.That(renderer.sprite.name, Is.EqualTo(secondStep));
        Advance(animator, 0.21f);
        Assert.That(renderer.sprite.name, Is.EqualTo(idle));

        SetControllerVector(controller, "movementInput", Vector2.zero);
        Advance(animator, 0f);
        Assert.That(renderer.sprite.name, Is.EqualTo(idle));
    }

    private static void SetControllerVector(PlayerController controller,
        string fieldName, Vector2 value)
    {
        typeof(PlayerController).GetField(fieldName, Instance)
            .SetValue(controller, value);
    }

    private static void Advance(Component animator, float deltaTime)
    {
        MethodInfo method = animator.GetType().GetMethod("Advance", Instance);
        Assert.That(method, Is.Not.Null);
        method.Invoke(animator, new object[] { deltaTime });
    }

    private static void SetCarryPose(Component animator, Object owner, bool active)
    {
        MethodInfo method = animator.GetType().GetMethod("SetCarryPose", Instance);
        Assert.That(method, Is.Not.Null, "A held sample must request a carry pose.");
        method.Invoke(animator, new object[] { owner, active });
    }

    private GameObject FindPlayer()
    {
        return bootstrap.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == "Player").gameObject;
    }
}
