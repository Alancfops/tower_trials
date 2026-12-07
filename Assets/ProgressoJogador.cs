using System;
using UnityEngine;

/// <summary>
/// Progressão do jogador (GDD: "Derrotar inimigos para ganhar XP e aumentar de nível" e
/// "Espada: evolui conforme Valen sobe de nível"). É estático, então persiste entre as cenas
/// e entre as recargas de cena ao morrer. O menu inicial chama <see cref="Resetar"/>.
/// </summary>
public static class ProgressoJogador
{
    public const int DanoPorNivel = 1;   // a espada evolui: +1 de dano a cada 2 níveis
    public const int VidaPorNivel = 2;   // +2 de vida máxima por nível

    public static int Nivel { get; private set; } = 1;
    public static int Xp { get; private set; }
    public static int Pontuacao { get; private set; }

    // Curva mais íngreme: antes (5 por nível) o jogador chegava ao nível ~10 e a espada
    // ficava forte demais para os golens e chefes.
    public static int XpParaProximoNivel => 10 * Nivel;
    // +1 a cada 2 níveis: com +1 por nível o dano dobrava logo no nível 2 (apelão no início)
    public static int BonusDano => (Nivel - 1) / 2 * DanoPorNivel;
    public static int BonusVida => (Nivel - 1) * VidaPorNivel;

    /// <summary>Disparado a cada nível ganho, com o novo nível.</summary>
    public static event Action<int> SubiuNivel;
    /// <summary>Disparado quando XP, nível ou pontuação mudam.</summary>
    public static event Action Mudou;

    public static void AdicionarXp(int quantidade)
    {
        if (quantidade <= 0) return;

        Xp += quantidade;
        Pontuacao += quantidade * 10;

        while (Xp >= XpParaProximoNivel)
        {
            Xp -= XpParaProximoNivel;
            Nivel++;
            SubiuNivel?.Invoke(Nivel);
        }

        Mudou?.Invoke();
    }

    public static void AdicionarPontos(int pontos)
    {
        if (pontos <= 0) return;
        Pontuacao += pontos;
        Mudou?.Invoke();
    }

    public static void Resetar()
    {
        Nivel = 1;
        Xp = 0;
        Pontuacao = 0;
        Mudou?.Invoke();
    }

    // Garante estado limpo mesmo com "Enter Play Mode" sem domain reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetarEstatico()
    {
        Nivel = 1;
        Xp = 0;
        Pontuacao = 0;
        SubiuNivel = null;
        Mudou = null;
    }
}
