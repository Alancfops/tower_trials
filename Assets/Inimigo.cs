using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// IA dos inimigos e chefes: vê o jogador por uma caixa, persegue e ataca por evento de animação.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Inimigo : MonoBehaviour
{
    [HideInInspector] public bool estaAtacando = false;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer sr;
    private EnemyLife vida;
    private PlayerLife vidaPlayer;
    private Collider2D corpoPlayer;

    [Header("Configurações")]
    public Transform player;
    [SerializeField] private float velocidade = 2f;

    /// <summary>Usado pelo <see cref="ForcaDosAndares"/>.</summary>
    public void MultiplicarVelocidade(float fator) => velocidade *= fator;
    [SerializeField] private float raioAtaque = 0.9f;
    [SerializeField] private float tempoEntreAtaques = 1.5f;
    [SerializeField] private float tempoReacao = 3f;

    [Header("Detecção de Visão")]
    [SerializeField] private Vector2 tamanhoDeteccao = new Vector2(8f, 2f);
    [SerializeField] private float boxOffsetX = 2f;

    [Header("Verificação de Chão")]
    [SerializeField] private Transform peDoInimigo;
    [SerializeField] private LayerMask layerChao;

    [Header("Ataque")]
    public GameObject ataqueArea;
    [SerializeField] private Transform pontoAtaque;
    [Tooltip("Tempo em que o inimigo não vira de lado depois de começar um ataque.")]
    [SerializeField] private float travaDirecaoNoAtaque = 0.6f;

    [Header("Física")]
    [Tooltip("Se falso, o corpo do inimigo não empurra o jogador nem os outros inimigos " +
             "(evita ficar preso/em cima do inimigo). As hitboxes continuam funcionando.")]
    [SerializeField] private bool colidirComPersonagens = false;

    private bool estaNoChao;
    private float proximoAtaque = 0f;
    private float direcao = 1f;
    private bool devePerseguir;
    private float tempoDeEspera;
    private float travarDirecaoAte;
    private float fimAtaqueSeguranca;

    private int andandoHash;
    private bool temParamAndando;
    private readonly int atacandoTrig = Animator.StringToHash("atacando");
    private bool temParamAtacando;

    // Espelhamento: em vez de só flipX no sprite (que deixava o modelo deslocado e a hitbox
    // do lado errado), espelha modelo + hitbox + pontos em torno do centro do corpo.
    private struct Espelhavel { public Transform t; public float x; public float sx; }
    private readonly List<Espelhavel> espelhaveis = new List<Espelhavel>();
    private float centroCorpoX;          // em espaço local
    private bool flipXOriginal;
    private bool espelharPorFlipX;       // quando o sprite está no próprio objeto raiz
    private Collider2D[] corpos;

    private static readonly List<Inimigo> ativos = new List<Inimigo>();

    public bool OlhandoDireita => direcao > 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb) rb.interpolation = RigidbodyInterpolation2D.Interpolate; // sem tremer entre passos de física
        vida = GetComponent<EnemyLife>();

        var modelo = transform.Find("Modelo");
        if (modelo != null)
        {
            animator = modelo.GetComponentInChildren<Animator>();
            sr = modelo.GetComponentInChildren<SpriteRenderer>();
        }
        else
        {
            animator = GetComponentInChildren<Animator>();
            sr = GetComponentInChildren<SpriteRenderer>();
        }

        // Parâmetro de andar: os controllers usam "andando" ou "movendo".
        if (animator != null)
        {
            foreach (var p in animator.parameters)
            {
                if (p.name == "andando") { andandoHash = p.nameHash; temParamAndando = true; }
                else if (p.name == "movendo" && !temParamAndando) { andandoHash = p.nameHash; temParamAndando = true; }
                if (p.nameHash == atacandoTrig) temParamAtacando = true;
            }
        }

        var lista = new List<Collider2D>();
        foreach (var c in GetComponents<Collider2D>())
            if (!c.isTrigger) lista.Add(c);
        corpos = lista.ToArray();
        if (corpos.Length > 0) centroCorpoX = corpos[0].offset.x;

        // O que espelha ao virar
        if (modelo != null) AdicionarEspelhavel(modelo);
        else if (sr != null && sr.transform != transform) AdicionarEspelhavel(sr.transform);
        else espelharPorFlipX = true;

        if (ataqueArea) AdicionarEspelhavel(ataqueArea.transform);
        if (pontoAtaque) AdicionarEspelhavel(pontoAtaque);
        if (peDoInimigo) AdicionarEspelhavel(peDoInimigo);

        if (sr) flipXOriginal = sr.flipX;
    }

    void AdicionarEspelhavel(Transform t)
    {
        foreach (var e in espelhaveis) if (e.t == t) return;
        espelhaveis.Add(new Espelhavel { t = t, x = t.localPosition.x, sx = t.localScale.x });
    }

    void OnEnable()
    {
        ativos.Add(this);
    }

    void OnDisable()
    {
        ativos.Remove(this);
    }

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p) player = p.transform;
        }
        if (player)
        {
            vidaPlayer = player.GetComponent<PlayerLife>();
            foreach (var c in player.GetComponents<Collider2D>())
                if (!c.isTrigger) { corpoPlayer = c; break; }
        }

        rb.gravityScale = 2.5f;
        rb.freezeRotation = true;

        if (ataqueArea) ataqueArea.SetActive(false);

        if (!colidirComPersonagens) IgnorarColisoesComPersonagens();

        // Começa olhando para o jogador, sem "virar" no primeiro frame.
        if (player) direcao = player.position.x < CentroX ? -1f : 1f;
        AplicarDirecao();
    }

    // Centro do corpo no mundo (o colisor da raiz não espelha, então é fixo).
    float CentroX => transform.TransformPoint(new Vector3(centroCorpoX, 0f, 0f)).x;

    void IgnorarColisoesComPersonagens()
    {
        if (corpos == null || corpos.Length == 0) return;

        if (player)
        {
            foreach (var pc in player.GetComponents<Collider2D>())
                if (!pc.isTrigger)
                    foreach (var c in corpos) Physics2D.IgnoreCollision(c, pc, true);
        }

        foreach (var outro in ativos)
        {
            if (outro == this || outro.corpos == null || outro.colidirComPersonagens) continue;
            foreach (var oc in outro.corpos)
                foreach (var c in corpos) Physics2D.IgnoreCollision(c, oc, true);
        }
    }

    void Update()
    {
        if (!player || (vida != null && vida.EstaMorto))
        {
            Parar();
            return;
        }

        // Jogador morto: o inimigo para de atacar.
        if (vidaPlayer != null && vidaPlayer.EstaMorto)
        {
            Parar();
            return;
        }

        // Segurança: se a animação de ataque foi interrompida e o evento DesativarAtaque
        // não veio, o inimigo ficava travado "atacando" (sem virar nem andar).
        if (estaAtacando && Time.time >= fimAtaqueSeguranca)
            DesativarAtaque();

        float dx = player.position.x - CentroX;
        float distX = Mathf.Abs(dx);

        // Só vira fora do ataque e com uma pequena zona morta (evita "tremer" quando o
        // jogador está bem em cima do inimigo).
        if (Time.time >= travarDirecaoAte && !estaAtacando && distX > 0.15f)
        {
            float nova = Mathf.Sign(dx);
            if (nova != direcao)
            {
                direcao = nova;
                AplicarDirecao();
            }
        }

        estaNoChao = peDoInimigo == null ||
                     Physics2D.OverlapCircle(peDoInimigo.position, 0.15f, layerChao);

        // Visão (caixa)
        Vector2 centroVisao = new Vector2(CentroX + boxOffsetX * direcao, transform.position.y);
        bool playerNaVisao = false;
        foreach (var h in Physics2D.OverlapBoxAll(centroVisao, tamanhoDeteccao, 0f))
        {
            if (h.CompareTag("Player"))
            {
                playerNaVisao = true;
                break;
            }
        }

        if (!playerNaVisao)
        {
            Parar();
            return;
        }

        // Perseguir ou atacar
        if (distX > raioAtaque)
        {
            if (!estaAtacando && Time.time >= travarDirecaoAte)
            {
                devePerseguir = true;
                SetAndando(true);
            }
            tempoDeEspera = Time.time + tempoReacao;
        }
        else if (!JogadorNaMesmaAltura())
        {
            // Jogador embaixo/em cima de uma laje: perto na horizontal, mas fora de alcance.
            // Antes o inimigo golpeava assim mesmo e a hitbox atravessava a plataforma.
            Parar();
        }
        else if (Time.time >= tempoDeEspera)
        {
            devePerseguir = false;
            SetAndando(false);

            if (Time.time >= proximoAtaque)
            {
                proximoAtaque = Time.time + tempoEntreAtaques;
                travarDirecaoAte = Time.time + travaDirecaoNoAtaque;
                if (temParamAtacando) animator.SetTrigger(atacandoTrig);
            }
        }
        else
        {
            devePerseguir = false;
            SetAndando(false);
        }
    }

    void Parar()
    {
        devePerseguir = false;
        SetAndando(false);
    }

    void SetAndando(bool v)
    {
        if (temParamAndando) animator.SetBool(andandoHash, v);
    }

    void FixedUpdate()
    {
        if (rb.bodyType != RigidbodyType2D.Dynamic) return;

        float vx = (devePerseguir && estaNoChao && HaChaoAFrente()) ? direcao * velocidade : 0f;
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    /// <summary>Sem chão logo à frente (beira de plataforma), o inimigo para em vez de
    /// cair perseguindo o jogador.</summary>
    bool HaChaoAFrente()
    {
        if (peDoInimigo == null || corpos == null || corpos.Length == 0) return true;
        float meia = corpos[0].bounds.extents.x;
        var origem = new Vector2(CentroX + direcao * (meia + 0.15f), peDoInimigo.position.y + 0.2f);
        return Physics2D.Raycast(origem, Vector2.down, 0.9f, layerChao).collider != null;
    }

    /// <summary>O corpo do jogador está na altura do corpo do inimigo (não numa laje
    /// acima/abaixo)? Exige que pelo menos 1/3 da altura do jogador se sobreponha.</summary>
    public bool JogadorNaMesmaAltura()
    {
        if (corpoPlayer == null) return true;
        return SobrepoeNaAltura(corpoPlayer.bounds);
    }

    bool SobrepoeNaAltura(Bounds alvo)
    {
        if (corpos == null || corpos.Length == 0) return true;
        var b = corpos[0].bounds;
        float sobreposicao = Mathf.Min(b.max.y, alvo.max.y) - Mathf.Max(b.min.y, alvo.min.y);
        return sobreposicao >= alvo.size.y / 3f;
    }

    /// <summary>Usado pela hitbox: só acerta quem está na mesma altura e na frente
    /// (ou colado no corpo) — a hitbox do golem cobre os dois lados e passava pela laje.</summary>
    public bool PodeAcertar(Bounds alvo)
    {
        if (!SobrepoeNaAltura(alvo)) return false;
        if (corpos == null || corpos.Length == 0) return true;
        float meia = corpos[0].bounds.extents.x;
        float frente = (alvo.center.x - CentroX) * direcao;
        return frente > -meia * 0.5f;
    }

    void AplicarDirecao()
    {
        bool direita = direcao > 0f;

        if (espelharPorFlipX)
        {
            if (sr) sr.flipX = direita ? flipXOriginal : !flipXOriginal;
        }

        // A pose montada na cena é a "olhando para a direita".
        foreach (var e in espelhaveis)
        {
            if (!e.t) continue;
            var p = e.t.localPosition;
            p.x = direita ? e.x : 2f * centroCorpoX - e.x;
            e.t.localPosition = p;

            var s = e.t.localScale;
            s.x = direita ? e.sx : -e.sx;
            e.t.localScale = s;
        }
    }

    /// <summary>Chamado pelo EnemyLife ao morrer.</summary>
    public void AoMorrer()
    {
        DesativarAtaque();
        Parar();
        enabled = false;
    }

    // EVENTOS DA ANIMAÇÃO
    public void AtivarAtaque()
    {
        if (vida != null && vida.EstaMorto) return;
        estaAtacando = true;
        travarDirecaoAte = Mathf.Max(travarDirecaoAte, Time.time + 0.1f);
        fimAtaqueSeguranca = Time.time + 1.5f;
        if (ataqueArea) ataqueArea.SetActive(true);
    }

    public void DesativarAtaque()
    {
        estaAtacando = false;
        if (ataqueArea) ataqueArea.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(pontoAtaque != null ? pontoAtaque.position : transform.position, raioAtaque);

        float dir = Application.isPlaying ? direcao : 1f;
        Vector3 centroVisao = transform.position + new Vector3(boxOffsetX * dir, 0f, 0f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(centroVisao, tamanhoDeteccao);
    }
}
