using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu de pausa (Esc ou botão da HUD). Montado por código no estilo de <see cref="UiTema"/>;
/// os painéis antigos da cena ficam escondidos (os campos continuam para não quebrar as cenas).
/// </summary>
public class MenuPlayer : MonoBehaviour
{
    [Header("Painéis antigos (não usados: o menu é montado por código)")]
    public GameObject menuPanel;
    public GameObject sobrePanel;

    [Header("Botões antigos")]
    public Button startButton;
    public Button sobreButton;
    public Button quitButton;
    public Button voltarMenuButton;
    public Button hudMenuButton;

    const string CenaMenu = "SampleScene";

    private CanvasGroup grupo;
    private GameObject paginaPrincipal, paginaControles;
    private Button primeiroPrincipal, voltarControles;
    private bool aberto;

    public bool Aberto => aberto;

    void Start()
    {
        if (menuPanel) menuPanel.SetActive(false);
        if (sobrePanel) sobrePanel.SetActive(false);
        Time.timeScale = 1f;
        Montar();
    }

    void Montar()
    {
        var go = new GameObject("Menu de Pausa");
        UiTema.CriarCanvas(go, 90);
        UiTema.GarantirEventSystem();
        grupo = go.AddComponent<CanvasGroup>();

        var escurecer = UiTema.Imagem(go.transform, "Escurecer", UiTema.Branco, new Color(0.02f, 0.015f, 0.03f, 0.72f));
        UiTema.Esticar(escurecer.rectTransform);
        escurecer.raycastTarget = true;

        // Página principal
        paginaPrincipal = Pagina(go.transform, "Principal", "Pausado", new Vector2(560, 520));
        primeiroPrincipal = UiTema.ColunaDeBotoes(paginaPrincipal.transform, new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(420, 60), 12,
            TextAlignmentOptions.Center,
            ("Continuar", StartOuContinuar),
            ("Controles", MostrarSobre),
            ("Menu principal", IrParaMenuPrincipal),
            ("Sair do jogo", SairDoJogo));

        // Página de controles
        paginaControles = Pagina(go.transform, "Controles", "Controles", new Vector2(760, 640));
        var lista = UiTema.Texto(paginaControles.transform, "Lista",
            Linha("A / D", "andar") +
            Linha("setas", "andar") +
            Linha("W", "pular") +
            Linha("Espaço", "atacar, também no ar") +
            Linha("Esc", "pausar") +
            "\n<size=24><color=#99928a>Derrote inimigos para ganhar XP. A cada nível a espada fica mais forte e a vida máxima aumenta. Poções curam.</color></size>",
            30, UiTema.CorTexto, UiTema.Fonte.Corpo, TextAlignmentOptions.TopLeft);
        lista.lineSpacing = 12f;
        UiTema.Posicionar(lista.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(620, 360));
        voltarControles = UiTema.CriarBotao(paginaControles.transform, "Voltar", VoltarAoMenu, new Vector2(320, 64));
        UiTema.Posicionar((RectTransform)voltarControles.transform, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(320, 64));

        Mostrar(false);
    }

    static string Linha(string tecla, string acao) =>
        $"<color=#fac75c>{tecla}</color><pos=30%>{acao}\n";

    static GameObject Pagina(Transform pai, string nome, string titulo, Vector2 tamanho)
    {
        var painel = UiTema.CriarPainel(pai, nome);
        UiTema.Posicionar(painel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, tamanho);
        painel.raycastTarget = true;
        var t = UiTema.Sombra(UiTema.Texto(painel.transform, "Titulo", titulo, 84, UiTema.CorTexto, UiTema.Fonte.Titulo), 8f);
        UiTema.Posicionar(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(tamanho.x, 104));
        return painel.gameObject;
    }

    void Mostrar(bool sim)
    {
        aberto = sim;
        grupo.alpha = sim ? 1f : 0f;
        grupo.interactable = sim;
        grupo.blocksRaycasts = sim;
        grupo.gameObject.SetActive(sim);
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) || TelaVitoria.Ativa || TelaDerrota.Ativa || MenuController.Aberto) return;

        if (!aberto) AbrirMenuJogador();
        else if (paginaControles.activeSelf) VoltarAoMenu();
        else StartOuContinuar();
    }

    void OnDestroy()
    {
        // Nunca deixa o jogo pausado ao trocar de cena.
        Time.timeScale = 1f;
    }

    public void StartOuContinuar()
    {
        Mostrar(false);
        Time.timeScale = 1f;
    }

    public void MostrarSobre()
    {
        paginaPrincipal.SetActive(false);
        paginaControles.SetActive(true);
        UiTema.Selecionar(voltarControles);
    }

    public void VoltarAoMenu()
    {
        paginaControles.SetActive(false);
        paginaPrincipal.SetActive(true);
        UiTema.Selecionar(primeiroPrincipal);
    }

    public void AbrirMenuJogador()
    {
        if (TelaVitoria.Ativa || TelaDerrota.Ativa) return;
        Mostrar(true);
        VoltarAoMenu();
        Time.timeScale = 0f;
    }

    void IrParaMenuPrincipal()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(CenaMenu);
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
