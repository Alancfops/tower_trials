using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Estilo único da interface (HUD, menus e telas de fim), pensado para combinar com o
/// pixel art do jogo: fontes pixeladas, molduras de pedra desenhadas texel a texel,
/// sombras duras e menus em lista com cursor. Tudo é criado por código.
/// </summary>
public static class UiTema
{
    // ---------------------------------------------------------------- cores
    // Tiradas do cenário: pedra fria do castelo e luz de tocha.

    public static readonly Color Ouro = new Color(0.98f, 0.78f, 0.36f);        // realce / item escolhido
    public static readonly Color OuroEscuro = new Color(0.55f, 0.4f, 0.22f);
    public static readonly Color CorTexto = new Color(0.91f, 0.86f, 0.76f);    // pergaminho
    public static readonly Color TextoSuave = new Color(0.6f, 0.57f, 0.52f);
    public static readonly Color Sangue = new Color(0.78f, 0.16f, 0.14f);
    public static readonly Color Xp = new Color(0.45f, 0.72f, 0.95f);
    public static readonly Color Escuro = new Color(0.035f, 0.03f, 0.04f);

    static readonly Color Contorno = new Color(0.03f, 0.02f, 0.03f, 1f);
    static readonly Color PedraClara = new Color(0.45f, 0.41f, 0.38f, 1f);
    static readonly Color PedraEscura = new Color(0.2f, 0.17f, 0.17f, 1f);
    static readonly Color Recheio = new Color(0.085f, 0.07f, 0.075f, 0.96f);

    // ---------------------------------------------------------------- fontes

    public enum Fonte { Corpo, Forte, Titulo, Numeros }

    static TMP_FontAsset fonteTitulo, fonteCorpo, fonteForte, fonteNumeros;

    /// <summary>Jacquard 12: gótica pixelada, só para títulos grandes (sempre em minúsculas e maiúsculas, nunca tudo em caixa alta).</summary>
    public static TMP_FontAsset FonteTitulo => Obter(ref fonteTitulo, "UI/Jacquard12");
    /// <summary>Pixelify Sans: textos.</summary>
    public static TMP_FontAsset FonteCorpo => Obter(ref fonteCorpo, "UI/PixelifySans");
    /// <summary>Pixelify Sans Bold: itens de menu e números.</summary>
    public static TMP_FontAsset FonteForte => Obter(ref fonteForte, "UI/PixelifySans-Bold");
    /// <summary>Press Start 2P: números de vida (na Pixelify pequena o 3 parecia 8). Tamanhos múltiplos de 8.</summary>
    public static TMP_FontAsset FonteNumeros => Obter(ref fonteNumeros, "UI/PressStart2P");

