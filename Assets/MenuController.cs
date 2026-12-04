using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu principal (cena inicial). Montado por código no estilo de <see cref="UiTema"/>, por cima
/// do cenário de Castelbravo. O jogo fica pausado até "Iniciar Jornada".
/// </summary>
public class MenuController : MonoBehaviour
{
    [Header("Painéis antigos (não usados: o menu é montado por código)")]
    public GameObject menuPanel;
    public GameObject sobrePanel;
    public Button startButton;
    public Button sobreButton;
    public Button quitButton;
    public Button voltarMenuButton;

    /// <summary>Menu principal na tela (bloqueia o Esc da pausa).</summary>
    public static bool Aberto { get; private set; }

    private CanvasGroup grupo;
    private GameObject principal, historia, controles;
    private Button botaoIniciar, voltarHistoria, voltarControles;
    private RectTransform titulo;

    void Start()
    {
        // Voltar ao menu inicial começa uma partida nova.
        ProgressoJogador.Resetar();

        // Esconde a UI antiga da cena.
        foreach (var p in new[] { menuPanel, sobrePanel })
            if (p != null)
            {
                p.SetActive(false);
                var c = p.GetComponentInParent<Canvas>(true);
                if (c != null) c.rootCanvas.enabled = false;
            }

        Montar();
        Aberto = true;
        Time.timeScale = 0f;
        HudProgresso.Visivel = false;
        StartCoroutine(Fade(0f, 1f, 0.8f));
        UiTema.Selecionar(botaoIniciar);
    }

