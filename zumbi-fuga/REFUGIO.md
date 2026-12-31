# Refúgio em três etapas

Andamento da atualização pedida por Beraldo em 31/12/2026. Nada daqui foi publicado nem instalado.

## Etapa 1: utilidade imediata (em teste)

Regras em `Core/Refuge.cs`, números em `Core/RefugeConfig.cs`, missões em `Core/SpecialMission.cs`, textos em `Core/TextsCity.cs`.
Telas em `Unity/PrototypeApp.Refugio.cs`; cenário em `Unity/Refugio.cs` e `Unity/RefugioVida.cs`; o Max em `Unity/Cachorro.cs`.

### Decisões
- O mecânico continua sendo o **Nando**, que já existia. A especificação sugeria Rafael só se não houvesse um equivalente.
- Fogueira, Poço e Enfermaria dividem **uma** reserva: 1 entrega a cada 3 fases novas, até 3 guardadas. O aviso aparece só na Fogueira.
- Um item só entra nas entregas depois que o jogador o conhece na campanha. A proteção da Barricada espera a fase 8.
- Progresso antigo não recebe pelo passado: encontra uma entrega de boas-vindas (1 proteção, 1 suprimento e 3 alimentos, conforme as obras prontas).
- Cada missão diferente conta como um passo da reserva e da Horta, no máximo uma vez por entrega. Assim quem terminou a campanha continua tendo o que fazer.
- No máximo uma cena se conta sozinha por visita. As outras esperam na ficha da construção.

### Quanto rende (fases 1 a 40, solução conhecida, sem ajudas; `dotnet run -c Release --project ferramentas -- refugio`)
| | Moedas | Itens |
|---|---:|---:|
| Sem visitar o refúgio (igual a antes) | 4083 | 18 |
| Visitando sempre e escolhendo moedas | 4173 | 25 |
| Visitando sempre e escolhendo itens | 4128 | 34 |

A referência de antes da mudança está em `ferramentas/referencia-40.csv`, e um teste confere que a campanha continua pagando o mesmo.

### Save
O texto continua começando com `honk1` e agora leva `v=2`. Progressos antigos entram sem os campos novos, que começam do zero.
Um progresso de versão mais nova que a do jogo é recusado sem mudar nada.

### Outra mudança pedida no caminho
O botão "Chamar" virou **"Lotar carros"** ("Fill cars", "Llenar autos"), com ícone de veículo: ele traz da fila quem falta para encher todos os carros parados, e eles partem.

### O que foi testado na etapa 1 (31/12/2026)
- Regras: 137 testes automáticos, incluindo todos os marcos de 24 a 10.000 pessoas, migração, exportar/restaurar/exportar e a referência das fases 1 a 40.
- Na tela do PC, por robô: 14 tamanhos de refúgio, as 12 fichas, as cinco missões (vencer, voltar, repetir sem novo prêmio) e a festa. Nenhum erro; abrir e fechar 25 vezes: até 70 ms por abertura, memória de 267 para 287 MB.
- Textos medidos em três formatos de tela e três idiomas: nenhum cortado.
- No Chrome do PC, imitando a tela e os toques de um celular: oito toques seguidos em "Coletar tudo" pagaram uma vez; fechar no meio de uma cena não perdeu nem repetiu nada.
- **Não testado:** aparelhos de verdade (iPhone e Android).

### Versão de teste
Menu **Honk of the Dead → 7** (ou `BuildDemo`) gera `Builds/Refugio`. O nome do programa é outro, então o progresso dela é separado do jogo instalado.
Os progressos prontos ficam em `Unity/DemoProfiles.cs`, que só é compilado nessa versão (`HONK_DEMO`).

## Etapa 2: motivos para voltar (em teste)

Regras em `Core/Expeditions.cs`, números em `Core/RefugeConfig.cs`, textos em `Core/TextsTrips.cs`.
Telas em `Unity/PrototypeApp.Expedicoes.cs`; o que muda na cidade em `Unity/RefugioObras.cs`; testes em `tests/ExpeditionTests.cs`.

