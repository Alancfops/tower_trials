using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Aplica as melhorias dos andares de uma vez (pode rodar de novo: é idempotente).
///  1. Sprites dos chefes: Arkan = sprite próprio (Assets/Arkan), Guardião = Medieval King.
///     As sheets são refatiadas em grade com pivô nos pés (antes cada quadro tinha um tamanho
///     e pivô no centro, e o sprite "pulava" entre quadros).
///  2. Vida dos golens.
///  3. Mais inimigos por andar.
///  4. Tema visual por andar (luz, cores, céu, decoração e espinhos no chão).
///     As plataformas soltas no ar foram removidas (quebravam a imersão); quem estava
///     em cima delas desce para o chão.
/// Menu: Tower Trials/Aplicar melhorias dos andares. Linha de comando:
///   Unity -batchmode -projectPath . -executeMethod MelhoriasAndares.AplicarTudo -quit
/// </summary>
public static class MelhoriasAndares
{
    const string PastaAnim = "Assets/Animacoes";
    const string Hooded = "Assets/Hooded Knight Sprites/Spritesheets/";
    const string King = "Assets/Medieval King Pack 2/Medieval King Pack 2/Sprites/";
    const string Deco = "Assets/Medieval_Castle_Asset_Pack/Medieval_Castle_Asset_Pack/Decorations/";
    const string NomeCenario = "Cenario do Andar (gerado)";
    const string NomeExtra = "Inimigo Extra";

    // ------------------------------------------------------------------ entrada

    [MenuItem("Tower Trials/Aplicar melhorias dos andares")]
    public static void AplicarTudo()
    {
        // 1) Medidas atuais dos chefes (antes de refatiar as sheets).
        var medidaArkan = MedirChefe("Assets/SceneFinalGame.unity", "InimigoFinalController");
        var medidaGuardiao = MedirChefe("Assets/SceneGuardiaoInicial.unity", "GuardiaoController");

        // 2) Sheets em grade + animações + controllers.
        var arkan = CriarArkan();
        var guardiao = CriarGuardiao();
        tipos["cavaleiro"] = CriarCavaleiro();
        tipos["esqueleto"] = CriarEsqueleto();

        // 3) Cenas.
        CenarioCastelo.ImportarTexturas();
        foreach (var tema in Temas())
        {
            var cena = EditorSceneManager.OpenScene(tema.cena, OpenSceneMode.Single);
            Debug.Log($"[Melhorias] {tema.cena}");

            AjustarVidaGolens();
            if (tema.cena.EndsWith("SceneFinalGame.unity")) AplicarChefe("InimigoFinalController", arkan, medidaArkan);
            if (tema.cena.EndsWith("SceneGuardiaoInicial.unity")) AplicarChefe("GuardiaoController", guardiao, medidaGuardiao);
            AdicionarInimigos(cena, tema);
            AplicarTema(tema);

            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Melhorias] concluído");
    }

    /// <summary>Só o cenário (fundo, espinhos, tochas), sem mexer em chefes nem inimigos.</summary>
    [MenuItem("Tower Trials/Aplicar cenário do castelo")]
    public static void AplicarCenario()
    {
        CenarioCastelo.ImportarTexturas();
        foreach (var tema in Temas())
        {
            var cena = EditorSceneManager.OpenScene(tema.cena, OpenSceneMode.Single);
            AplicarTema(tema);
            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Castelo] cenário aplicado");
    }

    // ------------------------------------------------------------------ sheets

    class Fatia
    {
        public Sprite[] quadros;
        public float alturaPx; // altura visível do 1º quadro, em pixels
    }

    /// <summary>Refatia uma sheet de uma linha em células iguais, com pivô nos pés do 1º quadro.</summary>
    static Fatia Fatiar(string caminho, int celW, int celH)
    {
        AssetDatabase.ImportAsset(caminho);
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 100;
        imp.filterMode = FilterMode.Point;               // pixel art nítido
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();

        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(caminho));
        int colunas = tex.width / celW;