    void OnDestroy()
    {
        Aberto = false;
        Time.timeScale = 1f;
        HudProgresso.Visivel = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetarEstatico() => Aberto = false;

    void Montar()
    {
        var go = new GameObject("Menu Principal");
        UiTema.CriarCanvas(go, 95);
        UiTema.GarantirEventSystem();
        grupo = go.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        var raiz = go.transform;

        // Fundo: escurece o lado esquerdo (onde fica o texto) e deixa o castelo à direita.
        var faixa = UiTema.Imagem(raiz, "Faixa", UiTema.Branco, new Color(0.02f, 0.015f, 0.03f, 0.96f));
        faixa.rectTransform.anchorMin = Vector2.zero; faixa.rectTransform.anchorMax = new Vector2(0.2f, 1f);
        faixa.rectTransform.offsetMin = faixa.rectTransform.offsetMax = Vector2.zero;
        var lado = UiTema.Imagem(raiz, "Sombra", UiTema.GradienteLateral, new Color(0.02f, 0.015f, 0.03f, 0.96f));
        lado.rectTransform.anchorMin = new Vector2(0.2f, 0f); lado.rectTransform.anchorMax = new Vector2(0.75f, 1f);
        lado.rectTransform.offsetMin = lado.rectTransform.offsetMax = Vector2.zero;
        var vinheta = UiTema.Imagem(raiz, "Vinheta", UiTema.Vinheta, new Color(0, 0, 0, 0.6f));
        UiTema.Esticar(vinheta.rectTransform);
        var bloqueio = UiTema.Imagem(raiz, "Bloqueio", UiTema.Branco, Color.clear);
        UiTema.Esticar(bloqueio.rectTransform);
        bloqueio.raycastTarget = true;

        // Título
        var esquerda = new Vector2(0f, 0.5f);
        titulo = UiTema.Posicionar(UiTema.Rect("Titulo", raiz), esquerda, new Vector2(150, 230), new Vector2(1100, 300));
        var nome = UiTema.Sombra(UiTema.Texto(titulo, "Nome", "Tower Trials", 190, UiTema.CorTexto, UiTema.Fonte.Titulo, TextAlignmentOptions.BottomLeft), 8f);
        UiTema.Posicionar(nome.rectTransform, new Vector2(0f, 0.5f), new Vector2(0, 40), new Vector2(1100, 220));
        var sub = UiTema.Sombra(UiTema.Texto(titulo, "Subtitulo", "A Torre da Noite Eterna", 34, UiTema.TextoSuave, UiTema.Fonte.Corpo, TextAlignmentOptions.TopLeft));
        UiTema.Posicionar(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(10, -78), new Vector2(1000, 50));

        // Itens
        principal = UiTema.Rect("Principal", raiz).gameObject;
        UiTema.Esticar((RectTransform)principal.transform);
        botaoIniciar = UiTema.ColunaDeBotoes(principal.transform, esquerda, new Vector2(200, -20), new Vector2(520, 64), 14,
            TextAlignmentOptions.Left,
            ("Iniciar jornada", IniciarJogo),
            ("História", MostrarSobre),
            ("Controles", MostrarControles),
            ("Sair", SairDoJogo));

        var rodape = UiTema.Sombra(UiTema.Texto(raiz, "Rodape", "Enter escolhe    Esc volta", 24, UiTema.TextoSuave, UiTema.Fonte.Corpo, TextAlignmentOptions.BottomLeft));
        UiTema.Posicionar(rodape.rectTransform, new Vector2(0f, 0f), new Vector2(160, 48), new Vector2(800, 34));

        // História
        historia = Janela(raiz, "História", new Vector2(1000, 640), out voltarHistoria);
        var texto = UiTema.Texto(historia.transform, "Texto",
            "Na cidade de Castelbravo ergue-se a <color=#fac75c>Torre da Noite Eterna</color>, " +
            "um lugar de mistérios e monstros.\n\n" +
            "<color=#fac75c>Valen Draven</color>, um jovem desacreditado, decide desafiá-la para descobrir o legado " +
            "do maior guerreiro de todos os tempos: seu avô, <color=#fac75c>Arkan Draven</color>, fundador do reino.\n\n" +
            "Andar após andar, goblins, golens e a guarda de um rei esquecido barram o caminho. " +
            "No topo, Valen enfrentará o próprio destino.",
            30, UiTema.CorTexto, UiTema.Fonte.Corpo, TextAlignmentOptions.TopLeft);
        texto.lineSpacing = 10f;
        UiTema.Posicionar(texto.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(860, 360));
        historia.SetActive(false);

        // Controles
        controles = Janela(raiz, "Controles", new Vector2(760, 560), out voltarControles);
        var lista = UiTema.Texto(controles.transform, "Lista",
            Linha("A / D", "andar") + Linha("setas", "andar") + Linha("W", "pular") + Linha("Espaço", "atacar") + Linha("Esc", "pausar"),
            32, UiTema.CorTexto, UiTema.Fonte.Corpo, TextAlignmentOptions.TopLeft);
        lista.lineSpacing = 14f;
        UiTema.Posicionar(lista.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(560, 300));
        controles.SetActive(false);
    }

    static string Linha(string tecla, string acao) =>
        $"<color=#fac75c>{tecla}</color><pos=42%>{acao}\n";

    GameObject Janela(Transform pai, string titulo, Vector2 tamanho, out Button voltar)
    {
        var painel = UiTema.CriarPainel(pai, titulo);
        UiTema.Posicionar(painel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, tamanho);
        painel.raycastTarget = true;
        var t = UiTema.Sombra(UiTema.Texto(painel.transform, "Titulo", titulo, 80, UiTema.CorTexto, UiTema.Fonte.Titulo), 8f);
        UiTema.Posicionar(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(tamanho.x, 100));
        voltar = UiTema.CriarBotao(painel.transform, "Voltar", VolverParaMenu, new Vector2(320, 64));
        UiTema.Posicionar((RectTransform)voltar.transform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(320, 64));
        return painel.gameObject;
    }

    void Update()
    {
        if (Aberto && Input.GetKeyDown(KeyCode.Escape) && (historia.activeSelf || controles.activeSelf))
            VolverParaMenu();
    }

    IEnumerator Fade(float de, float para, float duracao)
    {
        for (float t = 0f; t < duracao; t += Time.unscaledDeltaTime)
        {
            grupo.alpha = Mathf.Lerp(de, para, t / duracao);
            yield return null;
        }
        grupo.alpha = para;
    }

    public void IniciarJogo()
    {
        if (!Aberto) return;
        Aberto = false;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
        Time.timeScale = 1f;
        HudProgresso.Visivel = true;
        StartCoroutine(SairDoMenu());
    }

    IEnumerator SairDoMenu()
    {
        yield return Fade(1f, 0f, 0.6f);
        grupo.gameObject.SetActive(false);
    }

    public void MostrarSobre()
    {
        principal.SetActive(false);
        titulo.gameObject.SetActive(false);
        historia.SetActive(true);
        UiTema.Selecionar(voltarHistoria);
    }

    void MostrarControles()
    {
        principal.SetActive(false);
        titulo.gameObject.SetActive(false);
        controles.SetActive(true);
        UiTema.Selecionar(voltarControles);
    }

    public void VolverParaMenu()
    {
        historia.SetActive(false);
        controles.SetActive(false);
        titulo.gameObject.SetActive(true);
        principal.SetActive(true);
        UiTema.Selecionar(botaoIniciar);
    }

    public void SairDoJogo()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
