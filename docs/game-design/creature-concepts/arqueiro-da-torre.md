# Arqueiro da Torre — conceito de criatura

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

Silhueta de arco, com a arma em destaque. Sprite de 64 × 64 px, distinto das silhuetas existentes (ver [ART_DIRECTION](../../art/ART_DIRECTION.md)).

## Dados para cálculo

DPS básico ≈ 7 ÷ 1,30 = 5,4. Disparo: 7 × 0,75 = 5,25 extras a cada 6 s ≈ +0,875 DPS (**≈ +16%**).
