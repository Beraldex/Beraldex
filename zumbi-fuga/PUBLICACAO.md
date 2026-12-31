# Guia de publicação

Os nomes de menus das lojas e do Unity mudam com o tempo; confira na tela.

## A. No computador (uma vez)
1. Instalar o Unity Hub e o **Unity 6 LTS**, marcando **Android Build Support** (com SDK, NDK e OpenJDK)
   e, se for usar Mac, **iOS Build Support**.
2. No Hub, adicionar a pasta `unity` como projeto.
3. Menu **Honk of the Dead → 1. Configurar projeto**.
4. Apertar **Play** e seguir o roteiro de testes abaixo.

## B. Roteiro de teste
- [ ] Nenhum erro vermelho no console.
- [ ] Carros, zumbis e sobreviventes aparecem (não quadrados brancos).
- [ ] As setas aparecem no teto; com "Símbolos nas cores" ligado no menu, cada cor ganha o seu símbolo.
- [ ] Toque responde no carro certo.
- [ ] Animações fluidas; som e música agradáveis; botão de som silencia os dois.
- [ ] Os três idiomas cabem nos botões.
- [ ] Desfazer, Vaga extra e Lotar carros funcionam depois do anúncio simulado.
- [ ] Fases 1, 9, 12, 20, 25, 40 e 60: dificuldade adequada.
- [ ] Refúgio 3D (fluido no celular), missões, baú, moedas, prêmio diário e janela de vitória aparecem certos.
- [ ] No celular: nada escondido pelo entalhe; botão voltar do Android vai ao menu.

## C. Anúncios (AdMob)
1. Criar conta no AdMob, um app para Android e outro para iOS e um bloco **com recompensa** em cada.
2. Instalar o pacote `com.google.ads.mobile` (versão 11 ou mais nova) pelo OpenUPM, seguindo
   https://github.com/googleads/googleads-mobile-unity . O código de anúncio liga sozinho.
3. Em **Assets → Google Mobile Ads → Settings**, informar os IDs de app (sem isso o app não abre).
4. Testar com os IDs de teste que já estão no código. **Só na versão final** trocar os IDs de bloco em
   `AdMobAds.cs`. Nunca clicar nos próprios anúncios reais.
5. No painel do AdMob, em **Privacy & messaging**, criar a mensagem de consentimento (e a do rastreamento do iOS).

## D. Android
1. Em **Project Settings → Player → Publishing Settings**, criar a chave de assinatura (keystore).
   Guardar o arquivo e as senhas em lugar seguro, fora do GitHub.
2. **Honk of the Dead → 2** para instalar o APK no seu celular. **Honk of the Dead → 3** para o arquivo da loja.
3. Play Console (US$ 25): criar o app, subir o AAB no **teste fechado**.
4. Conta pessoal nova: 12 testadores por 14 dias seguidos. **Comece a juntar os testadores já.**

## E. iPhone
1. Apple Developer Program (US$ 99 por ano).
2. **Honk of the Dead → 4**, abrir no Xcode (num Mac), assinar e enviar. Testar pelo TestFlight.

## F. Fichas das lojas
- Textos e imagens: `loja/`. Capturas de tela: tirar do jogo rodando.
- Política de privacidade: preencher `privacidade.html` e publicar num endereço público.
- Público-alvo: declarar **13 anos ou mais** (incluir crianças traz regras bem mais rígidas para anúncios).
- Classificação etária: violência contra pessoas em estilo realista, sem sangue. Responder ao questionário de novo com o visual atual.
- Dados (com AdMob): declarar ID de publicidade, localização aproximada, interações e diagnósticos,
  usados para publicidade. Conferir a lista atual que o Google publica para o SDK.
- "Contém anúncios": sim.