### Expedições (Torre)
| Destino | Aparece | Tempo | Alimentos | O que traz |
|---|---|---:|---:|---|
| Supermercado | com a Torre | 15 min | 0 | 2 alimentos |
| Oficina | com a Torre | 30 min | 1 | vale por duas expedições nas melhorias |
| Hospital | Torre nível 1 | 1 h | 2 | 1 ajuda já conhecida, uma vez por dia |
| Base militar | Torre nível 2 | 3 h | 3 | um caminhão para o portão; depois 1 suprimento por dia |
| Aeroporto | Torre nível 3 | 6 h | 4 | 3 partes de um helicóptero; depois 1 ajuda por dia |

- A primeira de todas dura 45 segundos. Só uma por vez. Ninguém se perde, e não existe pagamento para acelerar.
- Depois do prêmio do dia, o destino traz um alimento a mais do que custou. A ficha mostra isso antes de enviar.
- O que foi prometido na saída fica gravado e é o que chega, mesmo que as regras mudem numa atualização.
- Comida e suprimento de expedição cabem acima do limite. Nada se perde com o estoque cheio.
- O Max traz 1 alimento a mais (2 se treinado). Um guia treinado encurta a viagem em 20%.
- Morador em expedição some do cenário, mas a construção, as missões e as histórias dele continuam abertas.

### Relógio
Tempo em segundos UTC, então o fuso não interfere. Com o servidor respondendo, vale a hora dele; sem servidor, a do aparelho.
Se o relógio volta, a expedição volta junto e continua faltando o mesmo tempo. Os limites do dia só andam para a frente.
Adiantar o relógio do aparelho sem internet termina a expedição atual: isso não dá para impedir num jogo que funciona sem servidor.

### Evolução
- Melhorias de Horta, Torre e Oficina, três níveis, a partir do Gerador. Pedem alimentos (2, 4, 6) e um total de expedições que não é gasto.
- Treino dos moradores na Escola, depois da missão de treino: um quebra-cabeça curto para cada um.
- Três pedidos de socorro se alternam na Antena, depois da missão do rádio. Cada um atendido rende 2 alimentos e passa a vez.
- Episódios em ordem: a Helena monta o acampamento, o Max acha uma família, a Sofia refaz a transmissão. No máximo um por visita.
- Álbum com origem, história, expedições feitas e as cenas para rever, sem prêmio.

### Economia revista
Barricada: 1 proteção a cada 8 fases (era 5). Reserva: 1 entrega a cada 5 (era 3), com a opção de 20 moedas (era 5). Refeições pagam moedas duas vezes por dia.

| Fases 1 a 40, visitando depois de cada fase | Moedas | Itens |
|---|---:|---:|
| Sem visitar | 4083 | 18 |
| Escolhendo moedas | 4208 | 22 |
| Escolhendo itens | 4088 | 28 (eram 34) |

| Uma semana, 8 fases e 8 visitas por dia | Sem visitar | Visitando |
|---|---|---|
| A partir da fase 100 ou 300 | 3140 moedas, 22 itens | 3145 moedas, 41 itens |
| A partir da fase 990 | 705 moedas, 5 itens | 710 moedas, 17 itens |

A tabela da etapa 1 acima mostra os números antigos, de antes desta revisão.

### Save
`v=3`. Um progresso da etapa 1 entra sem expedição nenhuma e com tudo o que já tinha.

### O que foi testado na etapa 2 (31/12/2026)
- Regras: 160 testes automáticos, com relógio controlado: 14 e 15 minutos, 6 horas, 24 horas e 7 dias; saldo insuficiente, viagem grátis, toque duplo,
  estoque cheio, relógio atrasado, progresso da etapa 1 e mudança de aparelho com a equipe na rua.
- Na tela do PC, por robô: ida e volta com aviso no menu, três pedidos de socorro e os treinos de quatro moradores (vencer e repetir), três níveis de melhoria de dia e de noite.
  O jogo foi encerrado à força com a equipe na rua: ao voltar, continuou de onde estava e pagou uma vez.
