# Tower Trials — PRD (Product Requirements Document)

> Documento para a retomada do projeto. Complementa o GDD (`README.md`): o GDD descreve
> a visão do jogo; este PRD compara essa visão com o que existe hoje no código e define o
> que falta para chegar a uma versão 1.0 jogável e distribuível.
>
> Data: 2026-12-03 · Base: commit `491c564` ("Jogo completo")

---

## 1. Resumo

**Tower Trials** é um jogo de ação 2D side-scroller (Unity 2D/URP) em que o jogador controla
**Valen Draven**, que sobe os andares da Torre da Noite Eterna enfrentando inimigos e chefes
até o confronto final com **Arkan Draven**.

O projeto já tem um protótipo jogável: movimentação, pulo, ataque com espada, vida do jogador e
dos inimigos, IA simples de perseguição/ataque, troca de cenas por portal, menu de pausa e
painel de introdução. Faltam os sistemas de progressão (XP/nível, combo, especiais), HUD
completa, itens, chefes diferenciados, áudio, polimento e build final.

## 2. Objetivos

| # | Objetivo | Métrica de sucesso |
|---|----------|--------------------|
| O1 | Jogo completo do início ao fim (menu → 4 chefes → final) | Uma partida chega aos créditos sem bugs que travem o progresso |
| O2 | Combate com profundidade conforme o GDD | Combo de 3 golpes + 2 especiais funcionando |
| O3 | Sensação de progressão | XP/nível visível e com efeito no dano/vida |
| O4 | Build distribuível | Build Windows (e Linux) gerado por `unity build` |
| O5 | Código sustentável | Sem scripts mortos/duplicados; nomes consistentes |

**Fora de escopo (v1.0):** multiplayer, mobile, save em nuvem, geração procedural de andares.

## 3. Público e plataforma

- Jogadores casuais/intermediários, 12+.
- PC (Windows primário, Linux secundário), teclado + gamepad.
- Engine: **Unity 6000.2.1f1**, URP 2D, Cinemachine 3, Input System 1.14.

---

## 4. Estado atual (levantamento do código)

### 4.1 Cenas e fluxo (Build Settings)

| Ordem | Cena | Conteúdo | Portal leva para |
|---|---|---|---|
| 0 | `Scenes/SampleScene` | Menu inicial (`MenuController`) | `scene2` |
| 1 | `scene2` | Andar 1 — intro, inimigos | `SceneGoblinFinal` |
| 2 | `SceneGoblinFinal` | Chefe Rei Goblin | `SceneGolemInicial` |
| 3 | `SceneGolemInicial` | Andar 2 — golems | ⚠️ `SceneGoblinFinal` |
| 4 | `SceneGolemFinal` | Chefe Golem de Pedra | `SceneGuardiaoInicial` |
| 5 | `SceneGuardiaoInicial` | Andar 3 — Guardião | `SceneFinalGame` |
| 6 | `SceneFinalGame` | Chefe final (Arkan) | ⚠️ `SceneGoblinFinal` |

**Problemas encontrados:**
- `SceneGolemInicial` aponta de volta para `SceneGoblinFinal` → `SceneGolemFinal` fica inalcançável.
- `SceneFinalGame` volta para `SceneGoblinFinal` em vez de uma tela de vitória/créditos.
- `Assets/_Recovery/` tem 7 cenas de recuperação do editor (lixo, ~1,5 MB).
- `productName` está como **"Teste 2D"** e `companyName` como **"DefaultCompany"**.

### 4.2 Scripts do jogo (`Assets/*.cs`)

