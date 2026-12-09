using UnityEditor;
using UnityEngine;

/// <summary>
/// Visual novo do 1º chefe (Rei Goblin, SceneGoblinFinal), em Assets/ReiGoblin.
/// As tiras vêm da "Ficha de Animação do Rei Goblin" (fundo removido, reduzida à metade,
/// paleta de 48 cores, alfa binário), com células de 110x91 e tronco na coluna 54.
/// O chefe usava o InimigoController dos goblins comuns, então ganha controller próprio.
/// Ainda sem dano e especial (ficam para quando todos os sprites estiverem definidos).
/// </summary>
public static class ReiGoblin
{
    [MenuItem("Tower Trials/Aplicar Rei Goblin (1º chefe)")]
    public static void Aplicar() => new ChefeVisual
    {
        cena = "Assets/SceneGoblinFinal.unity",
        pastaSprites = "Assets/ReiGoblin/",
        pastaClips = "Assets/Animacoes/ReiGoblin/",
        prefixo = "ReiGoblin",
        retrato = "rei_retrato.png",
        celW = 110, celH = 91, pivoX = 54, alturaPx = 62,
        aumento = 1.15f,   // o rei fica um pouco maior que o goblin antigo
        ppuFixo = 51.3f,   // 1,15× a altura do goblin antigo (medida na 1ª aplicação)
        ehChefe = a =>
        {
            var v = a.GetComponentInParent<EnemyLife>(true);
            if (v == null) return false;
            var so = new SerializedObject(v);
            return so.FindProperty("maxLife").intValue >= so.FindProperty("vidaMinimaChefe").intValue;
        },
        idle = new ChefeVisual.Anim { tira = "rei_idle", fps = 6, loop = true },
        // A ficha só tem corrida: em 6 fps e devagar, vira uma passada pesada.
        andar = new ChefeVisual.Anim { tira = "rei_correr", fps = 6, loop = true },
        velocidade = 1.6f,
        quadrosImpacto = new[] { 3 },   // golpe com o arco
        // Prepara (0–2), golpe com o arco (3) e segura o impacto um quadro.
        ataque = new ChefeVisual.Anim { tira = "rei_ataque", quadros = new[] { 0, 1, 2, 3, 3 }, fps = 8,
            eventos = new[] { ("AtivarAtaque", 3f), ("DesativarAtaque", 4.6f) } },
        // Cai de joelhos e desaba (último quadro do "hurt" + 3 da morte).
        morte = new ChefeVisual.Anim { tira = "rei_morrer", fps = 8 },
        segurarMorte = 0.5f,
    }.Aplicar();
}
