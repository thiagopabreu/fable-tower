# Arqueiro da Torre — conceito de criatura

**Status do conceito:** G1 `APPROVED` pelo Game Director em 2026-12-10 (decisões 036 a 044). Espécie de teste da sinergia Caçador. Atributos são valores de teste, não metas de balanceamento. Direção visual a cargo do Artist (gate A1).

**Implementação (2026-12-10):** jogável para playtest, aguardando F1. Básico, Disparo Preciso e a regra Caçador genérica estão implementados. A sinergia só ativa com o Rastreador, fora do escopo, e por isso não aparece em jogo. As animações v1 entram como placeholder. Decisões provisórias do Game Director:

- **Alvo morto antes do contato:** o Disparo Preciso é consumido e o contador zera.
- **Empate residual de alvo:** vence o mais próximo; persistindo, a ordem da formação.
- **Contato do Disparo Preciso:** 210 ms.
- **Contador:** o disparo de Caçador conta em t0.

## Intenção

Arqueiro de retaguarda que ataca de longe e alcança inimigos frágeis. Seu básico é regular e modesto. A identidade está no disparo de Caçador, que escolhe o alvo mais frágil dentro de um alcance maior que o básico.

Ver [sistema de criaturas](../creature-system.md) e [Caçador (classe): regra aprovada](../synergy-system.md#caçador-classe-regra-aprovada).

## Ficha

| Campo | Valor |
| --- | --- |
| Espécie / ID | Arqueiro da Torre. `SpeciesId`: `tower_archer`; arquivos e arte: `tower-archer` (convenção do Recruta). |
| Lado, nível e etiquetas | Aliado; nível 1; Bestial / Caçador. A raça Bestial não ativa a sinergia Humana. Hoje a raça Bestial não tem efeito mecânico definido. |
| Forma | Bestial humanoide: arqueiro meio-fera com roupas de couro, arco de madeira, cabelos longos e postura centrada (decisão 037). |
| Papel | Retaguarda à distância, com força concentrada no disparo de Caçador. |
| Custo | 2 de mana de loja (teste). |
| Atributos | Vida 50; Ataque 7; intervalo de ataque 1,30 s; alcance básico **2,0 células** (decisão 038). |
| Ataque básico | Instantâneo, sem antecipação, contato aos 200 ms (decisão 021). Dano físico igual ao Ataque efetivo. A flecha é apenas visual. |
| Disparo de Caçador | Substitui o próximo ataque básico com 175% do Ataque, no inimigo de menor vida máxima a até **4,0 células** (alcance básico 2,0 + 2,0, decisão 025), com mira de 300 ms (decisões 024–034). |
| Habilidade individual | **Disparo Preciso**: o terceiro ataque de cada ciclo vira disparo com 120% do Ataque (8,4 com Ataque 7), no inimigo mais próximo a até 2,0 células. Funciona com ou sem a sinergia Caçador (decisões 045 a 052). |

## Alcance

- **Medição:** distância euclidiana entre centros de célula, com mínimo de 1 célula (`mechanics.md`). Tabuleiro padrão 4 × 4.
- **Básico 2,0:** 1,5 cobriria só células adjacentes, o que seria corpo a corpo e contradiria o papel de retaguarda. 2,0 é o alcance básico do Mago de Fogo; atinge adjacentes e células em linha reta a duas casas.
- **Disparo 4,0:** pela regra "alcance básico + 2,0". No tabuleiro 4 × 4, só a casa diagonalmente oposta a um canto fica fora de alcance.
- **Risco a observar em playtest:** com 4,0, a posição do Arqueiro quase não influencia o alvo do disparo.

## Leitura visual (requisitos para o Artist)

- Identificável pelo arco, legível em sprite na escala de jogo (frame e resolução definidos no piloto do Arqueiro, AD-002), no retrato da oferta e em formação densa.
- Distinto das silhuetas de Recruta da Torre e Mago de Fogo.
- Perspectiva elevada em ¾ de [ART_DIRECTION](../../art/ART_DIRECTION.md).
- Comunicar a forma Bestial humanoide descrita acima.

## Ações e estados

### Ataque básico

| Marco | Tempo | Regra |
| --- | --- | --- |
| Início | 0 ms | Alvo: inimigo vivo mais próximo dentro do alcance básico. |
| Contato | 200 ms | Valida alvo vivo e alcance; aplica dano se válido (decisão 021). |
| Fim do clipe | ≤ 520 ms | Fim da animação (`PROPOSED`, a validar com o Animator). |
| Recuperação | 1,30 s | Intervalo até o próximo ataque. |

**Cancelamento e interrupção:**

- Morte do Arqueiro antes do contato (0–199 ms): ataque cancelado, sem dano.
- Morte do Arqueiro depois do contato: o dano já foi aplicado.
- Alvo morto antes do contato: ataque sem efeito, sem troca de alvo, intervalo mantido (decisão 042).
- Nenhuma pose antes do contato atrasa o estado lógico. A flecha visual não tem trajetória simulada.

### Disparo Preciso

Habilidade individual, ativa com ou sem a sinergia Caçador. Substitui o ataque básico do terceiro slot do ciclo.

| Item | Regra |
| --- | --- |
| Contador | Conta básicos com contato validado e disparos de Caçador. Ao chegar a 2, o próximo slot vira Disparo Preciso. |
| Ciclo | B, B, DP ou B, C, DP. O Disparo Preciso não conta e zera o contador ao resolver. |
| Alvo | Inimigo vivo mais próximo a até 2,0 células, como o básico. |
| Dano | 120% do Ataque efetivo; 8,4 com Ataque 7. |
| Execução | Instantânea, sem mira (decisão 021). |
| Intervalo | 1,30 s. A cadência do Arqueiro não muda. |

**Prioridade (decisão 048).** Se o disparo de Caçador e o Disparo Preciso estiverem prontos no mesmo slot, o de Caçador sai primeiro e conta no contador. O Disparo Preciso fica pendente e sai no slot seguinte, com o contador mantido em 2. Nenhum dos dois se perde e nunca se combinam no mesmo golpe.

**Pendente.** O Disparo Preciso não acumula. Com o contador em 2, espera o próximo slot. Sem alvo elegível, permanece pendente até existir alvo (decisão 052).

**Cancelamento e interrupção:**

| Situação | Resultado |
| --- | --- |
| Alvo morre antes do contato | Sem dano e sem troca de alvo (decisão 049). Consumo do disparo: pendente. |
| Arqueiro morre depois de iniciar o disparo e antes do contato | O dano é aplicado (decisão 050). Difere do básico, que é cancelado. |
| Fim do combate com Disparo Preciso pendente | Disparo descartado; o contador recomeça do zero no próximo combate (decisão 051). |
| Sem alvo elegível | Permanece pendente, sem acúmulo, até existir alvo (decisão 052). |

### Disparo de Caçador

| Estado | Tempo | Regra |
| --- | --- | --- |
| Armando | 0 até 6 s | Temporizador próprio, iniciado no começo do combate (decisão 027). |
| Pendente | Após 6 s | No máximo um disparo. Espera até existir alvo elegível e um slot de ataque. Não acumula (decisão 026). Indicador visível sobre o Arqueiro (decisão 043). |
| Disparo (t0) | Primeiro instante em que o Arqueiro estaria pronto para atacar e existe alvo elegível | Escolhe o alvo (menor vida máxima; empate: menor vida atual; empate residual pendente). Consome o disparo, reinicia o temporizador e fixa o Ataque efetivo para o dano (decisão 040). |
| Mira e voo | 0–300 ms | Mira sobre o alvo, que diminui até o tamanho mínimo no impacto (decisões 029 e 044). |
| Impacto | 300 ms | Revalida alvo vivo e dentro de 4,0 células da célula de t0, mesmo se o Arqueiro estiver morto. Aplica 175% do Ataque fixado em t0. |
| Recuperação | Até 1,30 s após t0 | Intervalo do ataque. |

**Regras específicas:**

- **Sem movimento para o disparo (decisão 039).** Se houver alvo dentro de 4,0 células, o Arqueiro dispara parado, mesmo que o alvo esteja além do alcance básico.
- **Consumo em t0 (decisão 040).** Dissipação não devolve o disparo, como a mana do Mago (decisão 016).

**Cancelamento e interrupção:**

| Situação | Resultado |
| --- | --- |
| Arqueiro morre antes de t0, com disparo pendente | Disparo cancelado, sem dano (decisão 030). |
| Arqueiro morre entre t0 e o impacto | O disparo resolve normalmente, como a Bola de Fogo após a liberação (decisão 041). |
| Alvo morre ou sai do alcance antes do impacto | Disparo dissipa sem dano (decisão 030); não é devolvido. |
| Fim do combate com disparo em voo | Dissipa sem dano (decisão 022). |
| Sem alvo elegível | Permanece pendente, sem dano e sem acúmulo. |

## Desempenho analítico (hipótese, sem playtest)

| Situação | Ciclo | Dano por ciclo | DPS |
| --- | --- | --- | --- |
| Só básico | 1,30 s por ataque | 7 | 5,38 |
| Com disparo, cadência constante | 6,50 s (5 ataques) | 4 × 7 + 12,25 = 40,25 | 6,19 (+15%) |

Com cadência de 1,30 s, o primeiro ataque com temporizador vencido é o quinto, em 6,50 s. Com Swift (intervalo 1,105 s), o disparo ocorre a cada 6,63 s. Pausas por falta de alvo alongam o ciclo.

Com Disparo Preciso (hipótese de simulação determinística, sem playtest; atraso inicial de 0,2 a 0,8 s):

| Cenário | Ganho de dano | Caçador/min | Disparo Preciso/min |
| --- | --- | --- | --- |
| Só Disparo Preciso | +6,5% em 60 s; +6,7% em regime | 0 | 15 |
| Só sinergia | +14,7% | 9 | 0 |
| Ordem escolhida (Caçador primeiro) | +20,3% a +20,8%; 120 s: +20,5% | 9 | 13 a 14 |
| Ordem alternativa (Disparo Preciso primeiro) | +17,9% a +19,6%; 120 s: +18,7% | 7 a 8 | 15 |

A soma simples dos efeitos isolados é 21,2%. A ordem escolhida fica quase aditiva.

| Aliado | Vida | Ataque | Intervalo | Alcance | DPS básico |
| --- | --- | --- | --- | --- | --- |
| Recruta da Torre | 62 | 8 | 1,15 s | 1,0 | 6,96 |
| Mago de Fogo | 40 | 6 | 1,40 s | 2,0 | 4,29 |
| Arqueiro da Torre | 50 | 7 | 1,30 s | 2,0 | 5,38 |

## Critérios de aceitação

Verificados em build fixa, com seed e formação conhecidas.

1. **Atributos:** Vida 50, Ataque 7, intervalo 1,30 s, alcance básico 2,0.
2. **Alcance básico:** alvo a 1,41 (diagonal) e a 2,0 é atingido pelo básico; alvo a 2,24 (2 × 1) não é.
3. **Básico instantâneo:** o dano ocorre no contato de 200 ms; nenhuma pose antes do contato atrasa o estado.
4. **Morte antes do contato:** Arqueiro morto entre 0 e 199 ms não causa dano; morto após 200 ms, o dano já foi aplicado.
5. **Alvo morto antes do contato do básico:** sem dano, sem troca de alvo, intervalo de 1,30 s mantido.
6. **Ativação:** com Arqueiro e Rastreador vivos no início do combate, o temporizador de 6 s de cada Caçador começa no início do combate; com uma só espécie, não há disparo de Caçador.
7. **Cadência:** em combate sem pausas, o disparo ocorre a cada 6,50 s; com Swift, a cada 6,63 s.
8. **Sem acúmulo:** com alvo ausente por vários ciclos, existe no máximo um disparo pendente.
9. **Seleção:** o alvo é o de menor vida máxima dentro de 4,0 células, mesmo que outro inimigo mais próximo tenha vida máxima maior.
10. **Disparo sem movimento:** com alvo entre 2,0 e 4,0, o Arqueiro dispara sem se mover.
11. **Mira:** dura 300 ms, começa grande e atinge o tamanho mínimo exatamente no impacto.
12. **Dano:** 175% do Ataque efetivo em t0 (12,25 com Ataque 7).
13. **Alvo perdido:** alvo morto ou fora do alcance antes de 300 ms gera dissipação sem dano e não devolve o disparo.
14. **Morte antes de t0:** disparo pendente cancelado sem dano.
15. **Morte entre t0 e impacto:** o disparo resolve normalmente.
16. **Alvo único:** somente o alvo selecionado recebe dano.
17. **Dois Caçadores:** podem atingir o mesmo alvo; o segundo dano não é cancelado pelo primeiro.
18. **Fim do combate:** disparo em voo dissipa sem dano.
19. **Sinergia:** a contagem fica fixa no início do combate (decisão 034).
20. **Indicador:** o disparo pendente é visível sobre o Arqueiro e some em t0.
21. **Habilidade individual:** com uma só espécie Caçador, o Arqueiro executa o Disparo Preciso a cada 3 ataques.
22. **Contador:** sequências B, B, DP e B, C, DP. O Disparo Preciso não conta e zera o contador ao resolver.
23. **Dano do Disparo Preciso:** 120% do Ataque efetivo (8,4 com Ataque 7).
24. **Prioridade:** com Caçador e Disparo Preciso prontos no mesmo slot, o Caçador sai, o Disparo Preciso sai no slot seguinte, e os dois nunca se combinam no mesmo golpe.
25. **Sem mira:** o Disparo Preciso não tem pré-aviso e segue a decisão 021.
26. **Alvo do Disparo Preciso morto antes do contato:** sem dano e sem troca de alvo.
27. **Arqueiro morto antes do contato do Disparo Preciso:** o dano é aplicado.
28. **Fim do combate:** Disparo Preciso pendente é descartado; o combate seguinte começa com contador zero.
29. **Sem alvo:** com contador em 2 e nenhum alvo elegível, o Disparo Preciso espera e sai no primeiro slot com alvo.

## Assets necessários (requisitos funcionais, sem direção artística)

- **Sprite e retrato:** sprite em repouso na escala de jogo, com resolução, frames e direções definidos no piloto do Arqueiro da Torre (AD-002); retrato para oferta e carta.
- **Animações (Animator valida timing):** repouso em loop; ataque básico com contato em 200 ms e clipe de até 520 ms; disparo com marco em t0 e impacto em 300 ms, distinto do básico; reação a dano; morte.
- **VFX:** flecha do básico (apenas visual); flecha do disparo (300 ms); mira de 300 ms com encolhimento; impacto do disparo; dissipação por alvo perdido ou fim de combate; indicador de disparo pendente.
- **Ícones:** emblema da classe Caçador (inexistente no repositório; a cor de Bestial existe em [VISUAL_STANDARDS](../../art/VISUAL_STANDARDS.md)); ícone de disparo pendente.
- **Áudio:** não especificado.

## Dependências

- Decisões 009, 014 (`PROPOSED`), 016, 018–022, 024–052.
- Segunda espécie de Caçador, o [Rastreador da Torre](rastreador-da-torre.md), para ativar a sinergia.
- Implementação da regra de Caçador, ainda inexistente.
- TD-01 (combate sem progresso), que afeta unidades com alcance e movimento.
- Consulta ao Animator sobre timing do básico e do disparo.
- Direção visual pelo Artist (A1).

## Pendências

- Empate residual de alvo (mesma vida máxima e mesma vida atual).
- Fim do clipe do básico (≤ 520 ms) a validar com o Animator.
- Momento de contato do Disparo Preciso, que é instantâneo e sem mira, e clipe ou VFX próprio (Animator e Artist).
- Alvo do Disparo Preciso morre antes do contato: se o disparo é consumido (contador zerado) ou mantido.
- Nome e indicador do Disparo Preciso na interface, distintos do indicador de Caçador.
- Valor de 120% e prioridade a validar em playtest.

## Decisões de referência

- [design-decisions.md](../design-decisions.md): 009, 014, 016, 018–022, 024–052.
- [synergy-system.md](../synergy-system.md#caçador-classe-regra-aprovada): regra do Caçador.
- [Mago de Fogo](mago-de-fogo.md): modelo de cronologia, cancelamento e alcance.
- [Recruta da Torre](recruta-da-torre.md): modelo de formato.
**Status do conceito:** `APPROVED` pelo Game Director em 2026-12-10 como espécie de teste da sinergia Caçador (decisão 036). Atributos são valores de teste, não metas de balanceamento. Arte não aprovada. Nada implementado.

## Intenção

Arqueiro de retaguarda que mantém distância e alcança inimigos frágeis. Sua vantagem está no alcance e no alvo do disparo de Caçador, não no ataque básico.

Ver [sistema de criaturas](../creature-system.md) e [Caçador (classe): regra aprovada](../synergy-system.md#caçador-classe-regra-aprovada).

## Ficha do conceito

| Campo | Conceito |
| --- | --- |
| Espécie / nome de exibição | Arqueiro da Torre. |
| Lado, nível e etiquetas | Aliado; nível 1; Bestial / Caçador. Raça escolhida para não ativar a sinergia Humana durante o teste. |
| Papel | Retaguarda à distância. |
| Disponibilidade e custo | Ofertas dos primeiros andares; **2 mana de loja**. Quantidade de cópias em aberto. |
| Atributos iniciais para teste | **50 HP, 7 de ataque básico, intervalo de 1,30 s, alcance de 1,5 célula.** |
| Ataque básico | Flecha contra o alvo mais próximo ao alcance básico. |
| Efeito da sinergia Caçador | A cada 6 s, substitui o próximo ataque básico por disparo de 175% do Ataque no inimigo de menor vida máxima a até 3,5 células, com mira de 300 ms. |
| Passiva individual | Nenhuma. |

## Leitura visual (para o Artist)

Silhueta de arco, com a arma em destaque. Sprite na escala de jogo, com técnica e frame definidos no piloto (AD-002), distinto das silhuetas existentes (ver [ART_BIBLE](../../art/ART_BIBLE.md)).

## Dados para cálculo

DPS básico ≈ 7 ÷ 1,30 = 5,4. Disparo: 7 × 0,75 = 5,25 extras a cada 6 s ≈ +0,875 DPS (**≈ +16%**).
