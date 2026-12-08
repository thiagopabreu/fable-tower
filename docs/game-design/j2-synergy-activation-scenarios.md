# Cenários de ativação e perda de sinergia da J2

**Status:** `PROPOSED`. Estes cenários são verificações em papel. O [direcionamento da J2](synergy-system.md#refer%C3%AAncia-e-dire%C3%A7%C3%A3o) usa duas espécies aliadas vivas e distintas com a mesma característica, em qualquer posição do tabuleiro. O [protótipo J1](mechanics.md#synergy-and-frontline-defense) usa uma regra de proximidade. Os resultados abaixo não descrevem o comportamento atual do jogo.

## Alternativas comparadas

- **Quando atualizar.** Em atualização imediata, recontar após cada baixa e desligar o efeito assim que a contagem cair abaixo de duas espécies. Na alternativa de início de combate, a formação inicial fixa a ativação até o resultado. A contagem volta a ser avaliada na próxima preparação. Em ambas, só unidades vivas podem receber efeitos.
- **Quem recebe.** Com todos os portadores, cada unidade viva da característica recebe o efeito ativo, inclusive cópias. Com um representante por espécie, só a primeira unidade viva daquela espécie em uma ordem fixa de preparação recebe o efeito. Se ela cair, a próxima unidade viva da mesma espécie a substitui enquanto a característica estiver ativa. Nas duas propostas, cada espécie fornece um único ponto na contagem.
- **Raça e classe.** Avaliar os limiares separadamente. Comparar efeitos simultâneos com um único efeito por unidade. Para produzir uma expectativa verificável no segundo caso, o exemplo usa prioridade de classe. A prioridade é uma hipótese deste cenário.

## Cenários e resultados esperados

A, B e C são espécies ilustrativas. A e B são Humanas e Guerreiras. C não compartilha raça nem classe com A ou B. A1 e A2 são cópias de A, e A1 vem primeiro na ordem de preparação. Nos casos sem baixa, as duas alternativas de atualização produzem o mesmo resultado durante o combate.

| Cenário | Conferência da contagem | Resultado esperado |
| --- | --- | --- |
| Duas cópias, A1 e A2 | Humano = 1 espécie (A). Guerreiro = 1 espécie (A). | As duas características ficam inativas. Nenhuma cópia recebe efeito em qualquer alternativa de destinatário. |
| A1 e B em extremos do tabuleiro | Humano = 2 (A, B). Guerreiro = 2 (A, B). A distância não entra na contagem. | As duas características atingem o limiar. Com efeitos simultâneos, ambas as unidades recebem raça e classe. Com um único efeito por unidade e prioridade de classe, ambas recebem somente classe. |
| A1 e C | Cada característica presente conta uma espécie. | Nenhuma característica atinge o limiar. Nenhuma unidade recebe efeito. |
| A1, A2 e B vivos | Humano = 2 (A, B). Guerreiro = 2 (A, B). A2 não aumenta a contagem. | Na opção com todos os portadores, A1, A2 e B recebem cada efeito concedido. Com um representante por espécie, A1 e B recebem o efeito. Com efeitos simultâneos, vale para raça e classe. Com a prioridade ilustrativa, vale apenas para classe. |
| A1 cai e A2 e B sobrevivem | Humano e Guerreiro continuam em 2 (A, B). | A ativação se mantém nas duas alternativas de atualização. Com todos os portadores, A2 e B continuam beneficiários. Com um representante por espécie, A2 assume o lugar de A1 e B continua beneficiado. |
| Em seguida B cai, restando A2 | A contagem de vivos passa a 1 (A) nas duas características. | Na atualização imediata, A2 perde os efeitos ativos. Na alternativa de início de combate, A2 conserva os efeitos concedidos até o resultado. Sem outra espécie compatível na preparação seguinte, os efeitos ficam inativos. Com a prioridade ilustrativa, só o efeito de classe é mantido ou perdido. |

## Leitura para revisão

A conferência de cada linha segue a mesma ordem: listar as espécies vivas, agrupar por característica, comparar com o limiar e resolver os destinatários. A perda de A1 mostra troca de beneficiário sem mudança de contagem. A perda de B mostra mudança de contagem mesmo quando uma cópia de A sobrevive.

Atualizar por baixa torna a sobrevivência de cada espécie relevante durante o combate e exige explicar quando o efeito some. Fixar a ativação no início mantém o resultado da preparação previsível, mas o sinal precisa distinguir o efeito ainda ativo da contagem atual de vivos. Beneficiar todos os portadores dá valor a cópias depois que outra espécie ativa o efeito. Usar um representante reduz o alcance do efeito e exige indicar quem o recebe e quando a cópia assume. Se raça e classe coexistirem, os dois efeitos precisam aparecer separadamente. Com prioridade, a interface precisa mostrar qual dos efeitos aptos está sendo aplicado à unidade.

Os exemplos conferem ativação e destinatários. Valores de bônus, cálculo do HP ao ganhar ou perder o efeito e composição viável do elenco ficam em aberto.
