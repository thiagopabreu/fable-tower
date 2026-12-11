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

O jogador é motivado a aprimorar a formação e o deck, descobrir peças complementares, adaptar-se às ameaças e levar sobreviventes adiante. A agência atualmente vem do recrutamento, posicionamento, novas rolagens, escolha de recompensas e, como direção de design aprovada ainda não verificada como jogável, do momento de uso e da seleção de alvos das magias.

O protótipo apresenta uma etapa de preparação antes do combate, mas ainda não foram definidos um tutorial formal, uma sequência de integração, a dificuldade de aprendizado, o público-alvo ou as necessidades de acessibilidade. A complexidade deve surgir da interação entre sistemas compreensíveis; nenhuma curva de aprendizado específica foi aprovada.

## 4. Ciclo de gameplay

### Ciclo principal

Avaliar o próximo encontro, os sobreviventes, as ofertas e os recursos → recrutar ou reorganizar aliados e considerar a composição → confirmar a formação → resolver o combate automático usando as intervenções disponíveis conforme definidas → resolver vitória, derrota ou empate e as consequências das baixas → escolher uma recompensa quando elegível → subir e preparar-se para o próximo andar.

### Ciclos secundário e meta

- **Durante um andar:** analisar as ofertas e a situação dos inimigos, tomar decisões de formação e recursos, observar o combate e aprender com o resultado.
- **Durante uma expedição:** sobreviventes mantêm a vida e as marcas; baixas aliadas podem reduzir cópias no deck de invocação; recompensas e descobertas alteram opções posteriores. Essas regras do protótipo são descritas nos capítulos 6, 9 e 10.
- **Entre expedições:** nenhum sistema de progressão permanente foi aprovado. Registros persistentes ou desbloqueios continuam sendo decisões de produto.

### Fluxo de fases do protótipo

| Fase | Comportamento atual do protótipo |
|---|---|
| Preparação | Inspecionar criaturas e ofertas, invocar, fazer nova rolagem e organizar aliados. Iniciar a batalha confirma a formação. |
| Combate | As criaturas lutam automaticamente; o jogador pode inspecionar criaturas vivas. O protótipo atual não implementa o sistema de magias planejado. |
| Recompensa | Após vencer os andares 1–9, escolher uma espécie ainda não descoberta ou mana bônus. Se as três descobertas já tiverem sido obtidas, será oferecida mana bônus. |
| Subida | Uma sequência do elevador avança um andar. Ao chegar, recompensa e renda são aplicadas, sobreviventes retornam às células designadas e o próximo encontro e a mão são criados. |
| Vitória | No protótipo de dez andares, derrotar o Bell Guardian no andar 10 enquanto ao menos um aliado sobrevive. |
| Derrota | Perder todos os aliados encerra a partida; essa condição tem precedência se ambos os lados ficarem sem sobreviventes. |
| Empate | Na alteração posterior registrada do protótipo, se ainda houver unidades vivas em ambos os lados após 3.600 ticks de simulação, exibir o resultado de empate com opções de reinício e sem recompensa ou subida. |

A animação de subida do protótipo dura 2,2 segundos. Trate essa duração como detalhe de uma versão, não como meta final de ritmo.

## 5. Mecânicas fundamentais

### Ações na preparação

O jogador pode inspecionar ofertas e criaturas, invocar uma oferta acessível em uma célula aliada livre, pagar para fazer nova rolagem da mão inteira, arrastar aliados vivos entre células aliadas e iniciar a batalha. Soltar sobre uma célula aliada ocupada troca as unidades; uma soltura inválida não altera a formação. O protótipo documentado não especifica remoção voluntária de cartas do deck nem ações de melhoria.

### Tabuleiro e posicionamento

<a id="board-and-formation"></a>

O tabuleiro do protótipo tem 4 × 4 células. As linhas 0–1 são a área inicial inimiga; as linhas 2–3 oferecem oito células de formação aliadas, sendo a linha 2 a linha de frente. Ambos os lados podem atravessar o tabuleiro inteiro durante o combate. Uma invocação usa a primeira célula aliada livre, verificando primeiro a linha de frente e depois a retaguarda, da esquerda para a direita em cada linha.

A célula designada a um aliado (sua **célula de origem**) determina a proteção da linha de frente durante toda a batalha e para onde ele retorna no próximo andar. Sua posição atual em combate é independente e afeta o movimento, o alcance de ataque e a distância até os alvos.

