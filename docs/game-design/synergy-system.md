# Sistema de sinergias — proposta geral

**Status:** `PROPOSED`. O Game Director direcionou a contagem por espécies distintas e as categorias iniciais, mas valores, destinatários, patamares e semântica de efeitos ainda dependem de avaliação. Nada aqui foi implementado.

## Referência e direção

O protótipo concede **+25% de ataque uma vez por criatura** quando dois aliados vivos da mesma raça ou classe estão a até **1,5 células**. Cópias da mesma espécie podem formar esse vínculo. Não há facção implementada. A proposta anterior de vínculos por proximidade em [decisões de design](design-decisions.md#piece-synergy-system) permanece registro histórico `PROPOSED` e foi adiada; suas hipóteses de distância, cópias e facção de abertura não definem esta direção. [Mecânicas atuais](mechanics.md#synergy-and-frontline-defense)

Para a nova proposta, a característica ativa com **ao menos duas espécies distintas de aliados vivos no mesmo tabuleiro**, **sem requisito de proximidade**. Cópias da mesma espécie não aumentam a contagem. A morte de uma espécie pode alterar a contagem; o momento exato de atualização e se cópias recebem um efeito já ativado ainda precisam ser definidos. Classe, raça e facção são categorias distintas; facções ficam adiadas nesta etapa. A direção inicial investiga classe como expressão de função de combate e raça como identidade defensiva, sem obrigar que todos os efeitos se encaixem nessas definições.

## Efeitos iniciais em discussão

| Característica | Direção proposta | Questões antes da implementação |
| --- | --- | --- |
| Guerreiro, classe | **+ataque básico e +dano de habilidade somente para Guerreiros.** | Definir valores, ordem de cálculo e se habilidades que escalam com ataque recebem os dois bônus. É necessário evitar aumento duplo acidental: uma fórmula que primeiro aumenta o ataque e depois multiplica o dano derivado dele pode intensificar a habilidade duas vezes. Usar dano de habilidade independente, ou uma regra explícita de cálculo, são alternativas para teste. |
| Humano, raça | **+HP real do personagem**, com **+30 HP** como exemplo inicial, em vez de escudo temporário. | Definir aumento de vida máxima e atual, aplicação quando a sinergia aparece, perda quando deixa de estar ativa e persistência da vida restante entre andares. Evitar cura repetida por alternância da condição. Testar com a marca Vital e a defesa de linha de frente. |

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

1. Quando a contagem de aliados vivos é atualizada e quando um efeito pode começar ou terminar?
2. Cópias recebem os efeitos ativados por outras espécies, embora não aumentem a contagem?
3. Quais efeitos atingem portadores e quais atingem todo o time?
4. Qual fórmula separa ataque básico de dano de habilidade, e quais são os valores de Guerreiro?
5. Como o HP real de Humano altera vida máxima, vida atual e vida persistente entre andares? O exemplo de +30 é adequado?
6. O elenco e as oito casas justificam patamares além de duas espécies?
7. Quando houver facções, sua identidade será aura, campo, evento ou outra abordagem, e quais limites impedem propagação repetida?
