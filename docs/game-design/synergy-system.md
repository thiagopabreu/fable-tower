# Sistema de sinergias — proposta geral

**Status:** a contagem por espécies distintas está implementada na expedição. Os efeitos de Humano (decisão 023), Guerreiro e Mago (decisão 010) estão aprovados e implementados, com valores em `balance/synergies/`.

## Conceitos da J2

| Conceito | Definição de trabalho | Exemplo |
| --- | --- | --- |
| Sinergia | Efeito coletivo que a composição aliada habilita ao satisfazer uma condição. Cada regra define quais espécies contam, quem recebe o efeito e quando ele começa ou termina. | Duas espécies Guerreiras podem habilitar um benefício de combate para integrantes da classe. |
| Classe | Função da criatura em combate, expressa pelo seu comportamento, ataque ou habilidade. A classe orienta como a peça contribui para a formação. | Guerreiro identifica um papel ofensivo na proposta inicial. |
| Raça | Origem ou natureza compartilhada por espécies. Ela pode se traduzir em uma resposta mecânica comum, como resistência ou vitalidade. | Humano é a identidade de raça associada ao efeito de vida em estudo. |
| Facção | Vínculo de pertencimento a um grupo do mundo, como uma ordem ou aliança que pode reunir espécies de raças e classes diferentes. | Uma ordem da torre pode reunir combatentes e conjuradores. A categoria fica para uma etapa futura. |

**Espécie** é a identidade da peça usada na contagem. Duas cópias da mesma espécie contam como uma, inclusive quando têm marcas ou aparências diferentes. O Recruta da Torre é um conceito de espécie Humana e Guerreira, sem facção definida. Para ativar cada característica, a formação precisa de outra espécie que compartilhe a característica correspondente.

## O que a mecânica acrescenta ao jogo

A sinergia dá ao jogador um motivo para avaliar o conjunto da formação a cada oferta. Com mana e casas limitadas, comprar uma segunda espécie compatível pode reforçar uma estratégia de combate, enquanto uma cópia pode preencher uma necessidade imediata ou preservar uma posição importante. Durante o combate, a perda de uma espécie pode ameaçar o benefício coletivo. Na subida, o HP preservado e as cópias que restam no baralho influenciam quais composições continuam viáveis.

O primeiro recorte deve mostrar uma escolha de recrutamento compreensível e uma diferença perceptível em combate. Comparar uma equipe com duas espécies compatíveis, uma com duas cópias e uma composição alternativa sob as mesmas condições. As oito casas aliadas seguem sendo um recurso disputado, e a linha de frente continua relevante para proteger a formação. O efeito precisa ser legível na preparação e após baixas quando a regra aprovada mudar naquela fase.

## Referência e direção