    static TMP_FontAsset Obter(ref TMP_FontAsset campo, string caminho)
    {
        if (campo == null)
        {
            var f = Resources.Load<Font>(caminho);
            if (f != null)
            {
                // Dinâmica: gera os glifos sob demanda (acentos incluídos).
                campo = TMP_FontAsset.CreateFontAsset(f, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
                campo.name = f.name;
                var reserva = new List<TMP_FontAsset>();
                if (caminho != "UI/PixelifySans" && FonteCorpo != null) reserva.Add(FonteCorpo);
                if (TMP_Settings.defaultFontAsset != null) reserva.Add(TMP_Settings.defaultFontAsset);
                campo.fallbackFontAssetTable = reserva;
            }
        }
        return campo != null ? campo : TMP_Settings.defaultFontAsset;
    }

    // ---------------------------------------------------------------- sprites

    static Sprite painel, molduraFina, cursor, branco, vinheta, brilho, gradiente, gradienteLateral;
    static readonly Dictionary<string, Sprite> recursos = new Dictionary<string, Sprite>();

    /// <summary>Sprite de Resources/UI (moldura da barra, retrato etc.).</summary>
    public static Sprite Recurso(string nome)
    {
        if (recursos.TryGetValue(nome, out var s) && s != null) return s;
        var todos = Resources.LoadAll<Sprite>("UI/" + nome);
        s = todos != null && todos.Length > 0 ? todos[0] : null;
        recursos[nome] = s;
        return s;
    }

    /// <summary>Moldura de pedra: contorno escuro, luz em cima/esquerda, sombra embaixo/direita.</summary>
    public static Sprite Painel
    {
        get
        {
            if (painel != null) return painel;
            const int n = 12;
            var tex = NovaTextura(n, n, FilterMode.Point);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y);
                    Color c;
                    if (dx == 0 && dy == 0) c = Color.clear;                    // canto arredondado de 1 texel
                    else if (dx == 0 || dy == 0) c = Contorno;
                    else if (dx == 1 || dy == 1) c = (y == n - 2 || x == 1) ? PedraClara : PedraEscura;
                    else c = Recheio;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            // 25 px/unidade: cada texel vira 4 px na tela de referência (1080p)
            return painel = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, new Vector4(3, 3, 3, 3));
        }
    }

    /// <summary>Moldura fina (barra de XP).</summary>
    public static Sprite MolduraFina
    {
        get
        {
            if (molduraFina != null) return molduraFina;
            const int n = 6;
            var tex = NovaTextura(n, n, FilterMode.Point);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(n - 1 - x, n - 1 - y));
                    tex.SetPixel(x, y, d == 0 ? Contorno : new Color(0.06f, 0.05f, 0.06f, 0.9f));
                }
            tex.Apply();
            return molduraFina = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 25f, 0, SpriteMeshType.FullRect, new Vector4(1, 1, 1, 1));
        }
    }

    /// <summary>Cursor de menu: setinha pixelada.</summary>
    public static Sprite Cursor
    {
        get
        {
            if (cursor != null) return cursor;
            string[] desenho =
            {
                "##.....",
                "#o#....",
                "#oo#...",
                "#ooo#..",
                "#oo#...",
                "#o#....",
                "##.....",
            };
            int h = desenho.Length, w = desenho[0].Length;
            var tex = NovaTextura(w, h, FilterMode.Point);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = desenho[h - 1 - y][x];
                    tex.SetPixel(x, y, ch == '#' ? Contorno : ch == 'o' ? Ouro : Color.clear);
                }
            tex.Apply();
            return cursor = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 25f);
        }
    }

    public static Sprite Branco
    {
        get
        {
            if (branco != null) return branco;
            var tex = NovaTextura(4, 4, FilterMode.Point);
            for (int i = 0; i < 16; i++) tex.SetPixel(i % 4, i / 4, Color.white);
            tex.Apply();
            return branco = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    /// <summary>Escurece as bordas da tela.</summary>
    public static Sprite Vinheta => vinheta != null ? vinheta : vinheta = Radial(128, d => Mathf.SmoothStep(0.35f, 1.1f, d));

    /// <summary>Ponto de luz suave (textura das partículas de poeira).</summary>
    public static Sprite Brilho => brilho != null ? brilho : brilho = Radial(32, d => Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));

    /// <summary>Transparente em cima, opaco embaixo.</summary>
    public static Sprite Gradiente => gradiente != null ? gradiente : gradiente = Faixa(false);

    /// <summary>Opaco na esquerda, transparente na direita.</summary>
    public static Sprite GradienteLateral => gradienteLateral != null ? gradienteLateral : gradienteLateral = Faixa(true);

    static Sprite Faixa(bool lateral)
    {
        int w = lateral ? 64 : 1, h = lateral ? 1 : 64;
        var tex = NovaTextura(w, h, FilterMode.Bilinear);
        for (int i = 0; i < 64; i++)
        {
            var c = new Color(1, 1, 1, Mathf.SmoothStep(1f, 0f, i / 63f));
            if (lateral) tex.SetPixel(i, 0, c); else tex.SetPixel(0, i, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite Radial(int n, System.Func<float, float> alfa)
    {
        var tex = NovaTextura(n, n, FilterMode.Bilinear);
        float c = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alfa(d))));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    static Texture2D NovaTextura(int w, int h, FilterMode filtro) =>
        new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = filtro, wrapMode = TextureWrapMode.Clamp };

    // ---------------------------------------------------------------- construção

    public static Canvas CriarCanvas(GameObject go, int ordem)
    {
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordem;
        canvas.pixelPerfect = false;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Rect(string nome, Transform pai)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(pai, false);
        return (RectTransform)go.transform;
    }

    /// <summary>Âncora, pivô e posição no mesmo ponto (0..1).</summary>
    public static RectTransform Posicionar(RectTransform rt, Vector2 ancora, Vector2 pos, Vector2 tamanho)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = ancora;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamanho;
        return rt;
    }

    public static RectTransform Esticar(RectTransform rt, float margem = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(margem, margem);
        rt.offsetMax = new Vector2(-margem, -margem);
        return rt;
    }

    public static Image Imagem(Transform pai, string nome, Sprite sprite, Color cor, bool fatiada = false)
    {
        var img = Rect(nome, pai).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = cor;
        img.raycastTarget = false;
        if (fatiada) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
        return img;
    }

    public static Image CriarPainel(Transform pai, string nome) => Imagem(pai, nome, Painel, Color.white, true);

    public static TextMeshProUGUI Texto(Transform pai, string nome, string conteudo, float tamanho, Color cor,
        Fonte fonte = Fonte.Corpo, TextAlignmentOptions alinhamento = TextAlignmentOptions.Center)
    {
        var t = Rect(nome, pai).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = fonte switch { Fonte.Titulo => FonteTitulo, Fonte.Forte => FonteForte, Fonte.Numeros => FonteNumeros, _ => FonteCorpo };
        t.text = conteudo;
        t.fontSize = tamanho;
        t.color = cor;
        t.alignment = alinhamento;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    /// <summary>Sombra dura deslocada para baixo e à direita (como texto de jogo em pixel art).
    /// <paramref name="pixels"/> é o deslocamento na tela de referência (4 px = 1 texel da UI).</summary>
    public static T Sombra<T>(T t, float pixels = 4f) where T : TMP_Text
    {
        // O deslocamento do underlay é medido no padding do SDF (8 de 72 na amostragem),
        // então precisa ser convertido pelo tamanho da fonte; acima de 1 ele é cortado.
        float desloc = Mathf.Clamp(pixels * 72f / (8f * Mathf.Max(1f, t.fontSize)), 0.05f, 1f);
        var m = t.fontMaterial;
        m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.02f, 0.01f, 0.02f, 0.95f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, desloc);
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -desloc);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
        m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        return t;
    }

    /// <summary>Linha fina de pedra para separar blocos.</summary>
    public static RectTransform Divisor(Transform pai, string nome, float largura)
    {
        var img = Imagem(pai, nome, Branco, new Color(PedraClara.r, PedraClara.g, PedraClara.b, 0.55f));
        img.rectTransform.sizeDelta = new Vector2(largura, 4f);
        return img.rectTransform;
    }

    /// <summary>Item de menu: só texto; quando escolhido fica amarelo e ganha o cursor ao lado.</summary>
    public static Button CriarBotao(Transform pai, string rotulo, UnityAction acao, Vector2 tamanho, float fonte = 40f,
        TextAlignmentOptions alinhamento = TextAlignmentOptions.Center)
    {
        var area = Imagem(pai, "Item " + rotulo, Branco, Color.clear);
        area.raycastTarget = true;
        area.rectTransform.sizeDelta = tamanho;
        var b = area.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(acao);

        var t = Sombra(Texto(area.transform, "Texto", rotulo, fonte, CorTexto, Fonte.Forte, alinhamento));
        Esticar(t.rectTransform);

        area.gameObject.AddComponent<BotaoUi>().Configurar(t);
        return b;
    }

    /// <summary>Lista vertical de itens; devolve o primeiro (para seleção por teclado).</summary>
    public static Button ColunaDeBotoes(Transform pai, Vector2 ancora, Vector2 posicao, Vector2 tamanho, float espaco,
        TextAlignmentOptions alinhamento, params (string rotulo, UnityAction acao)[] itens)
    {
        Button primeiro = null;
        for (int i = 0; i < itens.Length; i++)
        {
            var b = CriarBotao(pai, itens[i].rotulo, itens[i].acao, tamanho, 40f, alinhamento);
            Posicionar((RectTransform)b.transform, ancora, posicao + new Vector2(0, -i * (tamanho.y + espaco)), tamanho);
            if (primeiro == null) primeiro = b;
        }
        return primeiro;
    }

    public static void GarantirEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static void Selecionar(Selectable s)
    {
        if (s == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(s.gameObject);
    }
}

