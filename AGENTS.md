# Convenções de código

Use inglês nos nomes de arquivos, classes, métodos e variáveis. Escreva comentários em português que expliquem a função, as regras que ela preserva e os efeitos relevantes para quem a chama. Prefira `/// <summary>` em C# para que a explicação apareça no editor. Use comentários locais para decisões que não ficam claras pela leitura do código.

# Arte do jogo

Para novas criaturas, use o gerador de imagens do GPT para produzir pixel art. Peça poses da mesma criatura em células regulares e com fundo transparente. Recorte os quadros, alinhe os pés e valide a animação sobre o tabuleiro. O atlas atual usa células de 64 × 64, uma coluna por espécie e uma linha por pose.

Monte o piso dos andares com tilesets isométricos. Mantenha os parâmetros ajustáveis nas tabelas de `balance/`.

# Edição pelo Godot

Mantenha a composição visual em cenas editáveis. A tela de preparação usa `main.tscn`, `cenas/arena.tscn` e `cenas/hud.tscn`. As cartas compartilham `cenas/carta.tscn` e a ficha usa `cenas/ficha.tscn`. Ao atualizar os dados da partida, preserve as posições e os tamanhos definidos no editor.
