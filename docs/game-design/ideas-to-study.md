# Ideias de jogo a estudar

Este documento reúne ideias de gameplay que ainda precisam de análise, prototipagem ou playtest. Os registros aqui não alteram as regras atuais nem autorizam implementação. Quando uma ideia for aprovada, suas regras devem ser transferidas para a documentação de mecânicas e decisões correspondente.

## Sistema de magias durante o combate

**Status:** `PROPOSED` — conceito em estudo; regras e valores não aprovados.

### Ideia

Manter o deck de monstros com seu funcionamento atual e criar um deck separado de magias. No início de cada combate, o jogador recebe cartas desse deck e escolhe quais levar para a luta. Ao segurar uma carta de magia para mirar ou lançá-la, o combate entra em câmera lenta, dando ao jogador tempo para escolher o momento e o alvo.

A seleção da mão deve acontecer depois de o jogador conhecer a formação daquele andar. Assim, ele não precisa prever quais criaturas terá ao montar as opções de magia. As magias consideradas para a primeira versão são universais e utilizáveis por qualquer formação.

### Direção atual

- Preservar o deck de monstros e suas regras existentes; o deck de magia é um sistema independente.
- Oferecer a escolha das magias no início do combate, com a formação do jogador conhecida.
- Usar magias universais como base, para que as opções não dependam de uma composição específica de heróis.
- Ao segurar uma carta disponível, desacelerar temporariamente a luta enquanto o jogador mira. Cancelar ou escolher um alvo inválido não deve gastar a magia nem seu recurso.
- Tratar a câmera lenta como uma ajuda para mirar e decidir, não como pausa ilimitada. A duração, velocidade e limite por combate ainda precisam de teste.
- Separar qualquer recurso gasto para lançar magias da mana atual de invocação e renovação de ofertas, caso o combate precise de mana própria.

### Adiado para uma etapa posterior

Magias condicionadas à presença de classes, raças ou espécies e assinaturas próprias de heróis ficam fora da primeira exploração. Retomar essas possibilidades depois que o sistema de sinergias estiver definido e o elenco tiver mais heróis. Isso permitirá avaliar esses requisitos junto das regras de composição, em vez de criar interações prematuras.

### Questões para estudar

- Quantas cartas o grimório contém e quantas o jogador escolhe para cada combate?
- O grimório é fixo, construído no início da expedição ou alterado ao longo da run?
- Qual é a quantidade e a recuperação de mana de combate? Cada magia pode ser usada uma vez ou várias vezes?
- Qual velocidade de combate durante a mira dá tempo suficiente sem tornar a luta lenta?
- A mira deve usar segurar e soltar, ou também oferecer seleção e confirmação por clique/tecla?
- Quais efeitos universais criam decisões úteis sem eclipsar recrutamento, posicionamento e combate automático?
- Como as magias interagem com vida persistente entre andares, baixas e encontros como o Bell Guardian?

### Primeiro teste sugerido

Testar uma mão pequena composta apenas por magias universais simples, como dano direto e proteção temporária. Comparar combates equivalentes com e sem magia e observar se o jogador entende a mão, escolhe alvos de forma confiável e toma decisões relevantes sobre quando gastar suas cartas. Registrar cartas escolhidas e lançadas, tempo gasto mirando, cancelamentos, baixas e vida restante ao avançar.

Os valores de mana, dano, escudo, velocidade lenta e quantidade de cartas devem ser definidos como parâmetros experimentais do protótipo, não como regras finais.
