# Ranking, amigos e desafios

**Estado: teste local.** Nada disto está publicado. O jogo só mostra ranking e amigos quando existe um endereço de
servidor; sem ele (o caso do site atual), os botões não aparecem e o resto funciona igual, sem internet.

## Testar com dois jogadores no mesmo PC
1. Gere as versões de Windows e de navegador (menu **Honk of the Dead**, itens 5 e 6).
2. Ligue o servidor, a partir da pasta `servidor`:
   ```
   dotnet run -c Release -- --url http://localhost:5080 --banco teste.db --jogo ../unity/Builds/Web
   ```
3. Abra o jogo duas vezes, com progressos separados:
   ```
   HonkOfTheDead.exe -servidor http://localhost:5080 -perfil 1
   HonkOfTheDead.exe -servidor http://localhost:5080 -perfil 2
   ```
   O segundo jogador também pode ser o navegador, em http://localhost:5080/jogo/.
4. No jogador 1: troféu, **Participar**, ícone de amigos, **Convidar amigo**, **Copiar**.
5. No jogador 2: troféu, **Participar**, amigos, **Inserir código**, **Colar**, **Abrir**, **Aceitar**.
6. Para o desafio: vença uma fase, **Desafiar amigo**, escolha o amigo e confirme; ou use o link.
7. Visita: no jogador 1, Refúgio, ícone de troféu, **Amigos podem visitar**. No jogador 2, amigos, toque no nome, **Visitar refúgio**.

Opções do servidor: `--avancar 7` adianta o relógio sete dias (troca de semana); `--endereco` é o endereço público usado
nos links; `--android`, `--apple`, `--playstore` e `--appstore` ligam os links verificados e os botões das lojas.
Opções do jogo: `-servidor`, `-perfil N` e `-convite CODIGO` (abre como se fosse pelo link).

## Como funciona
| Parte | Onde |
|---|---|
| Regras puras: tabuleiros da semana, pontos, repetição da partida | `Scripts/Core/Boards.cs` |
| Cliente, igual em todas as plataformas | `Scripts/Online/` |
| Ligação com Unity: rede, compartilhar, copiar | `Scripts/Unity/Rede.cs`, `Plugins/` |
| Telas | `Scripts/Unity/PrototypeApp.Online.cs` |
| Refúgio com amigos | `Scripts/Unity/PrototypeApp.Amigos.cs`, `Scripts/Core/Decor.cs`, `servidor/Social.cs` |
| Servidor (.NET 8 e SQLite) | `servidor/` |

- O jogo manda as **jogadas**, nunca os pontos. O servidor refaz a partida com o mesmo código de regras e calcula.
- Cada pedido tem um identificador: repetir não duplica. Convites e desafios têm código aleatório e prazo.
- Sem conexão, o resultado espera na fila do aparelho. Resultado de uma semana encerrada é recusado, nunca trocado de semana.
- A semana vira na segunda-feira, 00h UTC, pelo relógio do servidor. Os troféus dela saem no primeiro pedido depois disso, uma vez (`closed`, `trophies`).
- Refúgio com amigos (detalhes em [REFUGIO.md](REFUGIO.md)): `cities` guarda só a aparência de quem ligou as visitas e é apagada ao desligar;
  `gifts` tem um registro por remetente, amigo e dia; `rescues`, `rescue_parts` e `prizes` guardam o resgate em dupla.
- Perfil apagado leva junto cidade, presentes e troféus. Desfazer a amizade ou bloquear corta visita, presente e resgate na hora.
- Perfil: apelido sorteado e avatar do catálogo. Não há e-mail, nome, telefone, contatos nem conversa.
- Mudou uma regra que altera o resultado das partidas? Aumente `Boards.Rules`. Versões antigas recebem o aviso de atualizar.
- O servidor não detecta quem usa um programa para achar a solução: a partida é válida. Isso só se vê por análise posterior.

## Links no celular (falta fazer; precisa de domínio e das contas das lojas)
O jogo já recebe links (`Application.deepLinkActivated` e `absoluteURL`) e o servidor já entrega os dois arquivos de verificação.

**Android.** Em `Assets/Plugins/Android/AndroidManifest.xml`, na atividade principal:
```xml
<intent-filter android:autoVerify="true">
  <action android:name="android.intent.action.VIEW" />
  <category android:name="android.intent.category.DEFAULT" />
  <category android:name="android.intent.category.BROWSABLE" />
  <data android:scheme="https" android:host="SEU-DOMINIO" android:pathPrefix="/c/" />
</intent-filter>
```
Ligue o servidor com `--android` e a impressão SHA-256 do Play Console (assinatura do app), em maiúsculas. O arquivo
`/.well-known/assetlinks.json` precisa abrir por HTTPS sem redirecionamento.

**iPhone.** Na conta de desenvolvedor, ligue *Associated Domains* e acrescente `applinks:SEU-DOMINIO`. Ligue o servidor com
`--apple EQUIPE.com.beraldex.honkofthedead`.

Se o app não estiver instalado, o link abre a página `convite.html`: jogar no navegador, lojas e copiar o código. Quem
instala depois digita o código; o convite não atravessa a loja sozinho.

## Antes de publicar
- Hospedar com HTTPS e domínio próprio, disco persistente e cópia de segurança diária do banco.
- Pôr o endereço em `Assets/StreamingAssets/online.txt` e gerar as versões. Só HTTPS é aceito fora do próprio PC.
- Atrás de um proxy, configurar o endereço real de quem chama, para o limite por endereço valer por pessoa.
- Atualizar `privacidade.html` e os formulários de dados das lojas (perfil, resultados, amizades, aparência do refúgio, presentes, exclusão).
- Alguém precisa ler as denúncias de apelido (tabela no banco). Ainda não há painel.
- Testar em aparelhos reais. Compartilhar no Android e no iPhone foi escrito e **não foi testado em aparelho**.

## Serviços avaliados (consulta em 31/12/2026; confirmar nas páginas oficiais)
| Opção | Serve? | Custo esperado |
|---|---|---|
| **Servidor próprio** (este) numa máquina pequena | Sim. Mesmo código de regras do jogo e uma só base para celular, navegador e PC | Fly.io: cerca de US$ 2,19/mês (256 MB) + US$ 0,15 por GB de disco, mais domínio |
| Unity Gaming Services | Em parte. A conferência teria de ser refeita no Cloud Code; suporte ao navegador a confirmar | Tem cotas grátis; o preço dos rankings está como "grátis por tempo limitado", segundo o fórum |
| PlayFab | Em parte, com a mesma conferência por fora; SDK no navegador a confirmar | Grátis em desenvolvimento até 100 mil contas; depois, por uso |
| Firebase | Não com o SDK oficial: a lista de plataformas não inclui navegador | Não avaliado |
| Game Center e Play Games | Só como complemento: cada um cobre a própria plataforma | Incluídos nas contas das lojas |

Recomendação: servidor próprio. O SQLite numa máquina só basta para o começo; se crescer, trocar por PostgreSQL.
Nada foi contratado.

Fontes: [Fly.io](https://fly.io/pricing/), [PlayFab](https://developer.microsoft.com/en-us/games/products/playfab/pricing/),
[Firebase para Unity](https://firebase.google.com/docs/unity/learn-more),
[fórum da Unity](https://discussions.unity.com/t/leaderboard-pricing-change/1586457),
[Android App Links](https://developer.android.com/training/app-links/configure-assetlinks).
