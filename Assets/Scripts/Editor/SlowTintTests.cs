using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public class SlowTintTests
{
    private const string SandboxCryoPath = "Assets/Configurations/Sandbox/Overrides/CryoFieldConfig_Sandbox.asset";
    private const float ColorTolerance = 0.002f;
    private const string ToonShader = "Manners/Toon Character";
    private const string ShaderWithoutOverlay = "Universal Render Pipeline/Unlit";
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int OverlayColorId = Shader.PropertyToID("_OverlayColor");

    private readonly List<Object> ownedObjects = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object owned in ownedObjects)
            if (owned != null) Object.DestroyImmediate(owned);
        ownedObjects.Clear();
    }

    [Test]
    public void TintGetsStrongerTheMoreTheEnemyIsSlowed()
    {
        var tint = new SlowTint();

        float[] alphas = { tint.Evaluate(0f, 1f).a, tint.Evaluate(0.2f, 1f).a, tint.Evaluate(0.37f, 1f).a, tint.Evaluate(0.6f, 1f).a, tint.Evaluate(1f, 1f).a };

        Assert.AreEqual(0f, alphas[0], "A velocidad normal el enemigo conserva su color.");
        for (int i = 1; i < alphas.Length; i++)
            Assert.Greater(alphas[i], alphas[i - 1]);
    }

    [Test]
    public void TintFadesInAndOutOverItsFadeSeconds()
    {
        var tint = new SlowTint { fadeSeconds = 0.2f };

        float halfIn = tint.StepPresence(0f, true, 0.1f);
        float fullIn = tint.StepPresence(halfIn, true, 0.1f);
        float staysIn = tint.StepPresence(fullIn, true, 0.1f);
        float halfOut = tint.StepPresence(fullIn, false, 0.1f);

        Assert.AreEqual(0.5f, halfIn, 0.0001f);
        Assert.AreEqual(1f, fullIn, 0.0001f);
        Assert.AreEqual(1f, staysIn, 0.0001f);
        Assert.AreEqual(0.5f, halfOut, 0.0001f);
    }

    [Test]
    public void FadingScalesTheTintStrengthButKeepsItsColor()
    {
        var tint = new SlowTint();

        Color full = tint.Evaluate(0.5f, 1f);
        Color half = tint.Evaluate(0.5f, 0.5f);

        Assert.AreEqual(full.a * 0.5f, half.a, 0.0001f);
        Assert.AreEqual(full.b, half.b, 0.0001f);
    }

    [Test]
    public void EveryToonMaterialOfAPartGetsTheTintOnTopAndKeepsItsOwnColor()
    {
        Renderer part = Part(ToonShader, new Color(0.41f, 0.41f, 0.28f), new Color(0.9f, 0.89f, 0.28f));
        var tint = new RendererTint(new[] { part });
        Color halfBlue = new Color(0.3f, 0.6f, 1f, 0.5f);

        tint.Apply(halfBlue);

        AssertColor(halfBlue, Block(part, 0).GetColor(OverlayColorId));
        AssertColor(halfBlue, Block(part, 1).GetColor(OverlayColorId));
        Assert.IsFalse(Block(part, 0).HasColor(BaseColorId), "El tinte va encima de la textura: el color propio del material no se toca.");
        Assert.IsFalse(Block(part, 1).HasColor(BaseColorId));
    }

    [Test]
    public void MaterialsWithoutTheOverlayBlendTheirOwnColorTowardsTheTint()
    {
        Color olive = new Color(0.41f, 0.41f, 0.28f);
        Color yellow = new Color(0.9f, 0.89f, 0.28f);
        Renderer part = Part(ShaderWithoutOverlay, olive, yellow);
        var tint = new RendererTint(new[] { part });
        Color blue = new Color(0.3f, 0.6f, 1f, 1f);

        tint.Apply(new Color(blue.r, blue.g, blue.b, 0.5f));

        AssertColor(Color.Lerp(olive, blue, 0.5f), Block(part, 0).GetColor(BaseColorId));
        AssertColor(Color.Lerp(yellow, blue, 0.5f), Block(part, 1).GetColor(BaseColorId));
    }

    [Test]
    public void DamageFlashFadesTheTintSoTheHitReadsAsUsual()
    {
        Color red = Color.red;
        Color original = new Color(0.41f, 0.41f, 0.28f);
        Renderer part = Part(ToonShader, original);
        var tint = new RendererTint(new[] { part });
        Color blue = new Color(0.3f, 0.6f, 1f, 0.6f);

        tint.Apply(blue, red, 0.5f);
        MaterialPropertyBlock halfway = Block(part, 0);
        tint.Apply(blue, red, 1f);
        MaterialPropertyBlock peak = Block(part, 0);

        AssertColor(new Color(blue.r, blue.g, blue.b, 0.3f), halfway.GetColor(OverlayColorId));
        AssertColor(Color.Lerp(original, red, 0.5f), halfway.GetColor(BaseColorId));
        Assert.AreEqual(0f, peak.GetColor(OverlayColorId).a, 0.0001f, "En el pico del destello se ve el color de daño, como sin tinte.");
        AssertColor(red, peak.GetColor(BaseColorId));
    }

    [Test]
    public void ClearingTheTintRemovesTheOverridesSoTheMaterialColorShowsAgain()
    {
        Renderer part = Part(ToonShader, Color.gray, Color.white);
        var tint = new RendererTint(new[] { part });
        tint.Apply(new Color(0f, 0f, 1f, 1f));

        tint.Clear();

        Assert.IsTrue(Block(part, 0).isEmpty);
        Assert.IsTrue(Block(part, 1).isEmpty);
    }

    [Test]
    public void WithoutTheOverlayTheFlashGoesFromTheTintedColorToTheDamageColor()
    {
        Color original = new Color(0.4f, 0.4f, 0.3f, 1f);
        Color tint = new Color(0.3f, 0.6f, 1f, 0.6f);

        Color rest = RendererTint.Compose(original, tint, Color.red, 0f);
        Color halfway = RendererTint.Compose(original, tint, Color.red, 0.5f);
        Color peak = RendererTint.Compose(original, tint, Color.red, 1f);

        AssertColor(Color.Lerp(original, new Color(0.3f, 0.6f, 1f, 1f), 0.6f), rest);
        AssertColor(Color.Lerp(rest, Color.red, 0.5f), halfway);
        AssertColor(Color.red, peak);
    }

    [Test]
    public void SandboxSyncComparesTheEnemyTintGradient()
    {
        CryoFieldConfig sandbox = AssetDatabase.LoadAssetAtPath<CryoFieldConfig>(SandboxCryoPath);
        Assert.IsNotNull(sandbox, SandboxCryoPath);
        Gradient original = sandbox.enemyTint.color;
        var changed = new Gradient();
        changed.SetKeys(new[] { new GradientColorKey(Color.red, 0f) }, new[] { new GradientAlphaKey(1f, 0f) });

        bool differsBefore = TintDiffers(SandboxDiffTool.Compare(false));
        bool differsAfterChange;
        try
        {
            sandbox.enemyTint.color = changed;
            differsAfterChange = TintDiffers(SandboxDiffTool.Compare(false));
        }
        finally
        {
            sandbox.enemyTint.color = original;
        }

        Assert.IsFalse(differsBefore, "Producción y sandbox empiezan con el mismo tinte.");
        Assert.IsTrue(differsAfterChange, "Un tinte cambiado en el sandbox debe aparecer en la sincronización.");
    }

    private static bool TintDiffers(SandboxDiffTool.DiffResult result)
    {
        return result.entries.Any(entry => entry.pair.label.Contains("CryoFieldConfig") && entry.propertyPath == "enemyTint.color");
    }

    private Renderer Part(string shader, params Color[] colors)
    {
        var part = new GameObject("Tint fixture");
        ownedObjects.Add(part);
        part.AddComponent<MeshFilter>();
        var renderer = part.AddComponent<MeshRenderer>();
        var materials = new Material[colors.Length];
        for (int i = 0; i < colors.Length; i++)
        {
            materials[i] = new Material(Shader.Find(shader));
            materials[i].SetColor(BaseColorId, colors[i]);
            ownedObjects.Add(materials[i]);
        }

        renderer.sharedMaterials = materials;
        return renderer;
    }

    private static MaterialPropertyBlock Block(Renderer renderer, int materialIndex)
    {
        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block, materialIndex);
        return block;
    }

    private static void AssertColor(Color expected, Color actual)
    {
        Assert.AreEqual(expected.r, actual.r, ColorTolerance, "r");
        Assert.AreEqual(expected.g, actual.g, ColorTolerance, "g");
        Assert.AreEqual(expected.b, actual.b, ColorTolerance, "b");
        Assert.AreEqual(expected.a, actual.a, ColorTolerance, "a");
    }
}
