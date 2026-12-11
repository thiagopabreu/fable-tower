# Arqueiro da Torre — animações v1

> **Status (2026-12-11):** legado pixel art — referência de identidade preservada ([AD-002](../ART_DECISIONS.md#ad-002--técnica-de-renderização-2d-estilizado-e-ilustrativo)).

**IN_PRODUCTION · correções solicitadas no Gate 4.** O Game Director pediu revisão do arco elevado e rígido no Master, idle, run, hit e death, e maior distinção entre os três ataques. A revisão v1 não está aprovada como pacote artístico final; nenhum clipe está `READY` ou `INTEGRATED`. A versão v1 fica preservada como registro de produção, e a nova pose-base segue primeiro para aprovação no Gate 2.

## Referência e formato

- Master canônico: [Master Sprite v1](../../../art-dev/characters/tower-archer/master/tower-archer-master-v1.png), SHA-256 `777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871`.
- Cada quadro: PNG RGBA de 64 × 64 px, alfa transparente, perspectiva elevada em ¾, paleta canônica de 31 cores e pivô (35, 56).
- Cada pasta contém `frames/`, `sheet.png`, `preview.gif` e `animation.json`. A folha é horizontal, sem margem ou espaçamento; ler da esquerda para a direita. Importar com filtragem Nearest e mipmaps desligados.
- Os GIFs são prévias a 3× (192 × 192 px). Por resolução de centésimos do formato GIF, `precise_attack` usa atrasos de 60/60 ms nos dois primeiros quadros; o manifesto mantém 55/65 ms. Ambos preservam os 320 ms totais.

## Clipes

| Clipe | Quadros e tempos | Duração / loop | Evento visual principal |
| --- | --- | --- | --- |
| Repouso (`idle`) | 4 · 320 / 180 / 180 / 320 ms | 1.000 ms · loop | Respiração discreta; botas e empunhadura firmes. |
| Deslocamento (`run`) | 6 · 100 / 130 / 90 / 100 / 130 / 90 ms | 640 ms · loop | Apoios alternados em 0 e 320 ms; ciclo no lugar. |
| Ataque básico (`basic_attack`) | 5 · 80 / 120 / 50 / 100 / 130 ms | 480 ms · uma vez | Soltura em 0 ms; contato visual se validado em 200 ms. |
| Disparo de Caçador (`special_attack`) | 6 · 90 / 110 / 100 / 60 / 90 / 110 ms | 560 ms · uma vez | Soltura e alvo travado em 0 ms; resolver ou dissipar em 300 ms. Mira e projétil são efeitos externos. |
| Disparo Preciso (`precise_attack`) | 4 · 55 / 65 / 90 / 110 ms | 320 ms · uma vez | Soltura visual em 0 ms, sem pré-mira, voo ou marcador de dano forçado. A confirmação segue o evento real da gameplay. |
| Reação a dano (`hit`) | 4 · 50 / 70 / 90 / 50 ms | 260 ms · uma vez | Começa no evento de dano confirmado. |
| Baixa (`death`) | 6 · 60 / 90 / 110 / 130 / 100 / 190 ms | 680 ms · uma vez, retém o último quadro | Joelho toca o piso em 150 ms; pose ajoelhada final começa em 490 ms. |

## Prévias para Gate 4

Comparação de v1, mantida apenas como histórico da revisão solicitada:

![Master, idle, run, basic attack, Hunter shot, precise shot, hit e death](../../../art-dev/characters/tower-archer/previews/tower-archer-animation-v1-board.png)

### Repouso

![Prévia do repouso do Arqueiro](../../../art-dev/characters/tower-archer/animations/v1/idle/preview.gif)

### Deslocamento

![Prévia do deslocamento do Arqueiro](../../../art-dev/characters/tower-archer/animations/v1/run/preview.gif)

### Ataque básico

![Prévia do ataque básico do Arqueiro](../../../art-dev/characters/tower-archer/animations/v1/basic_attack/preview.gif)

### Disparo de Caçador

![Prévia do disparo de Caçador](../../../art-dev/characters/tower-archer/animations/v1/special_attack/preview.gif)

### Disparo Preciso

![Prévia do Disparo Preciso](../../../art-dev/characters/tower-archer/animations/v1/precise_attack/preview.gif)

### Reação a dano

![Prévia da reação a dano](../../../art-dev/characters/tower-archer/animations/v1/hit/preview.gif)

### Baixa

![Prévia da baixa do Arqueiro](../../../art-dev/characters/tower-archer/animations/v1/death/preview.gif)

## Produção, validação e integração

A produção recompõe e articula pixels do Master aprovado com ferramentas determinísticas locais. Os fontes reproduzíveis estão em [source/animations-v1](../../../art-dev/characters/tower-archer/source/animations-v1/). O exportador registra o hash do Master nos manifestos; não houve geração de personagens independentes nem alteração do PNG canônico. Não há licença específica do Master registrada.

A validação técnica de v1 conferiu 35 quadros individuais, dimensões, margens transparentes, silhueta conexa, paleta e correspondência entre quadros e folhas. A revisão visual inicial do Animator não substitui a correção solicitada pelo Game Director.

Para integração futura, carregar as folhas como atlas com células de 64 × 64, aplicar o pivô (35, 56), filtragem Nearest e mipmaps desativados. Reproduzir somente `idle` e `run` em loop; os demais clipes são de execução única e `death` retém o último quadro. Sincronizar os efeitos externos apenas com os eventos reais do combate. O instante funcional do contato do Disparo Preciso não é definido por este pacote. Não há integração no Godot nem validação em cena.

**Próximo Gate: Pose Study / Gate 2.** Master v3 é referência de identidade apenas; sua postura não foi aprovada. O Artist e o Animator prepararão três posturas Combat Ready distintas e recomendarão uma. Após escolha explícita do Game Director, o Artist consolidará a Master e o Identity Lock; o plano de animações será revisto no Gate 3 e aguardará aprovação antes da produção definitiva. O pacote corrigido voltará ao Gate 4. Classificar como `READY` somente após essa aprovação; `INTEGRATED` exige integração e verificação efetivas no Godot.
