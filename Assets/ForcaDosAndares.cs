using System.Collections.Generic;
using UnityEngine.SceneManagement;

/// <summary>
/// Quanto mais alto o andar, mais fortes os inimigos comuns (os chefes já têm valores próprios).
/// Soma-se ao ajuste pelo nível do jogador que o <see cref="EnemyLife"/> já faz.
/// </summary>
public static class ForcaDosAndares
{
    public struct Forca
    {
        public float vida;       // multiplicador da vida
        public int dano;         // dano extra por golpe
        public float velocidade; // multiplicador da velocidade
    }

    static readonly Dictionary<string, Forca> PorCena = new Dictionary<string, Forca>
    {
        { "scene2",               new Forca { vida = 1.00f, dano = 0, velocidade = 1.00f } },
        { "SceneGoblinFinal",     new Forca { vida = 1.15f, dano = 0, velocidade = 1.05f } },
        { "SceneGolemInicial",    new Forca { vida = 1.40f, dano = 1, velocidade = 1.08f } },
        { "SceneGolemFinal",      new Forca { vida = 1.60f, dano = 1, velocidade = 1.10f } },
        { "SceneGuardiaoInicial", new Forca { vida = 1.85f, dano = 1, velocidade = 1.14f } },
        { "SceneFinalGame",       new Forca { vida = 2.20f, dano = 2, velocidade = 1.18f } },
    };

    public static Forca Atual =>
        PorCena.TryGetValue(SceneManager.GetActiveScene().name, out var f) ? f : new Forca { vida = 1f, velocidade = 1f };
}
