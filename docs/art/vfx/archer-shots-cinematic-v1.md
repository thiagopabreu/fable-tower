# Disparos do Arqueiro, VFX cinematográfico v2

> **Status (2026-12-11):** regime experimental; linguagem a revalidar no piloto 2D ilustrativo ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)). Limites de AD-001 seguem vigentes.

Estado: implementado na branch `feature/archer-shots-cinematic-vfx`, pendente de nova revisão independente. **v2 (2026-12-11):** ajustes do Artist, do Animator e do Reviewer aplicados (capturas em `art-dev/vfx/archer-shots/previews/v2/`; a v1 fica para comparação). Fontes: aparência em [archer-shots-concept-v1](archer-shots-concept-v1.md) (Artist), tempo em [archer-shots-timing-v1](archer-shots-timing-v1.md) (Animator), formato em [fireball-cinematic-v1](fireball-cinematic-v1.md). ADR: [ADR-FX](../../architecture/decisions/ADR-FX-layer-composition.md) (emenda "Disparos físicos"). A ligação é por `AbilityDefinition.Name` ("Disparo Preciso").

Perfis (schema `fable-tower/shot-vfx@1`, irmão do `element-vfx@1`): `art/vfx/precise-shot/precise-shot.fx.json`, `art/vfx/hunter-shot/hunter-shot.fx.json`. Ligações: `art/vfx/shots.bindings.json`. O disparo do Caçador pertence à origem `HunterShot` (vale para qualquer criatura que o receba, nunca a uma espécie); o Preciso é ligado por dado a habilidades com `ProjectileFlight == 0`.

## Decisões de arbitragem

- A aparência é do Artist; o tempo é do Animator.
- Preciso: hitstop 17 ms (a partir de 10 ms após o impacto), sem tremor, sem distorção, uma luz de impacto.
- Caçador: hitstop 33 ms (a partir de 20 ms), tremor 2/1/0 px nativos em 60 ms no eixo do tiro, sem luz, distorção global permitida; a Bola de Fogo tem prioridade.
- Tint do hitstop e tremor combinam pelo máximo com a Bola de Fogo, nunca pela soma.
- **Teto aditivo (Game Director, 2026-12-10):** o teto de 0,60 (flash 0,75 por 1 quadro, ReducedMotion 0,45; emenda A11 de [VISUAL_STANDARDS](../VISUAL_STANDARDS.md)) vale também para disparos físicos. Na v2, as camadas persistentes (rastro, brilho de voo, antecipação base) ficam no alvo artístico de 0,50; os picos de soltura e impacto (`chg-spike`, `chg-peak`, flashes) usam o teto 0,60 e os flashes até 0,75 por 1 quadro (`additive_cap` 0,6 e `flash_cap` 0,75 nos perfis). `VISUAL_STANDARDS.md` não foi editado aqui.

## Âncoras e fases novas

`ready` (laço enquanto o disparo está pronto) e `charge` (janela antes da soltura, dirigida por `max(0, Cooldown)`); depois `release`, `trajectory`, `impact`, `dissipation`, `dissipated`, `cancel`. Tipos novos: `bolt` (flecha presa à grade, 16 direções) e `wisp` (1 a 2 fios helicoidais).

## Camadas por fase

| Fase | Preciso | Caçador |
| --- | --- | --- |
| ready | ponto de concentração na ponta (estável), duas linhas de ar | poeira rara (`ready-dust`) |
| charge (-400 / -220 ms) | convergência, platô, inspiração, pico seco; poucas partículas em linha reta | pressão de ar, pico em 200 ms, duas rajadas de ar |
| release | flash de 1 quadro (único branco puro), onda estreita perpendicular, vibração da corda | flash, cone, rajada, recuo, distorção local |
| trajectory | agulha (comprimento por velocidade), duas correntes de ar, partículas em linha, flecha | rastro, fios, riscos, flecha de madeira em arco |
| impact | flecha penetra 3 px, segmento atrás do alvo, anel, saída, luz de metal, flash | flecha, estilhaços, arco de impacto, distorção, flash, sem luz |
| dissipation / dissipated | agulha recolhe, resíduo mínimo, sopro fraco | rastro, fios, poeira, desfazer |
| cancel | brilho some sem tremor | assentamento curto |

Espaçamento p(u)=u+a·u·(1-u)²: Preciso a=0,25 (adjacente, <90 px, a=-0,4), Caçador a=1,2 com arco clamp(0,08·D, 4, 18). A cabeça chega exatamente ao alvo em u=1.

