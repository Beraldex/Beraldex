# Outbreak Lot — documento de design

> Chamava-se "Fuga Lotada" até 30/12/2026 e "Honk of the Dead" até 01/01/2027. Quebra-cabeça de estacionamento com zumbis, para Android e iPhone, feito em Unity.
> Substitui o foco em tower defense (`../zumbi-td`, mantido como referência).

## 1. Ideia
Sobreviventes fazem fila num estacionamento lotado enquanto a horda se aproxima. O jogador tira os carros na
ordem certa para que cada grupo embarque e fuja.

## 2. Regras
- O estacionamento é uma grade; cada carro aponta para uma direção.
- Tocar num carro com a saída livre o leva a uma vaga de embarque. Com a saída bloqueada, ele só buzina.
- Há **4 vagas de embarque**.
- Os sobreviventes formam uma fila colorida. O primeiro entra num carro da sua cor que esteja na vaga.
- Carro cheio vai embora e libera a vaga. Capacidades: 4, 6 ou 10 lugares.
- **Vitória:** todos embarcam.
- **Derrota:** vagas cheias sem ninguém poder embarcar, ou a horda chega.

## 3. Zumbis
A horda avança **com o barulho**, não pelo relógio:
- tocar num carro bloqueado (buzina);
- levar à vaga um carro em que ninguém entra de imediato (motor esperando).

O jogador pensa com calma, mas cada erro custa. As três primeiras fases não têm horda, e nelas o jogo
não fala de horda. Quando ela alcança a fila, ataca as pessoas e a partida acaba.

Quem estiver no caminho de um carro é atropelado: voa, cai e depois se levanta. É só espetáculo e missão; a horda
continua dependendo apenas do barulho.

Os zumbis chegam andando pelos fundos, pela calçada, pelas ruas laterais e por trás do estacionamento.
Quando faltam dois barulhos para o ataque, a tela ganha uma borda vermelha, a luz vira sirene e a música muda;
com um só, tudo fica mais forte.

Desafios, todos contados por carros que saem, nunca por tempo: carro trancado com chave em outro carro, zumbi em
cima de um carro, carro misterioso (cinza até a saída ficar livre), alarme que dispara e vale 2 barulhos, portão que fecha um dos lados, vaga de
embarque interditada e tempestade, em que o trovão abafa o barulho do próximo carro.

## Itens contra a horda
| Item | O que faz | Preço | Aparece na fase |
|---|---|---|---|
| Sinalizador | a horda recua 3 barulhos | 60 | 5 |
| Barricada | segura os próximos 2 barulhos | 40 | 8 |
| Extintor | derruba os zumbis de cima dos carros | 70 | 13 |

Cada um chega com duas unidades de presente. Desfazer uma jogada não desfaz o item usado.

## Combos
Cada carro que sai e já embarca alguém aumenta o combo; um que espera vazio zera. Vale a ordem, não o tempo.
2 Boa!, 3 Combo x3, 4 Excelente!, 5 Fuga perfeita!, 6 ou mais Imparável! Rende 1 a 4 moedas por carro, até 30
por fase; repetir a fase só paga a melhora.

## 4. Ajudas
Desfazer (30 moedas), vaga extra (80) e lotar carros (100: enche todos os carros parados e eles partem). Sem moedas, a ajuda sai por um anúncio.
Toda fase é vencível sem elas.

## Progressão e recompensas
- **1000 fases.** A cada 10, uma **difícil** (recompensa em dobro), seguida de uma de respiro.
- **Novidades:** horda (4), cores escondidas (6), cadeado (9), zumbi (12), carro misterioso (25),
  alarme (32), só vans e ônibus (37), só 3 vagas (40), portão (48), vaga interditada (57), estacionamento maior (60),
  tempestade (66), só carros pequenos (72) e noite fechada (80). Depois disso, as fases misturam até quatro desafios.
- **Estacionamento gigante:** toda fase terminada em 5, a partir da 15: até 9x12, com 5 ou 6 vagas.
- **Cenários:** 15, um novo a cada 10 fases, com clima variado: supermercado, hospital, posto, centro, base militar,
  aeroporto, porto, cidade tomada, estrada de evacuação, zona de resgate, deserto, praia, montanha, cemitério, floresta.
- **Estrelas:** 3 sem barulho além do necessário, 2 com até dois a mais, 1 com mais que isso. A tela de vitória
  mostra o barulho feito, a meta e uma dica sobre o que tirou a estrela.
- **Moedas:** 10 + 5 por estrela na primeira vitória; melhorar estrelas paga a diferença.
- **Vitórias seguidas:** até +10 moedas. Abandonar uma partida começada zera.
- **Prêmio diário:** 20 a 100 moedas em dias consecutivos.
- **Refúgio:** 12 construções liberadas pelo total de sobreviventes resgatados, cada uma com 50 moedas.
  Depois da última, um reforço de 100 moedas a cada 1000 resgatados. É um acampamento 3D vivo: o território cresce em
  quatro etapas, cada construção surge animada, há gente passeando, trabalhando na horta, crianças brincando, guarda na
  torre, dia e noite pelo relógio do jogador. Tocar nas pessoas e nas construções dá resposta.
- **Missões:** três abertas por vez, oito tipos que crescem a cada volta (`Core/Missions.cs`), 40 a 80 moedas.
  Contam só em fases vencidas pela primeira vez, sem prazo e sem punição; o pagamento é automático na vitória.
- **Baú de suprimentos:** abre a cada 5 fases novas, com 40 moedas e um item.

