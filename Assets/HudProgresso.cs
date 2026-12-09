using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// HUD do jogo (criada por código pelo PlayerLife, uma por cena):
///  • topo esquerdo: retrato do Valen, nível, barra de vida, barra de XP e bônus da espada;
///  • topo direito: pontuação e botão de pausa;
///  • topo central: barra do chefe (aparece quando ele está perto ou leva dano);
///  • mensagens rápidas (poção, XP, nível) e o título do andar ao entrar.
/// Esconde a HUD antiga montada nas cenas.
/// </summary>
public class HudProgresso : MonoBehaviour
{
    private static HudProgresso instancia;
    private static bool visivel = true;

    /// <summary>Esconde/mostra a HUD (o menu principal esconde).</summary>
    public static bool Visivel
    {
        get => visivel;
        set { visivel = value; }
    }

    public static void Garantir()
    {
        if (instancia != null) return;
        new GameObject("HUD Progresso").AddComponent<HudProgresso>();
    }

    public static void MostrarMensagem(string msg, Color cor)
    {
        Garantir();
        instancia.Mostrar(msg, cor);
    }

    // nomes dos andares e chefes
    static readonly Dictionary<string, (string andar, string subtitulo, string chefe)> Andares = new Dictionary<string, (string, string, string)>
    {
        { "SampleScene", ("Castelbravo", "Aos pés da Torre da Noite Eterna", null) },
        { "scene2", ("Andar I", "Portões da Torre", null) },
        { "SceneGoblinFinal", ("Andar I", "Salão do Rei Goblin", "Rei Goblin") },
        { "SceneGolemInicial", ("Andar II", "Galerias de Pedra", null) },
        { "SceneGolemFinal", ("Andar II", "Covil do Golem Ancestral", "Golem Ancestral") },
        { "SceneGuardiaoInicial", ("Andar III", "Cripta do Guardião", "Guardião Perdido") },
        { "SceneFinalGame", ("Topo da Torre", "Trono de Arkan", "Arkan Draven") },
    };

    private CanvasGroup grupo, grupoChefe, grupoBanner;
    private Image hpFill, hpRastro, xpFill, chefeFill, chefeRastro;
    private TextMeshProUGUI hpTexto, nivelTexto, pontosTexto, chefeNome, chefeHpTexto, mensagem, bannerTitulo, bannerSub;
    private Coroutine rotinaMensagem;

    private PlayerLife player;
    private EnemyLife chefe;
    private float hp = 1f, hpTrilha = 1f, chefeHp = 1f, chefeTrilha = 1f, xp;
    private float esperaTrilha, esperaTrilhaChefe;
    private int pontosMostrados = -1;
    private string nomeCena;

    void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        nomeCena = SceneManager.GetActiveScene().name;

        UiTema.CriarCanvas(gameObject, 50);
        grupo = gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = true;

