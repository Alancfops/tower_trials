using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EnemyLife : MonoBehaviour
{
    [Header("UI Vida")]
    public Image greenbar;
    public Image redbar;
    public TMP_Text lifeText;

    [Header("Configuração de Vida")]
    public int maxLife = 3;
    public int currentLife;
    [SerializeField] private float tempoAnimacaoMorte = 0.6f;
    [Tooltip("A vida cresce com o nível do jogador, para os inimigos não ficarem fracos demais.")]
    [SerializeField] private bool escalarComNivel = true;
    [Tooltip("Vida extra por nível do jogador (0.2 = +20% por nível acima do 1).")]
    [SerializeField] private float vidaExtraPorNivel = 0.2f;

    [Header("Recompensa ao morrer")]
    public bool curaPlayerAoMorrer = false;
    public int quantidadeCura = 1;

    [Header("XP e Drops (GDD: Poção de Cura e Orbe de Experiência)")]
    [Tooltip("XP dado ao morrer. -1 = automático (cresce com a raiz da vida base).")]
    [SerializeField] private int xpAoMorrer = -1;
    [Range(0f, 1f)] [SerializeField] private float chancePocao = 0.25f;
    [Range(0f, 1f)] [SerializeField] private float chanceOrbe = 0.5f;
    [Tooltip("Chefes (vida >= este valor) sempre soltam uma poção.")]
    [SerializeField] private int vidaMinimaChefe = 15;
    [Tooltip("Opcional: prefab próprio da poção. Se vazio, uma é criada por código.")]
    [SerializeField] private GameObject prefabPocao;
    [Tooltip("Opcional: prefab próprio do orbe de XP. Se vazio, um é criado por código.")]
    [SerializeField] private GameObject prefabOrbe;

    private Animator anim;
    private readonly int morteTrigger = Animator.StringToHash("morrendo");
    private bool temTriggerMorte;
    private Coroutine redRoutine;
    private Coroutine flashRoutine;
    private bool morto;
    private int vidaBase;
    private float multiplicadorXp = 1f;

    private PlayerLife playerLife;
    private SpriteRenderer[] sprites;
    private Color[] coresOriginais;

    public bool EstaMorto => morto;
    public bool EhChefe => vidaBase >= vidaMinimaChefe;

    /// <summary>Chefes ativos na cena (a HUD mostra a barra do mais próximo).</summary>
    public static readonly System.Collections.Generic.List<EnemyLife> Chefes = new System.Collections.Generic.List<EnemyLife>();

    void OnEnable() { if (EhChefe && !Chefes.Contains(this)) Chefes.Add(this); }
    void OnDisable() { Chefes.Remove(this); }

    void Awake()
    {
        vidaBase = maxLife;

        // Inimigos comuns ficam mais fortes a cada andar (vida, dano e velocidade).
        if (!EhChefe)
        {
            var forca = ForcaDosAndares.Atual;
            maxLife = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(maxLife * forca.vida));
            multiplicadorXp = forca.vida;
            foreach (var ataque in GetComponentsInChildren<AtaqueInimigo>(true)) ataque.dano += forca.dano;
            var ia = GetComponent<Inimigo>();
            if (ia != null) ia.MultiplicarVelocidade(forca.velocidade);
        }

        if (escalarComNivel && ProgressoJogador.Nivel > 1)
            maxLife = Mathf.RoundToInt(maxLife * (1f + vidaExtraPorNivel * (ProgressoJogador.Nivel - 1)));
        currentLife = maxLife;
        anim = GetComponentInChildren<Animator>();
        if (anim != null)
            foreach (var p in anim.parameters)
                if (p.nameHash == morteTrigger) temTriggerMorte = true;

        if (lifeText != null)
            lifeText.text = currentLife.ToString();
        EstilizarBarra();

        var playerGO = GameObject.FindGameObjectWithTag("Player");
        if (playerGO != null)
            playerLife = playerGO.GetComponent<PlayerLife>();

        // Sprites visíveis do inimigo (para o flash de dano), sem a hitbox de ataque.
        var todos = GetComponentsInChildren<SpriteRenderer>(true);
        var lista = new System.Collections.Generic.List<SpriteRenderer>();
        foreach (var s in todos)
            if (s.GetComponent<AtaqueInimigo>() == null) lista.Add(s);
        sprites = lista.ToArray();
        coresOriginais = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) coresOriginais[i] = sprites[i].color;
    }

    /// <summary>Barrinha sobre a cabeça no estilo da HUD: vermelha, rastro dourado, fundo escuro.</summary>
    void EstilizarBarra()
    {
        if (greenbar == null || greenbar.canvas == null || greenbar.canvas.renderMode != RenderMode.WorldSpace) return;
        greenbar.color = new Color(0.86f, 0.2f, 0.17f);
        if (redbar != null) redbar.color = new Color(1f, 0.84f, 0.5f);
        var fundo = greenbar.transform.parent != null ? greenbar.transform.parent.GetComponent<Image>() : null;
        if (fundo != null && fundo != redbar) fundo.color = new Color(0.05f, 0.02f, 0.03f, 0.85f);
        if (lifeText != null) lifeText.gameObject.SetActive(false);
    }

    public void TakeDamage(int amount)
    {
        if (morto || amount <= 0) return;

        currentLife = Mathf.Clamp(currentLife - amount, 0, maxLife);
        float ratio = (float)currentLife / maxLife;

        if (lifeText != null)
            lifeText.text = currentLife.ToString();

        SetGreen(ratio);

        if (redRoutine != null) StopCoroutine(redRoutine);
        redRoutine = StartCoroutine(AnimateRedTo(ratio));

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashDano());

        if (currentLife <= 0)
            Die();
    }

    void SetGreen(float x)
    {
        if (!greenbar) return;
        Vector3 s = greenbar.rectTransform.localScale;
        s.x = x;
        greenbar.rectTransform.localScale = s;
    }

    void SetRed(float x)
    {
        if (!redbar) return;
        Vector3 s = redbar.rectTransform.localScale;
        s.x = x;
        redbar.rectTransform.localScale = s;
    }

    IEnumerator AnimateRedTo(float target)
    {
        if (!redbar) yield break;

        yield return new WaitForSeconds(0.2f);

        float start = redbar.rectTransform.localScale.x;
        float t = 0f;
        float duration = 0.3f;

        while (t < duration)
        {
            t += Time.deltaTime;
            SetRed(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }

        SetRed(target);
    }

    IEnumerator FlashDano()
    {
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i]) sprites[i].color = new Color(1f, 0.35f, 0.35f, coresOriginais[i].a);

        yield return new WaitForSeconds(0.1f);

        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i]) sprites[i].color = coresOriginais[i];
    }

    private void Die()
    {
        morto = true;

        // Drops antes de desligar os colisores (usa o centro do corpo).
        SoltarDrops();

        // Para a IA, desliga a hitbox e os colisores (antes o inimigo continuava
        // andando, batendo e levando golpes durante a animação de morte).
        var ia = GetComponent<Inimigo>();
        if (ia != null) ia.AoMorrer();

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic; // não cai pelo chão sem colisor
        }
        foreach (var c in GetComponentsInChildren<Collider2D>())
            c.enabled = false;

        if (curaPlayerAoMorrer && playerLife != null)
            playerLife.Curar(quantidadeCura);

        // XP pela vida base e pelo andar (sem o bônus de nível, senão o XP se retroalimenta).
        int xp = xpAoMorrer >= 0 ? xpAoMorrer : Mathf.CeilToInt(Mathf.Sqrt(vidaBase) * 2f * multiplicadorXp);
        ProgressoJogador.AdicionarXp(xp);

        if (anim != null && temTriggerMorte)
            anim.SetTrigger(morteTrigger);
        else
            StartCoroutine(SumirAoMorrer()); // sem animação de morte: some com fade

        // Chefe final derrotado: tela de vitória.
        if (EhChefe && TelaVitoria.EhCenaFinal())
            TelaVitoria.Mostrar();

        Destroy(gameObject, tempoAnimacaoMorte);
    }

    IEnumerator SumirAoMorrer()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        float t = 0f;
        while (t < tempoAnimacaoMorte)
        {
            t += Time.deltaTime;
            float a = 1f - t / tempoAnimacaoMorte;
            for (int i = 0; i < sprites.Length; i++)
                if (sprites[i]) sprites[i].color = new Color(coresOriginais[i].r, coresOriginais[i].g, coresOriginais[i].b, coresOriginais[i].a * a);
            yield return null;
        }
    }

    void SoltarDrops()
    {
        Vector3 pos = transform.position;
        var corpo = GetComponent<Collider2D>();
        if (corpo != null) pos = corpo.bounds.center;

        bool soltaPocao = EhChefe || Random.value < chancePocao;
        bool soltaOrbe = Random.value < chanceOrbe;

        if (soltaPocao)
            CriarDrop(prefabPocao, Coletavel.Tipo.PocaoCura, pos + Vector3.left * 0.4f);

        if (soltaOrbe)
            CriarDrop(prefabOrbe, Coletavel.Tipo.OrbeXp, pos + Vector3.right * 0.4f);
    }

    static void CriarDrop(GameObject prefab, Coletavel.Tipo tipo, Vector3 pos)
    {
        if (prefab != null) Instantiate(prefab, pos, Quaternion.identity);
        else Coletavel.Criar(tipo, pos);
    }
}
