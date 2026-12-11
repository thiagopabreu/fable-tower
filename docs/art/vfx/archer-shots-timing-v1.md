# Disparo Preciso e Disparo do Caçador: timing e sincronização v1

> **Status (2026-12-11):** regime experimental; linguagem a revalidar no piloto 2D ilustrativo ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)). Limites de AD-001 seguem vigentes.

Autor: Animator (especificação), registrada pelo Orchestrator. Complementa o conceito do Artist em [archer-shots-concept-v1.md](archer-shots-concept-v1.md). Nada aqui altera sprites, coreografias ou o instante do dano.

Limites de quadro: Preciso 0–55 | 55–120 | 120–210 | 210–320 (dano em 210, início do quadro 3). Caçador 0–90 | 90–200 | 200–300 | 300–360 | 360–450 | 450–560 (impacto em 300, início do quadro 3, o curto de 60 ms).

Convenções: t = ms desde o início do clipe; S = slot de ataque (t = 0); t_rem = tempo até S, derivado do cooldown a cada quadro (sem temporizador próprio); u = t / T_voo, T_voo = 210 ms no Preciso e o voo do projétil no Caçador (lido do projétil). Impacto e follow-through são fixos em ms; só o voo escala com T_voo.

## Spacing único

p(u) = u + a·u·(1−u)², p(0)=0, p(1)=1, velocidade inicial 1+a, final 1; monotônica para a ≤ 1,4. A cabeça chega a 100% exatamente em T_voo. Nunca ease-out puro (impacto mole).

| Caso | a |
| --- | --- |
| Preciso | 0,25 |
| Caçador | 1,2 |
| Preciso com alvo adjacente (D < ~90 px) | −0,4 |

## Rastro

L(t) = clamp(v_inst·τ, L_min, L_max), com L ≤ distância percorrida + 6 px e L ≤ 0,45·D.
- Preciso: τ 55 ms, L 10–96 px, reto, fino (2–3 px), núcleo estável sem ruído lateral.
- Caçador: τ 40 ms, L 8–72 px, largo (6–8 px), ruído e dissolução por turbulência.

## 1. Disparo Preciso (clipe 320 ms, voo visual 0–210)

Antecipação (relativa a S):

| Janela | Comportamento | Curva |
| --- | --- | --- |
| Pronto | brilho 0,12; começa após o fim do 2º básico ou da flag, o que vier por último; nunca sobre a pose do básico | fade-in 150 ms, ease_out_cubic |
| −400 a −120 | convergência lenta 0,12 → 0,45, foco estreitando, sem tremor | ease_in_cubic |
| −120 a −70 | platô 0,45 (prender a respiração) | constante |
| −70 a −30 | inhale: queda para 0,30 | ease_in_out_cubic |
| −30 a 0 | subida seca 0,30 → 1,0, pico em t = 0 | ease_in_expo |

Slot atrasado: intensidade é função de t_rem; se t_rem sobe, cai a no máximo 1,0 por 150 ms; nunca passa de 0,12 sem t_rem ≤ 400; platô e inhale só se t_rem ≤ 120 ao cruzar. Cancelamento: fade 90 ms sem flash/shake; fim do combate 120 ms; morte do atirador corte em 60 ms.

Liberação: quadro 0 (0–55) flash de 1 quadro (~16 ms) deslocado para o arco, ≤ 0,75 só nesse quadro; vibração da corda (seno amortecido, 2 meios-ciclos, 2 px, τ 35 ms); brilho no braço do arco 0–90 ms. Quadro 1: vibração zera antes de 120. Quadros 2–3: nada preso à criatura.

Voo 0–210: a = 0,25; nasce a 8 px da mão em t = 0; luz 0,45; sem distorção de calor.

Impacto em 210: flash de 1 quadro, 24 px, 0,5, deslocado 6 px para o atirador; anel fino 10 → 18 px em 70 ms (ease_out_expo); 4 faíscas de 120 ms; rastro colapsa em 40 ms para o ponto; cabeça penetra 3 px em 30 ms e permanece 60 ms; hitstop emulado de 17 ms começando 10 ms após o impacto (tint do alvo estendido); sem shake.

Dissipação (alvo morto antes de 210): mesmo spacing até 210 na última posição conhecida; puff 70 ms; rastro colapsa em 40 ms; sem hitstop, shake ou faíscas.

## 2. Disparo do Caçador (clipe 560 ms, voo 0–300)

