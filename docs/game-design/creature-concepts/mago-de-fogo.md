# Mago de Fogo — conceito de criatura

**Status do conceito:** `APPROVED` pelo Game Director em 2026-12-09: raça Humana, classe Mago (distinta de Arcanist), nível 1, Bola de Fogo como habilidade do tipo Magia, mana de combate por criatura (decisão 008), soltura aos 480 ms e impacto aos 780 ms, alvo único, alcance de 3 células medido no impacto e os valores desta ficha. Valores numéricos marcados como **hipótese a simular** não são metas de balanceamento aprovadas. Implementação: não verificada nesta revisão.

## Intenção

O Mago de Fogo é um conjurador humano de nível 1 que sustenta a retaguarda. Seu ataque básico é fraco e regular. A força está na Bola de Fogo, que escala com Poder e substitui o ataque quando a mana de combate está cheia: após quatro ataques básicos que alcançam o contato, o quinto ataque é a Bola. É a primeira criatura com habilidade de cronologia dividida em carga, soltura, voo e impacto.

Ver [sistema de criaturas](../creature-system.md) e [sistema de sinergias](../synergy-system.md).

## Ficha

| Campo | Valor |
| --- | --- |
| Espécie / ID | Mago de Fogo / `fire_mage`. |
| Lado, nível e etiquetas | Aliado; nível 1; Humano / Mago. |
| Papel | Dano à distância na retaguarda, com força concentrada na habilidade e vida baixa. |
| Custo | 2 de mana de loja. |
| Atributos | Vida 40; Ataque 6; Poder 8; intervalo 1,40 s; alcance 2,0 células. |
| Mana de combate | Máximo 60; +15 por ataque básico que alcança o contato; começa em 0 em cada combate. |
| Ataque básico | Dano físico igual ao Ataque efetivo; contato aos 0,20 s, duração 0,52 s. Gera mana ao alcançar o contato. |
| Habilidade | **Bola de Fogo** (Magia). Com a mana cheia, o próximo ataque é a Bola. Dano = 2,0 × Poder efetivo no momento da soltura. Alvo único. Sem área e sem queimadura na versão 1. |
| Passiva individual | Nenhuma. |
| Início da expedição | Começa no tabuleiro junto com o Recruta da Torre (fase de teste). |

## Valores iniciais

Todos os números são **hipóteses a simular**, salvo onde indicado como decisão.

| Parâmetro | Valor inicial | Status |
| --- | --- | --- |
| Vida | 40 | Hipótese a simular |
| Ataque | 6 | Hipótese a simular |
| Poder | 8 | Hipótese a simular |
| Intervalo de ataque | 1,40 s | Hipótese a simular; a Bola ocupa o mesmo intervalo |
| Alcance do ataque básico | 2,0 células | Decisão de 2026-12-09 |
| Custo de invocação | 2 de mana de loja | Hipótese a simular |
| Mana máxima | 60 | Hipótese a simular (decisão 008) |
| Mana por ataque básico que alcança o contato | 15 | Hipótese a simular (decisão 008) |
| Básicos entre Bolas | 4 (60 ÷ 15) | Consequência dos valores acima |
| Multiplicador da Bola | 2,0 × Poder efetivo | Hipótese a simular |
| Alcance da Bola | 3 células, medido no impacto a partir da célula do Mago | Decisão de 2026-12-09 |
| Carga até a soltura | 480 ms | Decisão de 2026-12-09 |
| Voo | 300 ms, fixo | Decisão de 2026-12-09 |
| Impacto | 780 ms, dentro do clipe de 900 ms | Decisão de 2026-12-09 |
| Contato do ataque básico | 200 ms | Decisão de 2026-12-09 |
| Sinergia Mago | +25% de Poder aos Magos aliados com 2 ou mais espécies Mago vivas (Bola 20) | Decisão 010; inativa com uma só espécie |
| Sinergia Humano | +30 de vida máxima (exemplo) | **Proposta pendente**; não aprovada |

## Mana e cadência

- A mana começa em 0 em cada combate e soma 15 a cada ataque básico que alcança o contato.
- Ao alcançar 60, o próximo ataque da criatura é a Bola de Fogo.
- Um ataque básico cancelado não gera mana.
- **Ciclo:** 4 básicos + Bola = 5 ações × 1,40 s = **7,00 s**. A Bola ocupa o intervalo de 1,40 s.
- A mana é **zerada na soltura** (480 ms), não no impacto.
- Se o projétil se dissipar depois da soltura, a mana **não é devolvida**.

## Cronologia da Bola de Fogo

Tempos contados a partir do início da ação.

| Marco | Tempo | Regra |
| --- | --- | --- |
| Carga | 0–480 ms | Sem dano. Pode ser cancelada pela morte do Mago. |
| Soltura | 480 ms | Escolhe o alvo, consome a mana e passa o projétil para a simulação. |
| Voo | 480–780 ms | Duração fixa de 300 ms. |
| Impacto | 780 ms | Valida alcance e alvo, e aplica o dano, se válido. |
| Fim do clipe | 900 ms | Fim da animação; o intervalo de 1,40 s continua. |