## Ajustes da v2

- Preciso: antecipação maior e mais clara (`chg-conv` e `chg-plateau` 10 a 20 px, 0,20 a 0,50; `chg-inhale` cai a 0,15; `chg-spike` 0,15 a 0,60, 22 px), 8 partículas maiores (0,6 a 1,0), flashes de 24 px (impacto 33 ms, 0,60), anéis mais grossos (soltura 0,32 em 100 ms; impacto 0,34, 30 px, 130 ms, `ease_out_expo`), agulha fria `steel` de 2 px a 0,50, saída com 8 partículas, luz de impacto a 0,40. A agulha final recolhe em `ease_out_expo`. Para caber em `max_particles` 16, o resíduo `dis-motes` caiu de 4 para 2.
- Caçador: rastro quente (`dust`/`grit`, 10 px, ondulação 6, dissolução até 0,45), fios de 2 px com raio 7, arco `0,12·D` até 24 px, pressão de carga 14 a 26 px (0,25 a 0,50), pico 0,60 depois de um recuo a 0,10, rajadas de ar de carga com 10 partículas (0,5 a 0,8, raio 30), flash de soltura de 36 px e 33 ms deslocado 8 px à frente no eixo (`offset_along`, novo parâmetro de brilho), flash de impacto de 34 px e 40 ms, arco de impacto 0,34, 72 px, 185 ms, estilhaços maiores, boca 10 px à frente. Os riscos de voo ficaram em 7 (e não 8) partículas para caber em `max_particles` 24.
- Flecha do Caçador: 26 px, madeira `#A0643C`, ponta `#F4D8AB`, pena `#E8DCC4`, contorno `#2E2430`. A do Preciso segue com 24 px.
- Retículo (`HunterShotOverlay`): anel externo com alfa de 1,0 a 0,6 ao se fechar, amarelo `#EFD486` (menos saturado) e marcas firmes; forma e comportamento inalterados.
- Código: o orçamento é recalculado na soltura (o estado pronto não rebaixa o tiro); o fallback do Preciso também vale para inimigos; fim de combate e ataque interrompido dissipam sem impacto; cast visto só depois do contato mostra a cauda neutra (resultado desconhecido); as ligações são validadas no `Load`.
- A linha tan fina e longa que aparece entre o arqueiro e o alvo adjacente depois do impacto (cerca de 75 px) é o `AttackTrace` da própria Arena (`Arena.cs`, `Run.Traces`, 2 px, esvanece em 0,25 s), não a agulha: a agulha já recolhe. Fica como decisão do Game Director se a Arena deve suprimir esse rastro quando o disparo moderno está ativo.

## Ajustes da v3 (2026-12-11)

- Preciso: rastro nítido (`crisp` no shader `fx_trail`): núcleo `#DCEBE6` de 2 px e borda sálvia `#8FB3A6` de 1 px por lado, sem gradiente (medido em captura: núcleo cerca de 50% mais claro que o piso no meio do rastro; a cauda esvanece por desenho). `dis-needle` 60 ms, `imp-bolt` com `hold_ms` 80 (dur 150). Carga: `chg-plateau` 70 ms e `chg-inhale` 30 ms; para a soltura não mudar, `chg-conv` encurtou 10 ms (270).
- Caçador: ondulação do rastro 3,5 px com comprimento de onda de 14 px (`wavelength_px`), `chg-press` até 30 px com início em 0,35, `imp-chips` 8, `imp-flash` 50 ms. `chg-air` subiu a 14; para caber em `max_particles` 24, `chg-air2` ficou em 7 (era 10) e `fly-streaks` em 6 (era 7; o pedido da v2 era 8).
- Ambos: o impacto tem flash de 50 ms a 0,60 mais `imp-core-tail` (0,60 a 0,30 em 70 ms, pico total de 0,60 por 50 ms e 0,30 em 120 ms), com núcleo de raio ≤ 6 px (24 px com `core` 0,45; 34 px com `core` 0,35). Os vértices de todos os rastros dos disparos são arredondados para a grade nativa (`grid_px`).
- O rastro legado da Arena (`AttackTrace`) também é suprimido no acerto moderno do Preciso, não só no do Caçador. Sem o VFX moderno ele permanece como fallback.
- O retículo não foi alterado (será redesenhado depois).

## Mira do Caçador: marca de garra (v4, ajustada na v5)

