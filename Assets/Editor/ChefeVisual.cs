using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Troca o visual de um chefe a partir de tiras de sprites (uma tira por animação, células
/// de mesmo tamanho, tronco numa coluna fixa e pés na linha de baixo). Cria um controller
/// próprio com idle, andar, ataque e morte (parâmetros andando/atacando/morrendo, os que
/// Inimigo e EnemyLife usam), mantém a altura do sprite antigo (vezes "aumento") com os pés
/// no mesmo lugar e troca o retrato da barra de vida. Usado por ReiGoblin e GolemAncestral.
/// </summary>
public class ChefeVisual
{
    public string cena, pastaSprites, pastaClips, prefixo, retrato;
    public int celW, celH, pivoX, alturaPx;
    public float aumento = 1f;
    /// <summary>Se > 0, usa este PPU em vez de medir o sprite antigo.</summary>
    public float ppuFixo;
    /// <summary>Escolhe o Animator do chefe na cena aberta.</summary>
    public System.Func<Animator, bool> ehChefe;

    public struct Anim { public string tira; public int[] quadros; public float fps; public bool loop; public (string fn, float quadro)[] eventos; }
    public Anim idle, andar, ataque, morte;
    public float segurarMorte = 0.5f;   // tempo no chão antes de o chefe sumir
    /// <summary>Se > 0, velocidade de perseguição do chefe (passo de caminhada, não corrida).</summary>
    public float velocidade;
    /// <summary>Quadros do clip de ataque em que o golpe acerta (definem a hitbox e o alcance).</summary>
    public int[] quadrosImpacto;
    /// <summary>Encolhe o colisor do corpo para o tamanho do sprite parado (o do golem antigo era o dobro).</summary>
    public bool ajustarCorpo;

    public void Aplicar()
    {
        var cenaAberta = EditorSceneManager.OpenScene(cena, OpenSceneMode.Single);
        var animator = Object.FindObjectsByType<Animator>(FindObjectsInactive.Include).FirstOrDefault(ehChefe);
        if (animator == null) { Debug.LogError($"[{prefixo}] chefe não encontrado em {cena}"); return; }
        var vida = animator.GetComponentInParent<EnemyLife>(true);
        var sr = animator.GetComponent<SpriteRenderer>();
        if (vida == null || sr == null) { Debug.LogError($"[{prefixo}] EnemyLife/SpriteRenderer do chefe não encontrado"); return; }
        var raiz = vida.transform;
        var t = animator.transform;
        Debug.Log($"[{prefixo}] chefe '{raiz.name}' anim={animator.name} escala={t.localScale} pos={t.localPosition} flipX={sr.flipX}");

        // Mesma altura em tela do sprite antigo (vezes o aumento), pés no mesmo lugar.
        float escala = Mathf.Abs(t.localScale.y);
        var antigo = sr.sprite.bounds;
        float ppu = alturaPx / (antigo.size.y * aumento);
        float peAntigo = t.localPosition.y + antigo.min.y * escala;
        // Reaplicando: o sprite já é uma das tiras (pivô nos pés), então mantém tamanho e posição.
        if (AssetDatabase.GetAssetPath(sr.sprite).StartsWith(pastaSprites))
        {
            ppu = sr.sprite.pixelsPerUnit;
            peAntigo = t.localPosition.y;
        }
        if (ppuFixo > 0) ppu = ppuFixo;
        var pivo = new Vector2(pivoX / (float)celW, 0f);
        Debug.Log($"[{prefixo}] ppu={ppu:0.0} alturaAntiga={antigo.size.y * escala:0.00} pe={peAntigo:0.00}");

        var cIdle = Clip(idle, ppu, pivo, "Idle", out var quadrosIdle);
        var cAndar = Clip(andar, ppu, pivo, "Andando", out _);
        var cAtaque = Clip(ataque, ppu, pivo, "Ataque", out var quadrosAtaque);
        var cMorte = Clip(morte, ppu, pivo, "Morte", out var quadrosMorte);

        animator.runtimeAnimatorController = Controller(cIdle, cAndar, cAtaque, cMorte);
        EditorUtility.SetDirty(animator);

        // A pose da cena é "olhando para a direita", e as tiras olham para a direita.
        sr.sprite = quadrosIdle[0];
        sr.flipX = false;
        t.localScale = new Vector3(escala, escala, t.localScale.z);
        t.localPosition = new Vector3(t.localPosition.x, peAntigo, t.localPosition.z);
        EditorUtility.SetDirty(sr);
        EditorUtility.SetDirty(t);

        var soVida = new SerializedObject(vida);
        var p = soVida.FindProperty("tempoAnimacaoMorte");
        if (p != null) { p.floatValue = quadrosMorte.Length / morte.fps + segurarMorte; soVida.ApplyModifiedProperties(); }

        if (velocidade > 0) DefinirVelocidade(raiz.gameObject, velocidade, prefixo);
        if (quadrosImpacto != null)
            AjustarCombate(raiz.gameObject, t, quadrosIdle[0], quadrosImpacto.Select(i => quadrosAtaque[i]).ToArray(), prefixo, ajustarCorpo);

        // Retrato da barra de vida do chefe.
        var spriteRetrato = retrato != null ? Retrato(pastaSprites + retrato) : null;
        var img = raiz.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name.StartsWith("cabe"));
        if (img && spriteRetrato)
        {
            img.sprite = spriteRetrato;
            img.preserveAspect = true;
            EditorUtility.SetDirty(img);
        }
        else if (retrato != null) Debug.LogWarning($"[{prefixo}] retrato da barra não trocado");

        EditorSceneManager.MarkSceneDirty(cenaAberta);
        EditorSceneManager.SaveScene(cenaAberta);
        AssetDatabase.SaveAssets();
        Debug.Log($"[{prefixo}] visual aplicado em {cena}");
    }

    AnimationClip Clip(Anim a, float ppu, Vector2 pivo, string nome, out Sprite[] quadros)
    {
        var tira = Fatiar(a.tira, ppu, pivo);
        quadros = a.quadros == null ? tira : a.quadros.Select(i => tira[i]).ToArray();
        return CriarClip(pastaClips + prefixo + nome + ".anim", quadros, a.fps, a.loop, a.eventos ?? new (string, float)[0]);
    }

    AnimatorController Controller(AnimationClip idle, AnimationClip andar, AnimationClip ataque, AnimationClip morte)
    {
        string caminho = pastaClips + prefixo + "Controller.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(caminho)) AssetDatabase.DeleteAsset(caminho);
        var ctl = AnimatorController.CreateAnimatorControllerAtPath(caminho);
        ctl.AddParameter("andando", AnimatorControllerParameterType.Bool);
        ctl.AddParameter("atacando", AnimatorControllerParameterType.Trigger);
        ctl.AddParameter("morrendo", AnimatorControllerParameterType.Trigger);
        var sm = ctl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        var sAndar = sm.AddState("Andando"); sAndar.motion = andar;
        var sAtaque = sm.AddState("Atacando"); sAtaque.motion = ataque;
        var sMorte = sm.AddState("Morrendo"); sMorte.motion = morte;
        sm.defaultState = sIdle;

        var tr = sIdle.AddTransition(sAndar); Instantaneo(tr);
        tr.AddCondition(AnimatorConditionMode.If, 0, "andando");
        tr = sAndar.AddTransition(sIdle); Instantaneo(tr);
        tr.AddCondition(AnimatorConditionMode.IfNot, 0, "andando");

        tr = sIdle.AddTransition(sAtaque); Instantaneo(tr);
        tr.AddCondition(AnimatorConditionMode.If, 0, "atacando");
        tr = sAndar.AddTransition(sAtaque); Instantaneo(tr);
        tr.AddCondition(AnimatorConditionMode.If, 0, "atacando");
        tr = sAtaque.AddTransition(sIdle);
        tr.hasExitTime = true; tr.exitTime = 1f; tr.duration = 0f;

        var morrer = sm.AddAnyStateTransition(sMorte); Instantaneo(morrer);
        morrer.canTransitionToSelf = false;
        morrer.AddCondition(AnimatorConditionMode.If, 0, "morrendo");
        AssetDatabase.SaveAssets();
        return ctl;
    }

    /// <summary>
    /// Hitbox do golpe e alcance a partir dos quadros: o que aparece no impacto, não está no
    /// quadro parado e passa da frente do corpo é a arma/punho. A hitbox vai do tronco até a ponta
    /// do golpe (quem está colado no chefe também leva) e o raioAtaque é o alcance dela.
    /// A pose da cena olha para a direita; o Inimigo espelha a hitbox ao virar.
    /// </summary>
    public static void AjustarCombate(GameObject chefe, Transform modelo, Sprite parado, Sprite[] impactos, string prefixo, bool ajustarCorpo)
    {
        var ia = chefe.GetComponent<Inimigo>();
        var corpo = chefe.GetComponents<Collider2D>().FirstOrDefault(c => !c.isTrigger);
        if (ia == null || corpo == null) { Debug.LogWarning($"[{prefixo}] sem Inimigo/corpo: hitbox não ajustada"); return; }
        var soIa = new SerializedObject(ia);
        var area = soIa.FindProperty("ataqueArea").objectReferenceValue as GameObject;
        if (area == null) { Debug.LogWarning($"[{prefixo}] sem ataqueArea: hitbox não ajustada"); return; }

        // px do sprite (origem no canto de baixo do retângulo) -> coordenadas locais da raiz
        float ppu = parado.pixelsPerUnit;
        Vector2 Local(Sprite s, float px, float py) => new Vector2(
            modelo.localPosition.x + (px - s.pivot.x) / ppu * modelo.localScale.x,
            modelo.localPosition.y + (py - s.pivot.y) / ppu * modelo.localScale.y);

        var mParado = Mascara(parado);
        // frente do corpo parado (80% das colunas): o golpe é o que passa dela
        var colunas = new List<int>();
        for (int x = 0; x < mParado.GetLength(0); x++)
            for (int y = 0; y < mParado.GetLength(1); y++)
                if (mParado[x, y]) colunas.Add(x);
        colunas.Sort();
        int frentePx = colunas[(int)(colunas.Count * 0.8f)];
        float pe = Local(parado, 0, parado.pivot.y).y;
        float centroX = corpo.offset.x;

        // pontas do golpe: pixels novos além da frente do corpo (percentis cortam lascas soltas)
        var xs = new List<float>(); var ys = new List<float>();
        foreach (var s in impactos)
        {
            var m = Mascara(s);
            int w = m.GetLength(0), h = m.GetLength(1);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (!m[x, y] || x <= frentePx) continue;
                    if (Perto(mParado, x, y, 2)) continue;
                    var l = Local(s, x, y); xs.Add(l.x); ys.Add(l.y);
                }
        }
        if (xs.Count < 10) { Debug.LogWarning($"[{prefixo}] golpe não encontrado nos quadros: hitbox não ajustada"); return; }
        xs.Sort(); ys.Sort();
        float P(List<float> l, float q) => l[Mathf.Clamp((int)(l.Count * q), 0, l.Count - 1)];
        float xMax = P(xs, 0.97f);
        float xMin = Mathf.Min(P(xs, 0.03f), centroX);
        float yMin = Mathf.Min(P(ys, 0.03f), pe + 0.1f);          // pega quem está no chão
        float yMax = Mathf.Max(P(ys, 0.97f), pe + 1.4f);          // e quem está de pé na frente

        var t = area.transform;
        t.localPosition = new Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, t.localPosition.z);
        t.localScale = Vector3.one;
        var caixa = area.GetComponent<BoxCollider2D>();
        foreach (var c in area.GetComponents<Collider2D>()) if (c != caixa) Object.DestroyImmediate(c);
        if (caixa == null) caixa = area.AddComponent<BoxCollider2D>();
        caixa.isTrigger = true;
        caixa.offset = Vector2.zero;
        caixa.size = new Vector2(xMax - xMin, yMax - yMin);
        EditorUtility.SetDirty(t); EditorUtility.SetDirty(caixa);

        // decide golpear quando o jogador já está dentro do alcance (com folga)
        var raio = soIa.FindProperty("raioAtaque");
        float novoRaio = Mathf.Max(0.8f, (xMax - centroX) * 0.8f);
        Debug.Log($"[{prefixo}] hitbox x {xMin:0.00}..{xMax:0.00} y {yMin:0.00}..{yMax:0.00}  raioAtaque {raio.floatValue} -> {novoRaio:0.00}");
        raio.floatValue = novoRaio;
        soIa.ApplyModifiedProperties();

        if (ajustarCorpo && corpo is BoxCollider2D box)
        {
            // corpo do tamanho do sprite parado: mesma base, largura do miolo (10–90% das colunas)
            var cols = new List<float>(); float topo = float.MinValue;
            int w = mParado.GetLength(0), h = mParado.GetLength(1);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    if (mParado[x, y]) { var l = Local(parado, x, y); cols.Add(l.x); topo = Mathf.Max(topo, l.y); }
            cols.Sort();
            float base_ = box.offset.y - box.size.y / 2f;
            float esq = P(cols, 0.1f), dir = P(cols, 0.9f);
            float alto = (topo - base_) * 0.92f;
            Debug.Log($"[{prefixo}] corpo {box.size} -> ({dir - esq:0.00}, {alto:0.00})");
            box.offset = new Vector2((esq + dir) / 2f, base_ + alto / 2f);
            box.size = new Vector2(dir - esq, alto);
            EditorUtility.SetDirty(box);
        }
    }

    static bool Perto(bool[,] m, int x, int y, int r)
    {
        int w = m.GetLength(0), h = m.GetLength(1);
        for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
            {
                int a = x + dx, b = y + dy;
                if (a >= 0 && b >= 0 && a < w && b < h && m[a, b]) return true;
            }
        return false;
    }

    /// <summary>Alfa do quadro, lido direto do PNG (a textura importada não é legível).</summary>
    static bool[,] Mascara(Sprite s)
    {
        var tex = new Texture2D(2, 2);
        tex.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(s)));
        var r = s.rect;
        var m = new bool[(int)r.width, (int)r.height];
        var px = tex.GetPixels32();
        for (int x = 0; x < r.width; x++)
            for (int y = 0; y < r.height; y++)
                m[x, y] = px[((int)r.y + y) * tex.width + (int)r.x + x].a > 128;
        Object.DestroyImmediate(tex);
        return m;
    }

    public static void DefinirVelocidade(GameObject chefe, float v, string prefixo)
    {
        var ia = chefe.GetComponent<Inimigo>();
        if (ia == null) return;
        var so = new SerializedObject(ia);
        var p = so.FindProperty("velocidade");
        Debug.Log($"[{prefixo}] velocidade {p.floatValue} -> {v}");
        p.floatValue = v;
        so.ApplyModifiedProperties();
    }

    static void Instantaneo(AnimatorStateTransition tr)
    {
        tr.hasExitTime = false; tr.duration = 0f; tr.exitTime = 0f;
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

    static Sprite Retrato(string caminho)
    {
        AssetDatabase.ImportAsset(caminho);
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        if (imp == null) return null;
        Importar(imp, 100, SpriteImportMode.Single);
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }

    Sprite[] Fatiar(string nome, float ppu, Vector2 pivo)
    {
        string caminho = pastaSprites + nome + ".png";
        AssetDatabase.ImportAsset(caminho);
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        Importar(imp, ppu, SpriteImportMode.Multiple);

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
        int n = tex.width / celW;
        var fab = new SpriteDataProviderFactories(); fab.Init();
        var dp = fab.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        var antigos = dp.GetSpriteRects().ToDictionary(r => r.name);
        var novos = new List<SpriteRect>();
        for (int i = 0; i < n; i++)
        {
            string nm = $"{nome}_{i}";
            var r = antigos.TryGetValue(nm, out var a) ? a : new SpriteRect { spriteID = GUID.Generate() };
            r.name = nm; r.rect = new Rect(i * celW, 0, celW, celH);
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

    static AnimationClip CriarClip(string caminho, Sprite[] quadros, float fps, bool loop, (string fn, float quadro)[] eventos)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, caminho); }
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
        return clip;
    }
}
