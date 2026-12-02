using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

public sealed class Room2AnalyzerFaceTests
{
    private const string Art = "Assets/EsterQuest/OwnAssets/RoomDesign/";
    private GameObject root;
    private Component face;
    private SpriteRenderer frameRenderer;
    private SpriteRenderer contentRenderer;
    private TextMeshPro status;

    [SetUp]
    public void SetUp()
    {
        Type faceType = Type.GetType("Room2AnalyzerFace2D, Assembly-CSharp");
        Assert.That(faceType, Is.Not.Null,
            "Room 2 needs a single-frame analyzer face component.");
        root = new GameObject("Test analyzer face");
        frameRenderer = new GameObject("Frame").AddComponent<SpriteRenderer>();
        frameRenderer.transform.SetParent(root.transform);
        contentRenderer = new GameObject("Content").AddComponent<SpriteRenderer>();
        contentRenderer.transform.SetParent(root.transform);
        status = new GameObject("Status").AddComponent<TextMeshPro>();
        status.transform.SetParent(root.transform);
        face = root.AddComponent(faceType);
        Set("frameRenderer", frameRenderer);
        Set("contentRenderer", contentRenderer);
        Set("statusText", status);
        Set("frameSprite", Sprite("analyzersTwo", 0));
        Set("nameSprite", Sprite("analyzersTwo", 1));
        Set("neutralSprite", Sprite("functionGroupsAsset", 1));
        Set("cards", MakeCards(faceType));
        Call("ShowName");
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) UnityEngine.Object.DestroyImmediate(root);
    }

    [Test]
    public void DirectAnalysisReplacesTheNameWithRedOrGreenInOneFrame()
    {
        Call("PresentAnalysis", "ethanol", "Ethanol", false);
        Assert.That(frameRenderer.sprite.name, Is.EqualTo("analyzersTwo_0"));
        Assert.That(contentRenderer.sprite.name,
            Is.EqualTo("functionGroupsAsset_13"));
        Assert.That(status.text, Is.Empty);
        Assert.That(root.GetComponentsInChildren<SpriteRenderer>().Length,
            Is.EqualTo(3), "The formula and its full-size fill must share one bezel.");
        SpriteRenderer backing = root.transform.Find("Screen fill").GetComponent<SpriteRenderer>();
        Assert.That(backing.bounds.size.x, Is.EqualTo(0.64f).Within(0.005f));
        Assert.That(backing.bounds.size.y, Is.EqualTo(0.48f).Within(0.005f));
        Assert.That(backing.color, Is.EqualTo((Color)new Color32(100, 4, 30, 255)));

        Call("PresentAnalysis", "ethanoic_acid", "Ethanoic acid", true);
        Assert.That(contentRenderer.sprite.name,
            Is.EqualTo("functionGroupsAsset_2"));
    }

    [Test]
    public void CombinedSubmissionUsesGrayThenRedOrGreenWithoutChangingTheFrame()
    {
        Call("ShowSubmitted", "isopropanol", "Isopropanol");
        Assert.That(contentRenderer.sprite.name,
            Is.EqualTo("functionGroupsGray_2"));
        Call("ShowRejected", "isopropanol", "Isopropanol");
        Assert.That(contentRenderer.sprite.name,
            Is.EqualTo("functionGroupsAsset_6"));
        Call("ShowAccepted", "isopropanol");
        Assert.That(contentRenderer.sprite.name,
            Is.EqualTo("functionGroupsAsset_3"));
        Assert.That(frameRenderer.sprite.name, Is.EqualTo("analyzersTwo_0"));
    }

    [Test]
    public void EthanoicRejectedFallbackTintsTheGrayDiagramRed()
    {
        Call("ShowRejected", "ethanoic_acid", "Ethanoic acid");
        Assert.That(contentRenderer.sprite.name,
            Is.EqualTo("functionGroupsGray_0"));
        Assert.That(contentRenderer.color.r,
            Is.GreaterThan(contentRenderer.color.g));
    }

    [Test]
    public void UnknownSampleUsesTextInsideTheFaceUntilTheNameReturns()
    {
        Call("ShowRejected", "unknown", "Unknown sample");
        Assert.That(status.text, Does.Contain("Unknown"));
        Call("ShowName");
        Assert.That(contentRenderer.sprite.name, Is.EqualTo("analyzersTwo_1"));
        Assert.That(status.text, Is.Empty);
        Assert.That(root.transform.Find("Screen fill").GetComponent<SpriteRenderer>().enabled, Is.False);
    }

    [Test]
    public void CardKeepsItsAspectRatioWithinTheNameOpening()
    {
        Call("ShowSubmitted", "isopropanol", "Isopropanol");
        float sourceRatio = contentRenderer.sprite.rect.width /
            contentRenderer.sprite.rect.height;
        float actualRatio = contentRenderer.bounds.size.x /
            contentRenderer.bounds.size.y;
        Assert.That(actualRatio, Is.EqualTo(sourceRatio).Within(0.01f));
        Assert.That(contentRenderer.bounds.size.x,
            Is.LessThanOrEqualTo(frameRenderer.bounds.size.x * (66f / 72f)));
    }

    private Array MakeCards(Type faceType)
    {
        Type cardType = faceType.GetNestedType("CardEntry", BindingFlags.Public);
        Assert.That(cardType, Is.Not.Null);
        Array cards = Array.CreateInstance(cardType, 3);
        cards.SetValue(Card(cardType, "ethanoic_acid", 0, 2, -1), 0);
        cards.SetValue(Card(cardType, "ethanol", -1, -1, 13), 1);
        cards.SetValue(Card(cardType, "isopropanol", 2, 3, 6), 2);
        return cards;
    }

    private static object Card(Type type, string id, int gray, int green,
        int red)
    {
        object card = Activator.CreateInstance(type);
        type.GetField("sampleId").SetValue(card, id);
        if (gray >= 0) type.GetField("graySprite").SetValue(card,
            Sprite("functionGroupsGray", gray));
        if (green >= 0) type.GetField("greenSprite").SetValue(card,
            Sprite("functionGroupsAsset", green));
        if (red >= 0) type.GetField("redSprite").SetValue(card,
            Sprite("functionGroupsAsset", red));
        return card;
    }

    private static Sprite Sprite(string sheet, int index)
    {
        return AssetDatabase.LoadAllAssetsAtPath(Art + sheet + ".png")
            .OfType<Sprite>()
            .Single(sprite => sprite.name == sheet + "_" + index);
    }

    private void Set(string fieldName, object value)
    {
        FieldInfo field = face.GetType().GetField(fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, fieldName);
        field.SetValue(face, value);
    }

    private void Call(string methodName, params object[] args)
    {
        MethodInfo method = face.GetType().GetMethod(methodName,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, methodName);
        method.Invoke(face, args);
    }
}