Substitui o anel e os ticks do `HunterShotOverlay` (o retículo foi removido, inclusive a camada `ShotReticleLayer`). Código em `scenes/vfx/HunterAim.cs`; assets e spec do Artist e do Animator em `hunter-aim-concept-v1.md`, `hunter-aim-timing-v1.md` e `art/vfx/hunter-shot/hunter-aim-mark.{png,json}` (com o `.png.import` gerado pela importação do Godot).

- **Genérica e de gameplay:** pertence à habilidade (origem `HunterShot`), nunca à espécie, e não depende do `ShotVfx` nem do orçamento: sem o VFX moderno a marca continua aparecendo. Só lê a simulação (eventos e projéteis).
- **Posição:** ponto de chão do alvo, 2 px nativos para o lado do atirador, presa à grade de 1,25 px, desenhada em `DrawPiece` depois da sombra e antes do sprite do alvo (inclusive para inimigos). Atraso de 1 quadro. Eixo A ou B (espelho horizontal) pelo menor |cos| com a direção do tiro, fixo depois do primeiro travamento. Classe S, M ou L pela largura opaca da silhueta do retrato (< 28, 28 a 44, > 44 px nativos; sem arte, estimada pelo `SpriteSize`), calculada uma vez por criatura.
- **Fases:** lock (Q0 com `central_over`, Q1 com s 0,9), tracking por p̂ da flecha (omitido se T < 150 ms), latch de T-50 com `central_hot` em T-33 (só no disparo mais próximo; os outros ficam em alfa 0,8), impacto (`central_rip`, s 0,70 e depois 0,80 com alfa 0,8), congelada no hitstop do Caçador (T+20 a T+53, as mesmas constantes do perfil, verificadas em teste), dissipação pontilhada de 100 ms (66 ms se o alvo morreu), e presa perdida (1 quadro congelado, dessaturada, abrindo 0,25 e dissolvendo de fora para dentro, 117 ms, sem rasgo). A escala `s` vira só o deslocamento inteiro dos rasgos externos, `dx = floor(rest_dx·s + 0,5)` e `dy = (dx + 1) / 2`. O "V" no corpo fica 100 ms no lado do atirador. Fim de combate com a flecha no ar conta como presa perdida.
- **Simultaneidade:** uma marca por alvo com contagem de referências (X a partir do segundo disparo, re-lock de 2 quadros com `central_over` e s x1,12, mini-pop 0,52 a 0,65 a 0,52 em 50 ms nos impactos que não são o último, fundidos se houver outro a menos de 33 ms). Animadas: as 3 mais recentes por janela de 50 ms (cada alvo recém-escolhido ganha o lock); da 4ª em diante a marca aparece estática (mesmo desenho do ReducedMotion). Nunca some por orçamento.
- **ReducedMotion:** `outer` x2 e `central` em s 0,75 e alfa 0,7, `central_hot` com 0,9 em T-33, sem overshoot, deslocamento nem rasgo, e fim em 100 ms por `*_desat` e `d1` a `d3`. Alfa nunca passa de 0,9.
- **Sem alocação por quadro:** regiões, caixas e pool de 16 marcas criados no `Load`.
- **v5:** alinhada ao manifesto atualizado (gash 0,65; `rest_dx` 7/10/12; `dx = floor(rest_dx·min(s,1)+0,5)`, verificado contra a `outer_offset_table` em teste, de modo que a abertura em dissipação, re-lock e presa perdida vem só do pontilhado e do alfa). `fly-shadow`: ponto de 2×1 px nativos, `grit` a 0,5, na projeção da flecha no chão (mesmo espaçamento do perfil), terminando no centro da marca, desenhado na camada de chão antes das criaturas. Latch com `t^1,5`; `p0 = p(0,033/T)`; último degrau da dissipação de 0,6 a 0,3; hitstop lido de `hunter-shot.fx.json`; mini-pop `s + 0,13` e volta. O "V" no corpo aparece (confirmado, `previews/v5/aim-tick-x12.png`), mas é pequeno (6×6 px nativos) e fica na borda do capuz.
- **Não implementado:** `aim-kick` (poeira), recentrar o `imp-arc` no centro da marca, `dis-dust` sobre a marca e desenhar por cima a marca de impacto mais próximo.
- Capturas: `art-dev/vfx/archer-shots/previews/v5/` (também `multitargets-f*-full.png`, 4 alvos distintos; `aim-near-*`, `aim-far-*`, `aim-reduced-*` com folhas de contato e x4 nos instantes 0, 17, 40, 120, 200, 267, 300, 320, 360 e 420 ms) e `previews/compare-v5/` (modo `compare`, com a mira). As versões v4 ficam para comparação.

