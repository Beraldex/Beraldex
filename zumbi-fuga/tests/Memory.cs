using System.Collections.Generic;
using FugaLotada.Core;

/// <summary>O "aparelho" de um jogador nos testes.</summary>
public sealed class Memory : IStore
{
    readonly Dictionary<string, int> data = new Dictionary<string, int>();
    readonly Dictionary<string, string> texts = new Dictionary<string, string>();
    public int Get(string key, int fallback) => data.TryGetValue(key, out var v) ? v : fallback;
    public void Set(string key, int value) => data[key] = value;
    public string GetText(string key) => texts.TryGetValue(key, out var v) ? v : "";
    public void SetText(string key, string value) => texts[key] = value;
}