        MontarJogador();
        MontarTopoDireito();
        MontarChefe();
        MontarMensagens();
    }

    void Start()
    {
        player = FindAnyObjectByType<PlayerLife>();
        EsconderHudAntiga();
        Atualizar(true);
        if (Andares.TryGetValue(nomeCena, out var a) && nomeCena != "SampleScene")
            StartCoroutine(Banner(a.andar, a.subtitulo));
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
    }

    // ---------------------------------------------------------------- montagem

    void MontarJogador()
    {
        var raiz = UiTema.Posicionar(UiTema.Rect("Jogador", transform), new Vector2(0, 1), new Vector2(32, -28), new Vector2(760, 140));

        // Retrato numa moldura de pedra
        var moldura = UiTema.CriarPainel(raiz, "Retrato");
        UiTema.Posicionar(moldura.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(112, 112));
        var cabeca = UiTema.Imagem(moldura.transform, "Cabeca", UiTema.Recurso("Retrato"), Color.white);
        cabeca.preserveAspect = true;
        UiTema.Posicionar(cabeca.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(2, -2), new Vector2(88, 88));

        // Barra de vida: moldura do próprio pacote do cenário, em escala 4x exata (118x13 texels)
        Barra(raiz, "Vida", new Vector2(128, -4), 472f, out hpFill, out hpRastro);
        hpTexto = UiTema.Sombra(UiTema.Texto(raiz, "VidaTexto", "", 24, UiTema.CorTexto, UiTema.Fonte.Numeros, TextAlignmentOptions.Left));
        UiTema.Posicionar(hpTexto.rectTransform, new Vector2(0, 1), new Vector2(616, -6), new Vector2(240, 48));

        // XP: barra fina logo abaixo
        var xpFundo = UiTema.Imagem(raiz, "XP", UiTema.MolduraFina, Color.white, true);
        UiTema.Posicionar(xpFundo.rectTransform, new Vector2(0, 1), new Vector2(164, -60), new Vector2(400, 16));
        xpFill = UiTema.Imagem(xpFundo.transform, "Preenchimento", UiTema.Branco, UiTema.Xp);
        UiTema.Esticar(xpFill.rectTransform, 4f);
        xpFill.type = Image.Type.Filled;
        xpFill.fillMethod = Image.FillMethod.Horizontal;

        // Nível, XP e bônus da espada numa linha só
        nivelTexto = UiTema.Sombra(UiTema.Texto(raiz, "Nivel", "", 26, UiTema.CorTexto, UiTema.Fonte.Corpo, TextAlignmentOptions.TopLeft));
        UiTema.Posicionar(nivelTexto.rectTransform, new Vector2(0, 1), new Vector2(166, -82), new Vector2(600, 36));
    }

    /// <summary>Barra com a moldura do pacote (bar.png) e rastro do dano recebido.</summary>
    RectTransform Barra(Transform pai, string nome, Vector2 pos, float largura, out Image fill, out Image rastro, bool topoEsquerdo = true)
    {
        var rt = UiTema.Rect(nome, pai);
        if (topoEsquerdo) UiTema.Posicionar(rt, new Vector2(0, 1), pos, new Vector2(largura, 52));
        else UiTema.Posicionar(rt, new Vector2(0.5f, 1f), pos, new Vector2(largura, 52));

        // vão interno da moldura: 9 texels nas laterais, 3 em cima e embaixo (4 px por texel)
        var fundo = UiTema.Imagem(rt, "Fundo", UiTema.Branco, new Color(0.08f, 0.03f, 0.04f, 0.95f));
        UiTema.Esticar(fundo.rectTransform);
        fundo.rectTransform.offsetMin = new Vector2(36, 12);
        fundo.rectTransform.offsetMax = new Vector2(-36, -12);

        rastro = UiTema.Imagem(fundo.transform, "Rastro", UiTema.Branco, new Color(0.95f, 0.85f, 0.7f));
        UiTema.Esticar(rastro.rectTransform);
        rastro.type = Image.Type.Filled; rastro.fillMethod = Image.FillMethod.Horizontal;

        var spriteVida = UiTema.Recurso("BarraVida");
        fill = UiTema.Imagem(fundo.transform, "Preenchimento", spriteVida ?? UiTema.Branco, spriteVida ? Color.white : UiTema.Sangue);
        UiTema.Esticar(fill.rectTransform);
        fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;

        var moldura = UiTema.Imagem(rt, "Moldura", UiTema.Recurso("MolduraBarra"), Color.white, true);
        UiTema.Esticar(moldura.rectTransform);
        return rt;
    }

    void MontarTopoDireito()
    {
        var raiz = UiTema.Posicionar(UiTema.Rect("Topo Direito", transform), new Vector2(1, 1), new Vector2(-32, -28), new Vector2(560, 120));

        // botão de pausa: quadradinho de pedra
        var fundoPausa = UiTema.CriarPainel(raiz, "Pausa");
        UiTema.Posicionar(fundoPausa.rectTransform, new Vector2(1, 1), Vector2.zero, new Vector2(64, 64));
        fundoPausa.raycastTarget = true;
        var pausa = fundoPausa.gameObject.AddComponent<Button>();
        pausa.transition = Selectable.Transition.None;
        pausa.navigation = new Navigation { mode = Navigation.Mode.None };
        pausa.onClick.AddListener(AbrirPausa);
        var ii = UiTema.Texto(fundoPausa.transform, "II", "II", 30, UiTema.CorTexto, UiTema.Fonte.Forte);
        UiTema.Esticar(ii.rectTransform);

        pontosTexto = UiTema.Sombra(UiTema.Texto(raiz, "Pontos", "0", 40, UiTema.CorTexto, UiTema.Fonte.Forte, TextAlignmentOptions.Right));
        UiTema.Posicionar(pontosTexto.rectTransform, new Vector2(1, 1), new Vector2(-84, -2), new Vector2(360, 44));
        var rotulo = UiTema.Sombra(UiTema.Texto(raiz, "Rotulo", "pontos", 24, UiTema.TextoSuave, UiTema.Fonte.Corpo, TextAlignmentOptions.TopRight));
        UiTema.Posicionar(rotulo.rectTransform, new Vector2(1, 1), new Vector2(-84, -44), new Vector2(300, 30));
    }

    void MontarChefe()
    {
        // no topo, centralizada (embaixo cobria o personagem, que anda no chão da tela)
        var raiz = UiTema.Posicionar(UiTema.Rect("Chefe", transform), new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(800, 130));
        grupoChefe = raiz.gameObject.AddComponent<CanvasGroup>();
        grupoChefe.alpha = 0f;

        Andares.TryGetValue(nomeCena, out var a);
        chefeNome = UiTema.Sombra(UiTema.Texto(raiz, "Nome", a.chefe ?? "", 64, UiTema.CorTexto, UiTema.Fonte.Titulo), 8f);
        UiTema.Posicionar(chefeNome.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(800, 72));

        var barra = Barra(raiz, "Barra", new Vector2(0, -70), 800, out chefeFill, out chefeRastro, false);
        chefeFill.color = new Color(0.85f, 0.6f, 0.7f); // tom mais sombrio que a do herói
        // vida em números, em preto sobre a barra
        chefeHpTexto = UiTema.Texto(barra, "VidaNumeros", "", 24, Color.black, UiTema.Fonte.Numeros);
        UiTema.Esticar(chefeHpTexto.rectTransform);
        chefeHpTexto.textWrappingMode = TextWrappingModes.NoWrap;
    }

    void MontarMensagens()
    {
        mensagem = UiTema.Sombra(UiTema.Texto(transform, "Mensagem", "", 40, Color.white, UiTema.Fonte.Forte));
        UiTema.Posicionar(mensagem.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -320), new Vector2(1400, 60));
        mensagem.gameObject.SetActive(false);

        // Título do andar: faixa escura atravessando a tela
        var banner = UiTema.Posicionar(UiTema.Rect("Banner do Andar", transform), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(0, 220));
        banner.anchorMin = new Vector2(0f, 0.5f); banner.anchorMax = new Vector2(1f, 0.5f);
        banner.sizeDelta = new Vector2(0, 220);
        grupoBanner = banner.gameObject.AddComponent<CanvasGroup>();
        grupoBanner.alpha = 0f;
        grupoBanner.blocksRaycasts = false;
        var faixa = UiTema.Imagem(banner, "Faixa", UiTema.Branco, new Color(0.02f, 0.015f, 0.03f, 0.7f));
        UiTema.Esticar(faixa.rectTransform);
        foreach (float y in new[] { 0f, 1f })
        {
            var borda = UiTema.Imagem(banner, "Borda", UiTema.Branco, new Color(0.45f, 0.41f, 0.38f, 0.5f));
            borda.rectTransform.anchorMin = new Vector2(0f, y); borda.rectTransform.anchorMax = new Vector2(1f, y);
            borda.rectTransform.sizeDelta = new Vector2(0, 4);
        }
        bannerTitulo = UiTema.Sombra(UiTema.Texto(banner, "Titulo", "", 120, UiTema.CorTexto, UiTema.Fonte.Titulo), 8f);
        UiTema.Posicionar(bannerTitulo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1600, 140));
        bannerSub = UiTema.Sombra(UiTema.Texto(banner, "Subtitulo", "", 34, UiTema.Ouro, UiTema.Fonte.Corpo));
        UiTema.Posicionar(bannerSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(1400, 50));
    }

    /// <summary>Desliga a HUD antiga das cenas (barra verde, "Player", textos soltos).</summary>
    void EsconderHudAntiga()
    {
        var antigas = new HashSet<Canvas>();
        if (player != null)
            foreach (var g in new Graphic[] { player.greenbar, player.redbar, player.lifebar, player.lifeText })
                if (g != null && g.canvas != null) antigas.Add(g.canvas.rootCanvas);

        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            if (c.isRootCanvas && (c.CompareTag("HUD") || c.GetComponentInChildren<MenuPlayer>(true) != null))
                antigas.Add(c);

        // barras de chefe fixas na tela
        foreach (var v in FindObjectsByType<EnemyLife>(FindObjectsInactive.Include))
            if (v.EhChefe && v.greenbar != null && v.greenbar.canvas != null && v.greenbar.canvas.rootCanvas.renderMode != RenderMode.WorldSpace)
                antigas.Add(v.greenbar.canvas.rootCanvas);

        foreach (var c in antigas)
            if (c != null && c.gameObject != gameObject) c.enabled = false;
    }

    // ---------------------------------------------------------------- atualização

    void Update()
    {
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, visivel ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        grupo.blocksRaycasts = visivel;
        Atualizar(false);
    }

    void Atualizar(bool imediato)
    {
        float dt = Time.unscaledDeltaTime;

        // vida
        if (player == null) player = FindAnyObjectByType<PlayerLife>();
        if (player != null)
        {
            float alvo = player.maxLife > 0 ? Mathf.Clamp01((float)player.currentLife / player.maxLife) : 0f;
            AnimarBarra(ref hp, ref hpTrilha, ref esperaTrilha, alvo, imediato, dt);
            hpFill.fillAmount = hp;
            hpRastro.fillAmount = hpTrilha;
            hpTexto.text = $"{Mathf.Max(0, player.currentLife)}<color=#99928a>/{player.maxLife}</color>";
            // pisca quando a vida está baixa (em passos, sem suavizar)
            bool alerta = alvo <= 0.3f && alvo > 0f && Mathf.Floor(Time.unscaledTime * 4f) % 2f == 0f;
            hpFill.color = alerta ? new Color(1f, 0.6f, 0.6f) : Color.white;
        }

        // XP e nível
        float xpAlvo = (float)ProgressoJogador.Xp / ProgressoJogador.XpParaProximoNivel;
        xp = imediato || xpAlvo < xp ? xpAlvo : Mathf.MoveTowards(xp, xpAlvo, dt * 1.5f);
        xpFill.fillAmount = xp;
        int bonus = ProgressoJogador.BonusDano;
        nivelTexto.text = $"Nível {ProgressoJogador.Nivel}   <color=#99928a>{ProgressoJogador.Xp}/{ProgressoJogador.XpParaProximoNivel} xp</color>" +
                          (bonus > 0 ? $"   <color=#fac75c>espada +{bonus}</color>" : "");

        // pontos (conta subindo)
        int pts = ProgressoJogador.Pontuacao;
        if (pontosMostrados != pts)
        {
            pontosMostrados = imediato || pontosMostrados < 0 ? pts : Mathf.Min(pts, pontosMostrados + Mathf.Max(1, Mathf.CeilToInt((pts - pontosMostrados) * dt * 8f)));
            if (pontosMostrados > pts) pontosMostrados = pts;
            pontosTexto.text = pontosMostrados.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        }

        AtualizarChefe(imediato, dt);
    }

    void AtualizarChefe(bool imediato, float dt)
    {
        if (chefe == null || chefe.EstaMorto && chefeHp <= 0.001f && grupoChefe.alpha <= 0f)
        {
            chefe = null;
            float melhor = float.MaxValue;
            foreach (var c in EnemyLife.Chefes)
            {
                if (c == null || c.EstaMorto) continue;
                float d = player ? Mathf.Abs(c.transform.position.x - player.transform.position.x) : 0f;
                if (d < melhor) { melhor = d; chefe = c; }
            }
            if (chefe != null) { chefeHp = chefeTrilha = (float)chefe.currentLife / chefe.maxLife; }
        }

        bool mostrar = false;
        if (chefe != null)
        {
            float alvo = chefe.maxLife > 0 ? Mathf.Clamp01((float)chefe.currentLife / chefe.maxLife) : 0f;
            AnimarBarra(ref chefeHp, ref chefeTrilha, ref esperaTrilhaChefe, alvo, imediato, dt);
            chefeFill.fillAmount = chefeHp;
            chefeRastro.fillAmount = chefeTrilha;
            chefeHpTexto.text = $"{Mathf.Max(0, chefe.currentLife)}/{chefe.maxLife}";
            bool perto = player && Mathf.Abs(chefe.transform.position.x - player.transform.position.x) < 17f;
            mostrar = !chefe.EstaMorto && (perto || chefe.currentLife < chefe.maxLife);
            if (string.IsNullOrEmpty(chefeNome.text)) chefeNome.text = "Chefe";
        }
        grupoChefe.alpha = Mathf.MoveTowards(grupoChefe.alpha, mostrar ? 1f : 0f, dt * (mostrar ? 2.5f : 1f));
    }

    static void AnimarBarra(ref float valor, ref float trilha, ref float espera, float alvo, bool imediato, float dt)
    {
        if (imediato) { valor = trilha = alvo; return; }
        if (alvo < valor) { espera = 0.45f; valor = Mathf.MoveTowards(valor, alvo, dt * 3f); }
        else { valor = Mathf.MoveTowards(valor, alvo, dt * 1.6f); if (trilha < valor) trilha = valor; }
        if (espera > 0f) espera -= dt;
        else trilha = Mathf.MoveTowards(trilha, valor, dt * 0.9f);
    }

    void AbrirPausa()
    {
        var mp = FindAnyObjectByType<MenuPlayer>();
        if (mp != null) mp.AbrirMenuJogador();
    }

    // ---------------------------------------------------------------- mensagens

    void OnEnable()
    {
        ProgressoJogador.SubiuNivel += AoSubirNivel;
    }

    void OnDisable()
    {
        ProgressoJogador.SubiuNivel -= AoSubirNivel;
    }

    void AoSubirNivel(int nivel)
    {
        Mostrar(nivel % 2 == 1 ? $"Nível {nivel}   espada +{ProgressoJogador.DanoPorNivel}   vida +{ProgressoJogador.VidaPorNivel}" : $"Nível {nivel}   vida +{ProgressoJogador.VidaPorNivel}", UiTema.Ouro);
    }

    void Mostrar(string msg, Color cor)
    {
        if (mensagem == null) return;
        if (rotinaMensagem != null) StopCoroutine(rotinaMensagem);
        rotinaMensagem = StartCoroutine(RotinaMensagem(msg, cor));
    }

    IEnumerator RotinaMensagem(string msg, Color cor)
    {
        mensagem.gameObject.SetActive(true);
        mensagem.text = msg;
        var rt = mensagem.rectTransform;

        // entra crescendo
        for (float t = 0f; t < 0.18f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.18f;
            mensagem.color = new Color(cor.r, cor.g, cor.b, k);
            yield return null;
        }
        rt.localScale = Vector3.one;
        mensagem.color = cor;

        yield return new WaitForSecondsRealtime(1.4f);

        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            mensagem.color = new Color(cor.r, cor.g, cor.b, 1f - t / 0.4f);
            yield return null;
        }
        mensagem.gameObject.SetActive(false);
    }

    IEnumerator Banner(string titulo, string sub)
    {
        bannerTitulo.text = titulo;
        bannerSub.text = sub;
        yield return new WaitForSecondsRealtime(0.4f);
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime) { grupoBanner.alpha = t / 0.7f; yield return null; }
        grupoBanner.alpha = 1f;
        yield return new WaitForSecondsRealtime(1.8f);
        for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime) { grupoBanner.alpha = 1f - t / 0.9f; yield return null; }
        grupoBanner.alpha = 0f;
    }
}