## Captura comparativa

`godot --path . --fixed-fps 60 --disable-vsync --resolution 1280x720 res://tests/ShotCapture.tscn -- art-dev/vfx/archer-shots/previews/compare compare`. Mesmo atirador, mesmo alvo, 3 células (far) e 1 célula (near), recorte fixo de 400x250 nas duas habilidades, um PNG nativo por quadro de -400 a +500 ms em relação à soltura, nomeado `{precise|hunter}-{far|near}-{+/-ms}.png`, sem retículo, mais `index.json` (quadros, ms e marcos de soltura, impacto ou contato e fim).

## Apresentação

- ReducedMotion pelo portão único `FxPresentation`: sem tremor, hitstop, distorção, partículas, fios; flash a 0,5x, teto 0,45; a flecha (`keep`) e o anel estático fraco permanecem.
- Hitstop não congela flash nem flecha; não pausa simulação nem relógio.
- Tremor determinístico, quantizado em octantes do eixo do tiro (empurra, depois recua).

## Limites

| Item | Preciso | Caçador |
| --- | --- | --- |
| Aditivo (alvo / teto) | 0,50 / 0,60 | 0,50 / 0,60 |
| Flash | 0,60 (teto 0,75, 1 quadro) | 0,60 (teto 0,75, 1 quadro) |
| ReducedMotion | 0,45 | 0,45 |
| Instâncias modernas | 3 (o excedente só com a flecha primitiva) | 3 |
| Partículas por instância | 16 | 24 |
| Luz | 1 (impacto, cai no ranking 2) | nenhuma |
| Distorção | nenhuma | 1 global, ≤ 90 px; bloqueada pela Bola de Fogo |
| Tremor | nenhum | 2/1/0 px em 60 ms |

Orçamento: `FxBudget.ShotPlan` (rank < 3 habilitado; partículas x0,5 no rank 2; camadas com `drop_rank` somem). Pools pré-criados e aquecidos, sem alocação por quadro.

## Custo medido

Placa NVIDIA RTX 3060 Ti, gl_compatibility, 60 fps fixos, janela de -450 a +650 ms (`art-dev/vfx/archer-shots/previews/v2/cost.txt`). As passagens de custo não gravam recortes (na v1 a leitura de imagem inflava a média com FX). Com FX o quadro médio fica em 3,6 a 4,1 ms contra 3,5 a 3,6 ms sem FX (até cerca de +0,6 ms); chamadas de desenho 397 a 401 contra 392 a 394 (máximo 410). Cena com 4 disparos sem gravar imagens: média 4,05 ms, p95 4,94 ms, máximo 10,2 ms, 429 chamadas (máximo 460). O p95 de 72 ms visto na v1 era artefato do harness (gravação de PNG no mesmo quadro): com gravação a cena fecha em p95 72,5 ms, sem ela em 4,9 ms.

## Como capturar

`godot --path . --fixed-fps 60 --disable-vsync --resolution 1280x720 res://tests/ShotCapture.tscn -- DIR` (padrão `art-dev/vfx/archer-shots/previews/`; esta rodada em `.../previews/v2/`). Os recortes seguem a cabeça pela curva de espaçamento do perfil. Gera recortes nativos e x4, folhas de contato (perto, longe, ReducedMotion), cena com 3+ disparos simultâneos e `cost.txt`. Variáveis de depuração: `SHOT_ONLY=<tipo>-<rótulo>`, `SHOT_DEBUG=1`. Teste sem janela: `res://tests/ShotVfxScenario.tscn`.

## Limitações e riscos

- O Preciso não tem evento de contato: o acerto é inferido por mudança de `target.DamageVersion` no quadro do contato; dano de outra fonte no mesmo quadro conta como acerto (falso positivo residual). Se o cast só é observado depois do contato, o resultado é desconhecido e mostra só a cauda neutra. Oportunidade (precisa de aprovação do Game Director): a simulação emitir um evento de contato.
- Anéis, arcos e brilhos pequenos duram poucos quadros e seguem sutis; a v2 engrossou os anéis e subiu os picos.
- A flecha de madeira do Caçador se camufla no torso perto da boca; o recorte segue a corda e um arco pode sair dele.
- A origem da boca é uma fração do sprite (`muzzle_lift`), não medida por espécie.
- Os 3 slots modernos são compartilhados com o estado pronto.
- `.github/workflows/test.yml` não foi alterado; o novo cenário não roda no CI.
