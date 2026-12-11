# Fable Tower — Documento de Game Design

> **Documento oficial de Game Design.** Este documento define a direção de design aprovada e as regras atuais do jogo. Ele distingue a aprovação de design do estado de implementação. Quando uma regra é marcada como comportamento do protótipo, isso descreve uma versão específica e não aprova, por si só, uma direção futura de design. Consulte [Padrões do GDD](gdd-standards.md) ao manter este documento.

## 1. Visão geral do jogo

### Conceito e identidade

Fable Tower é um jogo de estratégia e fantasia para um jogador, em um tabuleiro isométrico. O jogador monta um exército e um deck durante uma expedição pela torre. As criaturas combatem automaticamente; o jogador prepara a formação e deverá intervir durante o combate usando magias. Sobreviventes, baixas, recursos e opções de cartas conectam um andar ao seguinte.

**Direção aprovada.** O projeto combina combate automático, expedições roguelike, construção de deck e intervenção em tempo real. Teamfight Tactics é uma referência para composição, posicionamento, sinergias e batalhas automatizadas; Slay the Spire é uma referência para a evolução do deck durante uma partida, escolhas de recursos, recompensas e variedade de builds. São inspirações, não regras a copiar.

| Campo | Definição atual |
|---|---|
| Gênero | Estratégia de fantasia; elementos de auto-battler, expedição roguelike e construção de deck. |
| Plataforma | PC; o protótipo foi projetado para desktop e prioriza o mouse. Outras plataformas e esquemas de controle estão indefinidos. |
| Público | Ainda não especificado. |
| Ambientação | Uma torre misteriosa, com atmosfera de fábula, à noite; um elevador ascendente conecta os andares. |
| Escopo do protótipo | Uma expedição por partida, dez andares e o Bell Guardian no andar 10. Este é o formato do protótipo, não o escopo final aprovado da torre. |
| Direção diferenciadora | Uma formação persistente e seus sobreviventes conectam o combate automatizado, as escolhas de cartas e as decisões sobre recursos durante a subida da torre; a intervenção planejada com magias acrescenta agência momento a momento. |

### Estado e autoridade