Antecipação: pendente = brilho base 0,20 com cintilação em passos ±0,10 a cada 50 ms (determinística por Id), entrada 60 ms. Janela −220 a 0: três pulsos de 25 ms em −150 (0,40), −90 (0,60), −40 (0,80); inhale −20 a 0 (queda para 0,30); pico 1,0 em t = 0 (ease_in_expo). Pulsos disparam por cruzamento de limiar de t_rem, uma vez por ciclo; se t_rem subir > 120 ms acima do mínimo visto, reseta para a cintilação base. Criatura andando: só a base. Cancelamento: fade 60 ms; fim do combate 120 ms. O retículo não aparece na antecipação.

Liberação e overlapping:

| Quadro | Janela | Resíduo |
| --- | --- | --- |
| 0 | 0–90 | flash de 1 quadro, 40 px; corda chicoteia 5 px, 3 meios-ciclos, τ 45 ms |
| 1 | 90–200 | 3–4 fiapos de vento derivando para trás, vida 120–220 ms |
| 2 | 200–300 | 1–2 puffs de poeira nos pés; fiapos diminuindo |
| 3 | 300–360 | 1 pulso de rajada (kick de 60 ms) no impacto |
| 4 | 360–450 | assentamento; resíduos presos à criatura acabam em 450 |
| 5 | 450–560 | guarda limpa |

Retículo: nasce em t = 0 com 1,35·R0 e trava em 1,0·R0 em 40 ms (ease_out_expo), depois encolhe linear até 0,2·R0 em T_voo; R0 = clamp(0,5·silhueta, 24, 40) px; com D ≤ ~90 px vai para a camada do chão com alfa 0,5.

Voo: a = 1,2 (~20% da distância nos primeiros 30 ms); rastro com ruído 6–8 px; luz 0,6; distorção só com orçamento.

Impacto em 300: flash 40 ms, 36 px, 0,6, deslocado 8 px para o atirador; cabeça penetra 6 px em 45 ms (ease_out_expo), fica 60 ms, esmaece em 80 ms; rastro chicoteia mais 30 ms e dissolve em 90 ms; anel 14 → 30 px em 90 ms; 8 faíscas em cone de 70° na direção do tiro, vida 100–220 ms; retículo pulsa em 0,2·R0 no hitstop e colapsa em 60 ms; hitstop 33 ms começando 20 ms após o impacto (flash e cabeça não congelam); shake no fim do hitstop, passos 2, 1, 0 em 60 ms (px nativos inteiros, 1,25 px locais), no eixo do tiro, barras compensadas. Vários impactos em 50 ms: um só shake, o maior.

Dissipação: spacing até 300 na última posição conhecida; puff 80 ms; retículo some em 60 ms; sem hitstop, shake ou rajada.

## Diferenças

| Aspecto | Preciso | Caçador |
| --- | --- | --- |
| Antecipação | longa (400 ms), suave, platô imóvel | curta (220 ms), cintilação em passos, 3 pulsos acelerando |
| Inhale | 40 ms, −33% | 20 ms, −70% |
| Soltura | seca, flash 24 px | violenta, flash 40 px, corda 5 px |
| Spacing | a = 0,25 | a = 1,2 |
| Rastro | fino, reto, τ 55 ms | largo, turbulento, τ 40 ms |
| Follow-through | limpo em 120 ms | vento, poeira e rajada até 450 ms |
| Impacto | ping fino, hitstop 17 ms, sem shake | overshoot 6 px, hitstop 33 ms, shake 2/1/0 |

## Riscos

- Alvo adjacente: a cabeça entra na silhueta (~80 px) em u ≈ 0,4, parecendo acerto 100 ms antes do dano. Preciso usa a = −0,4; Caçador mantém a = 1,2 com flash deslocado; rastro ≤ 0,45·D; reduzir o brilho da cabeça. Capturar a 1×.
- Três disparos: no máximo 3 instâncias modernas por habilidade; excedente só com a flecha simples; hitstop local; shake único (máximo); ≤ 2 luzes por disparo; sementes por Id; sem escalonar tempos.
- ReducedMotion: sem shake, hitstop, distorção, partículas e cintilação; flash e luz 0,5×; teto 0,45.
- Voo mutável: T_voo > 450 ms deixa retículo e flecha seguirem sozinhos; < 200 ms sobrepõe resíduos do quadro 1. Aceitável.
- Atualizar VFX e clipe no mesmo `_Process` para o pico de t = 0 não atrasar 1 quadro.
