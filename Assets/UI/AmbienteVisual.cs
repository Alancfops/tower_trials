using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Atmosfera aplicada a todas as cenas, sem precisar editá-las:
///  • pós-processamento (bloom nas tochas e luzes, vinheta, contraste e cor por andar);
///  • poeira/brasas flutuando na frente da câmera.
/// </summary>
public class AmbienteVisual : MonoBehaviour
{
    struct Clima
    {
        public Color filtro, particula;
        public float saturacao, contraste, vinheta, bloom, exposicao;
        public bool brasas;
    }

    static readonly Dictionary<string, Clima> Climas = new Dictionary<string, Clima>
    {
        { "SampleScene",          new Clima { filtro = new Color(0.96f, 0.98f, 1.00f),   particula = new Color(0.75f, 0.85f, 1f, 0.5f),  saturacao = 8,  contraste = 5, vinheta = 0.20f, bloom = 0.9f, exposicao = 0.2f } },
        { "scene2",               new Clima { filtro = new Color(1.00f, 0.98f, 0.96f),   particula = new Color(1f, 0.92f, 0.75f, 0.45f), saturacao = 6,  contraste = 6, vinheta = 0.22f, bloom = 0.8f, exposicao = 0.2f } },
        { "SceneGoblinFinal",     new Clima { filtro = new Color(1.00f, 0.97f, 0.92f),   particula = new Color(1f, 0.7f, 0.35f, 0.6f),   saturacao = 8,  contraste = 7, vinheta = 0.26f, bloom = 1f, brasas = true, exposicao = 0.2f } },
        { "SceneGolemInicial",    new Clima { filtro = new Color(0.96f, 0.98f, 1.00f),   particula = new Color(0.8f, 0.88f, 1f, 0.4f),   saturacao = 0,  contraste = 6, vinheta = 0.24f, bloom = 0.8f, exposicao = 0.2f } },
        { "SceneGolemFinal",      new Clima { filtro = new Color(1.00f, 0.96f, 0.91f),   particula = new Color(1f, 0.72f, 0.38f, 0.55f), saturacao = 6,  contraste = 7, vinheta = 0.26f, bloom = 1f, brasas = true, exposicao = 0.2f } },
        { "SceneGuardiaoInicial", new Clima { filtro = new Color(0.94f, 0.97f, 1.00f),   particula = new Color(0.6f, 0.8f, 1f, 0.55f),   saturacao = -4, contraste = 7, vinheta = 0.28f,  bloom = 1.1f, exposicao = 0.45f } },
        { "SceneFinalGame",       new Clima { filtro = new Color(1.00f, 0.94f, 0.94f),   particula = new Color(1f, 0.38f, 0.25f, 0.65f), saturacao = 10, contraste = 9, vinheta = 0.30f, bloom = 1.2f, brasas = true, exposicao = 0.45f } },
    };

    static Material materialParticula;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Instalar()
    {
        SceneManager.sceneLoaded -= AoCarregar;
        SceneManager.sceneLoaded += AoCarregar;
        AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void AoCarregar(Scene cena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single || FindAnyObjectByType<AmbienteVisual>() != null) return;
        if (!Climas.TryGetValue(cena.name, out var clima)) return;
        var go = new GameObject("Ambiente Visual");
        SceneManager.MoveGameObjectToScene(go, cena);
        go.AddComponent<AmbienteVisual>().Aplicar(clima);
    }

    void Aplicar(Clima c)
    {
        // ---- pós-processamento
        var cam = Camera.main;
        if (cam != null)
        {
            var dados = cam.GetUniversalAdditionalCameraData();
            if (dados != null) dados.renderPostProcessing = true;
        }

        var vol = gameObject.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        vol.sharedProfile = perfil;

        var bloom = perfil.Add<Bloom>(true);
        bloom.threshold.Override(0.82f);
        bloom.intensity.Override(c.bloom);
        bloom.scatter.Override(0.68f);

        var vin = perfil.Add<Vignette>(true);
        vin.intensity.Override(c.vinheta);
        vin.smoothness.Override(0.45f);
        vin.color.Override(new Color(0.02f, 0.0f, 0.03f));

        var cor = perfil.Add<ColorAdjustments>(true);
        cor.contrast.Override(c.contraste);
        cor.saturation.Override(c.saturacao);
        cor.colorFilter.Override(c.filtro);

        cor.postExposure.Override(c.exposicao);

        // ---- luz suave nos chefes (o Arkan, de armadura preta, sumia no fundo)
        foreach (var chefe in EnemyLife.Chefes)
        {
            if (chefe == null) continue;
            var corpo = chefe.GetComponent<Collider2D>();
            var luz = new GameObject("Luz do Chefe").AddComponent<Light2D>();
            luz.transform.SetParent(chefe.transform, false);
            luz.transform.position = corpo ? corpo.bounds.center : chefe.transform.position;
            luz.lightType = Light2D.LightType.Point;
            luz.pointLightOuterRadius = 5.5f;
            luz.pointLightInnerRadius = 0.5f;
            luz.intensity = 0.9f;
            luz.color = Color.Lerp(c.particula, Color.white, 0.55f);
        }

        // ---- partículas acompanhando a câmera
        if (cam != null) CriarParticulas(cam, c);
    }

    void CriarParticulas(Camera cam, Clima c)
    {
        var go = new GameObject("Poeira");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 9f);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        float h = cam.orthographic ? cam.orthographicSize * 2f : 10f;
        float w = h * Mathf.Max(1.3f, cam.aspect);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
        main.startSpeed = 0f;
        main.startSize = c.brasas ? new ParticleSystem.MinMaxCurve(0.04f, 0.1f) : new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = c.particula;
        main.maxParticles = 140;
        main.simulationSpace = ParticleSystemSimulationSpace.World; // não "anda" junto com a câmera
        main.gravityModifier = 0f;

        var em = ps.emission;
        em.rateOverTime = c.brasas ? 14f : 10f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(w * 1.3f, h * 1.2f, 0.1f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        vel.y = c.brasas ? new ParticleSystem.MinMaxCurve(0.15f, 0.45f) : new ParticleSystem.MinMaxCurve(-0.08f, 0.12f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var ruido = ps.noise;
        ruido.enabled = true;
        ruido.strength = 0.25f;
        ruido.frequency = 0.35f;
        ruido.scrollSpeed = 0.2f;

        var alfa = ps.colorOverLifetime;
        alfa.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        alfa.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.material = MaterialParticula();
        r.sortingOrder = 50; // na frente do cenário e dos personagens, atrás da UI
        r.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
    }

    static Material MaterialParticula()
    {
        if (materialParticula != null) return materialParticula;
        // Usa o mesmo material padrão de sprites do projeto (garantido no build).
        var tmp = new GameObject("tmp").AddComponent<SpriteRenderer>();
        var baseMat = tmp.sharedMaterial;
        DestroyImmediate(tmp.gameObject);
        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        materialParticula = shader != null ? new Material(shader) : new Material(baseMat);
        materialParticula.mainTexture = UiTema.Brilho.texture;
        return materialParticula;
    }
}