Use os significados dos estados de design definidos uma única vez em [Padrões do GDD](gdd-standards.md#estados-e-evidências). Registre a implementação separadamente como **Implementado**, **Não implementado** ou **Desconhecido**, vinculada a uma versão ou evidência quando conhecida. Uma implementação jogável não é automaticamente uma decisão de design aprovada. O Game Director tem autoridade final sobre a direção, a identidade e o escopo do design.

### Fonte única de verdade e escopo

Este GDD é a fonte oficial para a visão do jogo, a experiência do jogador, as regras, as mecânicas e os sistemas do jogo. Documentos auxiliares podem manter evidências detalhadas, procedimentos de playtest, fichas conceituais ou histórico de decisões; eles não substituem uma regra registrada aqui. Em caso de conflito, preserve a fonte divergente e registre a questão para o Game Director, em vez de escolher uma regra silenciosamente.

<a id="implementation-and-tuning-reference"></a>

### Referência de implementação e ajuste

 A revisão `908937a` é a referência histórica do protótipo jogável, não a autoridade atual de design. A revisão `c7249ae` adicionou a exibição da composição de espécies da expedição. A revisão `0f78cf4` substituiu o bônus histórico de ataque por proximidade pela contagem de espécies distintas vivas na composição e removeu o antigo bônus de proximidade de +25%. Essa revisão exibe a contagem e o limiar da composição, mas não aplica bônus de características de raça/classe. A revisão `a35decb` adicionou o estado explícito **Formation full** para invocações que o jogador pode pagar. A revisão `94cc63c` registra integrações posteriores do protótipo, incluindo validação da velocidade de movimento e limite de tempo de combate. Consulte a [referência de mecânicas por versão](mechanics.md) e o [histórico de decisões de design](design-decisions.md); esses registros auxiliares não transformam uma proposta não aprovada em regra.

**Divergência conhecida entre fontes:** [Visão do Produto](../project-management/product-vision.md) ainda resume a sinergia como baseada em proximidade. Esse resumo conflita com a direção posterior aprovada, baseada em espécies distintas, registrada aqui e em [Sistema de Sinergias](synergy-system.md). Este GDD registra a regra atual de Game Design; o responsável pelo documento deve reconciliar a divergência sem alterar a decisão aprovada subjacente.

## 2. Pilares de Game Design

**Pilares aprovados:**

1. **Monte um exército.** Recrute e posicione criaturas de acordo com funções, habilidades, sinergias e a composição inimiga. A formação inicial deve importar durante toda a luta.
2. **Construa um deck durante a expedição.** Permita que as opções de cartas evoluam durante a partida para que as expedições comportem estratégias diferentes.
3. **Intervenha durante o combate automático.** As magias planejadas em tempo real devem permitir que o jogador responda a ameaças ou aproveite aberturas, com tempo suficiente para ler a situação e escolher.
4. **Encontre peças complementares.** Personagens, cartas, habilidades, raças, classes e facções devem permitir várias composições viáveis à medida que suas regras forem definidas.
5. **Gerencie o risco entre os andares.** Decisões de preparação e combate podem afetar a formação e os recursos disponíveis para encontros posteriores.

Esses pilares orientam o trabalho de design, mas não autorizam mudanças unilaterais em regras aprovadas. A identidade acordada combina combate automático de criaturas, preparação do jogador e intervenção planejada com magias. Os limites de escopo que ainda exigem decisões de produto incluem suporte final a plataformas, extensão total da torre, progressão permanente e chefe final além do protótipo. Ainda não foi aprovada uma lista separada de experiências que o jogo deve evitar; não a infira das referências de gênero.

## 3. Experiência do jogador

### Fantasia e sensações

O jogador lidera um grupo de aliados pela subida de uma torre misteriosa, fazendo preparativos táticos e observando suas consequências. As experiências desejadas documentadas até agora são antecipação estratégica, vínculo com uma formação em evolução, tensão legível durante o combate automático e decisões significativas sobre recursos e sobrevivência entre andares.

### Motivação, agência e aprendizado

O jogador é motivado a aprimorar a formação e o deck, descobrir peças complementares, adaptar-se às ameaças e levar sobreviventes adiante. A agência vem do recrutamento, posicionamento, gestão da mão e do deck e da escolha de rota: o mapa completo da run fica visível desde o início, com nós alcançáveis e caminhos futuros. A rota escolhida determina as paradas de recompensa, mas não remove combates. A direção aprovada do mapa ainda não foi implementada. O momento de uso e a seleção de alvos das magias também são direções aprovadas ainda não verificadas como jogáveis.

O protótipo apresenta uma etapa de preparação antes do combate, mas ainda não foram definidos um tutorial formal, uma sequência de integração, a dificuldade de aprendizado, o público-alvo ou as necessidades de acessibilidade. A complexidade deve surgir da interação entre sistemas compreensíveis; nenhuma curva de aprendizado específica foi aprovada.

## 4. Ciclo de gameplay

### Ciclo principal

Consultar o mapa e avaliar o próximo encontro, os sobreviventes e os recursos → recrutar ou reorganizar aliados e considerar a composição → confirmar a formação → resolver o combate automático usando as intervenções disponíveis conforme definidas → resolver o resultado e as consequências das baixas → após uma vitória nos andares 1–9, escolher e resolver um nó alcançável no mapa → subir e preparar-se para o próximo andar. Todos os combates continuam obrigatórios.

### Ciclos secundário e meta

- **Durante um andar:** analisar as ofertas e a situação dos inimigos, tomar decisões de formação e recursos, observar o combate e aprender com o resultado.
- **Durante uma expedição:** sobreviventes mantêm a vida (as marcas foram removidas, decisão 067); a baixa de um aliado não remove cartas do deck (decisão 071); recompensas e descobertas alteram opções posteriores. Essas regras do protótipo são descritas nos capítulos 6, 9 e 10.
- **Entre expedições:** nenhum sistema de progressão permanente foi aprovado. Registros persistentes ou desbloqueios continuam sendo decisões de produto.

### Fluxo de fases do protótipo

| Fase | Comportamento atual do protótipo |
|---|---|
| Preparação | Inspecionar criaturas e ofertas, invocar cartas de criatura, usar Runas e organizar aliados (sem nova rolagem, decisão 066); a mão de 7 cartas é reposta após cada ação (decisão 064). Iniciar a batalha confirma a formação. |
| Combate | As criaturas lutam automaticamente; o jogador pode inspecionar criaturas vivas. O protótipo atual não implementa o sistema de magias planejado. |
| Recompensa e mapa | O protótipo atual gera um único nó por andar, sorteado por seed. Direção aprovada (decisões 062 e 090, ainda não implementada): mapa inteiro visível, com escolha de rota entre nós Baú, Mercador e Mana bônus após vitórias dos andares 1–9; ver seção 6.9. |
| Subida | Uma sequência do elevador avança um andar. Ao chegar, recompensa e renda são aplicadas, sobreviventes retornam às células designadas e o próximo encontro e a mão são criados. |
| Vitória | No protótipo de dez andares, derrotar o Bell Guardian no andar 10 enquanto ao menos um aliado sobrevive. |
| Derrota | Perder todos os aliados encerra a partida; essa condição tem precedência se ambos os lados ficarem sem sobreviventes. |
| Empate | Na alteração posterior registrada do protótipo, se ainda houver unidades vivas em ambos os lados após 3.600 ticks de simulação, exibir o resultado de empate com opções de reinício e sem recompensa ou subida. |

A animação de subida do protótipo dura 2,2 segundos. Trate essa duração como detalhe de uma versão, não como meta final de ritmo.

## 5. Mecânicas fundamentais

### Ações na preparação

O jogador pode inspecionar ofertas e criaturas, invocar uma carta de criatura acessível em uma célula aliada livre, arrastar aliados vivos entre células aliadas e iniciar a batalha. Soltar sobre uma célula aliada ocupada troca as unidades; uma soltura inválida não altera a formação. O protótipo documentado não especifica remoção voluntária de cartas do deck nem ações de melhoria.

### Tabuleiro e posicionamento

<a id="board-and-formation"></a>

O tabuleiro do protótipo tem 4 × 4 células. As linhas 0–1 são a área inicial inimiga; as linhas 2–3 oferecem oito células de formação aliadas, sendo a linha 2 a linha de frente. Ambos os lados podem atravessar o tabuleiro inteiro durante o combate. Uma invocação usa a primeira célula aliada livre, verificando primeiro a linha de frente e depois a retaguarda, da esquerda para a direita em cada linha.

A célula designada a um aliado (sua **célula de origem**) determina a proteção da linha de frente durante toda a batalha e para onde ele retorna no próximo andar. Sua posição atual em combate é independente e afeta o movimento, o alcance de ataque e a distância até os alvos.

**Intenção de design: aprovada.** Espaço, cobertura de funções, posicionamento em relação a aliados e inimigos e proteção de sobreviventes orientam o recrutamento. Um sobrevivente pode manter ocupada uma célula valiosa; uma baixa libera a célula e pode enfraquecer a composição ou as futuras opções de recrutamento.

### Recursos e restrições de ação

Invocar exige uma oferta disponível, mana suficiente e uma célula aliada vazia. Uma compra inválida não altera a mana, a mão nem a formação. Não há nova rolagem nem troca de cartas (decisão 066, aprovada; ainda não aplicada no código). Na alteração posterior registrada do protótipo, uma invocação acessível sem célula aliada livre tem o estado explícito **Formation full**. Os valores padrão detalhados estão no capítulo 10.

## 6. Sistemas de jogo

Este capítulo centraliza as regras de design dos sistemas. Procedimentos detalhados de validação e histórico de design permanecem nos documentos auxiliares vinculados.

### 6.1 Sistema de expedição

Uma expedição consiste em encontros sucessivos por andar. No protótipo jogável, uma nova partida começa no andar 1 com 2 de mana. A configuração histórica (Bastion posicionado e conjunto com Bastion, Salamander e Moon Wolf) foi substituída: a decisão 012 removeu esses aliados, e a decisão 013 previa o Recruta da Torre e o Mago de Fogo já posicionados, e foi substituída como regra final pela decisão 072. **Aprovado (decisão 072, 2026-12-11):** as criaturas iniciais ficam fora do deck e a criatura inicial é sorteada por RNG com a seed da run, em fluxo próprio e com seed estável. **Aprovado (decisão 079):** a abertura tem 1 criatura inicial sorteada pela seed (fluxo próprio) entre as 3 espécies atuais (Recruta, Arqueiro, Mago de Fogo), fora do deck. **Aprovado (decisão 081):** seeds antigas deixam de reproduzir, com RNG próprio por fluxos derivados; ver ADRs propostos em `docs/architecture/decisions`. **Valor de teste vigente (decisão 063):** a build de playtest começa só com o Arqueiro da Torre, até a implementação; consulte [Balanceamento](balacing.md). A partida termina em vitória, derrota ou, conforme a alteração posterior registrada, empate, como especificado no capítulo 4. A configuração inicial e a duração total além deste protótipo continuam sujeitas à direção de produto.

**Aprovado (decisão 057, 2026-12-11):** os sorteios usam fluxos aleatórios separados por subsistema. O Game Director exige seeds estáveis: a mesma seed com as mesmas ações produz os mesmos resultados. A forma técnica cabe ao Architect.

**Aprovado (decisão 062, 2026-12-11):** cada andar de 1 a 9 tem um nó sorteado por seed entre Baú, Mercador e Mana bônus. Somente o Baú (sem armadilha por ora) é fonte de descoberta de espécies; o Mercador não vende espécies (seção 6.9).

### 6.2 Sistema de construção de tabuleiro

O protótipo usa o tabuleiro 4 × 4 e as oito células aliadas descritas no capítulo 5. A preparação define a célula de origem de cada aliado. O movimento durante o combate é permitido por todo o tabuleiro, enquanto a célula de origem preserva a regra de defensor da linha de frente e o posicionamento no próximo andar. Outras arenas, tamanhos de tabuleiro e regras de terreno ainda não foram definidos.

### 6.3 Sistema de invocação de criaturas

**Direção aprovada (decisões 064 a 067, 2026-12-11):** a mão tem sempre 7 cartas (criaturas e Runas) retiradas de uma pilha de compra, com uma pilha de descarte (seção 6.6); isso substitui a mão de 3 ofertas descrita a seguir. Não há marcas nem nova rolagem. O texto abaixo é o comportamento histórico do protótipo, ainda não alterado no código. **Aprovado (decisão 071):** a baixa não remove cópia do deck.

As ofertas de invocação vêm de um conjunto reutilizável de cópias de espécies. A mão de ofertas contém até três cartas retiradas de uma cópia embaralhada desse conjunto. As cópias podem fazer uma mesma espécie aparecer repetidamente na mão. Uma oferta invocada é consumida, mas a cópia correspondente do deck continua disponível para retiradas posteriores. No histórico do protótipo, uma baixa removia do conjunto uma cópia da espécie; essa regra foi substituída (decisão 071, a baixa não remove cópia) e ainda não foi alterada no código. As marcas pertencem ao comportamento histórico e foram removidas (decisão 067).

### 6.4 Sistema de composição

A composição é moldada pelas oito células aliadas, espécies disponíveis, funções, posicionamento na célula de origem, sobrevivência e características compartilhadas. Raça descreve origem ou natureza; classe descreve especialização ou função de combate; facção descreve vínculo com um grupo ou entidade. Uma criatura pode pertencer às três dimensões. Para o limiar de sinergia aprovado, conta-se a identidade da espécie, não o número de cópias ou variações cosméticas.

### 6.5 Sistema de sinergias

**Direção aprovada:** duas espécies aliadas distintas e vivas com a mesma característica de raça ou classe satisfazem o limiar inicial em qualquer ponto do tabuleiro; a distância não afeta a contagem, e cópias de uma espécie contam uma única vez. A contagem de espécies distintas é atualizada após baixas. A revisão `0f78cf4` exibe a contagem e o limiar no HUD, mas não aplica bônus de raça/classe. A atualização dos efeitos após baixas e demais detalhes do sistema futuro ainda estão em aberto. O antigo bônus genérico de ataque por proximidade foi descontinuado; o primeiro efeito de característica jogável ainda aguarda aprovação.

**Aprovado (direção conceitual); Em avaliação (detalhes); Não implementado:**

- **Guardião (Guardian, classe):** enquanto sua sinergia estiver ativa, um Guardian protege aliados próximos redirecionando parte dos ataques normais recebidos por eles. Alcance, parcela redirecionada, regras de destinatário, interação com a defesa da linha de frente e comportamento após a desativação continuam indefinidos.
- **Curandeiro (Healer, classe):** Healers restauram a vida de aliados durante o combate. Gatilho, frequência, seleção de alvo, limite de vida e comportamento após a desativação continuam indefinidos.
- **Caçador (classe; Hunter):** regra aprovada (decisões 024 a 044). A cada 6 s de combate, cada Caçador ativo substitui seu próximo ataque básico por um disparo de 175% do Ataque contra o inimigo vivo de menor vida máxima a até alcance básico + 2,0 células. A cadência não muda. Detalhes em [Sistema de sinergias](synergy-system.md#caçador-classe-regra-aprovada).
- **Goblin (raça):** cada Goblin começa o combate com uma esquiva disponível enquanto a sinergia estiver ativa. Se não receber dano por `X` segundos, a esquiva permanece disponível sem acumular cargas. Esquivar de um ataque a consome até o fim da recarga. O comportamento contra ataques em área/especiais e da recarga após a perda da sinergia continua indefinido.
- **Orc (raça):** quando um Orc morre durante uma rodada, uma fração `X%` de cada atributo é transferida ao Orc aliado vivo com os maiores atributos. A herança se limita à expedição atual. O escopo dos atributos, comparação de destinatários, tratamento da vida atual/máxima e encadeamento de herança continuam indefinidos.

**Aprovado:** a sinergia da raça Human concede **+30 de vida máxima** aos aliados Humanos vivos durante o combate, sem cura. O bônus é removido no fim do combate e a vida atual é limitada à base (decisão 023). A sinergia da classe Warrior multiplica o Ataque por ×1,15 e a da classe Mage multiplica o Poder por ×1,25 (decisão 010). Os valores ficam em `balance/synergies/`. O [Sistema de Sinergias](synergy-system.md) detalhado é a fonte das demais hipóteses. Mecânicas de facção estão adiadas; limiares maiores, como 2/4/6, são candidatos a discussão, não regras.

Entre as decisões em aberto estão se os efeitos são atualizados imediatamente após baixas, quem recebe um efeito, se cópias recebem efeitos, se características podem se acumular, como mudanças de HP de Human se aplicam e persistem e como distinguir um eventual efeito de facção. Cenários em papel e modelos numéricos são apenas propostas; consulte os arquivos J2 vinculados no capítulo 19 e o [histórico de decisões](design-decisions.md).

### 6.6 Sistema de construção de deck

**Aprovado (decisão 064, 2026-12-11):** o deck usa uma pilha de compra e uma pilha de descarte. Quando a pilha de compra acaba, o descarte é reembaralhado, somente na preparação e nunca no meio do combate. A mão tem sempre 7 cartas (criaturas e Runas), repostas após cada ação de preparação e ao fim do combate. A criatura invocada vai ao descarte e a carta é considerada usada; um baú acrescenta uma carta ao descarte. **Aprovado (decisão 071):** a baixa de uma criatura não altera o deck; a carta já está no descarte e volta no reembaralhamento normal. **Aprovado (decisão 072):** a criatura inicial no tabuleiro fica fora do deck. O deck inicial tem 15 cartas (hipótese; hipótese anterior de 10): as 6 Runas mais criaturas, com a composição de criaturas a definir. **Em aberto:** o que a mão contém quando compra e descarte somam menos de 7 cartas. Os números 7 e 15 são hipóteses a simular. As Runas são etéreas (decisão 065) e podem ser usadas em combate e na preparação (decisão 073).

O texto a seguir descreve o histórico e as alternativas anteriores. O protótipo usa atualmente um conjunto reutilizável de cópias para invocação e adiciona uma espécie descobrível após uma recompensa de descoberta. Continuam em aberto: composição do conjunto inicial, remoção voluntária, melhorias e raridade.

Os modelos candidatos de deck incluem um conjunto unificado, decks separados de invocação e magia ou uma coleção compartilhada com seleções específicas por fase. São alternativas, não decisões aprovadas. A exploração atual de magias propõe um deck separado de magias, mas isso não foi aprovado. A perda de cópias de invocação causada por baixas era a referência do protótipo e foi substituída (decisão 071): a baixa não remove cópia. O custo persistente de uma baixa fica concentrado na formação e na vida dos sobreviventes.

As compensações entre eles continuam relevantes para a decisão: um conjunto unificado torna a proporção entre invocações e magias uma escolha explícita de deck, mas pode deixar uma fase sem cartas utilizáveis; conjuntos separados tornam o acesso previsível e isolam a base de invocação, mas acrescentam gerenciamento e exigem recompensas vinculadas; uma coleção compartilhada com seleções por fase protege o acesso, mas acrescenta regras de seleção/alocação e pode suavizar o custo da especialização. A estrutura do conjunto inicial, incluindo as cópias iniciais pretendidas e se a criatura posicionada no início está representada nesse conjunto, ainda exige uma decisão além da configuração conhecida do protótipo.

### 6.7 Sistema de cartas de magia

**Aprovado (conceito):** as magias foram concebidas como intervenções em tempo real durante o combate automático. A formação continua sendo a principal fonte de poder de combate sustentado. As categorias conceituais de cartas são:

- **Global:** não depende da presença de um personagem específico; ainda pode ter requisitos de recurso, alvo ou momento.
- **Condicional:** a elegibilidade depende da composição, sinergia, recursos ou estado da batalha.
- **Vinculada a personagem:** depende de um personagem específico e pode ter outro requisito de ativação.
- **Invocação:** adiciona um personagem à formação.

Os rótulos das categorias podem se sobrepor; área de efeito é uma propriedade separada. As regras para combinações de elegibilidade, seleção de alvos, custos, momento de uso, cancelamento, alvos inválidos, conjurações já confirmadas e reembolsos continuam em aberto. **Aprovado (Alternativa A, decisões 053 e 054, 2026-12-11):** o grimório tem 6 cartas de magia universais (proposta do designer aprovada para simulação, todos os valores são hipóteses: Centelha x2, 12 de dano direto, custo 1; Brasa x1, 24 de dano direto, custo 2; Égide x2, escudo de 15 por 6 s, custo 1; Maré x1, inimigo a 70% da velocidade de movimento e de ataque por 4 s, custo 2). Como a Runa usada é consumida, as 6 Runas do grimório inicial são o total finito. As cartas de magia vêm junto com as cartas de criatura nas ofertas e na mão da preparação (a mesma mão de cartas); não há draft separado. As cartas não exigem recurso novo. **Aprovado (decisão 065):** as Runas são etéreas: ao serem usadas, são removidas do deck pelo resto da expedição, sem voltar no reembaralhamento nem no combate seguinte; portanto são finitas e dependem de reposição, cuja fonte (baús, Mercador ou eventos) está **em aberto**. Cancelar a mira antes de confirmar não gasta nada. **Aprovado (decisão 076):** uma Runa conjurada sem nenhum alvo válido gasta a mana e a carta é perdida; **A CONFIRMAR:** a distinção entre "cancelar a mira" (sem custo) e "conjurar sem nenhum alvo válido existente" (gasta). **Aprovado (decisão 073):** as Runas podem ser usadas em combate e na preparação. **Aprovado (decisão 074):** os efeitos das Runas acumulam e não renovam (escudos e lentidões empilham); há risco de equilíbrio ao empilhar Égide e Maré, e os tetos de lentidão e de escudo foram definidos como hipóteses a simular (decisões 085 e 086). **Aprovado (decisão 075):** a lentidão (Maré) também afeta o ataque em andamento.

**Efeitos das Runas, tetos e feedback (decisões 082 a 089, 2026-12-11; todo número é hipótese a simular):**

- **Escudo (082, 083):** absorve todo o dano que atinge o alvo, inclusive o dano direto das Runas; Égide só tem aliados como alvo. O dano direto de Runa ignora a redução de 15% da linha de frente (não é "ataque normal"), e o escudo absorve o dano depois dessa redução.
- **Teto de lentidão (085):** fator efetivo mínimo de 0,5, aplicado ao produto das lentidões; sem limite de instâncias; duração fixa por instância, sem renovação. Ainda não implementado (hoje sem teto).
- **Teto de escudo (086):** no máximo 2 escudos simultâneos e 30 de escudo total por alvo. Passar do teto bloqueia a conjuração sem gastar mana nem carta (como a cura em alvo cheio, decisão 080). O indicador "no teto" é obrigatório na barra do alvo e na prévia da carta. Ainda não implementado.
- **Lentidão e projéteis (084, 087, 088):** projéteis já lançados não mudam de velocidade com a lentidão. O disparo do Caçador libera o projétil ao fim da mira, como a habilidade do Mago; a lentidão atrasa o dano, e sem lentidão o impacto ocorre no mesmo instante de hoje; o voo é apresentação. Ainda não implementado: hoje o dano é congelado em t0 (item para o Developer). Criatura morta não recebe novos efeitos, e a lentidão aplicada antes da morte continua no ataque póstumo.
- **Feedback (089):** um golpe totalmente absorvido pelo escudo conta como acerto para a apresentação (flash e impacto, com feedback de absorção distinto), não como dissipado. A interface não usa DamageVersion para decidir o acerto. A câmera lenta durante a mira é uma **pausa de decisão**: a simulação não avança enquanto o jogador mira, o que é apresentação e não regra de tempo. A desaceleração de inimigo como carta é uma regra separada e continua em aberto. **Aprovado (decisão 056):** o nome das cartas é "Runas", para não colidir com o tipo de criatura "Magia". **Aprovado (decisão 055):** a mão tem sempre 7 cartas (hipótese a simular, seção 6.6). Substitui a exploração anterior de magias em um deck separado, com escolha de uma mão após ver a formação. Magias condicionadas à composição e magias exclusivas continuam adiadas. **Estado de implementação: Não implementado.** Consulte [Ideias para estudo](ideas-to-study.md) para hipóteses de experimentos.

**Aprovado (conceito de requisitos):** uma magia ou habilidade pode depender de personagem, raça, classe, facção, sinergia ativa, quantidade de unidades, posição, estado do personagem, recurso disponível ou condição do encontro; vários requisitos podem ser combinados. Os exemplos são ilustrativos, não compromissos de conteúdo. Entre as decisões em aberto estão como os requisitos se combinam, quando a elegibilidade é atualizada e o que ocorre quando movimento, baixa ou mudança de recurso invalida a elegibilidade. **Proposto:** exibir mudanças de elegibilidade imediatamente e bloquear a confirmação sem gasto se um requisito ou alvo falhar antes da confirmação. Após confirmar, comparar resolver usando o estado confirmado, verificar novamente no impacto ou encerrar um efeito contínuo quando seu pré-requisito falhar; definir regras de reembolso e requalificação. **Proposto:** habilidades futuras podem ser passivas, acionadas automaticamente, condicionais ou ativadas pelo jogador, inclusive por uma carta vinculada a personagem. Cada habilidade futura deve especificar gatilho, alvo, efeito, limite de repetição e indicação ao jogador; nenhuma forma é considerada implementada.

### 6.8 Sistema de mana

A mana do protótipo é um recurso de loja usado para invocações e novas rolagens. A mana de combate por criatura está aprovada pela decisão 008 (2026-12-09), com o Mago de Fogo como primeiro caso (máximo aprovado de 60, +15 por ataque básico que alcança o contato); o estado de implementação consta na ficha da criatura. As magias não usam um recurso novo (decisão 054, 2026-12-11). Consulte o [conceito do Mago de Fogo](creature-concepts/mago-de-fogo.md).

### 6.9 Sistema de recompensas

**Aprovado (decisão 090; implementação: não implementado):** cada run gera uma única vez e pela seed um mapa completo de recompensas, visível desde o início. Após vencer cada andar de 1 a 9, o jogador escolhe um nó alcançável clicando nele; essa escolha registra a rota e abre o nó antes da subida. O nó não é aberto automaticamente. A recompensa é resolvida pela ação específica do nó. O mapa tem 9 camadas de recompensa, cada uma com 3 faixas. Cada nó se conecta à faixa igual e às faixas adjacentes na camada seguinte; os três nós da primeira camada são acessíveis a partir do início, e os nós da última convergem no Bell Guardian do andar 10. Todos os combates são obrigatórios. A rota escolhida permanece marcada; nós e linhas mostram as opções futuras (decisão 077).

Os tipos dos nós são sorteados pelo fluxo isolado do mapa entre Baú, Mercador e Mana bônus. Os pesos de protótipo 40/30/30 (respectivamente) são hipóteses, assim como as 3 faixas e 9 camadas; repetição de tipos é permitida. O mapa não é rerrolado nem adaptado ao estado da run. A renda-base da subida é concedida independentemente da rota. Esses parâmetros aguardam validação em playtest e não são balanceamento final.

A descoberta de espécies vem somente de baús (sem armadilha por ora); o Mercador não vende espécies. A descoberta também serve para acrescentar peças mais fortes ao baralho. **Aprovado (decisão 079):** o baú nunca entrega espécie já possuída ou inicial; a descoberta é só de espécies que o jogador não tem. O pool descobrível tem 3 espécies fora do deck (Rastreador, Guerreiro 2 e Mago 2), com uma cópia por espécie por expedição. A descoberta permanece registrada mesmo que sua única cópia seja perdida posteriormente. Guerreiro 2 e Mago 2 ainda não têm conceito de criatura. Os efeitos dos tipos de nó permanecem conforme definidos nesta seção. A decisão 090 substitui a distribuição de nó único da decisão 062; a decisão 062 continua valendo para descoberta exclusiva por baús e a restrição do Mercador. As referências a Oracle, Watcher e Fenrir estão obsoletas (decisão 012).

**Mercador (decisões 058 e 062, 2026-12-11):** vende artefatos (só a Ferradura de Vigia por ora) e consumíveis de cura, com 3 slots fixos (Ferradura de Vigia, Ataduras e Elixir da Torre; decisão 080). Não vende espécies. As compras usam moedas (decisão 069). O Mercador reabastece a cada visita; a Ferradura de Vigia tem limite de 1 compra por run (decisão 080).

**Artefatos (decisão 059):** o conjunto mínimo contém somente a **Ferradura de Vigia**: no início do combate, aliados na linha de frente (células de origem) recebem +10% de vida máxima durante o combate, sem cura. Efeito e preço são hipóteses; o preço agora é em moedas (hipótese anterior: 6 moedas), no lugar da hipótese anterior de 4 de mana. Ficam fora do conjunto: Colar de Sobrevivência, Bolsa de Cobre e Caderno do Mercador.

**Consumíveis (decisão 060, aprovado 2026-12-11):** Ataduras (cura 30% da vida máxima base) e Elixir da Torre (cura total) fazem parte do conjunto mínimo; preços e valores continuam hipóteses a simular. Regras de uso na seção 9. **Aprovado (decisão 080):** um consumível de cura não pode ser usado em alvo com vida cheia; o uso é bloqueado e nada é gasto.

**Moedas (decisão 069, 2026-12-11):** recurso separado da mana, usado somente no Mercador. Fontes: possível saque de inimigos mortos, baús e eventos (eventos ainda não definidos no GDD: a definir). Valores, chances, teto e preços são hipóteses a simular (propostas anteriores: Ataduras 2, Elixir da Torre 5, Ferradura de Vigia 6, teto 10).

### 6.10 Sistema de encontros

As composições de encontro do protótipo usam espécies inimigas regulares elegíveis e células de surgimento definidas. A composição e a escala por andar estão especificadas no capítulo 12. Sequências de encontros planejadas, eventos, minibosses e outros chefes são direções propostas, não sistemas aprovados.

### 6.11 Sistema de dificuldade roguelike

A direção aprovada para a partida é aumentar a pressão e oferecer oportunidades de adaptação do deck e da formação. O protótipo atual aumenta a vida e o ataque dos inimigos por andar (capítulo 12). Recuperação de perdas iniciais, curvas de dificuldade mais amplas e progressão de dificuldade entre partidas ainda não foram definidas.

### 6.12 Sistema de eventos

Nenhum sistema de eventos foi especificado ou implementado. Eventos são uma proposta para apresentar escolhas de risco e recompensa, mas seu momento, efeitos, frequência e relação com facções ou encontros exigem uma decisão de design própria.

### 6.13 Sistema de modificadores

As marcas do protótipo (Vital, Astral e Swift) foram removidas (decisão 067); não há modificadores de oferta aprovados. Modificadores adicionais de criatura, encontro, andar ou partida ainda não foram definidos. Se propostos, devem especificar alvos, acúmulo, duração, persistência e interações antes de se tornarem regras.

## 7. Sistema de combate

### Estrutura e resolução

O combate do protótipo ocorre automaticamente após o jogador confirmar a formação. Aliados vivos agem na ordem da formação, seguidos pelos inimigos na ordem do encontro. Cada unidade seleciona o oponente vivo mais próximo pela distância atual no tabuleiro; em caso de empate, escolhe-se o primeiro oponente elegível na lista daquele lado. O combate termina quando um dos lados fica sem unidades vivas. Uma criatura que chega a zero de vida é derrotada.

### Movimento, alcance e ataques

As unidades se movem por passos ortogonais através de células livres. Para atacar um alvo ao alcance, o atacante deve ter concluído o movimento e estar com a recarga de ataque pronta. O alcance usa distância euclidiana, com mínimo efetivo de uma célula. Se um oponente estiver fora de alcance, a unidade pode esperar que ele se aproxime ou buscar uma posição de ataque livre e alcançável; uma unidade sem rota aguarda e reavalia. Uma unidade em movimento ocupa/reserva os extremos de seu trajeto até chegar. Essas são regras do protótipo, não uma especificação de arquitetura de código.

A simulação do protótipo avança em passos de 1/60 de segundo. A velocidade de movimento é de 0.65 célula por segundo. Aliados recém-invocados e inimigos começam com uma recarga aleatória entre 0.2 e 0.8 segundo; o Bastion inicial e aliados que retornam posteriormente começam com 0.4 segundo. Trate esses valores como parâmetros atuais do protótipo.

### Dano, defesa e condições de combate

Um aliado designado à linha de frente recebe 15% menos dano de ataques normais, inclusive enquanto se move para outro local. Isso é determinado por sua célula de origem. O dano secundário do Bell Guardian é um golpe fixo separado e ignora essa proteção. O comportamento do Guardian a cada terceiro ataque e os parâmetros do protótipo estão no capítulo 12.

Se ambos os lados ainda tiverem unidades vivas ao atingir o limite posterior do protótipo, de 3.600 ticks de simulação, o resultado é um empate sem recompensa ou subida. Esse limite é uma regra registrada do protótipo; o tratamento geral de combates sem progresso ainda não foi definido além disso.

### Habilidades de criatura com carga e projétil

Uma habilidade de criatura com carga e projétil segue a cronologia em milissegundos declarada na ficha da criatura. Até a soltura, a morte do conjurador cancela a carga sem dano e sem gasto do recurso. Na soltura, o recurso da habilidade é consumido e não é devolvido se o projétil se dissipar. Depois da soltura, o projétil pertence à simulação e resolve no impacto, mesmo que o conjurador tenha morrido. No impacto, o alcance é medido a partir da célula do conjurador, ainda que ele esteja morto. Alvo morto ou fora do alcance faz o projétil se dissipar sem dano. Essas regras estão aprovadas apenas para o Mago de Fogo, em 2026-12-09; a aplicação a outras criaturas exige aprovação própria.

### Intervenção do jogador

A intervenção com magias em tempo real é uma direção de design aprovada, mas magias, seleção de alvos pelo jogador durante o combate e a pausa de decisão não fazem parte das regras verificadas do protótipo nas fontes. A Alternativa A (decisões 053 e 054, seção 6.7) define: cartas de uso único por combate, sem recurso novo; cancelar a mira antes de confirmar não gasta nada, e conjurar sem nenhum alvo válido gasta mana e carta (decisão 076, distinção A CONFIRMAR); a câmera lenta durante a mira é uma pausa de decisão, pois a simulação não avança enquanto o jogador mira. Quando o sistema de magias for desenvolvido, ainda deverão ser especificados aviso antecipado, alvo válido por carta, efeito, e momento de resolução. Nenhuma nova regra de alvo ou habilidade está implícita aqui.

## 8. Personagens e entidades

<a id="creature-roster"></a>

### Elenco aliado do protótipo

<a id="allies"></a>

Os atributos do protótipo são valores-base anteriores à escala por andar (as marcas foram removidas). Eles descrevem o elenco jogável na referência registrada, não metas universais de balanceamento.

| Espécie | Disponibilidade | Raça | Classe | Vida (HP) | Ataque | Intervalo (s) | Alcance (células) | Mana |
|---|---|---|---|---:|---:|---:|---:|---:|
| Bastion | Começa posicionado; 2 cópias no conjunto | Automaton | Sentinel | 88 | 9 | 1.45 | 0.90 (efetivo 1.00) | 2 |
| Salamander | 1 cópia no conjunto inicial | Elemental | Arcanist | 48 | 11 | 1.25 | 2.10 | 2 |
| Moon Wolf | 1 cópia no conjunto inicial | Bestial | Duelist | 54 | 7 | 0.82 | 0.85 (efetivo 1.00) | 2 |

**Nota (decisões 012 e 062):** esta tabela é a referência histórica do protótipo. Bastion, Salamander e Moon Wolf foram removidos dos aliados (decisão 012); as linhas históricas de Oracle, Watcher e Fenrir foram retiradas por obsolescência. Os aliados atuais constam nas fichas de criatura; o pool de descoberta aprovado é Rastreador, Guerreiro 2 e Mago 2 (seção 6.9).

### Inimigos do protótipo

<a id="enemies"></a>

| Espécie | Primeiro andar elegível | Raça | Classe | Vida (HP) | Ataque | Intervalo (s) | Alcance (células) |
|---|---:|---|---|---:|---:|---:|---:|
| Wraith | 1 | Shadow | Arcanist | 43 | 6 | 1.25 | 1.10 |
| Executioner | 2 | Shadow | Executioner | 59 | 8 | 1.60 | 1.00 |
| Crimson Eye | 3 | Shadow | Seer | 39 | 8 | 1.40 | 2.30 |
| Bell Guardian | 10, primeiro inimigo criado | Boss | Sovereign | 165 base | 12 base | 1.60 | 1.20 |

### Conceito aprovado: Recruta da Torre

**Status do conceito: Aprovado.** O Game Director aprovou a identidade e a direção do Recruta da Torre como Humano/Guerreiro de nível 1: um combatente corpo a corpo inicial, com um ataque simples de espada e o conceito de um terceiro golpe mais forte, capaz de contribuir na linha de frente sem assumir a função de tanque do Bastion. Essas etiquetas conceituais ainda não estão implementadas como tags de entidade. Ele não tem facção definida. Este conceito e a direção de sua habilidade estão **Não implementado**; a aprovação da produção da arte final continua em aberto. Atributos sugeridos para teste (62 HP, 8 de ataque, intervalo de 1.15 segundo, alcance de 1 célula), custo de 2 de mana e 14 de dano da habilidade são hipóteses, não valores de balanceamento aprovados. O **Golpe Certeiro** proposto substitui o terceiro ataque básico e consiste em um único ataque; o comportamento quando o alvo se torna inválido e se o contador reinicia entre combates continuam indefinidos. Ainda não foi decidido se o Recruta aparece entre as ofertas iniciais, quantas cópias existem, se faz parte do conjunto inicial de invocação ou se começa na formação; não infira essas respostas do protótipo atual. Consulte o [conceito da criatura](creature-concepts/recruta-da-torre.md).

### Conceito aprovado: Mago de Fogo

**Status do conceito: Aprovado** pelo Game Director em 2026-12-09 quanto a raça Humana, classe Mago, nível 1, Bola de Fogo como habilidade do tipo Magia, mana de combate por criatura (decisão 008), cronologia de soltura em 480 ms e impacto em 780 ms, alvo único, alcance de 3 células e regras de cancelamento. Valores numéricos são hipóteses a simular. A habilidade está com implementação não verificada. Consulte o [conceito do Mago de Fogo](creature-concepts/mago-de-fogo.md).

### Modelo de ficha de conceito de criatura

<a id="creature-concept-briefs"></a>

Para conceitos futuros de criaturas, registre identidade e função, comportamento na formação, disponibilidade durante a partida, tags, ações e indicações de combate e questões em aberto para revisão. Nível 1 é o menor nível de criatura: mais fraca, disponível mais cedo e mais simples em identidade e indicações de combate. Nível da criatura, custo na loja e número de cópias na partida são dimensões de design distintas. Ainda está em aberto se os níveis determinam faixas numéricas de atributos ou apenas força, complexidade e disponibilidade relativas. Passivas individuais são opcionais, e não foi estabelecido um recurso de combate separado para habilidades.

Duas ou três variantes visuais para criaturas recrutáveis estão **Proposto; Em avaliação**. Ainda não foi decidido se são variações cosméticas de uma espécie, espécies distintas ou variantes com diferenças mecânicas. Variações cosméticas de uma espécie não contam como espécies distintas para sinergia.

## 9. Progressão

### Durante uma expedição

A subida dos andares aumenta a pressão e oferece oportunidades para o jogador adaptar o deck e a formação. Um sobrevivente mantém exatamente a vida restante, e retorna à sua célula de origem no andar seguinte. **Substituído (decisão 071):** uma baixa aliada não remove cópia do deck; a perda por baixa é só a criatura em campo e sua vida persistente. Isso reduz a pressão que antes vinha da perda de cópias, e o efeito sobre o risco entre andares deve ser observado no playtest. Uma espécie descoberta amplia o acesso futuro, sujeito à sua oferta, ao custo de mana e à disponibilidade de uma célula. **Emenda (decisão 061, 2026-12-11):** a cura fora de combate é aceita como exceção à regra de que o sobrevivente mantém exatamente a vida restante. Consumíveis de cura (seção 6.9) atuam somente fora de combate, apenas em sobreviventes vivos, até a vida máxima base, e não ressuscitam. Fora essa exceção, a vida restante continua sendo mantida. Essas consequências do protótipo tornam a condição da formação parte da progressão.

### Entre expedições

A progressão permanente não está definida. Há uma referência documentada para uma nova partida; registros que reconhecem conquistas sem conceder poder e desbloqueios que ampliam opções futuras são alternativas a serem decididas pelo Product Owner. Não infira a existência de um sistema de metaprogressão.

## 10. Economia e recursos

### Regras de mana no protótipo

| Regra | Valor do protótipo |
|---|---:|
| Reserva inicial | 2 |
| Limite da reserva | 20 |
| Renda-base por subida | 2 (mantida até a simulação, decisão 068) |
| Recompensa de mana bônus | +1 nessa subida (total de 3 antes do limite) |
| Nova rolagem | Removida (decisão 066) |
| Mão | Sempre 7 cartas, hipótese (decisão 064) |
| Invocação de espécie inicial | 2 |
| Invocação de espécie descobrível | 3 (histórico; custo das novas espécies a definir) |

A recompensa de mana é aplicada junto com a renda da subida, sujeita ao limite. Invocar consome o custo indicado na carta. Moedas, usadas só no Mercador, são um recurso separado (seção 6.9). Não há troca de cartas nem remoção voluntária documentada.

### Marcas das ofertas (removidas)

**Removidas (decisão 067, 2026-12-11):** as marcas deixam de existir no protótipo. A mudança afeta código e testes e ainda não foi aplicada no código. A tabela a seguir é só o histórico substituído.

Cada oferta tem 25% de chance independente de receber uma marca; quando recebe, todas as marcas têm a mesma probabilidade.

| Marca | Efeito no protótipo |
|---|---|
| Vital | +12 de vida máxima; a criatura invocada começa com essa vida adicional. |
| Astral | +2 de ataque-base antes dos modificadores de combate. |
| Swift | Intervalo de ataque multiplicado por 0.85. |



### Outras decisões de economia

As magias (Runas) não usam recurso novo (decisão 054) e são etéreas (decisão 065). A renda de mana de 2 por andar se mantém até a simulação (decisão 068). As moedas são um recurso separado, usado só no Mercador (decisão 069); valores e preços são hipóteses.

## 11. Conteúdo do jogo

O conteúdo atual do protótipo consiste no elenco do capítulo 8, cartas de invocação, o pool de três espécies descobríveis aprovado (Rastreador, Guerreiro 2 e Mago 2, decisão 062) e os inimigos elegíveis por andar do capítulo 12. Não há catálogo completo de magias, itens, equipamentos, eventos ou facções definido.

Conteúdos futuros devem acrescentar uma função de gameplay ou identidade distinta, indicar suas tags e disponibilidade, especificar gatilho/alvo/efeito/limite de repetição de qualquer habilidade e sua indicação ao jogador, além de identificar interações e valores não definidos. Use uma ficha de criatura em vez de transformar um conceito não aprovado em regra do elenco. As propostas detalhadas existentes para personagens e sinergias continuam explicitamente identificadas como propostas.

## 12. Mundo e design de fases

### Torre, arena e andares

A ambientação é uma torre noturna com um elevador ascendente. O protótipo usa uma arena fixa de 4 × 4 durante uma expedição de dez andares. A geração aprovada de rotas de recompensa é definida na seção 6.9: trata-se de um mapa de nós entre os combates, não de novas áreas ou de caminhos que eliminam encontros; sua implementação ainda não existe. Biomas, outras arenas e exploração além desse mapa de rotas não foram especificados. Uma direção de produção menciona mais de dez andares e um chefe final diferente, com tom solene, mas o total de andares e a identidade do chefe continuam sem definição e não constituem escopo aprovado.

### Calendário de encontros do protótipo

O protótipo embaralha quatro células de surgimento inimigo predefinidas para criar uma ordem de células elegíveis e, em seguida, preenche o número de vagas de inimigos daquele andar. Inimigos regulares são selecionados independentemente entre as espécies elegíveis naquele andar; pode haver duplicatas. No andar 10, o Bell Guardian é criado como primeiro inimigo e usa a primeira célula dessa ordem aleatória de células elegíveis; sua posição não é uma posição fixa predefinida. Ainda não foi decidido se um encontro futuro lhe atribuirá uma posição fixa.

| Andar | Número de inimigos | Espécies regulares elegíveis |
|---|---:|---|
| 1 | 1 | Wraith |
| 2 | 1 | Wraith, Executioner |
| 3–5 | 2 | Wraith, Executioner, Crimson Eye |
| 6–8 | 3 | Wraith, Executioner, Crimson Eye |
| 9 | 4 | Wraith, Executioner, Crimson Eye |
| 10 | 4, incluindo o chefe | Wraith, Executioner, Crimson Eye |

No andar `F`, a escala dos encontros regulares é de `3 × (F − 1)` de vida adicional e `0.45 × F` de ataque, conforme registrado para o protótipo. O Bell Guardian ocupa a primeira vaga inimiga no andar 10; três inimigos regulares ocupam as demais. Seus valores-base no capítulo 8 são, portanto, escalados para 192 HP e 16.5 de ataque normal nesse andar. A cada terceiro ataque, ele acerta o alvo primário com seu golpe normal e causa 8 de dano fixo adicional a cada outro aliado vivo, independentemente da distância. O golpe secundário ignora a proteção da linha de frente.

A variedade de encontros, andares predefinidos, efeitos ambientais, eventos, minibosses e identidade de futuros chefes continuam como propostas ou questões em aberto.

## 13. Narrativa e universo ficcional

O enquadramento narrativo documentado atualmente é a subida por uma torre misteriosa à noite, conectada por um elevador e culminando no Bell Guardian do protótipo. O conceito do Recruta descreve um jovem humano motivado pela coragem e pelo desejo de proteger o grupo, mas trata-se de um conceito de personagem, não de uma história completa do mundo.

O universo mais amplo, sua história, elenco de personagens, raças e facções como grupos narrativos, conflitos e eventos narrativos ainda não foram definidos. As etiquetas de raça no protótipo são categorias de Game Design; isso, por si só, não especifica sua lore.

## 14. Balanceamento

### Filosofia e evidências

O balanceamento deve apoiar escolhas significativas de recrutamento e posicionamento, risco e recompensa, efeitos legíveis e mais de uma composição viável. Não há metas finais de balanceamento nem curvas de dificuldade validadas documentadas. Os valores do protótipo nos capítulos 8, 10 e 12 são uma referência para comparação, não metas finais. Os valores de teste intencionais vigentes (decisão 063) estão em [Balanceamento](balacing.md); eles não são bugs, e o alvo final continua sendo o valor aprovado. Valores propostos em conceitos ou documentos J2 são apenas exemplos experimentais.

### Parâmetros a avaliar

Entre os parâmetros relevantes estão vida, ataque, intervalo, alcance e custo das criaturas; número e escala de inimigos por andar; renda de mana, limite, tamanho da mão e do deck inicial, moedas e preços; capacidade do tabuleiro; pressão causada por baixas/perda de cartas do deck; efeitos e limiares de sinergia; disponibilidade, custo, momento e efeito das magias; composição dos encontros; e duração da partida. Qualquer alteração de fórmula ou parâmetro precisa de uma hipótese declarada e evidências proporcionais ao impacto.

### Questões atuais de análise

Avalie se a perda por baixas se acumula em excesso (sem perda de cópias, decisão 071, verifique se a pressão entre andares continua suficiente), se as composições continuam viáveis entre andares, como cura/defesa por magia afetaria a vida persistente, se a proteção da linha de frente se acumula com futuras sinergias defensivas e se alguma compra ou formação domina. Sempre que possível, use comparações com estado inicial fixo; informe fatores de confusão, como diferenças nos atributos, custos das criaturas, estados dos inimigos e seeds. Modelos numéricos J2 de dano e HP não são regras aprovadas.

O modelo antigo e expandido de sinergia por proximidade em [Decisões de Design](design-decisions.md#piece-synergy-system) está adiado e não deve ser confundido com o limiar atual aprovado de espécies distintas. Propostas adicionais e métodos de comparação estão vinculados no capítulo 19.

## 15. Interface e experiência do usuário

### Controles e informações do protótipo

| Entrada | Resposta do protótipo |
|---|---|
| Clicar em uma oferta ou criatura viva | Abre uma ficha informativa com retrato, raça, classe e atributos efetivos. |
| Clicar em **Summon** | Posiciona uma oferta acessível na primeira célula aliada livre; a oferta exibe **Summoned**. |
| Clicar em **Reroll** | Histórico: removido pela decisão 066; ainda não aplicado no código. |
| Arrastar e soltar um aliado durante a preparação | Destaca as células relevantes da formação e move ou troca o aliado quando a soltura é válida. |
| Passar o cursor sobre um indicador de sinergia ativa | Na revisão histórica `908937a`, o indicador exibia a regra de ativação e a contagem vinculada. Não trate essa dica como comportamento atual verificado da interface. |
| Pressionar **Esc** ou usar o botão de fechar da ficha | Fecha a inspeção; Esc também cancela um arraste pendente. |

O HUD de preparação mostra andar, total de andares, mana, mão, ações disponíveis e o painel **Team composition**. O combate mostra barras de vida, rastros de ataque, flashes de dano, contagens de sinergia e atributos atuais durante a inspeção. Os painéis de recompensa e resultado mostram sobreviventes e baixas; a subida mostra o progresso até o próximo andar. Textos e sinais visuais do protótipo não constituem uma especificação final de interface.

### Decisões de UX em aberto

A navegação final, o suporte a controle/teclado, a resolução mínima, as opções de acessibilidade, a apresentação de requisitos sobrepostos de magias e as prévias de alvos/efeitos continuam indefinidos. O GDD estabelece a necessidade de tornar legíveis ações, custos, elegibilidade, estados e resultados de combate; layouts exatos de interface e padrões de produção pertencem à documentação de arte/interface.

## 16. Direção artística

<a id="art-direction"></a>

**Aprovado — direção conceitual:** uma torre misteriosa à noite, com contraste estável na área jogável e variação visual concentrada nos fundos e nas bordas das plataformas. O jogador deve ver o tabuleiro inteiro de um ângulo elevado e oblíquo, com limites de célula distintos e separação clara entre criaturas e HUD. A paleta conceitual usa pedra cinza-ardósia, ferro cor de grafite, fundo azul-noturno discreto e bronze reservado a detalhes cerimoniais; a variação de iluminação pode se concentrar nos fundos e nas bordas das plataformas, preservando o contraste da área jogável. O protótipo usa um tabuleiro 2D fixo com células em forma de losango, horizonte escuro, luar e correntes do elevador. A técnica das criaturas é 2D estilizado e ilustrativo, conforme [AD-002](../art/ART_DECISIONS.md) e a [Art Bible](../art/ART_BIBLE.md); os assets pixel art em frame nativo de 64 × 64 são legado preservado, em uso no runtime até substituição aprovada. Resolução, frames, direções e orçamento técnico serão definidos no piloto do Arqueiro da Torre. Criaturas mais fracas têm proporções mais simples e naturais, com estilização crescente conforme a força/progressão. Exageros seletivos e contornos ajudam a leitura da silhueta e da função. Esses conceitos não substituem a documentação especializada de [Direção de Arte](../art/ART_DIRECTION.md), [Padrões Visuais](../art/VISUAL_STANDARDS.md) ou o catálogo de assets.

A direção da preparação usa cartas de oferta verticais distintas, cada uma mostrando retrato da criatura, nome e custo de mana visível. O estudo revisado posiciona a mão no canto inferior esquerdo, a mana acima dela (a nova rolagem foi removida, decisão 066) e a ação principal no canto inferior direito; posições e medidas exatas são exemplos. Molduras das cartas, tipografia, ornamentos, ícones, proporções das células, escala dos sprites, resolução mínima, tratamento dos andares e representação do sino do Bell Guardian continuam em produção ou em revisão de design. Consulte os [Padrões Visuais](../art/VISUAL_STANDARDS.md) para detalhes de produção.

## 17. Direção sonora

Não há identidade sonora, trilha, ambiência ou design detalhado de efeitos sonoros aprovado e documentado. O áudio deve comunicar claramente golpes normais, invocações, chegada do elevador e o terceiro ataque do Bell Guardian; a seleção desses sinais, seu estilo e implementação continuam em aberto. Não infira uma trilha ou recurso de áudio apenas pela ambientação.

## 18. Acessibilidade e configurações

Os requisitos de acessibilidade e as opções de configuração disponíveis ao jogador ainda não foram especificados. O design deve ser refinado para reduzir barreiras sem fazer com que informações de estado dependam apenas de cor, e deve avaliar legibilidade, opções de controle, configurações de áudio/visuais, redução de movimento e personalização. Esses são tópicos a definir e validar, não afirmações de que as opções já estejam implementadas.

## 19. Validação de Game Design

### Abordagem de playtest

Use uma build fixa e uma seed de expedição não negativa ao comparar partidas repetidas; repita as mesmas compras, posições e recompensas. Cada run usa uma seed diferente por padrão, exibida e registrada, e pode ser fixada manualmente (decisão 070); a seed é um inteiro não negativo (decisão 078). Em aberto: onde fica o registro e se vale no Restart. Registre ambiente/build, seed e andar, a mão, escolhas de formação e seus motivos, duração e resultado do combate, baixas, vida dos sobreviventes, recompensas selecionadas e a interpretação dos sinais pelo jogador antes de explicá-los. Identifique comparações como não controladas quando as condições iniciais diferirem. O procedimento completo do protótipo está no [Protocolo de Playtest](playtest-protocol.md).

### Questões e critérios observáveis

- Os jogadores conseguem entender ofertas, custos, posicionamento, proteção da linha de frente, contagem de sinergia e resultados de batalha pelos sinais disponíveis?
- As escolhas de recrutamento e posicionamento mudam quando o jogador vê uma espécie distinta compatível, uma duplicata ou uma composição sem característica compartilhada?
- Sobreviventes e baixas (que agora custam só a criatura em campo, decisão 071) tornam a próxima preparação significativamente diferente sem impossibilitar a recuperação?
- A intervenção planejada com magias oferece uma decisão útil, deixando tempo para ler o combate e mantendo a formação como elemento central?
- Duração do combate, primeira baixa, vida retida, compreensão do jogador e escolhas reais de recrutamento/posicionamento revelam estratégias dominantes ou riscos não intencionais?

Estas são perguntas de validação, não limiares para aprovação. Nenhuma meta geral de duração da partida ou de sucesso no primeiro/último andar foi aprovada.

Critérios de aceitação de jogabilidade e a cronologia da Bola de Fogo do Mago estão em [conceito do Mago de Fogo](creature-concepts/mago-de-fogo.md).

### Estudos propostos

Os arquivos J2 de composição, ativação, sinais de sinergia, dano de Warrior e vitalidade de Human contêm cenários em papel ou comparações propostas, não resultados de playtest nem regras aprovadas. Eles distinguem duas espécies de cópias duplicadas, alternativas de atualização/perda, possíveis destinatários de efeitos, fórmulas de dano e persistência de vida. Nenhum resultado de sessão real está registrado nesses arquivos de cenários/modelos. Uma comparação de composição pode sofrer interferência de espécies, custos, atributos e marcas diferentes; os relatórios apontam explicitamente essas limitações. A exploração de magias propõe uma mão pequena de magias universais e compara combates com/sem elas, registrando escolhas, tempo de mira, cancelamentos, baixas e vida retida. Consulte [ideias](ideas-to-study.md), [candidatas de composição](j2-synergy-compositions.md), [cenários de ativação](j2-synergy-activation-scenarios.md), [protocolo de playtest de composição](j2-composition-playtest.md), [esboço de sinais](j2.3-synergy-signals.md), [modelo de dano de Warrior](j2.4-warrior-damage-model.md) e [modelo de vitalidade de Human](j2.4-warrior-vitality-model.md).

<a id="open-design-decisions"></a>

### Decisões de Game Design em aberto

- **Deck e conjunto inicial:** escolher a relação entre decks de invocação e magia, composição do deck inicial, aquisição/remoção/melhorias e a pressão entre andares após a decisão 071 (a observar no playtest).
- **Efeitos de sinergia:** definir beneficiários, valores, momento de atualização após baixas, tratamento de cópias, acúmulo, comportamento de HP de Human e limiares além de duas espécies.
- **Magias e habilidades:** a Alternativa A está aprovada (seção 6.7). Em aberto: composição final das 6 Runas do grimório, regra da desaceleração de inimigo como carta, fonte de novas Runas (etéreas, finitas), resolução da elegibilidade, seleção de alvos por carta e efeitos após confirmação.
- **Mercador e artefatos:** valores, chances de saque, teto e preços das moedas (hipóteses) e fontes de moedas por eventos (a definir). Resolvidos pela decisão 080: slots fixos, limite de 1 Ferradura por run e bloqueio de cura em alvo cheio.
- **Runas e recompensas:** valores dos tetos de lentidão (0,5) e de escudo (2 escudos, 30 total), hipóteses a simular com a vida máxima real, ainda não implementados; fonte de novas Runas; distinção entre cancelar a mira e conjurar sem alvo (A CONFIRMAR). Para o mapa aprovado na decisão 090, playtest deve validar se 3 faixas, 9 camadas e os pesos 40/30/30 produzem escolhas compreensíveis e relevantes. A resolução de um baú quando o pool de espécies elegíveis se esgota ainda precisa ser confirmada como regra de design.
- **Seed e interface:** onde fica o registro da seed e se vale no Restart; exibição e leitura do mapa de rotas; interface de 7 cartas, moedas e consumíveis. As aprovações técnicas (ruptura das seeds antigas, RNG próprio, extração prévia de ExpeditionRun, redação dos 2 ADRs; decisão 081) estão dadas como direção; os ADRs estão `PROPOSED` e a implementação não existe.
- **Deck e mão:** o que a mão contém com menos de 7 cartas disponíveis.
- **Valores de teste:** consolidação valor a valor pelo Game Director após o playtest; veja [Balanceamento](balacing.md).
- **Elenco/progressão de criaturas:** estabelecer relação entre nível e poder, regras de cópias iniciais, semântica das variantes, futuras espécies e detalhes de habilidades.
- **Escopo da partida:** decidir progressão permanente, total de andares, chefe final, variedade de encontros e sistema de eventos.
- **Suporte ao jogador:** definir público, integração inicial, suporte a controles, acessibilidade e opções de configuração.
- **Apresentação/validação:** especificar interface e som finais, além de metas mensuráveis de playtest quando necessário.

## 20. Glossário

| Termo | Significado oficial |
|---|---|
| **Expedição / partida** | Sequência de encontros e decisões por andar, do início de uma nova partida até vitória, derrota ou outro encerramento definido. |
| **Andar** | Uma etapa de encontro durante a subida da torre. |
| **Formação** | Criaturas aliadas do jogador e as células aliadas a elas designadas. |
| **Célula de origem** | Célula de formação designada a um aliado; no protótipo, determina a proteção da linha de frente e o posicionamento no andar seguinte. |
| **Espécie** | Identidade contada uma vez para uma sinergia de raça/classe, independentemente de cópias ou variações visuais. |
| **Raça** | Tag que descreve a origem ou natureza de uma criatura. |
| **Classe** | Tag que descreve a especialização ou função de combate de uma criatura. |
| **Facção** | Vínculo de uma criatura com um grupo ou entidade; mecânicas de facção estão adiadas. |
| **Sinergia** | Efeito coletivo ativado quando uma composição satisfaz a condição de característica. O limiar aprovado de espécies distintas está definido no capítulo 6; os efeitos continuam pendentes. |
| **Conjunto/deck de invocação** | Conjunto reutilizável de cópias de espécies do qual são retiradas as ofertas de invocação do protótipo. |
| **Oferta / mão** | Mão de 7 cartas (criaturas e Runas) disponível na preparação (decisão 064). A mão de 3 ofertas é histórica. |
| **Marca** | Histórico: Vital, Astral e Swift, removidas pela decisão 067. |
| **Runas** | Cartas de magia universais, etéreas: consumidas ao serem usadas, pelo resto da expedição (decisões 056 e 065). |
| **Moedas** | Recurso separado da mana, usado só no Mercador (decisão 069). |
| **Descoberta** | Obtenção, por baú, de uma cópia de espécie fora do deck, adicionada ao conjunto de invocação (uma por espécie por expedição; decisão 062). |
| **Linha de frente** | Linha aliada 2 do tabuleiro do protótipo; ser designado a ela concede a redução documentada de dano de ataques normais. |
| **Mana de combate** | Recurso por criatura, acumulado com ataques básicos que alcançam o contato e gasto por habilidades que o declaram (decisão 008). |
| **Bola de Fogo** | Habilidade do Mago de Fogo: carga, soltura, voo e impacto de um projétil de alvo único, usada quando a mana de combate está cheia. |
| **Soltura** | Marco em que a carga de uma habilidade com projétil passa a pertencer à simulação e consome seu recurso. |
| **Impacto** | Marco em que um projétil aplica seu dano, se o alvo e o alcance ainda forem válidos. |

### Documentos de apoio

- [Padrões do GDD](gdd-standards.md) — regras permanentes para manter este documento.
- [Decisões de Design](design-decisions.md) — histórico de decisões e modelo histórico/proposto de sinergia.
- [Mecânicas](mechanics.md) — referência versionada das mecânicas do protótipo jogável.
- [Sistema de Sinergias](synergy-system.md) e [Sistema de Criaturas](creature-system.md) — propostas detalhadas de design e regras conceituais de apoio.
- [Conceito de criatura: Recruta da Torre](creature-concepts/recruta-da-torre.md) — conceito de identidade aprovado e valores ainda não definidos.
- [Ideias para estudo](ideas-to-study.md) — exploração de magias não aprovada.
- [Protocolo de Playtest](playtest-protocol.md) e arquivos J2 — procedimentos de validação, cenários em papel e hipóteses.
- O [documento de balanceamento](balacing.md) registra apenas os valores de teste vigentes; o [documento de progressão](progression.md) e a [lista de bugs](bug-to-report.md) estão atualmente vazios; isso não significa que as áreas correspondentes do jogo não tenham regras ou problemas.
