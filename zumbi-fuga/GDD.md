# Fuga Lotada — documento de design

> Nome provisório. Quebra-cabeça de estacionamento com zumbis, para Android e iPhone, feito em Unity.
> Substitui o foco em tower defense (`../zumbi-td`, mantido como referência).

## 1. Ideia
Sobreviventes fazem fila num estacionamento lotado enquanto a horda se aproxima. O jogador tira os carros na
ordem certa para que cada grupo embarque e fuja.

## 2. Regras
- O estacionamento é uma grade; cada carro aponta para uma direção.
- Tocar num carro com a saída livre o leva a uma vaga de embarque. Com a saída bloqueada, ele só buzina.
- Há **4 vagas de embarque** (proposta).
- Os sobreviventes formam uma fila colorida. O primeiro entra num carro da sua cor que esteja na vaga.
- Carro cheio vai embora e libera a vaga. Capacidades: 4, 6 ou 10 lugares.
- **Vitória:** todos embarcam.
- **Derrota:** vagas cheias sem ninguém poder embarcar, ou a horda chega.

## 3. Zumbis
A horda avança **um passo a cada carro escolhido**, não pelo relógio. O jogador pensa com calma, mas cada
escolha errada custa. As primeiras fases não têm horda.

Obstáculos, um de cada vez: zumbi parado bloqueando um carro, carro trancado com chave em outro carro,
sobrevivente com cor escondida, barricada.

## 4. Ajudas
Desfazer, vaga extra e embaralhar a fila. Toda fase precisa ser vencível sem elas.

## 5. Dinheiro (decidido)
Jogo grátis, com anúncio **somente por escolha** (em troca de uma ajuda) e compra única de um pacote de ajudas.
Sem anúncio obrigatório, energia ou espera. A pesquisa de tower defense mostrou que anúncio forçado é uma
queixa forte no celular; falta confirmar isso no gênero Car Jam.

## 6. Tela e controles
Retrato, um toque, jogável com uma mão. Topo: fase e horda. Meio: fila e vagas. Baixo: estacionamento e ajudas.
Cada cor tem também um símbolo, para daltônicos.

## 7. Arte e som
Cartunesco, sem sangue, para manter a classificação etária baixa. Buzina, motor, gemidos e comemoração.

## 8. Idiomas (decidido)
Inglês, português do Brasil e chinês simplificado (proposta), desde o primeiro lançamento.
- Unity Localization: nenhum texto fixo no código ou nas imagens.
- Idioma segue o do aparelho, com troca nas opções; inglês como padrão.
- TextMesh Pro com fonte que cubra chinês, com licença verificada.
- Nome, descrição e capturas da loja nos três idiomas.
- Revisão do chinês por falante nativo antes de publicar.
- Lançar na China continental fica fora do escopo: jogos exigem licença do governo e o Google Play não opera lá.

## 9. Técnica
- Unity 6 LTS, 2D (proposta).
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
