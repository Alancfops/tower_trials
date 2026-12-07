using UnityEngine;

/// <summary>Hitbox de ataque do inimigo (filha do inimigo, ligada pelos eventos da animação).</summary>
public class AtaqueInimigo : MonoBehaviour
{
    public int dano = 2;
    [SerializeField] private float forcaKnockback = 6f;
    [Tooltip("Deixe ligado só para depurar: a hitbox tinha um sprite (goblin/golem) que aparecia no golpe.")]
    [SerializeField] private bool mostrarSpriteDaHitbox = false;

    private Inimigo inimigo;
    private EnemyLife vida;
    private bool jaCausouDano;

    void Awake()
    {
        inimigo = GetComponentInParent<Inimigo>();
        vida = GetComponentInParent<EnemyLife>();

        if (!mostrarSpriteDaHitbox)
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr) sr.enabled = false;
            var anim = GetComponent<Animator>();
            if (anim) anim.enabled = false;
        }
    }

    void OnEnable()
    {
        jaCausouDano = false;
    }

    private void OnTriggerEnter2D(Collider2D other) => TentarAcertar(other);
    // Stay: se o jogador estava invulnerável quando a hitbox ligou, ainda pode levar o golpe.
    private void OnTriggerStay2D(Collider2D other) => TentarAcertar(other);

    void TentarAcertar(Collider2D other)
    {
        if (jaCausouDano || other.isTrigger) return;
        if (inimigo != null && !inimigo.estaAtacando) return;
        if (vida != null && vida.EstaMorto) return;

        var player = other.GetComponentInParent<PlayerLife>();
        if (player == null) return;
        if (inimigo != null && !inimigo.PodeAcertar(other.bounds)) return;

        if (player.ReceberDano(dano))
        {
            jaCausouDano = true;

            var controle = player.GetComponent<TesteJogo>();
            if (controle != null && !player.EstaMorto)
            {
                float origemX = inimigo != null ? inimigo.transform.position.x : transform.position.x;
                controle.Empurrar(new Vector2(player.transform.position.x - origemX, 0f), forcaKnockback);
            }
        }
    }
}
