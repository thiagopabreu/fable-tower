# Roteiro de validação do Recruta da Torre

Este roteiro verifica a integração do Recruta em uma expedição repetível, a leitura das animações aprovadas e as regras de combate e composição. Registre ambiente, seed, formação, ações, desfecho e vida restante. Use uma cópia local do projeto para os cenários que alteram Resources.

## Preparação

1. Abra a cópia de QA do projeto no Godot 4.7.2 .NET. Em `main.tscn`, selecione o nó raiz **Tower** e defina **Reproducibility → Expedition Seed** como `1711`. Execute com **F6** e registre a versão, a plataforma e a seed.
2. No fluxo normal, mantenha Bastion como Starting Ally. Confira a mão inicial na ordem Bastion, Bastion, Recruta da Torre, todos sem marca. No Inspetor, `balance/GameRules.tres` contém uma cópia de `tower_recruit` em **Starting Deck**. Compre o Recruta, confira o custo e prossiga com o roteiro de posicionamento e expedição.
3. Abra a ficha do Recruta e confira nível 1, raça Human, classe Warrior, 62 HP, 8 de dano básico, intervalo de 1,15 s, alcance de 1 célula, movimento de 0,65 célula/s e custo de 2 mana. Use uma carta sem marca para conferir os valores base.

## Invocação, composição e expedição

1. Com 2 mana e uma casa livre, compre a oferta do Recruta. Confirme o débito de mana, a remoção da oferta e a entrada na formação. Tente posicioná-lo em casas da frente e da retaguarda, troque-o de casa com outra unidade e confira a ficha e a indicação de formação.
2. Inicie o combate e observe aquisição de alvo, movimento, alcance e ataque. Verifique o efeito aprovado de linha de frente do jogo e confirme que os atributos acima correspondem à ficha.
3. Conclua a luta e siga para a recompensa e o próximo andar. Confira que sobreviventes preservam a vida restante e a marca conforme o sistema de expedição, e que as cópias do deck são atualizadas em caso de baixa. Reinicie com a mesma seed e repita a sequência, comparando a mão e o resultado.
4. Registre duração, resultado, baixas por espécie, vida dos sobreviventes e decisões de compra, posicionamento e recompensa, seguindo o [protocolo geral de playtest](playtest-protocol.md).

## Habilidade Golpe Certeiro

1. Para um teste reproduzível sem aliados, salve uma cópia de `main.tscn` como `RecruitManual.tscn` dentro da cópia local de QA. Selecione **Tower** e torne únicos `Rules`, `Allies` e `Enemies` no Inspetor antes de editar os Resources. No `Rules` dessa cena, defina `StartingAllyId` como `tower_recruit` e `EnemySpawnCells` como uma única célula `Vector2(3, 0)`. No recurso `Tower → Reproducibility`, defina `Expedition Seed` como `1711`.
2. Expanda `Enemies → Species`, torne único o Resource do Wraith e defina `BaseHealth = 30` e `BaseDamage = 1`. Execute `RecruitManual.tscn` com **F6** e clique em **Start battle**. Não compre nem invoque aliados. O Recruta parte sozinho, deve se aproximar do Wraith e acertar dois ataques básicos de 8 antes do Golpe Certeiro de 14. Como o Wraith começa com 30 HP, o terceiro contato deve derrotá-lo. Observe o decréscimo de HP em cada contato e a sequência de animação correspondente. Resultado esperado: `All your creatures survived.`
3. Para observar morte, mantenha a mesma cena, seed, posição e demais valores, altere somente o `BaseDamage` do Wraith para `100` e execute de novo. Clique em **Start battle**. Confirme que um golpe letal no Recruta inicia Death, que a sequência termina em 775 ms e que a pose final fica retida. Resultado esperado: `One copy was removed from your deck.` e derrota da expedição.
4. Na luta normal, o ataque básico deve ter um contato aos 370 ms na sequência de 700 ms. Depois de dois ataques básicos válidos, o próximo usa Golpe Certeiro, com um único contato de 14 de dano fixo aos 455 ms na sequência de 835 ms. Confirme que ataque básico e especial recebem a mitigação normal e que não há dano antes do contato, alvo secundário ou novo acionamento pelo golpe especial.
5. O cenário automatizado `RecruitScenario` cobre a invalidação do alvo durante a antecipação, a preservação da carga quando o alvo se torna inválido e o contador zerado ao começar outro combate. A luta automática não oferece controle confiável do alvo para reproduzir esses casos manualmente.