- No Chrome do PC imitando celular: oito toques em Receber pagaram uma vez, oito toques em Enviar criaram uma viagem, e ela continuou depois de recarregar.
- Corrigido no caminho: tocar na Torre pegava o guarda em vez dela.
- **Não testado:** iPhone e Android de verdade.

## Etapa 3: jogar com amigos (em teste local)
Regras da decoração em `Core/Decor.cs`; servidor em `servidor/Social.cs`; telas em `PrototypeApp.Amigos.cs`; peças em `RefugioDecor.cs`.

### Decoração
- Oito lugares: bandeiras, vasos dos dois lados, piso, luzes, estátua, veículo e canto do Max. Cada um com 3 ou 4 peças, todas grátis e sem efeito nas regras.
- Prévia na cidade de verdade, com a câmera perto da entrada. Cancelar não muda nada; Confirmar grava tudo de uma vez; Restaurar anterior volta uma confirmação.
- As peças abrem com construções, história, expedições, estrelas, um troféu ou um resgate em dupla. A peça fechada diz o que falta.
- Funciona sem servidor. Os lugares ficam fora da avenida e das entradas em todos os tamanhos da cidade.

### Visitas
- Desligadas até a pessoa ligar, com a lista do que os amigos veem. Só amigos aceitos entram, e só olham.
- Vai para o servidor uma linha de números com a aparência (`CityLook`): construções, moradores, decoração. Nunca moedas, itens, fases, horários, expedições ou o progresso.
- Amizade, bloqueio e visibilidade são conferidos a cada visita. O aparelho não guarda cidade de ninguém.

### Troféus
Quando a semana vira, o servidor entrega ouro, prata e bronze do ranking global, uma vez. Empate divide a posição, como no ranking.
Quem escolheu não aparecer para todos não concorre. A vitrine está no refúgio desde o começo, sem esperar a Fonte.

### Presentes
Um alimento por amigo por dia, até três amigos, no dia UTC do servidor. Não sai do estoque de quem dá. Cabe acima do limite e espera a Horta.
Nada é enviado sozinho.

### Desafio direto e resgate em dupla
- Na vitória, Desafiar amigo mostra a lista; pede confirmação antes de enviar. O link continua para quem ainda não é amigo.
- No empate, o botão principal é "Desempatar com novo tabuleiro".
- Resgate: dois tabuleiros de dificuldade média (modelo da fase 11), um para cada amigo, em qualquer ordem, em até 14 dias. A meta é a soma das pessoas.
  Cada parte conta uma vez, refeita pelo servidor. Prêmio único: a bandeira Dupla. Dá para recusar, sair (a parte volta para quem ficou) ou jogar as duas sozinho.
- Nada disso muda campanha, semana, moedas ou itens.

### Save
`v=4`: decoração atual e anterior, bandeira Dupla e troféu. Um progresso das etapas 1 e 2 entra sem decoração e com o resto igual.

### O que foi testado na etapa 3 (31/12/2026)
- Regras e servidor: 173 testes automáticos. Visita só entre amigos, desligar, desfazer amizade, bloquear, esconder e trocar de conta; presente repetido,
  limite e virada do dia; semana fechada uma vez, com empate; desafio só para o amigo escolhido; resgate nas duas ordens, repetido, recusado, abandonado e sozinho.
- Na tela do PC, por robô: resgate e desafio direto do começo ao fim, com campanha, moedas e resgatados iguais; textos em 3 idiomas e 3 formatos de tela.
- No Chrome do PC imitando celular, com dois jogadores e um terceiro que não é amigo: decorar, cancelar, confirmar, convidar, visitar, oito toques no presente
  (chegou um), visita desligada, troféu depois de uma semana adiantada, servidor fora do ar e expedição pela hora do servidor.
- **Simulado:** os jogadores, a passagem do tempo e as marcas da semana do troféu (postas direto no banco descartável).
- **Não testado:** iPhone e Android de verdade; pessoas em casas diferentes. O servidor não está hospedado, então nada disso existe no site.

### Versão de teste
Pasta `Refugio em teste`: o atalho 7 liga o servidor neste PC e abre dois jogadores; o 8 repete uma semana depois.