        // Caixa visível de cada célula
        var caixas = new RectInt?[colunas];
        for (int c = 0; c < colunas; c++)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = 0; y < Mathf.Min(celH, tex.height); y++)
                for (int x = c * celW; x < (c + 1) * celW; x++)
                    if (tex.GetPixel(x, y).a > 0.1f)
                    {
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                        minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                    }
            if (maxX >= 0) caixas[c] = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        var primeira = caixas.First(b => b.HasValue).Value;
        var pivo = new Vector2(
            ((primeira.x % celW) + primeira.width * 0.5f) / celW,
            (float)primeira.y / celH);

        var fabrica = new SpriteDataProviderFactories();
        fabrica.Init();
        var dp = fabrica.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var antigos = dp.GetSpriteRects().OrderBy(r => r.rect.x).ToList();

        string baseNome = Path.GetFileNameWithoutExtension(caminho);
        var novos = new List<SpriteRect>();
        int i = 0;
        for (int c = 0; c < colunas; c++)
        {
            if (!caixas[c].HasValue) continue;
            // Reaproveita o ID dos sprites antigos (mantém referências de clips antigos).
            var r = i < antigos.Count && antigos.Count == caixas.Count(b => b.HasValue) ? antigos[i] : new SpriteRect { spriteID = GUID.Generate() };
            r.name = $"{baseNome}_{i}";
            r.rect = new Rect(c * celW, 0, celW, Mathf.Min(celH, tex.height));
            r.alignment = SpriteAlignment.Custom;
            r.pivot = pivo;
            r.border = Vector4.zero;
            novos.Add(r);
            i++;
        }
        dp.SetSpriteRects(novos.ToArray());

        // Tabela nome→ID (necessária para sprites novos)
        var nomes = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nomes != null)
            nomes.SetNameFileIdPairs(novos.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));

        dp.Apply();
        imp.SaveAndReimport();

        var quadros = AssetDatabase.LoadAllAssetsAtPath(caminho).OfType<Sprite>()
            .OrderBy(s => s.rect.x).ToArray();
        Object.DestroyImmediate(tex);
        return new Fatia { quadros = quadros, alturaPx = primeira.height };
    }

    // ------------------------------------------------------------------ animações

    class Chefe
    {
        public RuntimeAnimatorController controller;
        public Sprite spriteInicial;
        public float alturaPx;
        public float alturaMinima = 3.8f;
    }

    /// <summary>Arkan: sprite próprio (Assets/Arkan, 64 px de altura). As tiras saem das
    /// poses parada e de investida, com os pés alinhados no mesmo ponto em todos os quadros.</summary>
    static Chefe CriarArkan()
    {
        var idle = Fatiar("Assets/Arkan/arkan_idle.png", 128, 64);
        var run = Fatiar("Assets/Arkan/arkan_andando.png", 128, 64);
        var atk = Fatiar("Assets/Arkan/arkan_ataque.png", 128, 64);

        string pasta = Pasta("Arkan");
        var cIdle = Clip(pasta + "/ArkanIdle.anim", idle.quadros, 5, true);
        var cRun = Clip(pasta + "/ArkanAndando.anim", run.quadros, 8, true);
        // preparo (0–2) → estocada (3–5) → volta (6)
        var cAtk = Clip(pasta + "/ArkanAtaque.anim", atk.quadros, 9, false,
            ("AtivarAtaque", 3), ("DesativarAtaque", 6));

        var ctrl = Controller(pasta + "/ArkanController.controller", cIdle, cRun, cAtk, null);
        return new Chefe { controller = ctrl, spriteInicial = idle.quadros[0], alturaPx = idle.alturaPx, alturaMinima = 4f };
    }

    /// <summary>Troca só o sprite do Arkan na sala do trono (mantém posição e colisores).</summary>
    [MenuItem("Tower Trials/Aplicar sprite do Arkan")]
    public static void AplicarArkan()
    {
        var chefe = CriarArkan();
        var cena = EditorSceneManager.OpenScene("Assets/SceneFinalGame.unity", OpenSceneMode.Single);
        var anim = AnimatorDoChefe("ArkanController") ?? AnimatorDoChefe("InimigoFinalController");
        if (anim == null) { Debug.LogError("[Arkan] chefe não encontrado"); return; }
        anim.runtimeAnimatorController = chefe.controller;
        var sr = anim.GetComponent<SpriteRenderer>();
        sr.sprite = chefe.spriteInicial; sr.flipX = false;
        float escala = chefe.alturaMinima / (chefe.alturaPx / 100f);
        anim.transform.localScale = new Vector3(escala, escala, 1f);
        var srRaiz = anim.GetComponentInParent<EnemyLife>(true).GetComponent<SpriteRenderer>();
        if (srRaiz) srRaiz.sprite = chefe.spriteInicial;
        EditorUtility.SetDirty(anim); EditorUtility.SetDirty(sr); EditorUtility.SetDirty(anim.transform);
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Arkan] sprite novo aplicado, escala {escala:0.00}");
    }

    static Chefe CriarGuardiao()
    {
        var idle = Fatiar(King + "Idle.png", 160, 111);
        var run = Fatiar(King + "Run.png", 160, 111);
        var atk1 = Fatiar(King + "Attack1.png", 160, 111);
        var atk2 = Fatiar(King + "Attack2.png", 160, 111);
        var morte = Fatiar(King + "Death.png", 160, 111);

        string pasta = Pasta("Guardiao");
        var cIdle = Clip(pasta + "/GuardiaoIdle.anim", idle.quadros, 10, true);
        var cRun = Clip(pasta + "/GuardiaoAndando.anim", run.quadros, 12, true);
        // GDD: "sequência de 2–3 golpes de espada" → Attack1 + Attack2 em sequência, 2 janelas de dano.
        var combo = atk1.quadros.Concat(atk2.quadros).ToArray();
        var cAtk = Clip(pasta + "/GuardiaoCombo.anim", combo, 9, false,
            ("AtivarAtaque", 2), ("DesativarAtaque", 3), ("AtivarAtaque", 6), ("DesativarAtaque", 7.5f));
        var cMorte = Clip(pasta + "/GuardiaoMorte.anim", morte.quadros, 10, false);

        var ctrl = Controller(pasta + "/GuardiaoPerdidoController.controller", cIdle, cRun, cAtk, cMorte);
        return new Chefe { controller = ctrl, spriteInicial = idle.quadros[0], alturaPx = idle.alturaPx };
    }

    // ------------------------------------------------------------------ inimigos novos

    /// <summary>Visual + atributos de um tipo de inimigo comum criado a partir de um goblin.</summary>
    class TipoInimigo
    {
        public RuntimeAnimatorController controller;
        public Sprite sprite;
        public float alturaPx;
        public float altura;        // altura visível no mundo
        public float largura;       // largura do corpo
        public float alcance;       // comprimento da hitbox do golpe
        public int vida, dano;
        public float velocidade, tempoMorte, tempoEntreAtaques;
    }

    static readonly Dictionary<string, TipoInimigo> tipos = new Dictionary<string, TipoInimigo>();

    const string KnightPack = "Assets/Knight 2D Pixel Art/Knight 2D Pixel Art/Sprites/with_outline/";
    const string SkelPack = "Assets/Skeletons_Free_Pack/Skeletons_Free_Pack/Skeleton_Sword/Skeleton_White/Skeleton_Without_VFX/";

    // Cavaleiros da guarda do rei (andar do Guardião Perdido).
    static TipoInimigo CriarCavaleiro()
    {
        var idle = Fatiar(KnightPack + "IDLE.png", 96, 84);
        var walk = Fatiar(KnightPack + "WALK.png", 96, 84);
        var atk = Fatiar(KnightPack + "ATTACK 1.png", 96, 84);
        var morte = Fatiar(KnightPack + "DEATH.png", 96, 84);
        string pasta = Pasta("Cavaleiro");
        var ctrl = Controller(pasta + "/CavaleiroController.controller",
            Clip(pasta + "/CavaleiroIdle.anim", idle.quadros, 9, true),
            Clip(pasta + "/CavaleiroAndando.anim", walk.quadros, 11, true),
            // golpe largo: lâmina na frente nos quadros 3–5
            Clip(pasta + "/CavaleiroAtaque.anim", atk.quadros, 11, false, ("AtivarAtaque", 3), ("DesativarAtaque", 5.5f)),
            Clip(pasta + "/CavaleiroMorte.anim", morte.quadros, 14, false));
        return new TipoInimigo
        {
            controller = ctrl, sprite = idle.quadros[0], alturaPx = idle.alturaPx,
            altura = 1.65f, largura = 0.9f, alcance = 1.5f,
            vida = 7, dano = 2, velocidade = 2.3f, tempoMorte = 0.9f, tempoEntreAtaques = 1.1f,
        };
    }

    // Esqueletos de Arkan (sala do trono).
    static TipoInimigo CriarEsqueleto()
    {
        var idle = Fatiar(SkelPack + "Skeleton_01_White_Idle.png", 96, 64);
        var walk = Fatiar(SkelPack + "Skeleton_01_White_Walk.png", 96, 64);
        var atk = Fatiar(SkelPack + "Skeleton_01_White_Attack1.png", 96, 64);
        var morte = Fatiar(SkelPack + "Skeleton_01_White_Die.png", 96, 64);
        string pasta = Pasta("Esqueleto");
        var ctrl = Controller(pasta + "/EsqueletoController.controller",
            Clip(pasta + "/EsqueletoIdle.anim", idle.quadros, 9, true),
            Clip(pasta + "/EsqueletoAndando.anim", walk.quadros, 12, true),
            // estocada: espada estendida nos quadros 5–8
            Clip(pasta + "/EsqueletoAtaque.anim", atk.quadros, 13, false, ("AtivarAtaque", 5), ("DesativarAtaque", 8.5f)),
            Clip(pasta + "/EsqueletoMorte.anim", morte.quadros, 15, false));
        return new TipoInimigo
        {
            controller = ctrl, sprite = idle.quadros[0], alturaPx = idle.alturaPx,
            altura = 1.55f, largura = 0.7f, alcance = 1.7f,
            vida = 5, dano = 1, velocidade = 2.7f, tempoMorte = 0.9f, tempoEntreAtaques = 0.9f,
        };
    }

    /// <summary>Transforma um clone de goblin no tipo pedido, mantendo os pés onde estavam.</summary>
    static void Converter(GameObject g, TipoInimigo t)
    {
        // Corpo em caixa, alto o bastante para ser atingido na cabeça (o goblin usa um círculo).
        var circ = g.GetComponent<CircleCollider2D>();
        float baseY = circ ? circ.offset.y - circ.radius : -0.7f;
        if (circ) Object.DestroyImmediate(circ);
        var corpo = g.GetComponents<BoxCollider2D>().FirstOrDefault(b => !b.isTrigger) ?? g.AddComponent<BoxCollider2D>();
        corpo.size = new Vector2(t.largura, t.altura * 0.92f);
        corpo.offset = new Vector2(0f, baseY + corpo.size.y * 0.5f);

        var modelo = g.transform.Find("Modelo");
        var anim = modelo.GetComponent<Animator>();
        anim.runtimeAnimatorController = t.controller;
        var sr = modelo.GetComponent<SpriteRenderer>();
        sr.sprite = t.sprite; sr.flipX = false;
        float esc = t.altura / (t.alturaPx / 100f);
        modelo.localScale = new Vector3(esc, esc, 1f);
        modelo.localPosition = new Vector3(0f, baseY, 0f);
        var srRaiz = g.GetComponent<SpriteRenderer>();
        if (srRaiz) srRaiz.sprite = t.sprite;

        var ia = g.GetComponent<Inimigo>();
        var soIa = new SerializedObject(ia);
        soIa.FindProperty("velocidade").floatValue = t.velocidade;
        soIa.FindProperty("raioAtaque").floatValue = t.alcance * 0.85f;
        soIa.FindProperty("tempoEntreAtaques").floatValue = t.tempoEntreAtaques;
        soIa.FindProperty("tempoReacao").floatValue = 0.35f;
        soIa.ApplyModifiedPropertiesWithoutUndo();

        var pe = (Transform)soIa.FindProperty("peDoInimigo").objectReferenceValue;
        if (pe) pe.localPosition = new Vector3(0f, baseY - 0.05f, 0f);

        var area = ia.ataqueArea;
        if (area)
        {
            area.transform.localScale = Vector3.one;
            area.transform.localPosition = new Vector3(t.alcance * 0.5f + 0.15f, baseY + t.altura * 0.45f, 0f);
            var bc = area.GetComponent<BoxCollider2D>();
            bc.offset = Vector2.zero;
            bc.size = new Vector2(t.alcance, t.altura * 0.7f);
            var ai = area.GetComponent<AtaqueInimigo>();
            var soA = new SerializedObject(ai);
            soA.FindProperty("dano").intValue = t.dano;
            soA.ApplyModifiedPropertiesWithoutUndo();
        }

        var vida = g.GetComponent<EnemyLife>();
        var soV = new SerializedObject(vida);
        soV.FindProperty("maxLife").intValue = t.vida;
        soV.FindProperty("tempoAnimacaoMorte").floatValue = t.tempoMorte;
        soV.ApplyModifiedPropertiesWithoutUndo();

        // barrinha de vida acima da cabeça
        if (vida.greenbar)
        {
            var canvas = vida.greenbar.canvas.transform;
            float topoBarra = vida.greenbar.rectTransform.position.y - g.transform.position.y;
            float alvo = baseY + t.altura + 0.3f;
            canvas.localPosition += new Vector3(0f, (alvo - topoBarra) / Mathf.Max(0.01f, g.transform.lossyScale.y), 0f);
        }
        EditorUtility.SetDirty(g);
    }

    static string Pasta(string nome)
    {
        if (!AssetDatabase.IsValidFolder(PastaAnim)) AssetDatabase.CreateFolder("Assets", "Animacoes");
        string p = PastaAnim + "/" + nome;
        if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder(PastaAnim, nome);
        return p;
    }

    static AnimationClip Clip(string caminho, Sprite[] quadros, float fps, bool loop, params (string fn, float quadro)[] eventos)
    {
        // Reaproveita o asset (mantém o GUID referenciado pelos controllers).
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
        bool novo = clip == null;
        if (novo) clip = new AnimationClip();
        else clip.ClearCurves();
        clip.frameRate = fps;
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = quadros.Select((s, i) => new ObjectReferenceKeyframe { time = i / fps, value = s }).ToList();
        keys.Add(new ObjectReferenceKeyframe { time = quadros.Length / fps, value = quadros[quadros.Length - 1] });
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

    static AnimatorController Controller(string caminho, AnimationClip idle, AnimationClip andar, AnimationClip ataque, AnimationClip morte)
    {
        // Reaproveita o asset (mantém o GUID referenciado pelas cenas).
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(caminho);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(caminho);
        else
        {
            foreach (var p in ctrl.parameters.ToArray()) ctrl.RemoveParameter(p);
            var sm0 = ctrl.layers[0].stateMachine;
            foreach (var t0 in sm0.anyStateTransitions.ToArray()) sm0.RemoveAnyStateTransition(t0);
            foreach (var st in sm0.states.ToArray()) sm0.RemoveState(st.state);
        }
        ctrl.AddParameter("andando", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("atacando", AnimatorControllerParameterType.Trigger);
        if (morte) ctrl.AddParameter("morrendo", AnimatorControllerParameterType.Trigger);

        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        var sAndar = sm.AddState("Andando"); sAndar.motion = andar;
        var sAtk = sm.AddState("Atacando"); sAtk.motion = ataque;
        sm.defaultState = sIdle;

        var t = sIdle.AddTransition(sAndar); Rapida(t); t.AddCondition(AnimatorConditionMode.If, 0, "andando");
        t = sAndar.AddTransition(sIdle); Rapida(t); t.AddCondition(AnimatorConditionMode.IfNot, 0, "andando");

        var ta = sm.AddAnyStateTransition(sAtk); Rapida(ta); ta.canTransitionToSelf = false;
        ta.AddCondition(AnimatorConditionMode.If, 0, "atacando");
        t = sAtk.AddTransition(sIdle); t.hasExitTime = true; t.exitTime = 1f; t.duration = 0f;

        if (morte)
        {
            var sMorte = sm.AddState("Morrendo"); sMorte.motion = morte;
            var tm = sm.AddAnyStateTransition(sMorte); Rapida(tm); tm.canTransitionToSelf = false;
            tm.AddCondition(AnimatorConditionMode.If, 0, "morrendo");
        }
        return ctrl;
    }

    static void Rapida(AnimatorStateTransition t)
    {
        t.hasExitTime = false;
        t.duration = 0f;
        t.exitTime = 0f;
    }

    // ------------------------------------------------------------------ chefes na cena

    class Medida { public float altura, pes; }

    static Animator AnimatorDoChefe(string nomeController) =>
        Object.FindObjectsByType<Animator>(FindObjectsInactive.Include)
            .FirstOrDefault(a => a.runtimeAnimatorController && a.runtimeAnimatorController.name == nomeController
                                 && a.GetComponentInParent<EnemyLife>(true) != null
                                 && a.GetComponentInParent<EnemyLife>(true).gameObject.activeSelf);

    static Medida MedirChefe(string cena, string nomeController)
    {
        EditorSceneManager.OpenScene(cena, OpenSceneMode.Single);
        var anim = AnimatorDoChefe(nomeController);
        if (anim == null) { Debug.LogWarning($"[Melhorias] chefe {nomeController} não achado (já aplicado?)"); return null; }
        var sr = anim.GetComponent<SpriteRenderer>();
        var t = anim.transform;
        var sp = sr.sprite;
        // Altura visível pelos pixels (o rect pode ter sobra transparente).
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sp.texture)));
        int minY = int.MaxValue, maxY = -1;
        var r = sp.rect;
        for (int y = (int)r.y; y < (int)(r.y + r.height); y++)
            for (int x = (int)r.x; x < (int)(r.x + r.width); x++)
                if (tex.GetPixel(x, y).a > 0.1f) { minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
        Object.DestroyImmediate(tex);
        float escala = Mathf.Abs(t.localScale.y), ppu = sp.pixelsPerUnit;
        return new Medida
        {
            altura = (maxY - minY + 1) / ppu * escala,
            pes = t.localPosition.y + (minY - r.y - sp.pivot.y) / ppu * escala,
        };
    }

    static void AplicarChefe(string nomeController, Chefe chefe, Medida medida)
    {
        if (medida == null) return;
        var anim = AnimatorDoChefe(nomeController);
        if (anim == null) return;

        anim.runtimeAnimatorController = chefe.controller;
        var sr = anim.GetComponent<SpriteRenderer>();
        sr.sprite = chefe.spriteInicial;
        sr.flipX = false;

        var t = anim.transform;
        // Chefe precisa ter presença: no mínimo ~2,3x a altura do jogador.
        float altura = Mathf.Max(medida.altura, chefe.alturaMinima);
        float escala = altura / (chefe.alturaPx / 100f);
        t.localScale = new Vector3(escala, escala, 1f);
        // pivô novo = pés → apoia os pés na base do colisor do corpo (é ela que toca o chão)
        float pes = medida.pes;
        var corpo = anim.GetComponentInParent<EnemyLife>(true).GetComponents<Collider2D>().FirstOrDefault(c => !c.isTrigger);
        if (corpo is BoxCollider2D bx) pes = bx.offset.y - bx.size.y * 0.5f;
        else if (corpo is CircleCollider2D cc) pes = cc.offset.y - cc.radius;
        else if (corpo is CapsuleCollider2D cp) pes = cp.offset.y - cp.size.y * 0.5f;
        t.localPosition = new Vector3(t.localPosition.x, pes, t.localPosition.z);

        // Sprite da raiz (desligado) acompanha, para o ícone no editor.
        var raiz = anim.GetComponentInParent<EnemyLife>(true);
        var srRaiz = raiz.GetComponent<SpriteRenderer>();
        if (srRaiz) srRaiz.sprite = chefe.spriteInicial;

        EditorUtility.SetDirty(anim); EditorUtility.SetDirty(sr); EditorUtility.SetDirty(t);
        Debug.Log($"[Melhorias] {nomeController} → {chefe.controller.name}, escala {escala:0.00}");
    }

    // ------------------------------------------------------------------ golens

    static void AjustarVidaGolens()
    {
        foreach (var vida in Object.FindObjectsByType<EnemyLife>(FindObjectsInactive.Include))
        {
            var anim = vida.GetComponentInChildren<Animator>(true);
            string ctrl = anim && anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "";
            int nova = ctrl == "GolemUmController" ? 8 : ctrl == "GolemBossController" ? 70 : -1;
            if (nova < 0 || vida.maxLife == nova) continue;
            vida.maxLife = nova;
            EditorUtility.SetDirty(vida);
        }
    }

    // ------------------------------------------------------------------ inimigos extras

    static void AdicionarInimigos(Scene cena, Tema tema)
    {
        foreach (var velho in cena.GetRootGameObjects().Where(g => g.name.StartsWith(NomeExtra)))
            Object.DestroyImmediate(velho);

        // Troca os inimigos comuns originais (golens/goblins) pelo tipo do andar.
        var lista = tema.inimigos.ToList();
        if (tema.trocarComunsPor != null)
        {
            foreach (var v in Object.FindObjectsByType<EnemyLife>(FindObjectsInactive.Include))
            {
                var go = v.gameObject;
                if (go.scene != cena || go.transform.parent != null || go.name.StartsWith(NomeExtra)) continue;
                bool jaTrocado = go.name.EndsWith(MarcaTrocado);
                if (!jaTrocado && (!go.activeSelf || v.maxLife >= 15)) continue;
                var c = go.GetComponent<Collider2D>();
                float pes = c ? c.bounds.min.y : go.transform.position.y;
                lista.Add((go.transform.position.x, tema.trocarComunsPor));
                pesOriginais[lista.Count - 1] = pes;
                if (!jaTrocado) go.name += MarcaTrocado;
                go.SetActive(false);
                EditorUtility.SetDirty(go);
            }
        }

        int n = 0;
        for (int idx = 0; idx < lista.Count; idx++)
        {
            var (x, tipo) = lista[idx];
            bool novoTipo = tipos.ContainsKey(tipo);
            var modelo = Modelo(cena, novoTipo ? "goblin" : tipo);
            if (modelo == null) { Debug.LogWarning($"[Melhorias] sem modelo '{tipo}' para {tema.cena}"); continue; }

            var novo = Object.Instantiate(modelo);
            if (novo.scene != cena) SceneManager.MoveGameObjectToScene(novo, cena);
            novo.name = $"{NomeExtra} {++n} ({tipo})";
            novo.SetActive(true);
            novo.transform.position = new Vector3(x, modelo.transform.position.y, modelo.transform.position.z);

            // referência ao player pode ter vindo de outra cena: o script acha pela tag
            var ia = novo.GetComponent<Inimigo>();
            if (ia && (ia.player == null || ia.player.gameObject.scene != cena)) ia.player = null;

            if (novoTipo)
            {
                float pesModelo = novo.GetComponent<Collider2D>().bounds.min.y;
                Converter(novo, tipos[tipo]);
                // assenta os pés no chão (ou na plataforma do inimigo trocado)
                float alvo = pesOriginais.TryGetValue(idx, out var po) ? po : pesModelo;
                Physics2D.SyncTransforms();
                float agora = novo.GetComponents<Collider2D>().Where(c => !c.isTrigger).Min(c => c.bounds.min.y);
                novo.transform.position += new Vector3(0f, alvo - agora + 0.02f, 0f);
            }
            EditorUtility.SetDirty(novo);
        }
        pesOriginais.Clear();

        // Limpa cenas extras abertas para copiar modelos
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s != cena) EditorSceneManager.CloseScene(s, true);
        }
    }

    const string MarcaTrocado = " (trocado)";
    static readonly Dictionary<int, float> pesOriginais = new Dictionary<int, float>();

    /// <summary>Inimigo comum (não chefe) no chão, do tipo pedido; procura em outra cena se preciso.</summary>
    static GameObject Modelo(Scene cena, string tipo)
    {
        string ctrl = tipo == "goblin" ? "InimigoController" : "GolemUmController";
        GameObject Buscar(Scene s) => s.GetRootGameObjects()
            .Where(g => g.activeSelf && !g.name.StartsWith(NomeExtra))
            .Select(g => g.GetComponent<EnemyLife>()).Where(v => v && v.maxLife < 15)
            .Where(v => { var a = v.GetComponentInChildren<Animator>(true); return a && a.runtimeAnimatorController && a.runtimeAnimatorController.name == ctrl; })
            .OrderBy(v => v.transform.position.y).Select(v => v.gameObject).FirstOrDefault();

        var g = Buscar(cena);
        if (g) return g;

        var origem = EditorSceneManager.OpenScene(tipo == "goblin" ? "Assets/scene2.unity" : "Assets/SceneGolemInicial.unity", OpenSceneMode.Additive);
        return Buscar(origem);
    }

    // ------------------------------------------------------------------ tema visual

    class Tema
    {
        public string cena;
        public Color luz = Color.white; public float intensidade = 1f;
        public Color parede = Color.white, ceu = Color.white, fundoCamera = new Color(0.07f, 0.07f, 0.1f);
        public bool mexerParede = true;
        public (float x, string tipo)[] inimigos = { };
        public string trocarComunsPor;   // troca os inimigos comuns originais por este tipo
        public (float x, int largura)[] espinhos = { };
        public (float x, string sprite, float y, float escala)[] decoracao = { };
        public (float x, bool azul)[] tochas = { };
        public CenarioCastelo.Estilo estilo;   // fundo novo (folhas remake); substitui a decoração antiga
    }

    static IEnumerable<Tema> Temas()
    {
        // Andar 1 — pátio da torre ao entardecer (verde musgo, luz quente)
        yield return new Tema
        {
            cena = "Assets/scene2.unity",
            estilo = new CenarioCastelo.Estilo { embaixo = new[] { "estante_armas", "armas", "estandarte_vermelho", "barris", "armadura" }, miudos = new[] { "barril", "caixote" }, emCima = new[] { "vitral", "estandarte_vermelho_2" } },
            luz = new Color(1f, 0.93f, 0.82f), intensidade = 1f,
            mexerParede = false, ceu = new Color(1f, 0.78f, 0.62f), fundoCamera = new Color(0.16f, 0.1f, 0.12f),
            inimigos = new[] { (50f, "goblin"), (52.5f, "goblin"), (84f, "goblin"), (86.5f, "goblin"), (96f, "goblin") },
            decoracao = new[] { (44f, "flag_red", 4.6f, 4f), (66f, "flag_red", 4.6f, 4f), (98f, "flag_red", 4.6f, 4f),
                                (46f, "barrel", 0f, 3f), (47.2f, "crate_1", 0f, 3f), (78f, "barrel", 0f, 3f), (104f, "crate_2", 0f, 3f) },
        };

        // Rei Goblin — salão saqueado, tochas e tons de ocre
        yield return new Tema
        {
            cena = "Assets/SceneGoblinFinal.unity",
            estilo = new CenarioCastelo.Estilo { embaixo = new[] { "cortina_vermelha", "bau_aberto", "armas_2", "estandarte_haste", "barris" }, miudos = new[] { "barril", "caixote", "bau" }, emCima = new[] { "estandarte_vermelho_2", "vitral" } },
            luz = new Color(1f, 0.82f, 0.62f), intensidade = 0.95f,
            parede = new Color(0.78f, 0.66f, 0.45f), ceu = new Color(1f, 0.55f, 0.4f), fundoCamera = new Color(0.18f, 0.08f, 0.05f),
            inimigos = new[] { (46f, "goblin"), (48.5f, "goblin"), (76f, "goblin"), (78.5f, "goblin"), (90f, "goblin") },
            decoracao = new[] { (40f, "curtain_red_1", 5.2f, 4f), (56f, "curtain_red_2", 5.2f, 4f), (86f, "curtain_red_1", 5.2f, 4f), (100f, "curtain_red_2", 5.2f, 4f),
                                (42f, "weapon_rack", 0f, 4f), (82f, "barrel_damaged", 0f, 3f), (83.2f, "crate_1_damaged", 0f, 3f), (95f, "bag_1", 0f, 3f) },
            tochas = new[] { (48f, false), (64f, false), (80f, false), (96f, false), (108f, false) },
        };

        // Andar 2 — galerias de pedra dos golens (cinza-azulado, espinhos e escadas)
        yield return new Tema
        {
            cena = "Assets/SceneGolemInicial.unity",
            estilo = new CenarioCastelo.Estilo { embaixo = new[] { "estante_armas", "armadura", "armadura_2", "mesa", "escudo" }, miudos = new[] { "caixote", "barril" }, emCima = new[] { "vitral", "estandarte_azul_2" } },
            luz = new Color(0.82f, 0.88f, 1f), intensidade = 1.1f,
            parede = new Color(0.72f, 0.72f, 0.78f), ceu = new Color(0.6f, 0.66f, 0.85f), fundoCamera = new Color(0.06f, 0.07f, 0.1f),
            inimigos = new[] { (56f, "golem"), (66f, "goblin"), (68.5f, "goblin"), (92f, "golem"), (117f, "golem") },
            espinhos = new[] { (50.5f, 3), (99f, 3) },
            decoracao = new[] { (44f, "crate_3", 0f, 3f), (61f, "crate_2_damaged", 0f, 3f), (62.3f, "crate_3_damaged", 0f, 3f), (88f, "barrel", 0f, 3f),
                                (72f, "flag_blue", 4.6f, 4f), (110f, "flag_blue", 4.6f, 4f) },
            tochas = new[] { (40f, false), (74f, false), (104f, false) },
        };

        // Golem de Pedra — coração da montanha (âmbar, quente)
        yield return new Tema
        {
            cena = "Assets/SceneGolemFinal.unity",
            estilo = new CenarioCastelo.Estilo { embaixo = new[] { "braseiro", "bigorna", "armas", "barris", "estante_armas" }, miudos = new[] { "barril", "caixote" }, emCima = new[] { "estandarte_vermelho_2", "vitral" } },
            luz = new Color(1f, 0.74f, 0.52f), intensidade = 1f,
            parede = new Color(0.62f, 0.46f, 0.36f), ceu = new Color(0.9f, 0.45f, 0.3f), fundoCamera = new Color(0.14f, 0.06f, 0.03f),
            inimigos = new[] { (55f, "golem"), (75f, "golem"), (88f, "goblin"), (90.5f, "goblin") },
            espinhos = new[] { (69f, 2) },
            decoracao = new[] { (46f, "barrel", 0f, 3f), (47.2f, "barrel_damaged", 0f, 3f), (82f, "crate_1", 0f, 3f), (104f, "weapon_rack", 0f, 4f) },
            tochas = new[] { (44f, false), (60f, false), (78f, false), (94f, false), (110f, false), (120f, false) },
        };

        // Andar 3 — cripta do Guardião Perdido (luar azul)
        yield return new Tema
        {
            cena = "Assets/SceneGuardiaoInicial.unity",
            estilo = new CenarioCastelo.Estilo { embaixo = new[] { "estante_livros", "cortina_azul", "escrivaninha", "estante_livros_2", "globo", "estandarte_azul" }, miudos = new[] { "velas", "cadeira" }, emCima = new[] { "vitral", "estandarte_azul_2" } },
            luz = new Color(0.62f, 0.72f, 1f), intensidade = 0.95f,
            parede = new Color(0.58f, 0.62f, 0.78f), ceu = new Color(0.55f, 0.62f, 1f), fundoCamera = new Color(0.03f, 0.04f, 0.1f),
            // a guarda do rei: cavaleiros no lugar de golens e goblins
            trocarComunsPor = "cavaleiro",
            inimigos = new[] { (32f, "cavaleiro"), (64f, "cavaleiro"), (66.5f, "cavaleiro"), (82f, "cavaleiro"), (95f, "cavaleiro") },
            espinhos = new[] { (56f, 3), (75f, 3) },
            decoracao = new[] { (42f, "flag_blue", 4.6f, 4f), (68f, "flag_blue", 4.6f, 4f), (90f, "flag_blue", 4.6f, 4f),
                                (45f, "bookshelf_1", 0f, 3f), (86f, "bookshelf_2", 0f, 3f), (98f, "sword_1", 0f, 3f) },
        };

        // Final — trono de Arkan (carmesim)
        yield return new Tema
        {
            cena = "Assets/SceneFinalGame.unity",
            estilo = new CenarioCastelo.Estilo { embaixo = new[] { "cortina_vermelha", "armadura", "braseiro", "armadura_2", "estandarte_haste" }, miudos = new[] { "bau" }, emCima = new[] { "vitral", "estandarte_vermelho_2" } },
            luz = new Color(1f, 0.62f, 0.62f), intensidade = 1f,
            parede = new Color(0.72f, 0.42f, 0.42f), ceu = new Color(0.8f, 0.3f, 0.4f), fundoCamera = new Color(0.12f, 0.02f, 0.04f),
            // mortos-vivos de Arkan guardam o caminho até o trono
            inimigos = new[] { (34f, "esqueleto"), (48f, "esqueleto"), (50.5f, "esqueleto"), (66f, "esqueleto"), (80f, "esqueleto"), (82.5f, "esqueleto") },
            decoracao = new[] { (50f, "curtain_red_1", 5.2f, 4f), (62f, "flag_red", 4.6f, 4f), (76f, "curtain_red_2", 5.2f, 4f),
                                (90f, "flag_red", 4.6f, 4f), (104f, "curtain_red_1", 5.2f, 4f), (116f, "flag_red", 4.6f, 4f) },
        };
    }

    static void AplicarTema(Tema tema)
    {
        // Luz global
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include))
            if (l.lightType == Light2D.LightType.Global)
            {
                l.color = tema.luz;
                l.intensity = tema.intensidade;
                EditorUtility.SetDirty(l);
            }

        // Paredes e céu
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
        {
            if (!sr.sprite || sr.GetComponentInParent<EnemyLife>(true) || sr.transform.root.CompareTag("Player")) continue;
            string n = sr.sprite.name;
            if (tema.mexerParede && (n.StartsWith("main_tileset") || n.StartsWith("cenario_goblin")))
                { sr.color = tema.parede; EditorUtility.SetDirty(sr); }
            else if (n.StartsWith("layer_1"))
                { sr.color = tema.ceu; EditorUtility.SetDirty(sr); }
        }

        var cam = Camera.main;
        if (cam) { cam.backgroundColor = tema.fundoCamera; EditorUtility.SetDirty(cam); }

        // Objetos gerados: recria do zero
        var velho = GameObject.Find(NomeCenario);
        if (velho) Object.DestroyImmediate(velho);
        foreach (var t in Object.FindObjectsByType<Tilemap>().Where(t => t.name == "Plataformas extras").ToArray())
            Object.DestroyImmediate(t.gameObject);
        var raiz = new GameObject(NomeCenario);

        var chao = Object.FindObjectsByType<Tilemap>().FirstOrDefault(t => t.name == "TM_plataformas");
        var grade = Object.FindObjectsByType<Tilemap>().FirstOrDefault(t => t.name == "backgroundTimelap");
        if (chao == null || grade == null) { Debug.LogWarning("[Melhorias] tilemaps não encontrados"); return; }
        chao.CompressBounds();
        float yChao = chao.CellToWorld(new Vector3Int(chao.cellBounds.xMin, chao.cellBounds.yMax, 0)).y;
        Debug.Log($"[Melhorias] chão em y={yChao:0.00}");

        RemoverPlataformasSoltas(grade);
        AssentarNoChao(yChao);
        var rmChao = chao.GetComponent<TilemapRenderer>();
        foreach (var (x, largura) in tema.espinhos) CriarEspinhos(raiz, x, yChao, largura, rmChao);
        if (tema.estilo != null)
        {
            CenarioCastelo.Montar(yChao, tema.estilo, tema.mexerParede ? tema.parede : new Color(0.92f, 0.9f, 0.86f));
            var saida = Object.FindObjectsByType<PortalDeSaida>(FindObjectsInactive.Include).FirstOrDefault();
            float fim = saida ? saida.transform.position.x : 120f;
            CenarioCastelo.CriarPlataformas(raiz.transform, yChao, 14f, fim, tema.cena.Sum(c => (int)c));
        }
        else
            foreach (var (x, sprite, y, escala) in tema.decoracao) CriarDecoracao(raiz, x, yChao, sprite, y, escala);
        foreach (var (x, azul) in tema.tochas) CriarTocha(raiz, x, yChao, azul);
    }

    /// <summary>Tira os blocos soltos no ar (tilemap "backgroundTimelap") e as plataformas
    /// geradas antes. O andar fica no chão; o desafio vem dos espinhos e dos inimigos.</summary>
    static void RemoverPlataformasSoltas(Tilemap soltas)
    {
        soltas.ClearAllTiles();
        EditorUtility.SetDirty(soltas);
        foreach (var t in Object.FindObjectsByType<Tilemap>().Where(t => t.name == "Plataformas extras").ToArray())
            Object.DestroyImmediate(t.gameObject);
    }

    /// <summary>Quem estava em cima de uma plataforma removida desce até o chão.</summary>
    static void AssentarNoChao(float yChao)
    {
        foreach (var vida in Object.FindObjectsByType<EnemyLife>(FindObjectsInactive.Include))
        {
            var corpo = vida.GetComponents<Collider2D>().FirstOrDefault(c => !c.isTrigger && c.enabled);
            if (corpo == null) continue;
            Physics2D.SyncTransforms();
            float folga = corpo.bounds.min.y - yChao;
            if (folga <= 0.3f) continue;
            vida.transform.position -= new Vector3(0f, folga, 0f);
            EditorUtility.SetDirty(vida.transform);
            Debug.Log($"[Melhorias] {vida.name} desceu {folga:0.00} para o chão");
        }
    }

    static Sprite SpriteDe(string caminho) =>
        AssetDatabase.LoadAllAssetsAtPath(caminho).OfType<Sprite>().FirstOrDefault();

    /// <summary>Espinhos cravados no chão: a base de pedra do sprite fica escondida atrás
    /// do piso e só as pontas aparecem.</summary>
    static void CriarEspinhos(GameObject raiz, float x, float yChao, int largura, TilemapRenderer piso)
    {
        var sprite = SpriteDe("Assets/Medieval_Castle_Asset_Pack/Medieval_Castle_Asset_Pack/Tiles/spikes.png");
        if (!sprite) return;
        const float escala = 2.5f;
        const float basePx = 22f; // spikes.png: 16 px de pontas em cima de 22 px de pedra
        float ppu = sprite.pixelsPerUnit;
        float w = sprite.bounds.size.x * escala, h = sprite.bounds.size.y * escala;
        float afundar = basePx / ppu * escala;

        var go = new GameObject("Espinhos");
        go.transform.SetParent(raiz.transform);
        go.transform.position = new Vector3(x, yChao, 0);

        for (int i = 0; i < largura; i++)
        {
            var s = new GameObject("espinho").AddComponent<SpriteRenderer>();
            s.transform.SetParent(go.transform, false);
            s.sprite = sprite;
            if (piso)
            {
                s.sortingLayerID = piso.sortingLayerID;
                s.sortingOrder = piso.sortingOrder - 1; // o piso cobre a base
            }
            s.transform.localScale = new Vector3(escala, escala, 1);
            s.transform.localPosition = new Vector3((i + 0.5f) * w - sprite.bounds.center.x * escala,
                                                    h * 0.5f - sprite.bounds.center.y * escala - afundar, 0);
        }

        float pontas = h - afundar;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(largura * w - 0.25f, pontas * 0.7f);
        col.offset = new Vector2(largura * w * 0.5f, pontas * 0.35f);
        go.AddComponent<DamageOnTouch>().damage = 2;
    }

    static void CriarDecoracao(GameObject raiz, float x, float yChao, string nome, float y, float escala)
    {
        var sprite = SpriteDe(Deco + nome + ".png");
        if (!sprite) { Debug.LogWarning($"[Melhorias] decoração '{nome}' não encontrada"); return; }

        var sr = new GameObject(nome).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(raiz.transform);
        sr.sprite = sprite;
        sr.sortingOrder = 1;                 // na frente da parede (z mais perto), atrás dos personagens
        sr.transform.localScale = new Vector3(escala, escala, 1);
        // y = 0 → apoiado no chão; senão, altura do centro acima do chão
        float cy = y <= 0f ? yChao + (sprite.bounds.extents.y - sprite.bounds.center.y) * escala : yChao + y;
        sr.transform.position = new Vector3(x, cy, -1f);
    }

    static void CriarTocha(GameObject raiz, float x, float yChao, bool azul)
    {
        string pasta = Deco + "Animated Decorations/" + (azul ? "torch_big_blue/" : "torch_big/");
        var ctrl = AssetDatabase.FindAssets("t:AnimatorController", new[] { pasta.TrimEnd('/') })
            .Select(g => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
        var sprite = SpriteDe(pasta + (azul ? "torch_big_blue_1.png" : "torch_big_1.png"));

        var go = new GameObject(azul ? "Tocha azul" : "Tocha");
        go.transform.SetParent(raiz.transform);
        go.transform.position = new Vector3(x, yChao + 4.2f, -1f);
        go.transform.localScale = new Vector3(4f, 4f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;
        if (ctrl) go.AddComponent<Animator>().runtimeAnimatorController = ctrl;

        var luz = new GameObject("Luz").AddComponent<Light2D>();
        luz.transform.SetParent(go.transform, false);
        luz.transform.localPosition = new Vector3(0, 0.5f, 0);
        luz.lightType = Light2D.LightType.Point;
        luz.color = azul ? new Color(0.45f, 0.65f, 1f) : new Color(1f, 0.7f, 0.35f);
        luz.intensity = 1.3f;
        luz.pointLightOuterRadius = 6f;
        luz.pointLightInnerRadius = 0.5f;
    }
}