**Intenção de design: aprovada.** Espaço, cobertura de funções, posicionamento em relação a aliados e inimigos e proteção de sobreviventes orientam o recrutamento. Um sobrevivente pode manter ocupada uma célula valiosa; uma baixa libera a célula e pode enfraquecer a composição ou as futuras opções de recrutamento.

### Recursos e restrições de ação

Invocar exige uma oferta disponível, mana suficiente e uma célula aliada vazia. Uma compra inválida não altera a mana, a mão nem a formação. Fazer nova rolagem custa mana e exige que o deck de invocação não esteja vazio; um deck vazio não gera ofertas e impede novas rolagens. Na alteração posterior registrada do protótipo, uma invocação acessível sem célula aliada livre tem o estado explícito **Formation full**. Os valores padrão detalhados estão no capítulo 10.

## 6. Sistemas de jogo

Este capítulo centraliza as regras de design dos sistemas. Procedimentos detalhados de validação e histórico de design permanecem nos documentos auxiliares vinculados.

### 6.1 Sistema de expedição

Uma expedição consiste em encontros sucessivos por andar. No protótipo jogável, uma nova partida começa no andar 1 com 2 de mana, um Bastion já posicionado e um conjunto de invocação com duas cópias de Bastion, uma de Salamander e uma de Moon Wolf. A partida termina em vitória, derrota ou, conforme a alteração posterior registrada, empate, como especificado no capítulo 4. A configuração inicial e a duração total além deste protótipo continuam sujeitas à direção de produto.

### 6.2 Sistema de construção de tabuleiro

O protótipo usa o tabuleiro 4 × 4 e as oito células aliadas descritas no capítulo 5. A preparação define a célula de origem de cada aliado. O movimento durante o combate é permitido por todo o tabuleiro, enquanto a célula de origem preserva a regra de defensor da linha de frente e o posicionamento no próximo andar. Outras arenas, tamanhos de tabuleiro e regras de terreno ainda não foram definidos.

### 6.3 Sistema de invocação de criaturas

As ofertas de invocação vêm de um conjunto reutilizável de cópias de espécies. A mão de ofertas contém até três cartas retiradas de uma cópia embaralhada desse conjunto. As cópias podem fazer uma mesma espécie aparecer repetidamente na mão. Uma oferta invocada é consumida, mas a cópia correspondente do deck continua disponível para retiradas posteriores. Uma baixa remove do conjunto uma cópia correspondente da espécie, se ainda houver alguma; assim, recrutamento e sobrevivência podem se acumular durante a partida. As marcas pertencem a uma oferta e ao sobrevivente invocado; consulte o capítulo 10 para a definição canônica única.

### 6.4 Sistema de composição

A composição é moldada pelas oito células aliadas, espécies disponíveis, funções, posicionamento na célula de origem, sobrevivência e características compartilhadas. Raça descreve origem ou natureza; classe descreve especialização ou função de combate; facção descreve vínculo com um grupo ou entidade. Uma criatura pode pertencer às três dimensões. Para o limiar de sinergia aprovado, conta-se a identidade da espécie, não o número de cópias ou variações cosméticas.

### 6.5 Sistema de sinergias

**Direção aprovada:** duas espécies aliadas distintas e vivas com a mesma característica de raça ou classe satisfazem o limiar inicial em qualquer ponto do tabuleiro; a distância não afeta a contagem, e cópias de uma espécie contam uma única vez. A contagem de espécies distintas é atualizada após baixas. A revisão `0f78cf4` exibe a contagem e o limiar no HUD, mas não aplica bônus de raça/classe. A atualização dos efeitos após baixas e demais detalhes do sistema futuro ainda estão em aberto. O antigo bônus genérico de ataque por proximidade foi descontinuado; o primeiro efeito de característica jogável ainda aguarda aprovação.

**Aprovado (direção conceitual); Em avaliação (detalhes); Não implementado:**

