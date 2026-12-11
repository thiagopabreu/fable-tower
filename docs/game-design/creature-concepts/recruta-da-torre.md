# Recruta da Torre — conceito de criatura

**Status do conceito:** `APPROVED` pelo Game Director. A identidade e a direção da criatura foram aprovadas; valores de teste, fórmula da habilidade, custo e regras gerais de sistema continuam em avaliação. Nada nesta ficha foi implementado no jogo.

## Intenção

O Recruta da Torre é um jovem humano que começa a subida sem prestígio ou equipamento excepcional. Ele enfrenta a torre por coragem e pela vontade de provar que pode proteger quem sobe com ele. Sua técnica é simples: golpes comuns de espada e um corte deliberado, mais forte, que exige as duas mãos. A peça deve comunicar um herói novato, capaz de contribuir na primeira linha sem ocupar o papel de tanque de Bastion.

Ver [sistema de criaturas](../creature-system.md) para o significado de nível 1 e os campos gerais de uma peça; ver [sistema de sinergias](../synergy-system.md) para regras e questões compartilhadas.

## Ficha do conceito

| Campo | Conceito aprovado ou hipótese identificada |
| --- | --- |
| Espécie / nome de exibição | Recruta da Torre. |
| Lado, nível e etiquetas | Aliado; nível 1; Humano / Guerreiro; sem facção definida. |
| Papel | Combatente corpo a corpo de entrada, com dano previsível e breve destaque no terceiro golpe. Prefere a linha de frente, mas deve ser menos resistente que Bastion. |
| Disponibilidade e custo | Ofertas dos primeiros andares; **2 mana de loja** como hipótese para comparação com as criaturas iniciais atuais. Quantidade de cópias e presença no baralho inicial em aberto. |
| Atributos iniciais para teste | **62 HP, 8 de ataque básico, intervalo de 1,15 s, alcance de 1 célula.** Não são metas de balanceamento aprovadas. Para referência, Bastion tem 88 HP, 9 de ataque e intervalo de 1,45 s; Moon Wolf tem 54 HP, 7 de ataque e intervalo de 0,82 s. [Elenco atual](../game-design-document.md#allies) |
| Ataque básico | Um golpe de espada contra um alvo ao alcance. |
| Habilidade | **Golpe Certeiro:** a cada terceiro ataque, o Recruta firma os pés, empunha a espada com as duas mãos e desfere um corte vertical, de cima para baixo, no alvo atual. O golpe **substitui** o ataque básico daquela vez e causa dano maior; **14 de dano de habilidade** é apenas valor inicial para teste. |
| Ativação | Contagem de ataques executados, sem mana de combate nesta proposta. O Golpe Certeiro é **uma única instância de ataque**; seu dano não conta como novo ataque nem dispara novamente o próprio gatilho. Se o alvo deixar de ser válido antes do impacto, a regra de cancelamento e de consumo da contagem precisa ser definida. |
| Passiva individual | Nenhuma nesta primeira versão. Habilidade, raça e classe já oferecem sinais suficientes para avaliar o papel da peça. |

### Leitura visual do Golpe Certeiro

O sinal antecipatório deve distinguir o terceiro golpe antes do impacto: pequena pausa no movimento, postura estável e espada erguida com as duas mãos. Em seguida, o corte desce em arco vertical até um único alvo, com impacto mais forte que o ataque comum e retorno à pose de combate. A duração exata precisa preservar a cadência legível do combate; o sinal não deve sugerir uma segunda pancada ou atingir unidades adicionais. O mesmo gesto precisa continuar reconhecível no sprite na escala de jogo, cuja técnica, resolução e frames serão definidos no piloto do Arqueiro da Torre (AD-002). Não há animação ou arte final aprovada nesta ficha.

## Arte de referência

![Estudo visual do Recruta da Torre](../../../art-dev/characters/tower-recruit/concept/tower-recruit-concept-v1.png)

O estudo existente apresenta cabelo castanho, lenço avermelhado, peitoral metálico simples sobre roupa escura, espada de uma mão em repouso e uma leitura pequena sobre casa em losango. É **referência conceitual**, não sprite final. A ação com duas mãos pertence ao Golpe Certeiro; sua transição a partir da pose de repouso precisa ser verificada em animação. Avaliar silhueta, espada e lenço tanto na arena quanto no retrato da oferta, seguindo a direção de proporções mais naturais para criaturas fracas. [Direção artística](../../art/ART_DIRECTION.md#escolhas-do-game-director)

A primeira [comparação de pixel art](../../../art-dev/characters/tower-recruit/archive/tower-recruit-pose-study-v1-board.png), registrada como legado anterior ao AD-002, reúne repouso e antecipação do Golpe Certeiro. Os quadros estão em produção e aguardam avaliação; detalhes técnicos constam no [catálogo de assets](../../art/ASSET_CATALOG.md#recruta-da-torre--primeiro-estudo-de-poses).

O Recruta possui as etiquetas Humano e Guerreiro. Os efeitos, destinatários, patamares e cálculos pertencem à [proposta de sinergias](../synergy-system.md).

## Avaliação e decisões pendentes

- Confirmar se o papel, a fantasia heroica e o contraste com Bastion são reconhecíveis no tabuleiro e na carta; conferir a leitura do corte vertical em escala de jogo.
- Em combates com condições fixas, medir dano básico e de habilidade, frequência do terceiro golpe, tempo até a primeira baixa e HP carregado ao andar seguinte. Comparar a peça sozinha e com outra espécie Humana, Guerreira ou ambas, conforme a proposta de sinergias.
- Decidir se a habilidade substitui o terceiro ataque com dano fixo, percentual do ataque ou outra fórmula; definir o resultado de interrupção ou perda do alvo, e se a contagem reinicia em cada combate.
- Definir o custo final, a quantidade de cópias no baralho e a presença ou não na formação inicial.
- Avaliar se o estudo de arte conserva a identidade do Recruta no sprite final e se o Golpe Certeiro permanece legível em formações densas.

