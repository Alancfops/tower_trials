using UnityEngine;

/// <summary>Dano por contato (armadilhas, espinhos...). Continua causando dano enquanto o jogador fica em cima.</summary>
public class DamageOnTouch : MonoBehaviour
{
    public int damage = 1;
    [SerializeField] private float forcaKnockback = 6f;

    void OnCollisionEnter2D(Collision2D col) => TryHit(col.collider);
    void OnCollisionStay2D(Collision2D col) => TryHit(col.collider);
    void OnTriggerEnter2D(Collider2D col) => TryHit(col);
    void OnTriggerStay2D(Collider2D col) => TryHit(col);

    void TryHit(Collider2D col)
    {
        if (col.isTrigger) return; // a hitbox da espada não deve "levar" dano

        var hp = col.GetComponentInParent<PlayerLife>();
        if (hp == null) return;

        if (!hp.ReceberDano(damage) || hp.EstaMorto) return;

        // direção do empurrão = do dano para o player
        Vector2 dir = hp.transform.position - transform.position;
        var controle = hp.GetComponent<TesteJogo>();
        if (controle != null) controle.Empurrar(dir, forcaKnockback);
    }
}
