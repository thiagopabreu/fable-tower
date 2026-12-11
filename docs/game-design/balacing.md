# Balanceamento — valores de teste vigentes

Registro dos valores de teste intencionais em vigor (2026-12-11, decisão 063). Eles **não são bugs**. O alvo final continua sendo o valor aprovado nos documentos de origem. O Game Director consolida cada valor depois do playtest. Este arquivo registra apenas o estado informado; não aprova valores.

| Item | Valor de teste vigente | Valor aprovado | Origem do valor aprovado |
|---|---|---|---|
| Mago de Fogo: mana máxima | 15 | 60 | Decisão 016 |
| Mago de Fogo: mana por acerto | 15 | +15 | Decisão 016 |
| Mago de Fogo: intervalo de ataque | 1,7 s | 1,40 s | Conceito do Mago de Fogo (decisão 019) |
| Mago de Fogo: alcance do ataque básico | 3,0 | 2,0 | Conceito do Mago de Fogo (a Bola de Fogo mantém 3 células, decisão 018) |
| Caçador: limiar de sinergia | 1 espécie | 2 espécies | Decisão 032 |
| Caçador: intervalo do disparo | 2 s | 6 s | Decisão 027 |
| Arqueiro da Torre: alcance básico | 3,0 | 2,0 | Decisão 038 |
| Arqueiro da Torre: intervalo de ataque | 1,0 s | 1,30 s | Conceito do Arqueiro da Torre (ficha em creature-concepts) |
| Formação inicial | somente o Arqueiro da Torre | Criatura inicial sorteada por seed, fora do deck (quantidade e pool a definir) | Decisão 072 (substitui a 013) |
| Vida de inimigo por andar | 5 por andar | 3 por andar | GDD capítulo 12 |

Notas:

- O Game Director gostou do Mago com mana máxima e ganho por acerto de 15 (com isso a Bola de Fogo sai a cada acerto, diferente do ciclo de quatro ataques básicos da decisão 016).
- Os limiares de sinergia são editados pelo Game Director e podem mudar durante o playtest.
- Hipóteses a simular (decisões 064, 068, 074 e 069): mão de 7 cartas, deck inicial de 15 cartas (6 Runas mais criaturas), valores das 6 Runas e possível teto para escudos e lentidões acumulados, renda de 2 de mana por andar e moedas. Nenhum desses números é aprovado como final.
- Tetos de lentidão e escudo (decisões 085 e 086): hipóteses a simular; veja a tabela abaixo.
- Vida e progressão dos inimigos: balanceamento futuro, sem números definidos agora.
- As colunas de valor aprovado repetem os documentos citados; o autor deste registro não verificou os arquivos de configuração do jogo. Confirmar os valores de teste no código e nos recursos antes de usá-los em comparações.

## Tetos de Runas e Caçador: aprovado versus implementado

| Item | Aprovado (hipótese a simular) | Implementado hoje |
|---|---|---|
| Teto de lentidão (Maré) | Fator efetivo mínimo 0,5 sobre o produto; sem limite de instâncias; duração fixa sem renovação (decisão 085) | Sem teto |
| Teto de escudo (Égide) | No máximo 2 escudos simultâneos e 30 de escudo total por alvo; acima disso a conjuração é bloqueada sem gasto; indicador "no teto" (decisão 086) | Não implementado |
| Disparo do Caçador | Projétil liberado ao fim da mira; a lentidão atrasa o dano; voo é apresentação (decisão 084) | Dano congelado em t0 |
| Golpe totalmente absorvido | Conta como acerto, com feedback de absorção distinto (decisão 089) | Não implementado |

Os tetos de 0,5, 2 escudos e 30 de escudo são hipóteses a simular contra a vida máxima real das criaturas; não são valores finais.
