# Fuga Lotada — protótipo

Quebra-cabeça de estacionamento com zumbis. Planejamento em [GDD.md](GDD.md).

## Como abrir no Unity
1. Instale o Unity Hub e o **Unity 6 LTS**.
2. Crie um projeto novo com o modelo **2D** dentro de qualquer pasta.
3. Copie `unity/Assets/_Game` para a pasta `Assets` do projeto e use o menu **Fuga Lotada → 1. Configurar projeto**.
4. Na janela Game, escolha uma proporção de retrato (por exemplo, 1080×1920).
5. Aperte **Play** em qualquer cena.

## Como jogar
Toque nos carros com a saída livre (a seta mostra a direção). Cada sobrevivente da fila entra num carro da
mesma cor. Carro bloqueado ou esperando vazio faz barulho e aproxima a horda.

As regras de progressão e as novidades por fase estão no [GDD.md](GDD.md).

## Calibrar a dificuldade
```
dotnet run -c Release --project ferramentas              # mede
dotnet run -c Release --project ferramentas -- ajustar   # recalibra
```

## Testes das regras (sem Unity, precisa do .NET 8)
```
dotnet test tests
```

## O que já tem e o que falta
- Tem: 100 fases sempre vencíveis, moedas, prêmio diário, refúgio, obstáculos, 3 ajudas, desenhos, animações, sons e música, 3 idiomas,
  anúncio com recompensa (AdMob, com consentimento; simulado sem o plugin) e menu de build para celular.
- Falta: testar no Unity e no celular, contas nas lojas e no AdMob, capturas de tela e ajuste de dificuldade.
- Passo a passo até a loja: [PUBLICACAO.md](PUBLICACAO.md).
