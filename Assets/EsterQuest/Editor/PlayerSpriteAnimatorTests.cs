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

    private GameObject FindPlayer()
    {
        return bootstrap.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == "Player").gameObject;
    }
}