/// <summary>Realce do item de menu (mouse ou teclado): texto amarelo e cursor piscando ao lado.</summary>
public class BotaoUi : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    private TMP_Text texto;
    private RectTransform seta;
    private bool realcado;

    public void Configurar(TMP_Text txt)
    {
        texto = txt;
        var img = UiTema.Imagem(transform, "Cursor", UiTema.Cursor, Color.white);
        seta = img.rectTransform;
        seta.anchorMin = seta.anchorMax = new Vector2(0.5f, 0.5f);
        seta.sizeDelta = new Vector2(28, 28); // 7x7 texels, 4 px cada
        Aplicar();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }
    public void OnSelect(BaseEventData e) { realcado = true; Aplicar(); }
    public void OnDeselect(BaseEventData e) { realcado = false; Aplicar(); }

    void OnDisable() { realcado = false; Aplicar(); }

    void Update()
    {
        if (!realcado || seta == null) return;
        // o cursor fica colado à esquerda do texto e "anda" 4 px, em passos (sem suavizar)
        float passo = Mathf.Floor(Time.unscaledTime * 2.5f) % 2f;
        var b = texto.textBounds;
        float x = b.size.x > 0f ? b.min.x : -((RectTransform)transform).rect.width * 0.5f;
        seta.anchoredPosition = new Vector2(x - 30f - passo * 4f, 2f);
    }

    void Aplicar()
    {
        if (texto == null) return;
        texto.color = realcado ? UiTema.Ouro : UiTema.CorTexto;
        seta.gameObject.SetActive(realcado);
    }
}
