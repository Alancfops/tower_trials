using System.Collections.Generic;
using UnityEngine;

/// <summary>Hitbox da espada do jogador. O dano cresce com o nível (ProgressoJogador).</summary>
public class PlayerAttack : MonoBehaviour
{
    [Tooltip("Dano base da espada nesta cena. O bônus de nível é somado em cima.")]
    public int dano = 1;

    // Um inimigo só leva dano uma vez por golpe, mesmo tendo vários colisores.
    private readonly HashSet<EnemyLife> atingidos = new HashSet<EnemyLife>();

    public int DanoTotal => dano + ProgressoJogador.BonusDano;

    void OnEnable()
    {
        atingidos.Clear();
    }

    private void OnTriggerEnter2D(Collider2D other) => TentarAcertar(other);
    private void OnTriggerStay2D(Collider2D other) => TentarAcertar(other);

    void TentarAcertar(Collider2D other)
    {
        // Ignora triggers (visão/hitbox dos inimigos, portais, coletáveis): só o corpo conta.
        if (other.isTrigger) return;

        var vida = other.GetComponentInParent<EnemyLife>();
        if (vida == null || vida.EstaMorto) return;
        if (!atingidos.Add(vida)) return;

        vida.TakeDamage(DanoTotal);
    }
}