- **Guardião (Guardian, classe):** enquanto sua sinergia estiver ativa, um Guardian protege aliados próximos redirecionando parte dos ataques normais recebidos por eles. Alcance, parcela redirecionada, regras de destinatário, interação com a defesa da linha de frente e comportamento após a desativação continuam indefinidos.
- **Curandeiro (Healer, classe):** Healers restauram a vida de aliados durante o combate. Gatilho, frequência, seleção de alvo, limite de vida e comportamento após a desativação continuam indefinidos.
- **Caçador (classe; Hunter):** regra aprovada (decisões 024 a 044). A cada 6 s de combate, cada Caçador ativo substitui seu próximo ataque básico por um disparo de 175% do Ataque contra o inimigo vivo de menor vida máxima a até alcance básico + 2,0 células. A cadência não muda. Detalhes em [Sistema de sinergias](synergy-system.md#caçador-classe-regra-aprovada).
- **Caçador (classe; Hunter):** regra aprovada (decisões 024 a 036). A cada 6 s de combate, cada Caçador ativo substitui seu próximo ataque básico por um disparo de 175% do Ataque contra o inimigo vivo de menor vida máxima a até 3,5 células (alcance básico + 2,0). A cadência não muda. Detalhes em [Sistema de sinergias](synergy-system.md#caçador-classe-regra-aprovada).
- **Goblin (raça):** cada Goblin começa o combate com uma esquiva disponível enquanto a sinergia estiver ativa. Se não receber dano por `X` segundos, a esquiva permanece disponível sem acumular cargas. Esquivar de um ataque a consome até o fim da recarga. O comportamento contra ataques em área/especiais e da recarga após a perda da sinergia continua indefinido.
- **Orc (raça):** quando um Orc morre durante uma rodada, uma fração `X%` de cada atributo é transferida ao Orc aliado vivo com os maiores atributos. A herança se limita à expedição atual. O escopo dos atributos, comparação de destinatários, tratamento da vida atual/máxima e encadeamento de herança continuam indefinidos.

**Aprovado:** a sinergia da raça Human concede **+30 de vida máxima** aos aliados Humanos vivos durante o combate, sem cura. O bônus é removido no fim do combate e a vida atual é limitada à base (decisão 023). A sinergia da classe Warrior multiplica o Ataque por ×1,15 e a da classe Mage multiplica o Poder por ×1,25 (decisão 010). Os valores ficam em `balance/synergies/`. O [Sistema de Sinergias](synergy-system.md) detalhado é a fonte das demais hipóteses. Mecânicas de facção estão adiadas; limiares maiores, como 2/4/6, são candidatos a discussão, não regras.

Entre as decisões em aberto estão se os efeitos são atualizados imediatamente após baixas, quem recebe um efeito, se cópias recebem efeitos, se características podem se acumular, como mudanças de HP de Human se aplicam e persistem e como distinguir um eventual efeito de facção. Cenários em papel e modelos numéricos são apenas propostas; consulte os arquivos J2 vinculados no capítulo 19 e o [histórico de decisões](design-decisions.md).

### 6.6 Sistema de construção de deck

Construir um deck durante a expedição é um pilar aprovado. O protótipo usa atualmente um conjunto reutilizável de cópias para invocação e adiciona uma espécie descobrível após uma recompensa de descoberta. As regras mais amplas do deck continuam em aberto: conjuntos iniciais, aquisição de cartas, remoção voluntária, melhorias, raridade, regras de compra/descarte e relação entre invocações e magias.

Os modelos candidatos de deck incluem um conjunto unificado, decks separados de invocação e magia ou uma coleção compartilhada com seleções específicas por fase. São alternativas, não decisões aprovadas. A exploração atual de magias propõe um deck separado de magias, mas isso não foi aprovado. A perda de cópias de invocação causada por baixas é a referência atual do protótipo; sua manutenção ou alteração continua em aberto. Para o custo das baixas, comparar manter a perda de cópias de espécies, substituí-la por uma penalidade recuperável ou concentrar o custo persistente na formação e/ou nos recursos; nenhuma alternativa foi selecionada.

As compensações entre eles continuam relevantes para a decisão: um conjunto unificado torna a proporção entre invocações e magias uma escolha explícita de deck, mas pode deixar uma fase sem cartas utilizáveis; conjuntos separados tornam o acesso previsível e isolam a base de invocação, mas acrescentam gerenciamento e exigem recompensas vinculadas; uma coleção compartilhada com seleções por fase protege o acesso, mas acrescenta regras de seleção/alocação e pode suavizar o custo da especialização. A estrutura do conjunto inicial, incluindo as cópias iniciais pretendidas e se a criatura posicionada no início está representada nesse conjunto, ainda exige uma decisão além da configuração conhecida do protótipo.

### 6.7 Sistema de cartas de magia

**Aprovado (conceito):** as magias foram concebidas como intervenções em tempo real durante o combate automático. A formação continua sendo a principal fonte de poder de combate sustentado. As categorias conceituais de cartas são:

- **Global:** não depende da presença de um personagem específico; ainda pode ter requisitos de recurso, alvo ou momento.
- **Condicional:** a elegibilidade depende da composição, sinergia, recursos ou estado da batalha.
- **Vinculada a personagem:** depende de um personagem específico e pode ter outro requisito de ativação.
- **Invocação:** adiciona um personagem à formação.

Os rótulos das categorias podem se sobrepor; área de efeito é uma propriedade separada. As regras para combinações de elegibilidade, seleção de alvos, custos, momento de uso, cancelamento, alvos inválidos, conjurações já confirmadas e reembolsos continuam em aberto. **Proposto (primeira exploração):** magias universais em um deck separado, escolha de uma mão após ver a formação e desaceleração do combate durante a mira. Magias condicionadas à composição e magias exclusivas estão adiadas para essa exploração. **Estado de implementação: Não implementado.** Consulte [Ideias para estudo](ideas-to-study.md) para hipóteses de experimentos.

**Aprovado (conceito de requisitos):** uma magia ou habilidade pode depender de personagem, raça, classe, facção, sinergia ativa, quantidade de unidades, posição, estado do personagem, recurso disponível ou condição do encontro; vários requisitos podem ser combinados. Os exemplos são ilustrativos, não compromissos de conteúdo. Entre as decisões em aberto estão como os requisitos se combinam, quando a elegibilidade é atualizada e o que ocorre quando movimento, baixa ou mudança de recurso invalida a elegibilidade. **Proposto:** exibir mudanças de elegibilidade imediatamente e bloquear a confirmação sem gasto se um requisito ou alvo falhar antes da confirmação. Após confirmar, comparar resolver usando o estado confirmado, verificar novamente no impacto ou encerrar um efeito contínuo quando seu pré-requisito falhar; definir regras de reembolso e requalificação. **Proposto:** habilidades futuras podem ser passivas, acionadas automaticamente, condicionais ou ativadas pelo jogador, inclusive por uma carta vinculada a personagem. Cada habilidade futura deve especificar gatilho, alvo, efeito, limite de repetição e indicação ao jogador; nenhuma forma é considerada implementada.

### 6.8 Sistema de mana

A mana do protótipo é um recurso de loja usado para invocações e novas rolagens. Não há mana de combate por criatura implementada ou aprovada. Um recurso separado de combate é uma possibilidade caso as magias precisem dele; sua disponibilidade, custos, recuperação e relação com a mana da loja continuam indefinidos. Atualização de 2026-12-09: a decisão 008 aprova mana de combate por criatura, com o Mago de Fogo como primeiro caso (máximo de 60, +15 por ataque básico que alcança o contato). Consulte o [conceito do Mago de Fogo](creature-concepts/mago-de-fogo.md).

### 6.9 Sistema de recompensas

Após uma vitória que não seja a final no protótipo, o jogador escolhe o tipo de recompensa: descoberta ou mana bônus. Se escolher descoberta, o jogo sorteia uma espécie ainda não descoberta e adiciona uma cópia de Oracle, Watcher ou Fenrir ao conjunto de invocação, cada uma no máximo uma vez por expedição. A descoberta permanece registrada mesmo que sua única cópia seja perdida posteriormente. Quando as três espécies tiverem sido descobertas, a opção disponível será mana bônus. Cada subida também concede a renda básica, independentemente da recompensa.

### 6.10 Sistema de encontros

As composições de encontro do protótipo usam espécies inimigas regulares elegíveis e células de surgimento definidas. A composição e a escala por andar estão especificadas no capítulo 12. Sequências de encontros planejadas, eventos, minibosses e outros chefes são direções propostas, não sistemas aprovados.

### 6.11 Sistema de dificuldade roguelike

A direção aprovada para a partida é aumentar a pressão e oferecer oportunidades de adaptação do deck e da formação. O protótipo atual aumenta a vida e o ataque dos inimigos por andar (capítulo 12). Recuperação de perdas iniciais, curvas de dificuldade mais amplas e progressão de dificuldade entre partidas ainda não foram definidas.

### 6.12 Sistema de eventos

Nenhum sistema de eventos foi especificado ou implementado. Eventos são uma proposta para apresentar escolhas de risco e recompensa, mas seu momento, efeitos, frequência e relação com facções ou encontros exigem uma decisão de design própria.

### 6.13 Sistema de modificadores

As marcas do protótipo são os únicos modificadores de oferta documentados. Modificadores adicionais de criatura, encontro, andar ou partida ainda não foram definidos. Se propostos, devem especificar alvos, acúmulo, duração, persistência e interações antes de se tornarem regras.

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

A intervenção com magias em tempo real é uma direção de design aprovada, mas magias, seleção de alvos pelo jogador durante o combate e qualquer desaceleração do combate não fazem parte das regras verificadas do protótipo nas fontes. Quando o sistema de magias for desenvolvido, deverão ser especificados aviso antecipado, alvo válido, efeito, custo, comportamento de cancelamento e momento de resolução. Nenhuma nova regra de alvo ou habilidade está implícita aqui.

## 8. Personagens e entidades

<a id="creature-roster"></a>

### Elenco aliado do protótipo

<a id="allies"></a>

Os atributos do protótipo são valores-base anteriores às marcas e à escala por andar. Eles descrevem o elenco jogável na referência registrada, não metas universais de balanceamento.

| Espécie | Disponibilidade | Raça | Classe | Vida (HP) | Ataque | Intervalo (s) | Alcance (células) | Mana |
|---|---|---|---|---:|---:|---:|---:|---:|
| Bastion | Começa posicionado; 2 cópias no conjunto | Automaton | Sentinel | 88 | 9 | 1.45 | 0.90 (efetivo 1.00) | 2 |
| Salamander | 1 cópia no conjunto inicial | Elemental | Arcanist | 48 | 11 | 1.25 | 2.10 | 2 |
| Moon Wolf | 1 cópia no conjunto inicial | Bestial | Duelist | 54 | 7 | 0.82 | 0.85 (efetivo 1.00) | 2 |
| Oracle | Descoberta | Elemental | Arcanist | 56 | 14 | 1.55 | 2.60 | 3 |
| Watcher | Descoberta | Automaton | Arcanist | 94 | 12 | 1.35 | 1.00 | 3 |
| Fenrir | Descoberta | Bestial | Duelist | 67 | 10 | 0.78 | 0.95 (efetivo 1.00) | 3 |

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

A subida dos andares aumenta a pressão e oferece oportunidades para o jogador adaptar o deck e a formação. Um sobrevivente mantém exatamente a vida restante e as marcas, e retorna à sua célula de origem no andar seguinte. Uma baixa aliada pode remover uma cópia de sua espécie do conjunto. Uma espécie descoberta amplia o acesso futuro, sujeito à sua oferta, ao custo de mana e à disponibilidade de uma célula. Essas consequências do protótipo tornam a condição da formação parte da progressão.

### Entre expedições

A progressão permanente não está definida. Há uma referência documentada para uma nova partida; registros que reconhecem conquistas sem conceder poder e desbloqueios que ampliam opções futuras são alternativas a serem decididas pelo Product Owner. Não infira a existência de um sistema de metaprogressão.

## 10. Economia e recursos

### Regras de mana no protótipo

| Regra | Valor do protótipo |
|---|---:|
| Reserva inicial | 2 |
| Limite da reserva | 20 |
| Renda-base por subida | 2 |
| Recompensa de mana bônus | +1 nessa subida (total de 3 antes do limite) |
| Nova rolagem | 1 |
| Mão de ofertas | Até 3 cartas |
| Invocação de espécie inicial | 2 |
| Invocação de espécie descobrível | 3 |

A recompensa de mana é aplicada junto com a renda da subida, sujeita ao limite. Invocar consome o custo indicado na oferta; uma nova rolagem substitui a mão inteira. Não há economia de loja, venda, troca ou remoção voluntária documentada.

### Marcas das ofertas

Cada oferta tem 25% de chance independente de receber uma marca; quando recebe, todas as marcas têm a mesma probabilidade.

| Marca | Efeito no protótipo |
|---|---|
| Vital | +12 de vida máxima; a criatura invocada começa com essa vida adicional. |
| Astral | +2 de ataque-base antes dos modificadores de combate. |
| Swift | Intervalo de ataque multiplicado por 0.85. |

Sobreviventes mantêm suas marcas entre os andares. A interação das marcas com melhorias futuras ou outros modificadores não está definida.

### Outras decisões de economia

Ainda está em aberto se a intervenção com magias usa a mana da loja, um recurso de combate separado, usos limitados ou outro modelo econômico. Essa escolha deve ser feita junto com a disponibilidade das magias, seus custos, recuperação e efeitos sobre a economia da formação. Não há outra moeda além de mana documentada.

## 11. Conteúdo do jogo

O conteúdo atual do protótipo consiste no elenco do capítulo 8, ofertas de invocação e marcas, três espécies aliadas descobríveis e os inimigos elegíveis por andar do capítulo 12. Não há catálogo completo de magias, itens, equipamentos, eventos ou facções definido.

Conteúdos futuros devem acrescentar uma função de gameplay ou identidade distinta, indicar suas tags e disponibilidade, especificar gatilho/alvo/efeito/limite de repetição de qualquer habilidade e sua indicação ao jogador, além de identificar interações e valores não definidos. Use uma ficha de criatura em vez de transformar um conceito não aprovado em regra do elenco. As propostas detalhadas existentes para personagens e sinergias continuam explicitamente identificadas como propostas.

## 12. Mundo e design de fases

### Torre, arena e andares

A ambientação é uma torre noturna com um elevador ascendente. O protótipo usa uma arena fixa de 4 × 4 durante uma expedição de dez andares. Biomas, mapas, arenas, exploração e geração procedural adicionais não foram especificados. Uma direção de produção menciona mais de dez andares e um chefe final diferente, com tom solene, mas o total de andares e a identidade do chefe continuam sem definição e não constituem escopo aprovado.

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

O balanceamento deve apoiar escolhas significativas de recrutamento e posicionamento, risco e recompensa, efeitos legíveis e mais de uma composição viável. Não há metas finais de balanceamento nem curvas de dificuldade validadas documentadas. Os valores do protótipo nos capítulos 8, 10 e 12 são uma referência para comparação, não metas finais. Valores propostos em conceitos ou documentos J2 são apenas exemplos experimentais.

### Parâmetros a avaliar

Entre os parâmetros relevantes estão vida, ataque, intervalo, alcance e custo das criaturas; número e escala de inimigos por andar; renda de mana, limite, custos de nova rolagem e ofertas; probabilidade e efeitos das marcas; capacidade do tabuleiro; pressão causada por baixas/perda de cartas do deck; efeitos e limiares de sinergia; disponibilidade, custo, momento e efeito das magias; composição dos encontros; e duração da partida. Qualquer alteração de fórmula ou parâmetro precisa de uma hipótese declarada e evidências proporcionais ao impacto.

### Questões atuais de análise

Avalie se a perda por baixas se acumula em excesso, se as composições continuam viáveis entre andares, como cura/defesa por magia afetaria a vida persistente, se a proteção da linha de frente se acumula com futuras sinergias defensivas e se alguma compra ou formação domina. Sempre que possível, use comparações com estado inicial fixo; informe fatores de confusão, como diferenças nos atributos, custos e marcas das criaturas, estados dos inimigos e seeds. Modelos numéricos J2 de dano e HP não são regras aprovadas.

O modelo antigo e expandido de sinergia por proximidade em [Decisões de Design](design-decisions.md#piece-synergy-system) está adiado e não deve ser confundido com o limiar atual aprovado de espécies distintas. Propostas adicionais e métodos de comparação estão vinculados no capítulo 19.

## 15. Interface e experiência do usuário

### Controles e informações do protótipo

| Entrada | Resposta do protótipo |
|---|---|
| Clicar em uma oferta ou criatura viva | Abre uma ficha informativa com retrato, raça, classe, marca e atributos efetivos. |
| Clicar em **Summon** | Posiciona uma oferta acessível na primeira célula aliada livre; a oferta exibe **Summoned**. |
| Clicar em **Reroll** | Substitui a mão de ofertas e atualiza a mana. |
| Arrastar e soltar um aliado durante a preparação | Destaca as células relevantes da formação e move ou troca o aliado quando a soltura é válida. |
| Passar o cursor sobre um indicador de sinergia ativa | Na revisão histórica `908937a`, o indicador exibia a regra de ativação e a contagem vinculada. Não trate essa dica como comportamento atual verificado da interface. |
| Pressionar **Esc** ou usar o botão de fechar da ficha | Fecha a inspeção; Esc também cancela um arraste pendente. |

O HUD de preparação mostra andar, total de andares, mana, ofertas, ações disponíveis e o painel **Team composition**. O combate mostra barras de vida, rastros de ataque, flashes de dano, contagens de sinergia e atributos atuais durante a inspeção. Os painéis de recompensa e resultado mostram sobreviventes e baixas; a subida mostra o progresso até o próximo andar. Textos e sinais visuais do protótipo não constituem uma especificação final de interface.

### Decisões de UX em aberto

A navegação final, o suporte a controle/teclado, a resolução mínima, as opções de acessibilidade, a apresentação de requisitos sobrepostos de magias e as prévias de alvos/efeitos continuam indefinidos. O GDD estabelece a necessidade de tornar legíveis ações, custos, elegibilidade, estados e resultados de combate; layouts exatos de interface e padrões de produção pertencem à documentação de arte/interface.

## 16. Direção artística

<a id="art-direction"></a>

**Aprovado — direção conceitual:** uma torre misteriosa à noite, com contraste estável na área jogável e variação visual concentrada nos fundos e nas bordas das plataformas. O jogador deve ver o tabuleiro inteiro de um ângulo elevado e oblíquo, com limites de célula distintos e separação clara entre criaturas e HUD. A paleta conceitual usa pedra cinza-ardósia, ferro cor de grafite, fundo azul-noturno discreto e bronze reservado a detalhes cerimoniais; a variação de iluminação pode se concentrar nos fundos e nas bordas das plataformas, preservando o contraste da área jogável. O protótipo usa um tabuleiro 2D fixo com células em forma de losango, horizonte escuro, luar e correntes do elevador. A direção das criaturas usa pixel art detalhada em uma tela nativa de 64 × 64; criaturas mais fracas têm proporções mais simples e naturais, com estilização crescente conforme a força/progressão. Exageros seletivos e contornos ajudam a leitura da silhueta e da função. Esses conceitos não substituem a documentação especializada de [Direção de Arte](../art/ART_DIRECTION.md), [Padrões Visuais](../art/VISUAL_STANDARDS.md) ou o catálogo de assets.

A direção da preparação usa cartas de oferta verticais distintas, cada uma mostrando retrato da criatura, nome e custo de mana visível. O estudo revisado posiciona a mão no canto inferior esquerdo, mana e nova rolagem acima dela e a ação principal no canto inferior direito; posições e medidas exatas são exemplos. Molduras das cartas, tipografia, ornamentos, ícones, proporções das células, escala dos sprites, resolução mínima, tratamento dos andares e representação do sino do Bell Guardian continuam em produção ou em revisão de design. Consulte os [Padrões Visuais](../art/VISUAL_STANDARDS.md) para detalhes de produção.

## 17. Direção sonora

Não há identidade sonora, trilha, ambiência ou design detalhado de efeitos sonoros aprovado e documentado. O áudio deve comunicar claramente golpes normais, invocações com marca, chegada do elevador e o terceiro ataque do Bell Guardian; a seleção desses sinais, seu estilo e implementação continuam em aberto. Não infira uma trilha ou recurso de áudio apenas pela ambientação.

## 18. Acessibilidade e configurações

Os requisitos de acessibilidade e as opções de configuração disponíveis ao jogador ainda não foram especificados. O design deve ser refinado para reduzir barreiras sem fazer com que informações de estado dependam apenas de cor, e deve avaliar legibilidade, opções de controle, configurações de áudio/visuais, redução de movimento e personalização. Esses são tópicos a definir e validar, não afirmações de que as opções já estejam implementadas.

## 19. Validação de Game Design

### Abordagem de playtest

Use uma build fixa e uma seed de expedição não negativa ao comparar partidas repetidas; repita as mesmas compras, novas rolagens, posições e recompensas. Registre ambiente/build, seed e andar, ofertas e marcas, escolhas de formação e seus motivos, duração e resultado do combate, baixas, vida dos sobreviventes, recompensas selecionadas e a interpretação dos sinais pelo jogador antes de explicá-los. Identifique comparações como não controladas quando as condições iniciais diferirem. O procedimento completo do protótipo está no [Protocolo de Playtest](playtest-protocol.md).

### Questões e critérios observáveis

- Os jogadores conseguem entender ofertas, custos, posicionamento, proteção da linha de frente, contagem de sinergia e resultados de batalha pelos sinais disponíveis?
- As escolhas de recrutamento e posicionamento mudam quando o jogador vê uma espécie distinta compatível, uma duplicata ou uma composição sem característica compartilhada?
- Sobreviventes e perdas causadas por baixas tornam a próxima preparação significativamente diferente sem impossibilitar a recuperação?
- A intervenção planejada com magias oferece uma decisão útil, deixando tempo para ler o combate e mantendo a formação como elemento central?
- Duração do combate, primeira baixa, vida retida, compreensão do jogador e escolhas reais de recrutamento/posicionamento revelam estratégias dominantes ou riscos não intencionais?

Estas são perguntas de validação, não limiares para aprovação. Nenhuma meta geral de duração da partida ou de sucesso no primeiro/último andar foi aprovada.

Critérios de aceitação de jogabilidade e a cronologia da Bola de Fogo do Mago estão em [conceito do Mago de Fogo](creature-concepts/mago-de-fogo.md).

### Estudos propostos

Os arquivos J2 de composição, ativação, sinais de sinergia, dano de Warrior e vitalidade de Human contêm cenários em papel ou comparações propostas, não resultados de playtest nem regras aprovadas. Eles distinguem duas espécies de cópias duplicadas, alternativas de atualização/perda, possíveis destinatários de efeitos, fórmulas de dano e persistência de vida. Nenhum resultado de sessão real está registrado nesses arquivos de cenários/modelos. Uma comparação de composição pode sofrer interferência de espécies, custos, atributos e marcas diferentes; os relatórios apontam explicitamente essas limitações. A exploração de magias propõe uma mão pequena de magias universais e compara combates com/sem elas, registrando escolhas, tempo de mira, cancelamentos, baixas e vida retida. Consulte [ideias](ideas-to-study.md), [candidatas de composição](j2-synergy-compositions.md), [cenários de ativação](j2-synergy-activation-scenarios.md), [protocolo de playtest de composição](j2-composition-playtest.md), [esboço de sinais](j2.3-synergy-signals.md), [modelo de dano de Warrior](j2.4-warrior-damage-model.md) e [modelo de vitalidade de Human](j2.4-warrior-vitality-model.md).

<a id="open-design-decisions"></a>

### Decisões de Game Design em aberto

- **Deck e conjunto inicial:** escolher a relação entre decks de invocação e magia, cópias iniciais, aquisição/remoção/melhorias e recuperação de baixas.
- **Efeitos de sinergia:** definir beneficiários, valores, momento de atualização após baixas, tratamento de cópias, acúmulo, comportamento de HP de Human e limiares além de duas espécies.
- **Magias e habilidades:** definir resolução da elegibilidade, custos/recursos, seleção de alvos, momento, invalidação/cancelamento, efeitos após confirmação e reembolsos.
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
| **Espécie** | Identidade contada uma vez para uma sinergia de raça/classe, independentemente de cópias ou marcas visuais. |
| **Raça** | Tag que descreve a origem ou natureza de uma criatura. |
| **Classe** | Tag que descreve a especialização ou função de combate de uma criatura. |
| **Facção** | Vínculo de uma criatura com um grupo ou entidade; mecânicas de facção estão adiadas. |
| **Sinergia** | Efeito coletivo ativado quando uma composição satisfaz a condição de característica. O limiar aprovado de espécies distintas está definido no capítulo 6; os efeitos continuam pendentes. |
| **Conjunto/deck de invocação** | Conjunto reutilizável de cópias de espécies do qual são retiradas as ofertas de invocação do protótipo. |
| **Oferta / mão** | Cartas de invocação atualmente disponíveis ao jogador durante a preparação. |
| **Marca** | Modificador atribuído a uma oferta e mantido por um sobrevivente invocado: Vital, Astral ou Swift no protótipo. |
| **Descoberta** | Recompensa do protótipo que adiciona ao conjunto de invocação uma cópia de espécie antes indisponível. |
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
- [Documento de balanceamento](balacing.md), [documento de progressão](progression.md) e [lista de bugs](bug-to-report.md) estão atualmente vazios; isso não significa que as áreas correspondentes do jogo não tenham regras ou problemas.
