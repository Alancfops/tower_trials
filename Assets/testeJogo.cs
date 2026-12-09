using UnityEngine;

/// <summary>
/// Controle do jogador (Valen): andar (A/D), pular (W) e atacar (Espaço).
/// O nome da classe foi mantido para não quebrar as referências nas cenas.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class TesteJogo : MonoBehaviour
{
    [Header("Movimento")]
    [SerializeField] private int velocidade = 6;
    [Tooltip("Mesma escala do AddForce antigo (600). Vira velocidade de pulo = força * fixedDeltaTime / massa.")]
    [SerializeField] private float forcaPulo = 600f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float bufferPulo = 0.1f;

    [Header("Chão")]
    [SerializeField] private Transform peDoPersonagem;
    [SerializeField] private LayerMask layerChao;
    [SerializeField] private float raioChao = 0.15f;

    [Header("Ataque")]
    public GameObject ataqueArea;
    [Tooltip("Segurança: desliga a hitbox se o evento DesativarAtaque não vier (animação interrompida).")]
    [SerializeField] private float duracaoMaximaHitbox = 0.5f;
    [Tooltip("Duração da hitbox no ataque no ar (o clip PularAtacando não tem eventos).")]
    [SerializeField] private float duracaoAtaqueNoAr = 0.25f;
    [Tooltip("No chão o golpe \"planta\" os pés: o corpo freia até parar e não vira de lado.")]
    [SerializeField] private float duracaoAtaqueChao = 0.36f;
    [SerializeField] private float frenagemAtaque = 45f;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private PlayerLife vida;

    private float inputH;
    private bool estaNoChao;
    private float ultimoChao = -10f;
    private float ultimoPedidoPulo = -10f;
    private float travaControleAte;
    private float desligarHitboxEm;
    private bool olhandoDireita = true;
    private float atacandoAte;

    // Espelhamento da hitbox da espada
    private Transform ataqueTr;
    private float ataqueXOriginal;
    private float ataqueEscalaX;
    private float centroCorpoX;

    private readonly int movendoHash = Animator.StringToHash("movendo");
    private readonly int saltandoHash = Animator.StringToHash("saltando");
    private readonly int atacarTrig = Animator.StringToHash("atacar");

    public bool OlhandoDireita => olhandoDireita;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // A física roda a 50 Hz e a tela a 60+ Hz: sem interpolação o herói anda "aos degraus"
        // e a câmera que o segue treme (parecia lag mesmo com FPS alto).
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        vida = GetComponent<PlayerLife>();

        // Câmera segue um corpo interpolado: some o "tremido" do sprite.
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.freezeRotation = true;

        foreach (var c in GetComponents<Collider2D>())
        {
            if (!c.isTrigger) { centroCorpoX = c.offset.x; break; }
        }

        if (ataqueArea != null)
        {
            ataqueTr = ataqueArea.transform;
            ataqueXOriginal = ataqueTr.localPosition.x;
            ataqueEscalaX = Mathf.Abs(ataqueTr.localScale.x);
            ataqueArea.SetActive(false);
        }

        if (spriteRenderer != null)
            olhandoDireita = !spriteRenderer.flipX;
        AplicarDirecao();
    }

    void Start() => AssentarNoChao();

    /// <summary>Desce o corpo até encostar no chão. O herói nascia no ar e, com o menu
    /// pausando o jogo, ficava "flutuando" até a partida começar.</summary>
    public void AssentarNoChao()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        Physics2D.SyncTransforms();
        var hits = new RaycastHit2D[8];
        var filtro = new ContactFilter2D { useTriggers = false };
        if (layerChao.value != 0) filtro.SetLayerMask(layerChao);
        int n = rb.Cast(Vector2.down, filtro, hits, 20f);
        float menor = float.MaxValue;
        for (int i = 0; i < n; i++)
            if (hits[i].distance < menor && hits[i].normal.y > 0.5f) menor = hits[i].distance;
        if (menor == float.MaxValue || menor < 0.01f) return;
        var p = rb.position + Vector2.down * (menor - 0.01f);
        rb.position = p;
        transform.position = new Vector3(p.x, p.y, transform.position.z);
        rb.linearVelocity = Vector2.zero;
    }

    void Update()
    {
        bool morto = vida != null && vida.EstaMorto;
        bool pausado = Time.timeScale == 0f;

        if (ataqueArea != null && ataqueArea.activeSelf && Time.time >= desligarHitboxEm)
            ataqueArea.SetActive(false);

        if (morto || pausado)
        {
            inputH = 0f;
            if (animator) animator.SetBool(movendoHash, false);
            return;
        }

        inputH = Input.GetAxisRaw("Horizontal");

        estaNoChao = peDoPersonagem != null &&
                     Physics2D.OverlapCircle(peDoPersonagem.position, raioChao, layerChao);
        if (estaNoChao) ultimoChao = Time.time;

        if (Input.GetKeyDown(KeyCode.W))
            ultimoPedidoPulo = Time.time;

        // S / seta para baixo: desce da plataforma (lajes vazadas com PlatformEffector2D).
        if ((Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) && estaNoChao)
            DescerPlataforma();

        if (animator)
        {
            animator.SetBool(movendoHash, inputH != 0);
            animator.SetBool(saltandoHash, !estaNoChao);
        }

        bool golpeando = Time.time < atacandoAte;
        if (!golpeando)
        {
            if (inputH < 0 && olhandoDireita) { olhandoDireita = false; AplicarDirecao(); }
            else if (inputH > 0 && !olhandoDireita) { olhandoDireita = true; AplicarDirecao(); }
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (animator) animator.SetTrigger(atacarTrig);

            // O clip de ataque no ar não chama AtivarAtaque: liga a hitbox por código.
            if (!estaNoChao)
                LigarHitbox(duracaoAtaqueNoAr);
            else
                atacandoAte = Time.time + duracaoAtaqueChao; // golpe no chão: para de correr
        }
    }

    void FixedUpdate()
    {
        // Pulo com coyote time e buffer: aperta W um pouco antes de tocar o chão ou logo
        // depois de sair da borda e o pulo ainda sai. Velocidade fixa evita "super pulo"
        // de AddForce acumulado.
        bool podePular = Time.time - ultimoChao <= coyoteTime;
        bool pediuPulo = Time.time - ultimoPedidoPulo <= bufferPulo;
        if (podePular && pediuPulo && rb.linearVelocity.y <= 0.01f)
        {
            float vPulo = forcaPulo * Time.fixedDeltaTime / rb.mass;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, vPulo);
            ultimoPedidoPulo = -10f;
            ultimoChao = -10f;
        }

        if (Time.time < travaControleAte) return; // durante o knockback

        if (Time.time < atacandoAte)
        {
            // Antes o corpo seguia a 6 u/s enquanto a animação de golpe tocava: deslizava.
            float vx = Mathf.MoveTowards(rb.linearVelocity.x, 0f, frenagemAtaque * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(inputH * velocidade, rb.linearVelocity.y);
    }

    /// <summary>Empurra o jogador (knockback) e trava o controle horizontal por um instante.</summary>
    public void Empurrar(Vector2 direcao, float forca = 6f, float duracao = 0.15f)
    {
        if (direcao.sqrMagnitude < 0.0001f) return;
        float sx = Mathf.Sign(direcao.x == 0 ? 1f : direcao.x);
        rb.linearVelocity = new Vector2(sx * forca, Mathf.Max(rb.linearVelocity.y, forca * 0.5f));
        travaControleAte = Time.time + duracao;
    }

    void AplicarDirecao()
    {
        if (spriteRenderer) spriteRenderer.flipX = !olhandoDireita;

        // A hitbox é filha do player e não espelhava com o flipX: atacando para a
        // esquerda o golpe saía para a direita. Espelha em torno do centro do corpo.
        if (ataqueTr != null)
        {
            var p = ataqueTr.localPosition;
            p.x = olhandoDireita ? ataqueXOriginal : 2f * centroCorpoX - ataqueXOriginal;
            ataqueTr.localPosition = p;

            var s = ataqueTr.localScale;
            s.x = olhandoDireita ? ataqueEscalaX : -ataqueEscalaX;
            ataqueTr.localScale = s;
        }
    }

    void DescerPlataforma()
    {
        if (peDoPersonagem == null) return;
        foreach (var c in Physics2D.OverlapCircleAll(peDoPersonagem.position, raioChao + 0.1f, layerChao))
            if (c.GetComponent<PlatformEffector2D>() != null) StartCoroutine(AtravessarPor(c));
    }

    System.Collections.IEnumerator AtravessarPor(Collider2D plataforma)
    {
        var meus = GetComponents<Collider2D>();
        foreach (var m in meus) if (!m.isTrigger) Physics2D.IgnoreCollision(m, plataforma, true);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, -2f);
        yield return new WaitForSeconds(0.35f);
        foreach (var m in meus) if (m && !m.isTrigger && plataforma) Physics2D.IgnoreCollision(m, plataforma, false);
    }

    void LigarHitbox(float duracao)
    {
        if (ataqueArea == null) return;
        if (ataqueArea.activeSelf) ataqueArea.SetActive(false); // reinicia o golpe (OnEnable limpa os alvos)
        ataqueArea.SetActive(true);
        desligarHitboxEm = Time.time + duracao;
    }

    // Eventos do clip "Attack"
    public void AtivarAtaque()
    {
        LigarHitbox(duracaoMaximaHitbox);
    }

    public void DesativarAtaque()
    {
        if (ataqueArea) ataqueArea.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        if (peDoPersonagem == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(peDoPersonagem.position, raioChao);
    }
}
