# Arquitetura técnica e roteiro

## Estrutura de pastas (dentro do projeto Unity)

```
Assets/_Game/
  Scripts/
    Core/       GameManager, estados da partida
    Map/        Caminho (waypoints), lotes de construção
    Enemies/    Enemy, EnemySpawner
    Towers/     Tower, Targeting, Projectile
    Economy/    Sucata e vida do abrigo
    UI/         HUD e painel da torre
  Data/         ScriptableObjects de torres, zumbis e ondas
  Prefabs/
  Scenes/       MainMenu, Level01
  Art/
  Audio/
```

## Decisões

- **Dados em ScriptableObjects** (`TowerData`, `EnemyData`, `WaveData`): balancear sem mexer no código.
- **Caminho por waypoints:** com caminho fixo não é preciso pathfinding.
- **Object pooling** (`UnityEngine.Pool`) para zumbis e projéteis.
- **Eventos C#** entre lógica e interface, para a UI não controlar regras.
- **Estados da partida:** Preparação → Onda → Preparação … → Vitória ou Derrota.
- **Testes** com Unity Test Framework para economia, ondas e escolha de alvo.
- **Git:** `.gitignore` de Unity, *Force Text* na serialização e Git LFS para arte e áudio.

## Roteiro

| Marco | Entrega | Pronto quando |
|---|---|---|
| 0 | Projeto Unity criado e versionado | Abre sem erros numa cópia limpa |
| 1 | Mapa e um zumbi andando | Zumbi chega ao abrigo e tira vida |
| 2 | Torre Atirador | Construir, mirar e matar |
| 3 | Economia e ondas | Dá para vencer e perder |
| 4 | Arame, Molotov, Corredor, Brutamontes | As 10 ondas jogáveis |
| 5 | Melhorias, venda e interface | Partida completa sem usar o editor |
| 6 | Balanceamento, arte, som e build Windows | Outra pessoa joga sem explicação |
| 7 | Medidor de barulho | Muda as escolhas do jogador |