| Script | Função | Usado em cenas? | Observação |
|---|---|---|---|
| `testeJogo.cs` (`TesteJogo`) | Controle do jogador: andar (A/D), pular (W), atacar (Espaço) | Todas | Nome provisório; deveria ser `PlayerController` |
| `PlayerAttack.cs` | Hitbox da espada, dano 1 em `Inimigo` | Todas | — |
| `PlayerLife.cs` | Vida (10), barra verde/vermelha, invulnerabilidade com piscar, morte com fade e recarga da cena | Todas | — |
| `Inimigo.cs` | IA: visão por box, persegue, ataca por evento de animação | Todas | Quase igual a `InimigoMenor` |
| `InimigoMenor.cs` | Mesma IA, parâmetros menores | **Nenhuma** | Duplicado / não usado |
| `InimigoAnimationEvents.cs` | Repassa eventos de animação para `Inimigo` | Todas | — |
| `AtaqueInimigo.cs` | Hitbox do inimigo (dano 2, ou 1 para menor) | Todas | — |
| `EnemyLife.cs` | Vida do inimigo, barra, morte, cura opcional do jogador | Andares | HP: menores 3, chefes 20–50 |
| `DamageOnTouch.cs` | Dano por contato (armadilhas) | Todas | Variável `dir` não usada (knockback não implementado) |
| `MenuController.cs` | Menu inicial (Iniciar/Sobre/Sair) | Menu | "Iniciar" só esconde o painel |
| `MenuPlayer.cs` | Menu de pausa no HUD (Continuar/Sobre/Sair) | Andares | Usa `UnityEngine.UI.Text` legado |
| `PainelIntro.cs` | Painel de história com botão "Pular" | `scene2`, Guardião | — |
| `TrocaDeCena.cs` | Portal: carrega cena por nome | Todas | — |
| `SceneSpawn.cs` | Move o jogador para o spawn da cena | `scene2`, GolemInicial | — |
| `HudSingleton.cs` | HUD persistente entre cenas | **Nenhuma** | Não usado |
| `PlayerTopDown.cs` | Movimento top-down | **Nenhuma** | Resto de protótipo |

### 4.3 Gap: GDD × implementação

| Requisito do GDD | Status |
|---|---|
| Movimento A/D, pulo W | ✅ Feito |
| Ataque normal (Espaço) | ✅ Golpe único |
| Combo de até 3 golpes | ❌ Não existe |
| Especial 1 (L, após 3 acertos) | ❌ Não existe |
| Especial 2 (Shift+Espaço, após 5 acertos) | ❌ Não existe |
| XP e nível / espada evolui | ❌ Não existe |
| Barra de vida do jogador (topo esq.) | ✅ Feito |
| Pontuação (topo dir.) | ❌ Não existe |
| Barra de vida do chefe (centro superior) | 🟡 Barra presa ao inimigo, não à HUD |
| Menu inicial Iniciar/Opções/Sair | 🟡 Tem "Sobre" no lugar de "Opções" |
| Pausa Retomar/Voltar ao Menu | 🟡 Pausa existe; não volta ao menu inicial |
| Poção de cura / Orbe de XP | ❌ (só cura ao matar inimigo pequeno) |
| 4 chefes com comportamentos distintos | 🟡 Todos usam a mesma IA (`Inimigo`) com HP diferente |
| Cinemachine com Confiner e trava na arena | 🟡 Pacote instalado; verificar configuração por cena |
| Suporte a gamepad | ❌ Usa `Input.GetAxisRaw`/`GetKeyDown` (input legado) |
| Áudio (música/SFX) | ❌ Não encontrado |
| Tela de vitória / créditos | ❌ Não existe |

---

## 5. Requisitos

Prioridade: **P0** = bloqueia a v1.0 · **P1** = importante · **P2** = desejável.

### 5.1 Fluxo e cenas
- **R1 (P0)** Corrigir o portal de `SceneGolemInicial` → `SceneGolemFinal`.
- **R2 (P0)** Criar a cena `SceneVitoria` (créditos + voltar ao menu) e apontar `SceneFinalGame` para ela.
- **R3 (P0)** "Iniciar" no menu carrega `scene2`; pausa ganha "Voltar ao Menu".
- **R4 (P1)** Ao morrer: tela de Game Over com "Tentar de novo" (recarrega a cena) e "Menu".
- **R5 (P2)** Renomear as cenas de forma consistente (`00_Menu`, `01_Andar1`, `02_BossGoblin`…).

### 5.2 Combate do jogador
- **R6 (P0)** Combo de 3 golpes no Espaço, com janela de ~0,5 s entre os inputs e animação própria para cada golpe.
- **R7 (P1)** Contador de acertos seguidos (zera ao levar dano ou após X s sem acertar).
- **R8 (P1)** Especial 1 (L): disponível com ≥3 acertos; dano em área; consome o contador.
- **R9 (P1)** Especial 2 (Shift+Espaço): disponível com ≥5 acertos; golpe forte; consome o contador.
- **R10 (P1)** Knockback ao levar e ao causar dano (`DamageOnTouch` já calcula a direção).

### 5.3 Progressão
- **R11 (P1)** XP por inimigo derrotado; subir de nível aumenta o dano da espada e a vida máxima.
- **R12 (P1)** Orbe de XP e Poção de Cura como drops (prefabs coletáveis).
- **R13 (P1)** Estado do jogador (vida, nível, XP, pontuação) persiste entre cenas (`GameManager` singleton).
- **R14 (P2)** Save simples (PlayerPrefs/JSON) do último andar alcançado.

