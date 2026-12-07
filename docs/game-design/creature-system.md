# Sistema de criaturas — base de concepção

**Status:** estrutura de concepção em evolução. A definição de nível 1 abaixo veio do Game Director; campos e regras ainda não aprovados são identificados como questões. Este documento não descreve uma implementação nova.

## O que é uma peça

Para conceber uma espécie jogável, registrar: identidade e papel, nível, raça, classe, eventual facção, disponibilidade e custo na loja; vida máxima, ataque básico, intervalo e alcance; comportamento do ataque e escolha de alvo; habilidade com gatilho, efeito e sinal visual; e **passiva individual opcional** quando ela acrescentar identidade ou decisão reconhecível. Registrar também como a peça recebe ou concede sinergias. A [ficha de conceitos do GDD](game-design-document.md#creature-concept-briefs) orienta a apresentação na arena e na oferta.

### Nível 1 e progressão

Por decisão do Game Director, **nível 1 é a faixa mais baixa de criaturas**: são mais fracas, aparecem nas ofertas no começo da run e têm identidade e leitura de combate mais simples. Nível, custo em mana e quantidade de cópias são dimensões distintas. Continua em aberto se o nível fixa limites numéricos de atributos ou apenas orienta força relativa, complexidade e disponibilidade. Os níveis seguintes e a relação com a progressão entre andares ainda precisam de definição. Os números da [ficha do Recruta da Torre](creature-concepts/recruta-da-torre.md) são hipóteses para comparação com o [elenco do protótipo](game-design-document.md#allies).

### Habilidades, passivas e mana

Uma habilidade precisa declarar **gatilho, alvo, efeito, limite de repetições e sinal visual**. Exemplos de gatilho a avaliar são contagem de ataques, tempo, dano recebido, evento e recurso acumulado; a escolha depende da função da peça. Eventos gerados pela própria habilidade não devem dispará-la repetidamente sem uma regra explícita. A passiva individual é opcional para evitar sobrecarregar peças de entrada com efeitos que competem com habilidade, classe e raça.

A **mana de loja** é gasta para invocar ou renovar ofertas. O protótipo dispõe dessa mana, mas não de mana de combate por criatura. Introduzir um recurso próprio para ativar habilidades seria uma decisão de sistema separada, com regras de ganho, gasto, limite e apresentação. [Economia atual](mechanics.md#summoning-and-economy)

### Variantes visuais

Está aberta para avaliação a ideia de **duas ou três variantes visuais de recrutas**. É preciso decidir se representam somente aparências cosméticas da mesma espécie, espécies diferentes ou variações com efeitos próprios. Variações cosméticas de uma mesma espécie não aumentam sua contagem para [sinergias por espécies distintas](synergy-system.md). Comparar silhueta e retrato no tamanho real de jogo para que variantes sejam reconhecíveis sem parecer outra classe ou raça. [Direção artística](../art/ART_DIRECTION.md#escolhas-do-game-director)

## Questões para avaliação

- Qual é a relação entre nível, força, custo, disponibilidade e número de cópias na run?
- Quais tipos de gatilho e habilidade o jogo precisa sustentar antes de produzir mais criaturas?
- Quando uma peça de nível 1 ganha identidade suficiente com ataque e habilidade, sem passiva individual?
- As variantes visuais comunicam variedade sem confundir a identidade mecânica da espécie?