O clipe Hit dura 300 ms. A cadência de ataque não espera a animação de reação terminar, então o ataque seguinte pode abreviar o clipe. Com a marca Swift, isso pode ocorrer por volta de 133 ms após o fim do especial nos passos de simulação de 60 Hz. Confirme a próxima ação no tempo normal, sem exigir que Hit complete os 300 ms em todo caso.

## Animações e identidade visual

Inspecione os quadros na escala nativa e ampliados com filtragem **Nearest**. Confira o pivô de tabuleiro (32, 62), a silhueta, paleta e equipamento do Master Sprite. Use os arquivos aprovados em `art/characters/tower-recruit/` e a Idle v3. Os contatos são resolvidos no primeiro passo de simulação de 60 Hz que alcança o tempo especificado.

| Estado | Resultado esperado |
| --- | --- |
| Idle | 4 quadros em 1.000 ms, em loop, durante espera. |
| Run | 8 quadros em 480 ms, em loop e sem root motion, enquanto a unidade se desloca. |
| Ataque básico | 9 quadros em 700 ms, uma reprodução, com um contato em 370 ms. |
| Golpe Certeiro | 9 quadros em 835 ms, uma reprodução, com um contato em 455 ms. |
| Hit | 4 quadros em 300 ms após receber dano, podendo ser interrompida pela próxima ação conforme a cadência. |
| Death | 7 quadros em 775 ms, uma reprodução, mantendo a pose final. |

Confira o retorno à animação compatível com o estado de combate após as reproduções únicas. A morte deve mostrar sua sequência completa e reter a pose final.

## Sinergias

O HUD continua contando espécies aliadas distintas vivas para raça e classe. Duas cópias da mesma espécie contam uma única vez. Para uma checagem reproduzível do efeito, use uma cópia de QA da cena e Resources duplicados locais à cena. Nesse fixture, altere as tags de Bastion para Human e Warrior e use Bastion como a segunda espécie aliada distinta do Recruta. Não salve a alteração no Resource de produção.

1. Em outra cópia de QA da cena, torne únicos os Resources locais. Defina `StartingAllyId` como `tower_recruit`, `StartingDeck` como duas cópias de `tower_recruit` e uma de `bastion`, e `StartingMana = 6`. Inicie com seed `1711`. Com o Recruta inicial e sem outro tipo de espécie na formação, compre as duas cópias adicionais de Recruta. O HUD deve manter cada sinergia abaixo do limiar, pois as cópias contam como uma espécie.
2. Compre o Bastion e, nessa cópia de QA, altere suas tags para Human e Warrior. O HUD mostra `ready` na preparação. Para observar uma baixa sem encerrar logo a luta, torne único o Wraith e defina `BaseHealth = 500` e `BaseDamage = 100`. Ao iniciar combate, as duas sinergias ficam `active` e seus efeitos são definidos no início da luta.
3. Inspecione o Recruta antes e depois de iniciar o combate. Confira Human com +30 de vida máxima, sem aumentar a vida atual, e Warrior com ×1,15 aplicado uma única vez ao ataque básico (8 × 1,15 = 9,2) e ao Golpe Certeiro (14 × 1,15 = 16,1). Cópias elegíveis recebem o efeito, sem aumentar a contagem de espécies.
4. Se um Recruta cair primeiro e outra cópia sobreviver ao lado de Bastion, confirme `2/2 (active)`. Para testar a perda da segunda espécie, repita com o Wraith em `(3, 1)` como única célula de invocação inimiga, Bastion logo à frente em `(3, 2)` e os Recrutas no lado oposto. Quando Bastion cair e ao menos um Recruta ainda estiver vivo, confirme `1/2 (active)` para as duas sinergias e verifique que os bônus persistem até o resultado. A formação é reavaliada no próximo combate: com apenas Recrutas, os dois bônus ficam inativos.

Não existe parceiro Humano/Guerreiro na composição de produção. Esse fixture de QA valida os efeitos sem adicionar outra unidade ao jogo.

## Verificação complementar

O cenário automatizado `PrototypeBaseline` inclui cobertura do Recruta em memória. Execute-o como complemento à inspeção manual da cena, da importação dos assets, da apresentação das animações e da sincronização visual dos contatos.
