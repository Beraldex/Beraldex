# Honk of the Dead

Quebra-cabeça de estacionamento com zumbis. Planejamento em [GDD.md](GDD.md).

## Como abrir no Unity
1. Instale o Unity Hub e o **Unity 6 LTS**.
2. No Hub, **Add → Add project from disk** e escolha a pasta `unity`. A primeira abertura demora alguns minutos.
3. Use o menu **Honk of the Dead → 1. Configurar projeto**. Para testar no PC, **5. Gerar versão para Windows**;
   para o navegador, **6. Gerar versão para navegador** (precisa do módulo Web do Unity).
4. Na janela Game, escolha uma proporção de retrato (por exemplo, 1080×1920).
5. Aperte **Play** em qualquer cena.

## Como jogar
Toque nos carros com a saída livre (a seta mostra a direção). Cada sobrevivente da fila entra num carro da
mesma cor. Carro bloqueado ou esperando vazio faz barulho e aproxima a horda.

Se a horda alcançar a fila, ela ataca e a partida acaba.

As regras de progressão e as novidades por fase estão no [GDD.md](GDD.md).

## Calibrar a dificuldade
```
dotnet run -c Release --project ferramentas              # mede
dotnet run -c Release --project ferramentas -- ajustar   # recalibra
dotnet run -c Release --project ferramentas -- refugio   # quanto o refúgio rende nas fases 1 a 40
```

## Testes das regras (sem Unity, precisa do .NET 8)
```
dotnet test tests
```

## O que já tem e o que falta
- Tem: 1000 fases sempre vencíveis, 15 cenários 3D realistas com clima, 7 desafios, 3 ajudas, 3 itens contra a horda,
  combos, moedas, prêmio diário, refúgio 3D vivo, missões, baú de suprimentos, sons e músicas gravados, 3 idiomas, versão para navegador,
  anúncio com recompensa (AdMob, com consentimento; simulado sem o plugin) e menu de build para celular.
- Em teste, ainda não publicado: refúgio com função (entregas, moradores especiais, missões, expedições, melhorias e decoração). Veja [REFUGIO.md](REFUGIO.md).
- Em teste local: ranking semanal e histórico, amigos, desafios, visitas ao refúgio, presentes, troféus e resgate em dupla, com servidor próprio. Veja [ONLINE.md](ONLINE.md).
- Feedback: o botão do menu manda o texto para um formulário do Google. Endereço e campo ficam em `unity/Assets/StreamingAssets/feedback.txt`; arquivo vazio esconde o botão. No navegador não dá para saber se o formulário aceitou: depois de mudar o formulário, mande um teste.
- Erros e uso (só navegador, com permissão do jogador): a página `WebGLTemplates/Honk/index.html` guarda e envia para outro formulário, definido em `StreamingAssets/dados.txt`; vazio desliga. Cada resposta é um JSON; uma repetição tem o mesmo `s` e `n`. Abra o site com `?teste=1` para marcar os seus acessos. Ao publicar, aumente o número em `VERSAO`.
- Falta: testar no celular, contas nas lojas e no AdMob e capturas de tela.
- De onde vieram os modelos e sons: [CREDITOS.md](CREDITOS.md).
- Passo a passo até a loja: [PUBLICACAO.md](PUBLICACAO.md).
