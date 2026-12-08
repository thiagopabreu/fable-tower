# Roteiro de playtest do protótipo

Use o primeiro combate para observar como a formação e os sinais da interface orientam as decisões do jogador. O roteiro também permite repetir o combate com as mesmas condições e comparar o desfecho.

## Preparação da partida

1. Use uma cópia local do commit `dd852e28863d39e50ec41b10f57660d703c699c9`, com Godot 4.7.2 .NET e SDK .NET 10. Registre também a plataforma. Abra `project.godot` no editor.
2. Em `main.tscn`, selecione o nó raiz **Tower** e defina **Reproducibility → Expedition Seed** como `1711` no Inspetor. Salve esse ajuste na cópia local e execute o projeto com **F5**. O valor padrão `-1` sorteia uma seed nova. Use um valor não negativo para repetir a partida.
3. Confira o piso 1, 2 de mana, um Bastion já posicionado e a mão inicial. Registre as ofertas na ordem exibida, incluindo marcas. Use os recursos e as regras padrão da versão acima.

## Execução e registro

1. Na preparação, registre cada decisão na ordem em que ocorreu. Anote a oferta e sua marca se houver compra, os rerolls, a célula de destino de cada arraste e a formação final. Identifique posições pela fileira (frente ou retaguarda) e pela coluna da esquerda para a direita. Anote também por que o jogador tomou cada decisão.
2. Inicie o cronômetro ao clicar em **Start battle**. Durante o combate automático, registre quais sinais o jogador percebeu e o que entendeu deles. Por exemplo, pergunte o que significa a redução de dano na ficha da criatura ou como a interface indica uma sinergia. Registre a interpretação antes de explicar a regra.
3. Pare o cronômetro quando surgir a tela de resultado, antes de escolher a recompensa ou reiniciar. Registre a duração, o desfecho (vitória no combate, derrota ou impasse), as baixas por espécie e o HP de cada sobrevivente. Leia o HP na ficha quando houver acesso. Se um valor não puder ser lido, registre essa limitação. Se continuar para outro piso, anote a recompensa selecionada.
4. Para repetir o combate, reinicie com o mesmo commit e a mesma seed. Compare a mão inicial e reproduza as compras, rerolls e arrastes na mesma ordem. Para repetir a sequência em pisos posteriores, reproduza também as escolhas de recompensa. Registre qualquer divergência no estado inicial ou no resultado. Compare a duração de relógio separadamente, pois ela pode variar entre máquinas.

## Exemplo de registro preenchido

Exemplo ilustrativo. O desfecho, o tempo, o HP e a interpretação abaixo são fictícios e não constituem uma previsão para essa seed.

| Campo | Exemplo |
| --- | --- |
| Versão e ambiente | `dd852e28863d39e50ec41b10f57660d703c699c9`, Godot 4.7.2 .NET, SDK .NET 10, Windows |
| Seed e partida | `1711`, piso 1, 2 de mana, mão inicial ilustrativa em ordem: Bastion sem marca, Moon Wolf com Swift, Salamander sem marca |
| Decisões e composição | Sem compra, reroll ou arraste. Mantive o Bastion sozinho em sua casa inicial para observar a formação padrão. |
| Duração e desfecho | 12,4 s, vitória no combate. Nenhuma recompensa selecionada, pois o registro termina no primeiro resultado. |
| Baixas e vida restante | Zero baixas aliadas. Bastion com 31 de 88 HP. |
| Compreensão dos sinais | Identificou a perda de vida pela barra. Na ficha, interpretou a redução de dano na frente como um bônus de ataque. |