Precisão da simulação: o passo fixo é de 1/60 s, então a soltura ocorre no tick 29 (483,3 ms) e o impacto no tick 47 (783,3 ms). O voo de 300 ms é exato. Se o combate terminar com o projétil em voo, ele se dissipa sem dano (decisão 022). Se não houver inimigo vivo na soltura, a Bola é cancelada e a mana é mantida.

## Alvo, alcance e dissipação

- **Alvo:** o inimigo vivo mais próximo do Mago, escolhido no momento da soltura. O critério de empate é pendência.
- **Alcance:** 3 células, medidas no impacto a partir da célula do Mago, mesmo que ele já esteja morto.
- Se o alvo estiver fora do alcance no impacto, ou tiver morrido antes dele, o projétil se dissipa sem dano.
- **Dano:** usa o Poder efetivo do momento da soltura. Alterações de Poder entre soltura e impacto não mudam o dano.

## Cancelamento e resolução

| Situação | Resultado |
| --- | --- |
| Mago morre antes da soltura (0–479 ms) | Carga cancelada, sem dano. A mana permanece cheia, sem gasto. |
| Mago morre depois da soltura e antes do impacto (480–779 ms) | O projétil resolve normalmente. |
| Alvo morto ou fora do alcance no impacto | O projétil se dissipa sem dano. A mana já foi zerada e não é devolvida. |

## Desempenho analítico (sem playtest)

| Situação | Ciclo | Dano por ciclo | DPS |
| --- | --- | --- | --- |
| Sem sinergia | 4 básicos + Bola, 7,00 s | 4 × 6 + 16 = 40 | 5,7 |
| Com sinergia Mago | 4 básicos + Bola, 7,00 s | 4 × 6 + 20 = 44 | 6,3 |
| Referência: só básicos | 1,40 s por ataque | 6 por ataque | 4,3 |

Alavancas de ajuste, caso o playtest indique Mago fraco: máximo de mana, mana por acerto ou coeficiente da Bola.

## Critérios de aceitação de jogabilidade

Estes critérios são para teste pelo developer em build fixa.

1. **Ciclo:** com todos os básicos acertando, a sequência de ações é básico, básico, básico, básico, Bola, repetida; a Bola começa no quinto ataque.
2. **Mana:** a mana começa em 0; sobe 15 a cada básico que alcança o contato (200 ms); nunca passa de 60; um básico cancelado não altera a mana.
3. **Zeragem:** a mana vai a 0 na soltura (480 ms), e não no impacto (780 ms).
4. **Sem devolução:** se o projétil se dissipar após a soltura, a mana continua em 0; são necessários quatro novos básicos para a próxima Bola.
5. **Intervalo:** ações do Mago são separadas por 1,40 s; a Bola termina em 900 ms de clipe e não antecipa a próxima ação.
6. **Alvo:** no momento da soltura, o alvo é o inimigo vivo mais próximo; trocar o alvo mais próximo depois da soltura não muda o alvo.
7. **Alcance no impacto:** com o alvo a até 3 células da célula do Mago no impacto, há dano; a mais de 3 células, o projétil se dissipa sem dano.
8. **Mago morto no impacto:** com o Mago morto entre 480 e 779 ms, o alcance ainda é medido a partir da célula dele, e o dano é aplicado se o alvo estiver dentro de 3 células.
9. **Alvo morto antes do impacto:** o projétil se dissipa sem dano.
10. **Dano fixo na soltura:** o dano usa o Poder efetivo na soltura; uma variação de Poder entre 480 e 780 ms, como a perda de uma segunda espécie Mago, não altera o dano.
11. **Morte antes da soltura:** com o Mago morto entre 0 e 479 ms, não há dano e a mana permanece cheia, sem gasto.
12. **Morte depois da soltura:** com o Mago morto entre 480 e 779 ms, o projétil resolve no impacto.
13. **Escopo do dano:** apenas o alvo selecionado recebe dano; não há área nem dano ao longo do tempo.
14. **Isolamento:** a mana do Mago não altera o Golpe Certeiro do Recruta, e a do Recruta não altera o Mago.
15. **Visual:** o marco de soltura ocorre aos 480 ms e o de impacto aos 780 ms. A sincronia é conferida pelo Artist e pelo Animator.
16. **Analítico:** em combate com seed fixa e sem sinergia, o ciclo observado é de 7,00 s com 40 de dano; divergências devem ser explicadas antes de qualquer ajuste de valor.

## Pendências

1. Critério de empate quando dois inimigos estão à mesma distância mínima.
2. Nome do recurso na interface ("Foco" foi sugerido) e sua leitura visual na carta e no tabuleiro.
3. Validação dos tempos de voo e impacto pelo Animator e pelo VFX externo.
4. Sinergia Humano (+30 de vida máxima): permanece pendente de aprovação.
