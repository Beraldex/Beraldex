# Andamento: Outbreak Lot até a fase 1.000

Pedido completo: `entrega/pedido-outbreak-1000.md` (fora do repositório). Nada daqui foi publicado nem instalado.

## Etapa A, dificuldade e recuperação: pronta

Decisões
- **Fases 60 e 90**: tabuleiros novos (`60: 1,0,34`; `90: 0,0,17`), mesma mecânica. Quatro alternativas medidas em cada uma, com 300 partidas por estratégia. Foram escolhidas as que têm quase sempre uma boa opção com a cor da frente da fila.
- **Outras 21 fases** com queda grande para quem só usa o que vê (lista em `TuningTable.cs`, `Old`). As demais fases não mudaram.
- **Partidas antigas continuam valendo**: `Tuning.Old` guarda como cada fase era na 5.2, e `Board.Build(print)` monta o tabuleiro certo pela impressão digital, no jogo e no servidor. `Boards.Rules` continua 1, porque as regras não mudaram.
- **Ajuda grátis**: 40 e 70 oferecem a vaga depois de duas derrotas; 80 e 100 oferecem a dica depois de duas e a vaga depois de três, porque a vaga deixa a fase quase automática; 60 e 90 só a dica. Vitória com ajuda vale prêmio e estrelas, mas não vira partida de ranking.
- **Derrota**: causa real, uma dica, e o carro concreto só em lotação e só quando foi conferido até a vitória.

Limites
- Os robôs não são pessoas. "atento" só usa o que aparece na tela; "uma" e "duas" enxergam o estado real.
- A dica melhora pouco a 80 (de 18% para 26% com "atento") e a 90 (de 42% para 53%); o ganho grande vem da vaga.
- Seguem difíceis e sem mudança: 88 e 89 (três seguidas abaixo de 45% com a 90), 749, e as quedas 51→52, 771→772, 882→883, 901→902.

Comandos (na pasta `zumbi-fuga`)
```
dotnet run -c Release --project ferramentas -- criticas ferramentas/dados/criticas-nova.csv
dotnet run -c Release --project ferramentas -- varredura ferramentas/dados/fases-nova.csv
dotnet run -c Release --project ferramentas -- decisoes 60
dotnet run -c Release --project ferramentas -- alternativas 60
dotnet run -c Release --project ferramentas -- candidatas 60:1,0,34 60:0,0,27
dotnet run -c Release --project ferramentas -- dicas
dotnet run -c Release --project ferramentas -- trocar 60:1,0,34
dotnet test tests
```
Testes: 178 de 178. Antes/depois em `ferramentas/dados` (`criticas-5.2`, `criticas-nova`, `fases-5.2`, `fases-nova`, `revisao.txt`).

## Etapa B, mapa, bairro residencial e fase 100: pronta

- `Core/Regions.cs` é a lista única de regiões, marcos, missões e trabalhos. O mapa, os avisos, as obras e os textos saem dela.
- O mapa da cidade tem sete regiões e 49 marcos depois dos doze prédios do primeiro assentamento. A Fonte passou a abrir com a vitória da fase 80 (limite de 9.000 para 8.900 pessoas).
- Obras aparecem antes de abrir, em etapas que seguem as vitórias novas. O maior intervalo sem novidade depois da 80 é de 4 fases; antes dela, 11 (fases 57 a 67).
- A fase 100 tem cena própria, uma vez só. Repetir a fase não repete cena nem prêmio.

## Etapa C, regiões 3 a 7 e fase 1.000: pronta

- Cada região é montada só quando visitada e desmontada ao sair (`Distrito*.cs`).
- A fase 1.000 mostra tudo o que usa antes de começar. O tabuleiro antigo continua valendo para partidas já gravadas.
- Depois da 1.000: revisitar, completar estrelas, explorar a cidade, missões e um desafio por dia (`Core/Encore.cs`, 40 moedas, uma vez ao dia).

## Abertura e ícone

- `StreamingAssets/abertura.mp4` toca na página enquanto o jogo carrega e, no Windows e no Android, antes do menu. Um toque pula. Sem o vídeo aparece o logo parado.
- O ícone novo está em `_Game/Icon`, na página e em `loja`.

## Etapa D, economia, save e desempenho

- `dotnet run -c Release --project ferramentas -- campanha ferramentas/dados/economia-1000.csv` joga as mil fases com seis perfis de visita. A tabela sai por marco.
- Save: chaves novas começam com `x`. `xV` é a versão; `xWelcome`, `xSeen` e `xLook` fazem o resumo de boas-vindas aparecer uma vez só. Nada antigo é apagado nem recalculado.
- Limite: o servidor aceita 400.000 caracteres por save.
