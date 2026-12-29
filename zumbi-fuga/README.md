# Fuga Lotada — protótipo

Quebra-cabeça de estacionamento com zumbis. Planejamento em [GDD.md](GDD.md).

## Como abrir no Unity
1. Instale o Unity Hub e o **Unity 6 LTS**.
2. Crie um projeto novo com o modelo **2D** dentro de qualquer pasta.
3. Copie `unity/Assets/_Game` para a pasta `Assets` do projeto.
4. Na janela Game, escolha uma proporção de retrato (por exemplo, 1080×1920).
5. Aperte **Play** em qualquer cena.

## Como jogar
Toque nos carros com a saída livre (a seta mostra a direção). Cada sobrevivente da fila entra num carro da
mesma cor. Carro bloqueado ou esperando vazio faz barulho e aproxima a horda.

## Testes das regras (sem Unity, precisa do .NET 8)
```
dotnet test tests
```

## O que o protótipo tem e o que falta
- Tem: 20 fases geradas e sempre vencíveis, 4 vagas, horda, desfazer, vaga extra, progresso salvo e 3 idiomas.
- Falta: arte, som, animações, tutorial, obstáculos, embaralhar a fila, anúncios e compra.