### 5.4 Inimigos e chefes
- **R15 (P0)** Unificar `Inimigo` e `InimigoMenor` em uma IA parametrizável (ScriptableObject `EnemyData`).
- **R16 (P1)** Cada chefe com pelo menos um padrão próprio:
  - Rei Goblin: avanço rápido (dash) com adagas.
  - Golem de Pedra: ataque de área no chão, lento e resistente.
  - Guardião Perdido: sequência de 2–3 golpes de espada.
  - Arkan Draven: 2 fases (abaixo de 50% de HP fica mais rápido e ganha um novo golpe).
- **R17 (P1)** Barra de vida do chefe na HUD (centro superior) com o nome.
- **R18 (P1)** Arena do chefe: portas fecham ao entrar e a câmera trava (Cinemachine Confiner); portal só abre após a vitória.

### 5.5 HUD, UI e input
- **R19 (P0)** Migrar o input para o Input System (`InputSystem_Actions.inputactions` já existe): teclado + gamepad.
- **R20 (P1)** HUD: vida, pontuação, nível/XP e indicador de especial disponível.
- **R21 (P1)** Menu "Opções": volume de música/SFX e tela cheia.
- **R22 (P2)** Migrar `UnityEngine.UI.Text` para TextMeshPro.

### 5.6 Áudio e polimento
- **R23 (P1)** Música por andar e por chefe; SFX de golpe, dano, morte, pulo e portal.
- **R24 (P2)** Hit-stop e screen shake (Cinemachine Impulse) nos acertos fortes.
- **R25 (P2)** Fundo com parallax (o asset Halloween já tem script).

### 5.7 Técnico / qualidade
- **R26 (P0)** Remover o código morto: `PlayerTopDown`, `HudSingleton` (ou usá-lo), `InimigoMenor` após o R15, e o `ola.c` vazio na raiz.
- **R27 (P0)** Apagar `Assets/_Recovery/` e os assets de demo não usados (reduzir os ~294 MB de `Assets`).
- **R28 (P0)** `productName = "Tower Trials"`, ícone e splash definidos.
- **R29 (P1)** Renomear `TesteJogo` → `PlayerController` (mantendo o `.meta`/GUID para não quebrar as cenas).
- **R30 (P1)** Remover os `Debug.Log` com emoji dos caminhos quentes (`OnTriggerEnter2D`).
- **R31 (P1)** Testes EditMode para regras puras (dano, XP, combo) e um teste PlayMode de fumaça (carregar cada cena sem erro).
- **R32 (P1)** Build automatizado: `unity build` para Windows e Linux; CI opcional (`unity ci`).

---

## 6. Roadmap sugerido

| Marco | Escopo | Entregável |
|---|---|---|
| **M0 — Retomada** | Instalar o editor, abrir o projeto, R1–R3, R26–R28 | Jogo atravessável do menu ao fim |
| **M1 — Combate** | R6–R10, R15, R19 | Combo + especiais + gamepad |
| **M2 — Progressão** | R11–R13, R17, R20 | XP/nível, drops, HUD completa |
| **M3 — Chefes** | R16, R18 | 4 chefes distintos com arenas |
| **M4 — Polimento** | R4, R21, R23–R25 | Áudio, opções, game feel |
| **M5 — Release** | R29–R32, R5, R14, R22 | Build 1.0 Windows/Linux |

## 7. Riscos

| Risco | Mitigação |
|---|---|
| Renomear scripts/cenas quebra referências | Renomear pelo Editor (mantém o GUID) ou junto com o `.meta` |
| Assets da Asset Store com licenças diferentes | Conferir as licenças antes do release; listar nos créditos |
| `Assets` pesado (294 MB) no Git | Limpar os demos; considerar Git LFS para PNG/PSD/EPS |
| Input legado + Input System ao mesmo tempo (`activeInputHandler: 2`) | Migrar no M1 e então mudar para "Input System Package" |

## 8. Ambiente de desenvolvimento

```bash
# Editor (versão exata do projeto)
unity install 6000.2.1f1 -y --accept-eula
# Módulo para build Windows (opcional, a partir do Linux)
unity install-modules            # escolher windows-mono

# Abrir o projeto
unity open .

# Build / testes
unity build .
unity test .
```

Pacotes (resolvidos automaticamente pelo Unity em `Packages/manifest.json`): 2D Animation,
Aseprite, PSD Importer, SpriteShape, Tilemap (+Extras), Cinemachine 3.1.4, Input System 1.14.2,
URP 17.2.0, Timeline, UGUI, Test Framework, Visual Scripting.
