using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Visual novo do herói (cavaleiro de armadura prateada e capa vermelha), em
/// Assets/Heroi. As tiras têm células de 96x64 com os pés na linha de baixo; o pivô
/// é calculado para que os pés caiam na base do colisor do Player (nada de flutuar).
/// Reaproveita os clips e o controller atuais (mesmos GUIDs), então as cenas não mudam
/// de referência; só o sprite inicial do Player é trocado em cada cena.
/// Menu: Tower Trials/Aplicar herói novo.
/// </summary>
public static class HeroiNovo
{
    const string Pasta = "Assets/Heroi/";
    const string Clips = "Assets/Knight Files/Knight PNG/";
    const int CelW = 96, CelH = 64;
    const int AlturaPx = 46;          // altura do quadro parado (pluma até o pé)
    const float AlturaMundo = 1.9f;   // altura na tela, em unidades

    static readonly string[] Cenas =
    {
        "Assets/Scenes/SampleScene.unity", "Assets/scene2.unity", "Assets/SceneGoblinFinal.unity",
        "Assets/SceneGolemInicial.unity", "Assets/SceneGolemFinal.unity",
        "Assets/SceneGuardiaoInicial.unity", "Assets/SceneFinalGame.unity"
    };

    [MenuItem("Tower Trials/Aplicar herói novo")]
    public static void Aplicar()
    {
        // Medidas do Player (iguais em todas as cenas)
        EditorSceneManager.OpenScene(Cenas[0], OpenSceneMode.Single);
        var player = GameObject.FindGameObjectWithTag("Player");
        var corpo = player.GetComponents<Collider2D>().First(c => !c.isTrigger);
        float baseY, centroX = corpo.offset.x;
        if (corpo is CircleCollider2D cc) baseY = cc.offset.y - cc.radius;
        else if (corpo is CapsuleCollider2D cp) baseY = cp.offset.y - cp.size.y / 2f;
        else baseY = ((BoxCollider2D)corpo).offset.y - ((BoxCollider2D)corpo).size.y / 2f;
        float escala = Mathf.Abs(player.transform.localScale.y);
        float ppu = AlturaPx / (AlturaMundo / escala);
        var pivo = new Vector2((CelW / 2f - centroX * ppu) / CelW, (-baseY * ppu) / CelH);
        Debug.Log($"[Heroi] ppu={ppu:0.0} pivo={pivo} base={baseY:0.000}");

        var parado = Fatiar("heroi_parado", ppu, pivo);
        var correndo = Fatiar("heroi_correndo", ppu, pivo);
        var ataque = Fatiar("heroi_ataque", ppu, pivo);
        var pulo = Fatiar("heroi_pulo", ppu, pivo);
        var morte = Fatiar("heroi_morte", ppu, pivo);

        Clip(Clips + "Parado.anim", parado, 6, true);
        Clip(Clips + "Mover.anim", correndo, 20, true); // passada acompanha os 6 u/s
        // levanta a espada (0) → golpe (1–2) → estocada (3) → volta (4)
        Clip(Clips + "Attack.anim", ataque, 14, false, ("AtivarAtaque", 1), ("DesativarAtaque", 4));
        Clip(Clips + "Pular.anim", pulo, 8, true);
        Clip(Clips + "PularAtacando.anim", new[] { ataque[1], ataque[2] }, 12, true);
        var cMorte = Clip(Pasta + "HeroiMorte.anim", morte, 8, false);
        EstadoMorte(cMorte);

        foreach (var c in Cenas)
        {
            var cena = EditorSceneManager.OpenScene(c, OpenSceneMode.Single);
            var p = GameObject.FindGameObjectWithTag("Player");
            var sr = p ? p.GetComponent<SpriteRenderer>() : null;
            if (sr == null) { Debug.LogWarning($"[Heroi] {c}: Player sem SpriteRenderer"); continue; }
            var col = p.GetComponents<Collider2D>().First(x => !x.isTrigger);
            if (Mathf.Abs(Mathf.Abs(p.transform.localScale.y) - escala) > 0.01f || Mathf.Abs(col.offset.x - centroX) > 0.01f)
                Debug.LogWarning($"[Heroi] {c}: Player com escala/colisor diferente da SampleScene");
            sr.sprite = parado[0];
            EditorUtility.SetDirty(sr);
            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Heroi] herói novo aplicado");
    }

    static Sprite[] Fatiar(string nome, float ppu, Vector2 pivo)
    {
        string caminho = Pasta + nome + ".png";
        AssetDatabase.ImportAsset(caminho);
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();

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

    static AnimationClip Clip(string caminho, Sprite[] quadros, float fps, bool loop, params (string fn, int quadro)[] eventos)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
        bool novo = clip == null;
        if (novo) clip = new AnimationClip();
        else clip.ClearCurves();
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
        if (novo) AssetDatabase.CreateAsset(clip, caminho);
        else EditorUtility.SetDirty(clip);
        return clip;
    }

    /// <summary>Estado "Morrendo" (gatilho "morrendo") no controller do herói.</summary>
    static void EstadoMorte(AnimationClip clip)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/PersonagemController.controller");
        if (!ctrl.parameters.Any(p => p.name == "morrendo"))
            ctrl.AddParameter("morrendo", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var st = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Morrendo");
        if (st == null)
        {
            st = sm.AddState("Morrendo");
            var t = sm.AddAnyStateTransition(st);
            t.hasExitTime = false; t.duration = 0f; t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0, "morrendo");
        }
        st.motion = clip;
        EditorUtility.SetDirty(ctrl);
    }
}
