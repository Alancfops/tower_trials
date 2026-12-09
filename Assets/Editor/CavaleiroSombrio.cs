using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Visual novo do 3º chefe (Guardião Perdido): o Cavaleiro Sombrio, em Assets/CavaleiroSombrio.
/// As tiras vêm da folha "Sprite Sheet do Cavaleiro Sombrio" reduzida à metade (pixel art no
/// tamanho dos outros personagens), com células de 114x86, tronco na coluna 66 e pés na
/// linha de baixo. Reescreve os clips do Guardião (mesmos GUIDs, então controller e cena não
/// mudam de referência), troca o sprite do Modelo e o retrato da barra de vida do chefe.
/// Ainda sem pulo, dano, especial e investida (ficam para quando todos os sprites estiverem definidos).
/// Menu: Tower Trials/Aplicar Cavaleiro Sombrio (3º chefe).
/// </summary>
public static class CavaleiroSombrio
{
    const string Pasta = "Assets/CavaleiroSombrio/";
    const string Clips = "Assets/Animacoes/Guardiao/";
    const string Cena = "Assets/SceneGuardiaoInicial.unity";
    const int CelW = 114, CelH = 86, PivoX = 66;
    const int AlturaPx = 57;   // altura do quadro parado (pluma até o pé), em px da tira

    [MenuItem("Tower Trials/Aplicar Cavaleiro Sombrio (3º chefe)")]
    public static void Aplicar()
    {
        var cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Single);
        var animChefe = Object.FindObjectsByType<Animator>(FindObjectsInactive.Include)
            .FirstOrDefault(a => a.runtimeAnimatorController && a.runtimeAnimatorController.name == "GuardiaoPerdidoController");
        if (animChefe == null) { Debug.LogError("[Cavaleiro] chefe com GuardiaoPerdidoController não encontrado"); return; }
        var modelo = animChefe.transform;
        var raiz = modelo.parent;
        var corpo = raiz.GetComponents<BoxCollider2D>().First(c => !c.isTrigger);

        // O cavaleiro parado fica da altura do colisor do chefe (o Modelo tem escala própria).
        float escala = Mathf.Abs(modelo.localScale.y);
        float ppu = AlturaPx / (corpo.size.y / escala);
        var pivo = new Vector2(PivoX / (float)CelW, 0f);
        Debug.Log($"[Cavaleiro] ppu={ppu:0.0} escalaModelo={escala:0.###} alturaColisor={corpo.size.y:0.00}");

        var idle = Fatiar("cavaleiro_idle", ppu, pivo);
        var andar = Fatiar("cavaleiro_andar", ppu, pivo);
        var basico = Fatiar("cavaleiro_basico", ppu, pivo);
        var forte = Fatiar("cavaleiro_forte", ppu, pivo);
        var morrer = Fatiar("cavaleiro_morrer", ppu, pivo);

        Clip(Clips + "GuardiaoIdle.anim", idle, 6, true);
        // A folha só tem corrida: o andar foi gerado do idle 0 (pernas balançando em fases
        // opostas, espada e capa presas ao corpo, leve sobe-e-desce).
        Clip(Clips + "GuardiaoAndando.anim", andar, 8, true);
        ChefeVisual.DefinirVelocidade(raiz.gameObject, 1.8f, "Cavaleiro");
        // Combo: ataque básico (0–5) emendado no ataque forte (6–9).
        // Golpe 1: corte baixo e arco grande (1–3). Golpe 2: arco descendo (8).
        Clip(Clips + "GuardiaoCombo.anim", basico.Concat(forte).ToArray(), 10, false,
            ("AtivarAtaque", 1), ("DesativarAtaque", 4), ("AtivarAtaque", 8), ("DesativarAtaque", 9));
        Clip(Clips + "GuardiaoMorte.anim", morrer, 10, false);
        // Hitbox: os dois golpes do combo (corte baixo e arco descendo).
        ChefeVisual.AjustarCombate(raiz.gameObject, modelo, idle[0], new[] { basico[2], basico[3], forte[2] }, "Cavaleiro", false);

        // Sprite inicial e tempo para a queda terminar antes de o chefe sumir.
        var sr = modelo.GetComponent<SpriteRenderer>();
        sr.sprite = idle[0];
        EditorUtility.SetDirty(sr);
        var vida = raiz.GetComponent<EnemyLife>();
        if (vida)
        {
            var so = new SerializedObject(vida);
            var p = so.FindProperty("tempoAnimacaoMorte");
            // cai (0,5 s) e fica 0,4 s no chão antes de sumir
            if (p != null) { p.floatValue = morrer.Length / 10f + 0.4f; so.ApplyModifiedProperties(); }
        }

        // Retrato da barra de vida: era a cabeça de outro cavaleiro.
        var retrato = Retrato();
        var img = raiz.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name.StartsWith("cabe"));
        if (img && retrato)
        {
            img.sprite = retrato;
            img.preserveAspect = true;
            EditorUtility.SetDirty(img);
        }
        else Debug.LogWarning("[Cavaleiro] retrato da barra não trocado");

        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        AssetDatabase.SaveAssets();
        Debug.Log("[Cavaleiro] Cavaleiro Sombrio aplicado ao 3º chefe");
    }

    static void Importar(TextureImporter imp, float ppu, SpriteImportMode modo)
    {
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = modo;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
    }

    static Sprite Retrato()
    {
        string caminho = Pasta + "cavaleiro_retrato.png";
        AssetDatabase.ImportAsset(caminho);
        Importar((TextureImporter)AssetImporter.GetAtPath(caminho), 100, SpriteImportMode.Single);
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }

    static Sprite[] Fatiar(string nome, float ppu, Vector2 pivo)
    {
        string caminho = Pasta + nome + ".png";
        AssetDatabase.ImportAsset(caminho);
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        Importar(imp, ppu, SpriteImportMode.Multiple);

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        int n = tex.width / CelW;
        var fab = new SpriteDataProviderFactories(); fab.Init();
        var dp = fab.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var antigos = dp.GetSpriteRects().ToDictionary(r => r.name);
        var novos = new List<SpriteRect>();
        for (int i = 0; i < n; i++)
        {
            string nm = $"{nome}_{i}";
            var r = antigos.TryGetValue(nm, out var a) ? a : new SpriteRect { spriteID = GUID.Generate() };
            r.name = nm; r.rect = new Rect(i * CelW, 0, CelW, CelH);
            r.alignment = SpriteAlignment.Custom; r.pivot = pivo;
            novos.Add(r);
        }
        dp.SetSpriteRects(novos.ToArray());
        dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?
          .SetNameFileIdPairs(novos.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        dp.Apply();
        imp.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(caminho).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
    }

    static void Clip(string caminho, Sprite[] quadros, float fps, bool loop, params (string fn, int quadro)[] eventos)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
        if (clip == null) { Debug.LogError($"[Cavaleiro] clip não encontrado: {caminho}"); return; }
        clip.ClearCurves();
        clip.frameRate = fps;
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = quadros.Select((s, i) => new ObjectReferenceKeyframe { time = i / fps, value = s }).ToList();
        keys.Add(new ObjectReferenceKeyframe { time = quadros.Length / fps, value = quadros[^1] });
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        var cfg = AnimationUtility.GetAnimationClipSettings(clip);
        cfg.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, cfg);
        AnimationUtility.SetAnimationEvents(clip,
            eventos.Select(e => new AnimationEvent { functionName = e.fn, time = e.quadro / fps }).ToArray());
        EditorUtility.SetDirty(clip);
    }
}
