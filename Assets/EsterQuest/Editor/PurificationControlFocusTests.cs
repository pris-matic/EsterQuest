using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PurificationControlFocusTests
{
    private readonly List<GameObject> objects = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        for (int i = objects.Count - 1; i >= 0; i--)
            if (objects[i] != null) Object.DestroyImmediate(objects[i]);
        objects.Clear();
    }

    [Test]
    public void InteractorHighlightsOnlyTheNearestRoom5Lever()
    {
        GameObject player = New("Player", Vector2.zero);
        PlayerInteractor2D interactor = player.AddComponent<PlayerInteractor2D>();

        GameObject aspirin = New("Feed selector", new Vector2(1f, 0f));
        SpriteRenderer aspirinArt = Art(aspirin, "SwitchArtSlot", new Color(0.22f, 0.58f, 0.65f));
        aspirin.AddComponent<PurificationWorldSelector2D>()
            .Configure(null, PurificationConveyorControlId.Feed, null);

        GameObject ester = New("Wash lever", new Vector2(3f, 0f));
        SpriteRenderer esterArt = Art(ester, "LeverArtSlot", new Color(0.35f, 0.62f, 0.76f));
        ester.AddComponent<PurificationEsterWorkupControl2D>()
            .Configure(null, null, PurificationEsterControlId.Wash, null);

        Color aspirinBase = aspirinArt.color;
        Color esterBase = esterArt.color;
        Trigger(interactor, aspirin.GetComponent<BoxCollider2D>());
        Trigger(interactor, ester.GetComponent<BoxCollider2D>());

        FindNearest(interactor);
        Assert.That(aspirinArt.color.r, Is.GreaterThan(aspirinBase.r));
        Assert.That(aspirinArt.color.g, Is.GreaterThan(aspirinBase.g));
        Assert.That(esterArt.color, Is.EqualTo(esterBase));

        player.transform.position = new Vector2(3f, 0f);
        FindNearest(interactor);
        Assert.That(aspirinArt.color, Is.EqualTo(aspirinBase));
        Assert.That(esterArt.color.r, Is.GreaterThan(esterBase.r));
        Assert.That(esterArt.color.g, Is.GreaterThan(esterBase.g));
    }

    [Test]
    public void SharedArrowFollowsTheSelectedTargetAndHidesWhenInteractionLocks()
    {
        GameObject player = New("Player", Vector2.zero);
        var interactor = player.AddComponent<PlayerInteractor2D>();
        var ui = player.AddComponent<InteractionUI>();
        typeof(PlayerInteractor2D).GetField("interactionUI", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(interactor, ui);

        GameObject lever = New("Lever", Vector2.right);
        var reach = lever.AddComponent<BoxCollider2D>();
        reach.isTrigger = true;
        lever.AddComponent<InteractableObject>();
        var npc = New("Chemist", Vector2.right * 3f);
        var talk = npc.AddComponent<BoxCollider2D>();
        talk.isTrigger = true;
        npc.AddComponent<NpcInkInteractable>();
        var portrait = Art(npc, "NpcArt", Color.white);
        portrait.transform.localPosition = Vector3.up;
        var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one / 2f, 1f);
        portrait.sprite = sprite;
        try
        {
            Trigger(interactor, reach);
            Trigger(interactor, talk);
            FindNearest(interactor);
            UpdateFocusCue(interactor);
            var marker = player.transform.Find("Interaction Arrow")?.GetComponent<SpriteRenderer>();
            Assert.That(marker, Is.Not.Null);
            Assert.That(marker.enabled, Is.True);
            Assert.That(marker.transform.position.x, Is.EqualTo(lever.transform.position.x).Within(0.001f));

            player.transform.position = npc.transform.position;
            FindNearest(interactor);
            UpdateFocusCue(interactor);
            Assert.That(marker.transform.position.x, Is.EqualTo(npc.transform.position.x).Within(0.001f));
            Assert.That(marker.transform.position.y, Is.GreaterThan(portrait.bounds.max.y));

            interactor.SetInteractionLocked(ui, true);
            Assert.That(marker.enabled, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(sprite);
        }
    }

    [Test]
    public void AspirinMissingWarningReturnsAfterFocusMovesAway()
    {
        GameObject lever = New("Feed selector", Vector2.zero);
        SpriteRenderer art = Art(lever, "SwitchArtSlot", new Color(0.22f, 0.58f, 0.65f));
        PurificationWorldSelector2D selector = lever.AddComponent<PurificationWorldSelector2D>();
        selector.Configure(null, PurificationConveyorControlId.Feed, null);
        Color normal = art.color;

        selector.SetHighlighted(true);
        Color missing = art.color;
        selector.SetInteractionFocus(true);
        Assert.That(art.color, Is.Not.EqualTo(missing));
        selector.SetInteractionFocus(false);
        Assert.That(art.color, Is.EqualTo(missing));
        Assert.That(selector.IsHighlighted, Is.True);

        selector.SetHighlighted(false);
        Assert.That(art.color, Is.EqualTo(normal));
    }

    [Test]
    public void EsterFocusChangesOnlyLeverArtAndRestoresItsAuthoredTint()
    {
        GameObject lever = New("Pre-filter lever", Vector2.zero);
        SpriteRenderer decoration = Art(lever, "Decoration", Color.magenta);
        Color authoredTint = new Color(0.31f, 0.47f, 0.72f);
        SpriteRenderer leverArt = Art(lever, "LeverArtSlot", authoredTint);
        PurificationEsterWorkupControl2D control =
            lever.AddComponent<PurificationEsterWorkupControl2D>();

        // Existing saved scenes do not rerun Configure after a script update.
        control.SetInteractionFocus(true);
        Assert.That(leverArt.color.r, Is.GreaterThan(authoredTint.r));
        Assert.That(leverArt.color.g, Is.GreaterThan(authoredTint.g));
        Assert.That(decoration.color, Is.EqualTo(Color.magenta));

        control.SetInteractionFocus(false);
        Assert.That(leverArt.color, Is.EqualTo(authoredTint));
        Assert.That(decoration.color, Is.EqualTo(Color.magenta));
    }

    private GameObject New(string name, Vector2 position)
    {
        var item = new GameObject(name);
        item.transform.position = position;
        objects.Add(item);
        return item;
    }

    private static SpriteRenderer Art(GameObject owner, string name, Color tint)
    {
        var art = new GameObject(name);
        art.transform.SetParent(owner.transform);
        SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
        renderer.color = tint;
        return renderer;
    }

    private static void Trigger(PlayerInteractor2D player, Collider2D collider)
    {
        typeof(PlayerInteractor2D).GetMethod("OnTriggerEnter2D",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, new object[] { collider });
    }

    private static void FindNearest(PlayerInteractor2D player)
    {
        typeof(PlayerInteractor2D).GetMethod("FindNearestInteractable",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
    }

    private static void UpdateFocusCue(PlayerInteractor2D player)
    {
        typeof(PlayerInteractor2D).GetMethod("UpdatePrompt",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
    }
}