## Dificuldade calibrada
Cada fase foi ajustada com um jogador simulado (`ferramentas/`), sem usar ajudas. Alvo de vitórias: quase 100%
no começo, caindo até cerca de 55% no fim; fases difíceis cerca de 25 pontos abaixo. **É uma régua, não uma
pessoa:** os testes reais é que decidem. Ao mudar as regras ou o gerador, rode
`dotnet run -c Release --project ferramentas -- ajustar`.

## 5. Dinheiro (decidido)
Jogo grátis, com anúncio **somente por escolha** (em troca de uma ajuda). A compra única de um pacote de ajudas
fica para a versão 1.1, para lançar mais cedo.
Sem anúncio obrigatório, energia ou espera. A pesquisa de tower defense mostrou que anúncio forçado é uma
queixa forte no celular; falta confirmar isso no gênero Car Jam.

## 6. Tela e controles
Retrato, um toque, jogável com uma mão. Topo: fase e horda. Meio: fila e vagas. Baixo: estacionamento e ajudas.
No teto do veículo aparece só a seta de direção. Um símbolo por cor, para daltônicos, pode ser ligado no menu.

## 6b. Equilíbrio, história e competição (31/12/2026)
- Fase 10: a horda aguenta 4 pontos de barulho, e a meta de estrelas não muda. Fase 40: depois de duas derrotas seguidas, o jogo
  oferece uma quarta vaga grátis só na próxima tentativa. Os valores ficam em `Balance.cs`.
- A derrota diz quantos escaparam, a causa e uma dica tirada da partida real. Um carro só é citado se levava à vitória.
- Segurar o dedo num carro mostra o caminho, sem gastar jogada nem fazer barulho.
- Refúgio: o mecânico Nando e a missão da ambulância, que não mexe nas fases.
- **Refúgio com função (etapa 1):** cada uma das 12 construções tem uma utilidade, sempre opcional. Barricada separa um item a cada 8
  fases novas; Fogueira, Poço e Enfermaria dividem uma reserva (1 entrega a cada 5 fases novas: 20 moedas, 1 Sinalizador ou o kit da
  Helena); a Horta produz alimentos para refeições. Seis moradores especiais (Nando, Helena, João, Marcos, Sofia e o cachorro Max),
  cinco missões fora da campanha com prêmio único e uma festa na Fonte. Nada se perde por ausência, e nada disso vale no ranking.
  Números em `Core/RefugeConfig.cs`, decisões e medições em [REFUGIO.md](REFUGIO.md).
- **Motivos para voltar (etapa 2):** expedições de 15 minutos a 6 horas para cinco destinos, uma por vez, sempre seguras e sem pagamento para
  acelerar; melhorias em três níveis da Horta, da Torre e da Oficina; um treino por morador; pedidos de socorro que se alternam no rádio;
  três episódios em sequência e o álbum com a história de cada um. Ficar uma semana sem abrir não custa nada.
- **Jogar com amigos (etapa 3, só em teste local):** oito lugares para decorar a cidade, sem efeito nas regras; visita ao refúgio de um amigo,
  desligada por padrão; troféus do ranking semanal; um alimento de presente por amigo por dia; desafio direto; e o resgate em dupla, em que
  cada um joga um tabuleiro quando quiser. Nada disso muda as fases, os pontos ou o ranking.
- Ranking, amigos e desafios são opcionais e sem vantagem paga. Pontos: 1000 por estrela, 10 por carro do melhor combo (até 30)
  e 5 por ponto de barulho abaixo da meta (até 20). Detalhes em [ONLINE.md](ONLINE.md).

## 7. Arte e som
Realista, em 3D visto de cima (decidido em 30/12/2026, depois do primeiro teste). Sem sangue: no ataque da horda as
pessoas caem, e a classificação etária precisa ser refeita com isso em mente. Os veículos têm o teto aberto: os bancos
e os passageiros sentados são vistos de cima. Origem dos modelos e sons em [CREDITOS.md](CREDITOS.md).

## 8. Idiomas (decidido)
Inglês, português do Brasil e espanhol (latino-americano, proposta), desde o primeiro lançamento.
- Nenhum texto fixo nas telas ou nas imagens. O protótipo usa uma tabela própria (`Texts.cs`); depois, Unity Localization.
- Idioma segue o do aparelho, com troca na tela; inglês como padrão.
- Nome, descrição e capturas da loja nos três idiomas.

## 9. Técnica
- Unity 6 LTS, cenário 3D com painel desenhado por código.
- Fases como dados (ScriptableObject ou JSON): grade, carros, fila e horda.
- **Verificador de fases** que confirma que cada uma tem solução.
- Regras separadas da interface, com testes automáticos.
- Progresso salvo no aparelho após cada fase.

## 10. Roteiro
| Marco | Entrega |
|---|---|
| 1 | Grade, carros e saída livre ou bloqueada |
| 2 | Vagas, fila, vitória e derrota |
| 3 | 20 fases e verificador |
| 4 | Horda e um obstáculo |
| 5 | Arte, som e tutorial |
| 6 | Teste fechado no Android e TestFlight no iPhone |
| 7 | Anúncios opcionais, compra e publicação |

## 11. Publicação (consultado em 29/12/2026, confirmar nas páginas oficiais)
| Item | Custo |
|---|---|
| Google Play | US$ 25, uma única vez |
| Apple Developer Program | US$ 99 por ano |
| Unity Personal | grátis até US$ 200 mil de receita e investimento em 12 meses |

- Comissão sobre vendas: em geral 15% para pequenos desenvolvedores. O Google está mudando as tarifas por região.
- Conta pessoal nova no Google Play: teste fechado com 12 pessoas por 14 dias seguidos antes de publicar.
- A versão de iPhone exige Xcode, num Mac próprio ou num serviço de compilação na nuvem.