A decisão atual do Product Owner substitui a coexistência registrada na [#53](https://github.com/thiagopabreu/fable-tower/issues/53). A expedição usa **duas espécies distintas de aliados vivos com o mesmo traço**, independentemente da distância. Cópias contam uma vez. Quando cai o último aliado vivo de uma espécie, ela deixa de contar. O bônus antigo de **+25% de ataque por proximidade** foi retirado. A HUD mostra contagem e limiar, e o efeito do primeiro traço jogável depende de aprovação.

## Efeitos iniciais em discussão

| Característica | Direção proposta | Questões antes da implementação |
| --- | --- | --- |
| Guerreiro, classe | **+ataque básico e +dano de habilidade somente para Guerreiros.** | Definir valores, ordem de cálculo e se habilidades que escalam com ataque recebem os dois bônus. É necessário evitar aumento duplo acidental: uma fórmula que primeiro aumenta o ataque e depois multiplica o dano derivado dele pode intensificar a habilidade duas vezes. Usar dano de habilidade independente, ou uma regra explícita de cálculo, são alternativas para teste. |
| Humano, raça | **Aprovado (decisão 023):** **+30 de vida máxima** para cada aliado Humano vivo quando o combate começa com duas ou mais espécies Humanas distintas. Não há escudo temporário. | Regra implementada: o bônus é fixado no início do combate e dura até o resultado. Ele aumenta só a vida máxima, sem curar. No fim do combate, o bônus é removido e a vida atual é limitada à vida máxima base, por isso não há cura repetida por alternância. O valor está em [`balance/synergies/race/human.tres`](../../balance/synergies/race/human.tres). Pendente: testar a interação com a marca Vital e a defesa da linha de frente. |

## Próximas sinergias em concepção

**Direção do Game Director — conceitos escolhidos para desenvolvimento.** Os efeitos abaixo são conceitos de design em avaliação, não regras implementadas. Todos usam o limiar vigente de duas espécies aliadas distintas com o mesmo traço. Os intervalos e percentuais indicados por `X` aguardam definição e balanceamento.

| Característica | Direção escolhida | Regras que ainda precisam de definição |
| --- | --- | --- |
| Guardião, classe | Enquanto a sinergia estiver ativa, Guardiões protegem aliados redirecionando para si parte de ataques normais recebidos por aliados próximos. | Definir alcance, quais aliados podem ser protegidos, parcela redirecionada, resolução conjunta com a redução da linha de frente e se a proteção continua após a sinergia desativar. O dano recebido pelo Guardião pode reduzir a vida levada ao próximo andar. |
| Curandeiro, classe | Curandeiros restauram vida de aliados durante o combate. | Definir gatilho e frequência, escolha do aliado ferido, limite pela vida máxima e comportamento se a sinergia desativar. A vida restaurada permanece relevante entre andares. |
| Caçador, classe | **Aprovado (decisões 024 a 044):** regra completa na seção [Caçador (classe): regra aprovada](#caçador-classe-regra-aprovada). | Valores das espécies de teste em validação. Nenhum efeito implementado. |
| Caçador, classe | **Aprovado (decisões 024 a 036):** regra completa na seção [Caçador (classe): regra aprovada](#caçador-classe-regra-aprovada). | Valores das espécies de teste em validação. Nenhum efeito implementado. |
| Goblin, raça | Cada Goblin começa o combate com a esquiva disponível enquanto a sinergia estiver ativa. Se não sofrer dano durante `X` segundos, continua com a esquiva disponível, sem acumular cargas. Ao evitar um ataque, perde a esquiva até o cooldown terminar. | Definir como a esquiva interage com dano em área e ataques especiais e se o cooldown continua correndo caso a sinergia deixe de estar ativa. A evasão preserva vida que poderia seguir para o próximo andar. |
| Orc, raça | Quando um Orc morre durante a rodada, uma fração `X%` de cada um de seus atributos é transferida ao Orc aliado vivo com maiores status. A herança pode permanecer na expedição atual, mas não passa a runs futuras. | Definir o conjunto de atributos transferíveis, como comparar status para identificar o Orc mais forte, como combinar cada atributo incluindo vida atual e máxima, e se heranças recebidas podem ser transmitidas em outra baixa. Sem outro Orc vivo, não há beneficiário. |

### Caçador (classe): regra aprovada

**Status:** regra `APPROVED` pelo Game Director em 2026-12-10 (decisões 024 a 036 em [design-decisions.md](design-decisions.md)). Não implementado. Os valores das espécies de teste estão nas fichas de [Arqueiro da Torre](creature-concepts/arqueiro-da-torre.md) e [Rastreador da Torre](creature-concepts/rastreador-da-torre.md).

1. **Limiar.** Duas espécies distintas da classe Caçador vivas no início do combate. Cópias contam uma vez. Não há tiers adicionais por enquanto.
2. **Temporizador.** Cada Caçador ativo tem temporizador próprio de 6 s, iniciado no começo do combate. O temporizador reinicia quando o disparo é resolvido.
3. **Disparo.** Ao completar 6 s, o Caçador fica com um disparo pendente, no máximo um. O disparo substitui o próximo ataque básico: resolve-se no primeiro instante em que o Caçador iniciaria um ataque básico e existe alvo elegível. Não adiciona ataque; a cadência do Caçador não muda.
4. **Sem alvo.** Se não houver alvo elegível, o disparo pendente espera até existir um. Não há acúmulo de disparos.
5. **Alvo elegível.** Inimigo vivo a até alcance básico + 2,0 células da posição atual do Caçador (3,5 com básico 1,5; 4,0 no Arqueiro da Torre, decisão 038). O Caçador dispara sem se mover (decisão 039). Pode estar fora do alcance básico. O alvo é o de menor vida máxima; em empate, o de menor vida atual.
5. **Alvo elegível.** Inimigo vivo a até 3,5 células da posição atual do Caçador (alcance básico de 1,5 + 2,0). Pode estar fora do alcance básico. O alvo é o de menor vida máxima; em empate, o de menor vida atual.
6. **Dano.** 175% do Ataque do Caçador.
7. **Pré-aviso.** Ao escolher o alvo, aparece uma mira sobre ele que começa grande e encolhe até o tamanho mínimo no instante em que o projétil acerta. Duração de 300 ms. O dano ocorre no impacto. É a única exceção à decisão 021, válida só para este disparo.
8. **Alvo perdido.** Se o alvo morrer ou sair do alcance antes do impacto, o disparo se dissipa sem dano.
9. **Mesmo alvo.** Dois Caçadores podem atingir o mesmo alvo.
10. **Morte do Caçador.** Cancela apenas o disparo pendente dele, sem dano.
11. **Contagem.** A ativação é fixada no início do combate e só é atualizada no próximo combate (decisão 034, válida para todas as sinergias).

**Pendências:** empate residual (mesma vida máxima e mesma vida atual) sem critério definido; validar em playtest a leitura do alvo por menor vida máxima e o alcance ampliado, que torna a posição do Caçador pouco relevante para o disparo; confirmar com o Animator a legibilidade da mira de 300 ms.
**Pendências:** empate residual (mesma vida máxima e mesma vida atual) sem critério definido; validar em playtest a leitura do alvo por menor vida máxima e o alcance de 3,5, que torna a posição do Caçador pouco relevante para o disparo; confirmar com o Animator a legibilidade da mira de 300 ms.

**Decisões pendentes.** Para Guardião e Curandeiro, o Game Director selecionou a direção geral, enquanto gatilhos, alvos e valores permanecem em aberto. Para Caçador, as regras estão aprovadas na seção [Caçador (classe): regra aprovada](#caçador-classe-regra-aprovada). Para Goblin, estão definidos o estado inicial de esquiva e a recuperação sem acumular cargas após o cooldown. Para Orc, estão definidos a transferência de uma fração de todos os atributos ao Orc vivo com maiores status e o limite à run atual. Os valores `X`, o percentual `X%` e as semânticas operacionais listadas na tabela ainda requerem definição. Nenhum efeito está implementado.

**Riscos para avaliar.** A proteção do Guardião pode acumular com a defesa da linha de frente. A cura pode prolongar combates e aumentar vida persistente. Ataques extras de Caçadores podem concentrar eliminações ou atingir alvos cuja vida máxima seja baixa, mas que não estejam no alcance normal. Evasões Goblin precisam de sinal legível, e o cooldown deve impedir esquiva contínua após ataques sucessivos. Heranças Orc podem criar crescimento em cascata, mudar a vida máxima e atual do herdeiro e tornar vantajoso perder uma unidade.

**Primeira comparação.** Em encontros equivalentes, comparar duas espécies distintas, duplicatas da mesma espécie e uma composição sem a sinergia. Registrar decisões de recrutamento, ataques redirecionados ou evitados, cura, heranças, duração, baixas e vida restante ao avançar. Para Orc, observar também a rodada seguinte se atributos puderem persistir. Os casos de teste e valores experimentais devem ser definidos após fechar os alvos, gatilhos e persistência.

Outras características podem atingir **só seus portadores ou todo o time**. Antes de adicionar efeitos de equipe, definir destinatários e intensidade para que uma peça isolada não se torne escolha obrigatória apenas por conceder um benefício global.

## Patamares e limites do tabuleiro

O limiar inicial de **duas espécies distintas** segue o direcionamento do Game Director. Patamares adicionais **2/4/6**, inspirados em TFT, são uma **questão para discussão**, não uma decisão. O tabuleiro atual oferece **oito casas aliadas**; seis espécies distintas da mesma característica ocupariam seis delas e exigiriam elenco e ofertas capazes de formar essa composição. Comparar um único patamar com patamares adicionais apenas quando a variedade real de espécies na run permitir. [Tabuleiro e elenco](game-design-document.md#board-and-formation)

## Facções e eventos futuros

Facções permanecem adiadas. Aura, campo ou evento são alternativas futuras para dar a elas uma identidade diferente de classe e raça. A ativação por espécies distintas poderia ser global, enquanto uma aura ou campo define a área atingida; isso requer decisão específica. Um efeito provocado por evento precisa de limites claros para não acionar a si mesmo ou se propagar repetidamente por outros eventos. A semântica e os destinatários de facções serão definidos só após existirem vínculos temáticos suficientes entre criaturas.

## Critérios para uma variante de teste

- Duas cópias de uma espécie, sem outra espécie da mesma característica, não a ativam; duas espécies distintas vivas a ativam independentemente da distância.
- A interface informa contagem, efeito e beneficiários durante a preparação e, quando relevante, após uma baixa.
- Os cálculos de ataque e habilidade não aplicam bônus duplicados sem decisão explícita.
- A aplicação de HP Humano não cria cura repetida nem um resultado indefinido quando o vínculo se perde ou sobreviventes avançam ao próximo andar.
- Comparar decisões de recrutamento, duração do combate, baixas e HP retido em cenários com ofertas, inimigos e marcas fixos.

## Decisões pendentes do Game Director

1. ~~Quando a contagem de aliados vivos é atualizada e quando um efeito pode começar ou terminar?~~ Resolvida pela decisão 034: a contagem é fixada no início do combate e atualizada somente no próximo combate.
2. Cópias recebem os efeitos ativados por outras espécies, embora não aumentem a contagem?
3. Quais efeitos atingem portadores e quais atingem todo o time?
4. Qual fórmula separa ataque básico de dano de habilidade, e quais são os valores de Guerreiro?
5. ~~Como o HP real de Humano altera vida máxima, vida atual e vida persistente entre andares? O exemplo de +30 é adequado?~~ Resolvida pela decisão 023: +30 de vida máxima durante o combate, sem cura, com a vida atual limitada à base ao término.
6. O elenco e as oito casas justificam patamares além de duas espécies?
7. Quando houver facções, sua identidade será aura, campo, evento ou outra abordagem, e quais limites impedem propagação repetida?
