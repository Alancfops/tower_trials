using UnityEditor;
using UnityEngine;

/// <summary>
/// Visual novo do 2º chefe (Golem Ancestral, SceneGolemFinal), em Assets/GolemAncestral.
/// As tiras vêm da "Folha de Sprite do Colosso de Lava" (fundo removido, reduzida à metade,
/// paleta de 48 cores, alfa binário), com células de 245x109 e tronco na coluna 109.
/// O rosto foi retocado: nariz e boca afundados em sombra, sobrando só os olhos em brasa.
/// A folha não tem morte: ele desmonta (o corpo é dividido em pedras que saltam, caem e se
/// espalham num monte, com a lava esfriando), gerado a partir do quadro parado. Ataque básico é um soco; a pancada no chão fica para o especial.
/// </summary>
public static class GolemAncestral
{
    [MenuItem("Tower Trials/Aplicar Golem Ancestral (2º chefe)")]
    public static void Aplicar() => new ChefeVisual
    {
        cena = "Assets/SceneGolemFinal.unity",
        pastaSprites = "Assets/GolemAncestral/",
        pastaClips = "Assets/Animacoes/GolemAncestral/",
        prefixo = "GolemAncestral",
        celW = 245, celH = 109, pivoX = 109, alturaPx = 72,
        // altura parada ≈ 7,5 u (72 px × escala 1,5 do Modelo / 14,4), perto do golem antigo
        ppuFixo = 14.4f,
        ehChefe = a => a.runtimeAnimatorController != null &&
            (a.runtimeAnimatorController.name == "GolemBossController" || a.runtimeAnimatorController.name == "GolemAncestralController"),
        // Respira devagar entre duas poses parecidas.
        idle = new ChefeVisual.Anim { tira = "golem_parado", fps = 3, loop = true },
        andar = new ChefeVisual.Anim { tira = "golem_andar", fps = 6, loop = true },
        // Ataque básico: soco direto (parado, inclina, punho à frente e segura).
        // A pancada no chão (golem_ataque) fica guardada para um especial.
        ataque = new ChefeVisual.Anim { tira = "golem_soco", fps = 8,
            eventos = new[] { ("AtivarAtaque", 2f), ("DesativarAtaque", 3.8f) } },
        morte = new ChefeVisual.Anim { tira = "golem_morrer", fps = 12 },
        segurarMorte = 0.4f,   // total 0,9 s (o smoke test espera sumir em 1 s)
        velocidade = 1.3f,     // passos pesados
        quadrosImpacto = new[] { 2 },   // punho à frente
        ajustarCorpo = true,            // o colisor do golem antigo tinha o dobro da altura
    }.Aplicar();
}
