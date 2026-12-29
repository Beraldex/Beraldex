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

| A partir da fase | Novidade |
|---|---|
| 4 | Horda |
| 6 | Cores escondidas na fila (em algumas fases) |
| 9 | Carro trancado, que só sai depois do carro com a chave |
| 12 | Zumbi segurando um carro |

## Testes das regras (sem Unity, precisa do .NET 8)
```
dotnet test tests
```

## O que o protótipo tem e o que falta
- Tem: menu, 40 fases sempre vencíveis, estrelas, tutorial, 3 obstáculos, 3 ajudas, 3 veículos, 3 zumbis e
  4 sobreviventes desenhados, animações, sons sintetizados, anúncio simulado, progresso salvo e 3 idiomas.
- Os desenhos saem de `arte/gerar.js`; edite e rode `node arte/gerar.js` para mudá-los.
- Falta: som e música definitivos, SDK de anúncios, compra, ícone, telas de loja e build para Android e iPhone.
