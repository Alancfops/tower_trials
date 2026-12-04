using UnityEngine;

/// <summary>
/// Itens do GDD: Poção de Cura (restaura parte da vida) e Orbe de Experiência (concede XP).
/// Podem ser colocados na cena (adicione este componente + um Collider2D trigger) ou criados
/// por código com <see cref="Criar"/> (drops dos inimigos).
/// </summary>
public class Coletavel : MonoBehaviour
{
    public enum Tipo { PocaoCura, OrbeXp }

    public Tipo tipo = Tipo.PocaoCura;

    [Header("Poção de Cura")]
    [Tooltip("Fração da vida máxima recuperada.")]
    [Range(0f, 1f)] public float fracaoCura = 0.3f;
    [Tooltip("A poção fica no chão se a vida estiver cheia.")]
    public bool ignorarComVidaCheia = true;

    [Header("Orbe de Experiência")]
    public int xp = 3;
    public float raioIma = 3f;
    public float velocidadeIma = 9f;

    [Header("Visual")]
    public float alturaFlutuar = 0.12f;
    public float velocidadeFlutuar = 3f;

    private const string CaminhoSpritePocao = "Itens/PocaoCura";
    private static Sprite spritePocao;
    private static Sprite spriteOrbe;

    private Vector3 basePos;
    private float fase;
    private Transform alvo;
    private Collider2D corpoAlvo;
    private bool coletado;

    void Start()
    {
        basePos = transform.position;
        fase = Random.value * Mathf.PI * 2f;

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            alvo = p.transform;
            foreach (var c in p.GetComponents<Collider2D>())
                if (!c.isTrigger) { corpoAlvo = c; break; }
        }
    }

    void Update()
    {
        if (tipo == Tipo.OrbeXp && alvo != null)
        {
            Vector3 destino = corpoAlvo != null ? corpoAlvo.bounds.center : alvo.position;
            if (Vector2.Distance(basePos, destino) <= raioIma)
                basePos = Vector3.MoveTowards(basePos, destino, velocidadeIma * Time.deltaTime);
        }

        float y = Mathf.Sin(Time.time * velocidadeFlutuar + fase) * alturaFlutuar;
        transform.position = basePos + new Vector3(0f, y, 0f);
    }

    void OnTriggerEnter2D(Collider2D other) => TentarColetar(other);
    void OnTriggerStay2D(Collider2D other) => TentarColetar(other);

    void TentarColetar(Collider2D other)
    {
        if (coletado || other.isTrigger) return;

        var vida = other.GetComponentInParent<PlayerLife>();
        if (vida == null || vida.EstaMorto) return;

        switch (tipo)
        {
            case Tipo.PocaoCura:
                if (ignorarComVidaCheia && vida.VidaCheia) return;
                int cura = Mathf.Max(1, Mathf.CeilToInt(vida.maxLife * fracaoCura));
                int curado = vida.Curar(cura);
                HudProgresso.MostrarMensagem($"Poção de Cura  +{curado} de vida", new Color(0.45f, 1f, 0.45f));
                break;

            case Tipo.OrbeXp:
                // Mensagem antes do XP: se subir de nível, a mensagem de nível fica por cima.
                HudProgresso.MostrarMensagem($"+{xp} XP", new Color(0.45f, 0.85f, 1f));
                ProgressoJogador.AdicionarXp(xp);
                break;
        }

        coletado = true;
        Destroy(gameObject);
    }

    /// <summary>Cria um coletável em tempo de execução (sem precisar de prefab).</summary>
    public static Coletavel Criar(Tipo tipo, Vector3 posicao)
    {
        var go = new GameObject(tipo == Tipo.PocaoCura ? "Pocao de Cura" : "Orbe de XP");
        go.transform.position = posicao;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;

        if (tipo == Tipo.PocaoCura)
        {
            sr.sprite = SpritePocao();
            go.transform.localScale = Vector3.one * 1.2f;
        }
        else
        {
            sr.sprite = SpriteOrbe();
            sr.color = new Color(0.45f, 0.85f, 1f);
            go.transform.localScale = Vector3.one * 0.8f;
        }

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.35f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var c = go.AddComponent<Coletavel>();
        c.tipo = tipo;
        return c;
    }

    static Sprite SpritePocao()
    {
        if (spritePocao != null) return spritePocao;

        // LoadAll funciona com o sprite em modo Single ou Multiple.
        var sprites = Resources.LoadAll<Sprite>(CaminhoSpritePocao);
        if (sprites != null && sprites.Length > 0)
            spritePocao = sprites[0];
        else
            spritePocao = CriarSpriteCirculo(new Color(0.9f, 0.15f, 0.2f)); // reserva

        return spritePocao;
    }

    static Sprite SpriteOrbe()
    {
        if (spriteOrbe == null)
            spriteOrbe = CriarSpriteCirculo(Color.white);
        return spriteOrbe;
    }

    // Círculo com brilho suave, gerado por código.
    static Sprite CriarSpriteCirculo(Color cor)
    {
        const int tamanho = 32;
        var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float r = tamanho * 0.5f;
        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01(1f - d);
                a = d < 0.55f ? 1f : a * a * 3f;
                float brilho = Mathf.Lerp(1f, 0.75f, d);
                tex.SetPixel(x, y, new Color(cor.r * brilho, cor.g * brilho, cor.b * brilho, Mathf.Clamp01(a) * cor.a));
            }
        }
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), 64f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void LimparCache()
    {
        spritePocao = null;
        spriteOrbe = null;
    }
}
